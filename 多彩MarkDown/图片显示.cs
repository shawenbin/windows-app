using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Markdig.Wpf;
using 块 = System.Windows.Documents.Block;

namespace 多彩MarkDown;

/// <summary>
/// 让渲染模式中的图片能正确显示。
///
/// Markdig.Wpf 把图片渲染成 InlineUIContainer(Button)，并且会先用
/// <c>Uri.IsWellFormedUriString</c> 校验地址；任何含中文的相对路径都会被判为非法，
/// 地址随即被替换成 <c>#</c>，于是本地图片必然加载失败，控件却仍然占位，
/// 表现为章节之间莫名的大段空白。
///
/// 因此这里不依赖元素上的地址，而是从 Markdig 语法树按文档顺序取出真实地址，
/// 与 FlowDocument 中的图片容器逐一配对，再按文档目录解析、等比缩放显示。
/// </summary>
internal static class 图片显示
{
    /// <summary>
    /// 遍历文档，修正所有图片元素。
    /// </summary>
    /// <param name="文档">待处理的文档。</param>
    /// <param name="图片地址列表">按文档顺序排列的图片原始地址。</param>
    /// <param name="文档目录">当前 Markdown 文件所在目录，用于解析相对路径。</param>
    /// <param name="最大宽度">图片允许的最大显示宽度。</param>
    public static void 应用(FlowDocument 文档, IReadOnlyList<string> 图片地址列表, string? 文档目录, double 最大宽度)
    {
        var 容器列表 = 枚举图片容器(文档).ToArray();
        for (var 序号 = 0; 序号 < 容器列表.Length; 序号++)
        {
            var 容器 = 容器列表[序号];

            // 优先用语法树里的地址；数量不一致时退回元素上的地址（可能是 #）。
            var 地址 = 序号 < 图片地址列表.Count ? 图片地址列表[序号] : 取元素地址(容器);
            if (地址 is null)
            {
                continue;
            }

            var 完整路径 = 解析路径(地址, 文档目录);
            if (完整路径 is null || !File.Exists(完整路径))
            {
                容器.Child = 创建替代文字(地址, 完整路径);
                continue;
            }

            try
            {
                容器.Child = 创建图片元素(完整路径, 最大宽度);
            }
            catch (Exception 异常) when (异常 is IOException or NotSupportedException or ArgumentException or UriFormatException)
            {
                容器.Child = 创建替代文字(地址, 完整路径);
            }
        }
    }

    /// <summary>
    /// 从 Markdig 语法树按文档顺序收集图片地址。
    /// </summary>
    public static IReadOnlyList<string> 收集图片地址(string markdown, MarkdownPipeline 管道)
    {
        var 文档 = Markdig.Markdown.Parse(markdown, 管道);
        var 结果 = new List<string>();
        foreach (var 链接 in 文档.Descendants<LinkInline>().OfType<LinkInline>())
        {
            if (链接.IsImage && !string.IsNullOrEmpty(链接.Url))
            {
                结果.Add(链接.Url);
            }
        }

        return 结果;
    }

    private static IEnumerable<InlineUIContainer> 枚举图片容器(FlowDocument 文档)
    {
        var 结果 = new List<InlineUIContainer>();
        foreach (var 段落 in 枚举段落(文档.Blocks))
        {
            foreach (var 容器 in 段落.Inlines.OfType<InlineUIContainer>())
            {
                结果.Add(容器);
            }
        }

        return 结果;
    }

    private static string? 取元素地址(InlineUIContainer 容器)
    {
        if (容器.Child is Button 按钮 &&
            按钮.Command == Commands.Image &&
            按钮.CommandParameter is string 地址 &&
            !string.IsNullOrWhiteSpace(地址))
        {
            return 地址;
        }

        return null;
    }

    private static string? 解析路径(string 地址, string? 文档目录)
    {
        // Markdig 对非法 URI 会用 "#" 占位，这种情况无法定位文件。
        var 解码后 = Uri.UnescapeDataString(地址);
        if (解码后 == "#" || string.IsNullOrWhiteSpace(解码后))
        {
            return null;
        }

        if (Path.IsPathRooted(解码后))
        {
            return 解码后;
        }

        if (string.IsNullOrEmpty(文档目录))
        {
            return null;
        }

        return Path.GetFullPath(Path.Combine(文档目录, 解码后));
    }

    private static UIElement 创建图片元素(string 完整路径, double 最大宽度)
    {
        var 位图 = new BitmapImage();
        位图.BeginInit();
        位图.CacheOption = BitmapCacheOption.OnLoad; // 读完即释放文件句柄，避免锁住图片
        位图.UriSource = new Uri(完整路径, UriKind.Absolute);
        位图.EndInit();
        位图.Freeze();

        var 原始宽 = 位图.Width;
        var 原始高 = 位图.Height;
        var 缩放 = 原始宽 > 最大宽度 ? 最大宽度 / 原始宽 : 1.0;

        var 图片 = new Image
        {
            Source = 位图,
            Width = Math.Round(原始宽 * 缩放),
            Height = Math.Round(原始高 * 缩放),
            Stretch = Stretch.Fill,
            ToolTip = "点击用系统默认程序打开"
        };
        图片.Cursor = Cursors.Hand;
        图片.MouseLeftButtonUp += (_, _) => 用默认程序打开(完整路径);
        return 图片;
    }

    private static UIElement 创建替代文字(string 地址, string? 完整路径)
    {
        var 说明 = string.IsNullOrEmpty(完整路径) || 完整路径 == "#"
            ? Uri.UnescapeDataString(地址)
            : Path.GetFileName(完整路径);
        return new TextBlock
        {
            Text = $"[图片未找到：{说明}]",
            Foreground = (Brush)Application.Current.FindResource("次要文字画刷"),
            FontStyle = FontStyles.Italic,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 2, 0, 2)
        };
    }

    private static void 用默认程序打开(string 路径)
    {
        try
        {
            Process.Start(new ProcessStartInfo(路径) { UseShellExecute = true });
        }
        catch (Exception 异常) when (异常 is IOException or System.ComponentModel.Win32Exception)
        {
            MessageBox.Show($"无法打开图片：\n{异常.Message}", "打开失败", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static IEnumerable<Paragraph> 枚举段落(IEnumerable<System.Windows.Documents.Block> 块集合)
    {
        foreach (var 块 in 块集合)
        {
            switch (块)
            {
                case Paragraph 段落:
                    yield return 段落;
                    break;
                case Section 节:
                    foreach (var 段落 in 枚举段落(节.Blocks))
                    {
                        yield return 段落;
                    }
                    break;
                case List 列表:
                    foreach (var 段落 in 列表.ListItems.SelectMany(项 => 枚举段落(项.Blocks)))
                    {
                        yield return 段落;
                    }
                    break;
                case Table 表格:
                    foreach (var 段落 in 表格.RowGroups.SelectMany(组 => 组.Rows)
                                 .SelectMany(行 => 行.Cells)
                                 .SelectMany(单元格 => 枚举段落(单元格.Blocks)))
                    {
                        yield return 段落;
                    }
                    break;
            }
        }
    }
}