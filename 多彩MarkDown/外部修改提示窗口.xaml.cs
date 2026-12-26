using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace 多彩MarkDown;

/// <summary>外部修改检测后用户所做的选择。</summary>
public enum 外部修改选择
{
    重新加载,
    保留当前内容,
    取消
}

/// <summary>
/// 提示当前文档已在外部被修改，由用户决定重新加载、保留当前内容还是取消操作。
/// </summary>
public partial class 外部修改提示窗口 : Window
{
    public 外部修改选择 结果 { get; private set; } = 外部修改选择.取消;

    public 外部修改提示窗口(string 文件名, bool 保存前, bool 有未保存更改)
    {
        InitializeComponent();
        SourceInitialized += 窗口_源已初始化;

        文件名文本.Text = $"「{文件名}」";
        var 取消文案 = 保存前 ? "取消保存" : "暂不处理";
        取消按钮.Content = 取消文案;
        取消名称文本.Text = 取消文案;

        if (有未保存更改)
        {
            未保存警告文本.Visibility = Visibility.Visible;
        }
    }

    public 外部修改选择 显示选择()
    {
        ShowDialog();
        return 结果;
    }

    private void 窗口_源已初始化(object? sender, EventArgs e)
    {
        var 窗口句柄 = new WindowInteropHelper(this).Handle;
        var 启用暗色 = 1;
        var 结果码 = 设置窗口属性(窗口句柄, 20, ref 启用暗色, Marshal.SizeOf<int>());
        if (结果码 != 0)
        {
            设置窗口属性(窗口句柄, 19, ref 启用暗色, Marshal.SizeOf<int>());
        }
    }

    [DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute")]
    private static extern int 设置窗口属性(IntPtr 窗口句柄, int 属性, ref int 属性值, int 值长度);

    private void 重新加载_Click(object sender, RoutedEventArgs e)
    {
        结果 = 外部修改选择.重新加载;
        Close();
    }

    private void 保留_Click(object sender, RoutedEventArgs e)
    {
        结果 = 外部修改选择.保留当前内容;
        Close();
    }

    private void 取消_Click(object sender, RoutedEventArgs e)
    {
        结果 = 外部修改选择.取消;
        Close();
    }
}
