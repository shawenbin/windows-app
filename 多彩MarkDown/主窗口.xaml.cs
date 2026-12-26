using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Navigation;
using Markdig;
using Microsoft.Win32;
using WpfMarkdown = Markdig.Wpf.Markdown;

namespace 多彩MarkDown;

/// <summary>
/// 提供文本模式源码编辑与渲染模式富文本编辑，并负责两种模式之间的 Markdown 同步。
/// </summary>
public partial class 主窗口 : Window
{
    private static readonly UTF8Encoding UTF8无BOM = new(false);
    // 高级扩展默认把单个 ~x~ 解析为下标、^x^ 解析为上标，会吞掉中文区间写法（如 2025-07~09）。
    // Markdig 0.22 的 UseEmphasisExtras 在扩展已存在时不替换（AddIfNotAlready），
    // 必须先移除旧扩展，再以“删除线 + 高亮”重新添加，让单个 ~ 按字面显示。
    private static readonly MarkdownPipeline 渲染管道 = 构建渲染管道();

    private static MarkdownPipeline 构建渲染管道()
    {
        var 构建器 = new MarkdownPipelineBuilder().UseAdvancedExtensions();
        var 强调扩展 = 构建器.Extensions.Find<Markdig.Extensions.EmphasisExtras.EmphasisExtraExtension>();
        if (强调扩展 is not null)
        {
            构建器.Extensions.Remove(强调扩展);
        }
        构建器.UseEmphasisExtras(Markdig.Extensions.EmphasisExtras.EmphasisExtraOptions.Strikethrough |
                                 Markdig.Extensions.EmphasisExtras.EmphasisExtraOptions.Marked);
        return 构建器.Build();
    }

    /// <summary>磁盘文件指纹，用于识别外部程序对同一文件的修改。</summary>
    private sealed record 文件指纹(DateTime 修改时间Utc, long 字节数)
    {
        public static 文件指纹? 读取(string? 路径)
        {
            if (string.IsNullOrWhiteSpace(路径))
            {
                return null;
            }

            try
            {
                var 信息 = new FileInfo(路径);
                return 信息.Exists ? new 文件指纹(信息.LastWriteTimeUtc, 信息.Length) : null;
            }
            catch (Exception 异常) when (异常 is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return null;
            }
        }
    }

    private string? 当前文件路径;
    private 文件指纹? 已保存指纹;
    private 文件指纹? 已忽略的焦点指纹;
    private bool 已修改;
    private bool 正在更新文档;
    private bool 是否渲染模式;
    private bool 渲染内容已修改;

    public 主窗口()
    {
        InitializeComponent();
        SourceInitialized += 主窗口_源已初始化;
        Activated += 主窗口_激活;
        渲染编辑区.AddHandler(Hyperlink.RequestNavigateEvent, new RequestNavigateEventHandler(超链接_跳转));
        DataObject.AddPastingHandler(渲染编辑区, 渲染编辑区_粘贴);
        更新标题();
    }

    /// <summary>
    /// 打开通过命令行参数传入的文档。
    /// </summary>
    public void 打开启动文档(string 路径)
    {
        尝试打开文档(路径);
    }

    private void 新建_Click(object sender, RoutedEventArgs e) => 新建文档();

    private void 打开_Click(object sender, RoutedEventArgs e) => 打开文档();

    private void 保存_Click(object sender, RoutedEventArgs e) => 保存文档();

    private void 另存为_Click(object sender, RoutedEventArgs e) => 另存为文档();

    private void 退出_Click(object sender, RoutedEventArgs e) => Close();

    private void 切换模式_Click(object sender, RoutedEventArgs e) => 切换文本渲染模式();

    private void 行内样式_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string 标记 })
        {
            应用行内样式(标记);
        }
    }

    private void 块级样式_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string 样式 })
        {
            应用块级样式(样式);
        }
    }

    private void 清除样式_Click(object sender, RoutedEventArgs e) => 清除选区样式();

    private void 关于_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var 窗口 = new 关于窗口 { Owner = this };
            窗口.ShowDialog();
        }
        catch (Exception 异常)
        {
            MessageBox.Show(this, $"无法打开关于窗口：\n{异常.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void 编辑菜单_打开子菜单(object sender, RoutedEventArgs e)
    {
        // 撤销栈随焦点在两个编辑区之间切换，打开菜单时按当前编辑区刷新可用状态。
        撤销菜单.IsEnabled = 当前编辑区可撤销();
        恢复菜单.IsEnabled = 当前编辑区可恢复();
    }

    private bool 当前编辑区可撤销() => 是否渲染模式 ? 渲染编辑区.CanUndo : 编辑框.CanUndo;

    private bool 当前编辑区可恢复() => 是否渲染模式 ? 渲染编辑区.CanRedo : 编辑框.CanRedo;

    private void 撤销_Click(object sender, RoutedEventArgs e)
    {
        if (是否渲染模式)
        {
            渲染编辑区.Undo();
            return;
        }

        编辑框.Undo();
    }

    private void 恢复_Click(object sender, RoutedEventArgs e)
    {
        if (是否渲染模式)
        {
            渲染编辑区.Redo();
            return;
        }

        编辑框.Redo();
    }

    /// <summary>
    /// 仅在右键落在表格单元格内时弹出表格操作菜单；其余位置保持原行为。
    /// </summary>
    private void 渲染编辑区_右键(object sender, MouseButtonEventArgs e)
    {
        var 鼠标位置 = e.GetPosition(渲染编辑区);
        var 文档位置 = 渲染编辑区.GetPositionFromPoint(鼠标位置, true);
        var 单元格 = 表格编辑.定位单元格(文档位置);
        if (单元格 is null)
        {
            return;
        }

        e.Handled = true;

        if (文档位置 is not null)
        {
            渲染编辑区.CaretPosition = 文档位置;
        }

        var 菜单 = new ContextMenu
        {
            PlacementTarget = 渲染编辑区,
            Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint
        };
        菜单.Items.Add(创建菜单项("删除当前行", () => 表格编辑.删除行(单元格)));
        菜单.Items.Add(new Separator());
        菜单.Items.Add(创建菜单项("在上方插入行", () => 表格编辑.插入行(单元格, 在上方: true)));
        菜单.Items.Add(创建菜单项("在下方插入行", () => 表格编辑.插入行(单元格, 在上方: false)));
        菜单.Items.Add(new Separator());
        菜单.Items.Add(创建菜单项("删除当前列", () => 表格编辑.删除列(单元格)));
        菜单.Items.Add(new Separator());
        菜单.Items.Add(创建菜单项("在左侧插入列", () => 表格编辑.插入列(单元格, 在左侧: true)));
        菜单.Items.Add(创建菜单项("在右侧插入列", () => 表格编辑.插入列(单元格, 在左侧: false)));

        渲染编辑区.ContextMenu = 菜单;
        菜单.IsOpen = true;
    }

    private MenuItem 创建菜单项(string 标题, Action 操作)
    {
        var 项 = new MenuItem { Header = 标题 };
        项.Click += (_, _) =>
        {
            // 用 BeginChange/EndChange 把整次行列增删合并为一步，便于撤销。
            渲染编辑区.BeginChange();
            try
            {
                操作();
            }
            finally
            {
                渲染编辑区.EndChange();
            }

            标记渲染内容已修改();
        };
        return 项;
    }

    private void 应用行内样式(string 标记)
    {
        if (是否渲染模式)
        {
            富文本样式.应用行内样式(渲染编辑区, 标记);
            标记渲染内容已修改();
        }
        else
        {
            文本样式.应用行内样式(编辑框, 标记);
        }
    }

    private void 应用块级样式(string 样式)
    {
        if (是否渲染模式)
        {
            富文本样式.应用块级样式(渲染编辑区, 样式);
            标记渲染内容已修改();
        }
        else
        {
            文本样式.应用块级样式(编辑框, 样式);
        }
    }

    private void 清除选区样式()
    {
        if (是否渲染模式)
        {
            富文本样式.清除样式(渲染编辑区);
            标记渲染内容已修改();
        }
        else
        {
            文本样式.清除样式(编辑框);
        }
    }

    private void 新建文档()
    {
        if (!确认未保存更改())
        {
            return;
        }

        设置文档内容(string.Empty, null);
    }

    private void 打开文档()
    {
        if (!确认未保存更改())
        {
            return;
        }

        var 对话框 = new OpenFileDialog
        {
            Title = "打开 Markdown 文档",
            Filter = "Markdown 文档 (*.md;*.markdown;*.mdown;*.mkd)|*.md;*.markdown;*.mdown;*.mkd|文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*",
            DefaultExt = ".md",
            CheckFileExists = true,
            Multiselect = false
        };

        if (对话框.ShowDialog(this) == true)
        {
            尝试打开文档(对话框.FileName);
        }
    }

    /// <summary>以共享读写方式读取文档，不阻止其它进程读取或写入同一文件。</summary>
    private static string 读取文档(string 路径)
    {
        using var 流 = new FileStream(路径, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var 读取器 = new StreamReader(流, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return 读取器.ReadToEnd();
    }

    /// <summary>以共享读写方式写入文档（UTF-8 无 BOM），不独占文件。</summary>
    private static void 写入文档(string 路径, string 内容)
    {
        using var 流 = new FileStream(路径, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
        using var 写入器 = new StreamWriter(流, UTF8无BOM);
        写入器.Write(内容);
    }

    private bool 尝试打开文档(string 路径)
    {
        try
        {
            var 内容 = 读取文档(路径);
            设置文档内容(内容, Path.GetFullPath(路径), 打开后渲染: true);
            return true;
        }
        catch (Exception 异常) when (异常 is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            MessageBox.Show(this, $"无法打开文档：\n{异常.Message}", "打开失败", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    private void 主窗口_激活(object? sender, EventArgs e)
    {
        检查外部修改(保存前: false);
    }

    /// <summary>
    /// 比对磁盘指纹与打开（或上次保存）时的指纹，变化时由用户选择处理方式。
    /// 返回 true 表示可以继续保存；false 表示已重新加载或应中止本次操作。
    /// </summary>
    private bool 检查外部修改(bool 保存前)
    {
        if (string.IsNullOrWhiteSpace(当前文件路径) || 已保存指纹 is null)
        {
            return true;
        }

        var 当前指纹 = 文件指纹.读取(当前文件路径);
        if (当前指纹 == 已保存指纹 || (!保存前 && 当前指纹 == 已忽略的焦点指纹))
        {
            return true;
        }

        var 提示窗口 = new 外部修改提示窗口(
            Path.GetFileName(当前文件路径),
            保存前,
            已修改 || 渲染内容已修改)
        {
            Owner = this
        };
        var 选择 = 提示窗口.显示选择();

        switch (选择)
        {
            case 外部修改选择.重新加载:
                if (尝试打开文档(当前文件路径))
                {
                    状态文本.Text = $"已重新加载：{当前文件路径}";
                }
                else if (当前指纹 is null)
                {
                    // 文件已被外部删除或移走，暂不重复提示；下次保存会重新创建。
                    已保存指纹 = null;
                }

                已忽略的焦点指纹 = null;
                return false;

            case 外部修改选择.保留当前内容:
                已保存指纹 = 当前指纹;
                已忽略的焦点指纹 = null;
                状态文本.Text = "已保留当前内容，保存时将覆盖外部修改";
                return true;

            default:
                // 同一指纹在本次焦点周期内不再重复弹窗；主动保存时仍会再次提示。
                已忽略的焦点指纹 = 当前指纹;
                return false;
        }
    }

    private bool 保存文档()
    {
        if (string.IsNullOrWhiteSpace(当前文件路径))
        {
            return 另存为文档();
        }

        return 写入当前文档(当前文件路径);
    }

    private bool 另存为文档()
    {
        var 对话框 = new SaveFileDialog
        {
            Title = "保存 Markdown 文档",
            Filter = "Markdown 文档 (*.md)|*.md|所有文件 (*.*)|*.*",
            DefaultExt = ".md",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = 当前文件路径 is null ? "未命名.md" : Path.GetFileName(当前文件路径)
        };

        if (!string.IsNullOrEmpty(当前文件路径))
        {
            对话框.InitialDirectory = Path.GetDirectoryName(当前文件路径);
        }

        return 对话框.ShowDialog(this) == true && 写入当前文档(对话框.FileName);
    }

    private bool 写入当前文档(string 路径)
    {
        var 规范化路径 = Path.GetFullPath(路径);
        if (string.Equals(规范化路径, 当前文件路径, StringComparison.OrdinalIgnoreCase)
            && !检查外部修改(保存前: true))
        {
            return false;
        }

        try
        {
            同步渲染到源码();
        }
        catch (Exception 异常)
        {
            MessageBox.Show(this, $"无法将渲染内容同步为 Markdown：\n{异常.Message}", "同步失败", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }

        try
        {
            写入文档(路径, 编辑框.Text);
            当前文件路径 = 规范化路径;
            已保存指纹 = 文件指纹.读取(规范化路径);
            已忽略的焦点指纹 = null;
            已修改 = false;
            渲染内容已修改 = false;
            更新标题();
            状态文本.Text = $"已保存：{当前文件路径}";
            return true;
        }
        catch (Exception 异常) when (异常 is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            MessageBox.Show(this, $"无法保存文档：\n{异常.Message}", "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    private void 设置文档内容(string 内容, string? 路径, bool 打开后渲染 = false)
    {
        正在更新文档 = true;
        try
        {
            编辑框.Text = 内容;
            渲染编辑区.Document = new FlowDocument();
            当前文件路径 = 路径;
            已保存指纹 = 文件指纹.读取(路径);
            已忽略的焦点指纹 = null;
            已修改 = false;
            渲染内容已修改 = false;
        }
        finally
        {
            正在更新文档 = false;
        }

        显示文本模式();
        更新标题();
        更新编辑状态();

        if (打开后渲染)
        {
            显示渲染模式();
        }
    }

    private bool 确认未保存更改()
    {
        if (!已修改)
        {
            return true;
        }

        var 选择 = MessageBox.Show(
            this,
            "当前文档有未保存的更改，是否先保存？",
            "未保存的更改",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);

        return 选择 switch
        {
            MessageBoxResult.Yes => 保存文档(),
            MessageBoxResult.No => true,
            _ => false
        };
    }

    private void 编辑框_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (正在更新文档)
        {
            return;
        }

        已修改 = true;
        更新标题();
        更新编辑状态();
    }

    private void 渲染编辑区_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (正在更新文档 || !是否渲染模式)
        {
            return;
        }

        标记渲染内容已修改();
    }

    private void 渲染编辑区_粘贴(object sender, DataObjectPastingEventArgs e)
    {
        var 文本 = e.DataObject.GetData(DataFormats.UnicodeText) as string
            ?? e.DataObject.GetData(DataFormats.Text) as string;
        e.CancelCommand();
        e.Handled = true;

        if (文本 is null)
        {
            return;
        }

        渲染编辑区.Selection.Text = 文本;
        渲染编辑区.CaretPosition = 渲染编辑区.Selection.End;
        标记渲染内容已修改();
        渲染编辑区.Focus();
    }

    private void 标记渲染内容已修改()
    {
        渲染内容已修改 = true;
        已修改 = true;
        更新标题();
        更新编辑状态();
    }

    private void 更新标题()
    {
        var 文件名 = 当前文件路径 is null ? "未命名" : Path.GetFileName(当前文件路径);
        Title = $"{(已修改 ? "*" : string.Empty)}{文件名} - 多彩MarkDown";

        if (!已修改)
        {
            状态文本.Text = 当前文件路径 ?? "未命名";
        }
    }

    private void 更新编辑状态()
    {
        var 字符数 = 是否渲染模式
            ? new TextRange(渲染编辑区.Document.ContentStart, 渲染编辑区.Document.ContentEnd).Text.TrimEnd('\r', '\n').Length
            : 编辑框.Text.Length;
        字数状态.Text = $"{字符数} 个字符";
    }

    private void 切换文本渲染模式()
    {
        if (是否渲染模式)
        {
            try
            {
                同步渲染到源码();
                显示文本模式();
            }
            catch (Exception 异常)
            {
                MessageBox.Show(this, $"无法同步渲染内容：\n{异常.Message}", "同步失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return;
        }

        显示渲染模式();
    }

    private void 显示渲染模式()
    {
        try
        {
            正在更新文档 = true;
            // 中文句末的 **…。**下一句 会被 CommonMark 判为不可闭合，先临时修正再解析。
            var 预处理后 = 中文强调.预处理(编辑框.Text);
            var 渲染文档 = WpfMarkdown.ToFlowDocument(预处理后, 渲染管道);
            中文强调.清理(渲染文档);
            预览样式.配置文档(渲染文档);
            预览样式.应用区块间距(渲染文档);
            预览样式.统一列表缩进(渲染文档);
            预览样式.应用表格紧凑排版(渲染文档);
            表格列宽.应用(渲染文档, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            // 相对路径按文档目录解析；加载失败的图片退化为替代文字，避免留下大段空白。
            图片显示.应用(渲染文档,
                图片显示.收集图片地址(预处理后, 渲染管道),
                当前文件路径 is null ? null : Path.GetDirectoryName(当前文件路径),
                900);
            渲染编辑区.Document = 渲染文档;
            渲染编辑区.UpdateLayout();
            预览样式.应用类型颜色(渲染文档);

            渲染内容已修改 = false;
            是否渲染模式 = true;
            编辑框.Visibility = Visibility.Collapsed;
            渲染编辑区.Visibility = Visibility.Visible;
            渲染编辑区.UpdateLayout();
            渲染编辑区.UpdateLayout();
            模式菜单.Header = "文本模式";
        }
        catch (Exception 异常)
        {
            MessageBox.Show(this, $"无法生成渲染视图：\n{异常.Message}", "渲染失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            正在更新文档 = false;
        }

        渲染编辑区.Focus();
        更新编辑状态();
    }

    private void 显示文本模式()
    {
        是否渲染模式 = false;
        渲染编辑区.Visibility = Visibility.Collapsed;
        编辑框.Visibility = Visibility.Visible;
        模式菜单.Header = "渲染模式";
        编辑框.Focus();
        更新编辑状态();
    }

    private void 同步渲染到源码()
    {
        if (!是否渲染模式 || !渲染内容已修改)
        {
            return;
        }

        var Markdown内容 = Markdown序列化.转换(渲染编辑区.Document);
        正在更新文档 = true;
        try
        {
            编辑框.Text = Markdown内容;
            渲染内容已修改 = false;
        }
        finally
        {
            正在更新文档 = false;
        }
    }

    private void 超链接_跳转(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;

        if (e.Uri.IsAbsoluteUri && (e.Uri.Scheme == Uri.UriSchemeHttp || e.Uri.Scheme == Uri.UriSchemeHttps))
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
    }

    private void 主窗口_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F5)
        {
            切换文本渲染模式();
            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.N:
                    新建文档();
                    break;
                case Key.O:
                    打开文档();
                    break;
                case Key.S:
                    保存文档();
                    break;
                case Key.B:
                    应用行内样式("**");
                    break;
                case Key.I:
                    应用行内样式("*");
                    break;
                case Key.D1:
                    应用块级样式("一级标题");
                    break;
                case Key.D2:
                    应用块级样式("二级标题");
                    break;
                case Key.D3:
                    应用块级样式("三级标题");
                    break;
                case Key.D0:
                    应用块级样式("正文");
                    break;
                case Key.Q:
                    应用块级样式("引用");
                    break;
                case Key.U:
                    应用块级样式("无序列表");
                    break;
                case Key.Space:
                    清除选区样式();
                    break;
                default:
                    return;
            }

            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
        {
            switch (e.Key)
            {
                case Key.S:
                    另存为文档();
                    break;
                case Key.B:
                    应用行内样式("***");
                    break;
                case Key.X:
                    应用行内样式("~~");
                    break;
                case Key.H:
                    应用行内样式("==");
                    break;
                case Key.C:
                    应用行内样式("`");
                    break;
                case Key.O:
                    应用块级样式("有序列表");
                    break;
                default:
                    return;
            }

            e.Handled = true;
        }
    }

    private void 主窗口_源已初始化(object? sender, EventArgs e)
    {
        var 窗口句柄 = new WindowInteropHelper(this).Handle;
        var 启用暗色 = 1;
        var 结果 = 设置窗口属性(窗口句柄, 20, ref 启用暗色, Marshal.SizeOf<int>());

        if (结果 != 0)
        {
            设置窗口属性(窗口句柄, 19, ref 启用暗色, Marshal.SizeOf<int>());
        }

        应用任务栏图标(窗口句柄);
    }

    /// <summary>
    /// 显式把项目图标（构建时由 图标.ico 写入 exe 的图标资源）设为任务的窗口图标。
    ///
    /// WPF 的 Window.Icon 已设置过一次，但个别系统上任务栏按钮会沿用旧缓存或取不到小图标；
    /// 这里在窗口句柄创建后直接发送 WM_SETICON，分别指定 ICON_SMALL 与 ICON_BIG，
    /// 保证任务栏使用项目里的多彩图标。
    /// </summary>
    private void 应用任务栏图标(IntPtr 窗口句柄)
    {
        var 程序路径 = Environment.ProcessPath;
        if (string.IsNullOrEmpty(程序路径) || !File.Exists(程序路径))
        {
            return;
        }

        var 大图标 = new IntPtr[1];
        var 小图标 = new IntPtr[1];
        if (提取程序图标(程序路径, 0, 大图标, 小图标, 1) == 0)
        {
            return;
        }

        const uint 设置图标消息 = 0x0080; // WM_SETICON
        const int 小图标类型 = 0;         // ICON_SMALL：任务栏、窗口标题栏使用
        const int 大图标类型 = 1;         // ICON_BIG：Alt+Tab 等使用

        if (小图标[0] != IntPtr.Zero)
        {
            发送窗口消息(窗口句柄, 设置图标消息, new IntPtr(小图标类型), 小图标[0]);
        }

        if (大图标[0] != IntPtr.Zero)
        {
            发送窗口消息(窗口句柄, 设置图标消息, new IntPtr(大图标类型), 大图标[0]);
        }
    }

    [DllImport("shell32.dll", EntryPoint = "ExtractIconExW", CharSet = CharSet.Unicode)]
    private static extern uint 提取程序图标(string 文件路径, int 图标索引, IntPtr[] 大图标, IntPtr[] 小图标, uint 数量);

    [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
    private static extern IntPtr 发送窗口消息(IntPtr 窗口句柄, uint 消息, IntPtr 参数一, IntPtr 参数二);

    [DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute")]
    private static extern int 设置窗口属性(IntPtr 窗口句柄, int 属性, ref int 属性值, int 值长度);

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!确认未保存更改())
        {
            e.Cancel = true;
        }

        base.OnClosing(e);
    }
}











