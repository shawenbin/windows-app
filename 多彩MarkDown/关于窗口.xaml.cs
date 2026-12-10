using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Navigation;

namespace 多彩MarkDown;

/// <summary>
/// 显示程序名称、版本、作者与可点击的项目网址。
/// </summary>
public partial class 关于窗口 : Window
{
    public 关于窗口()
    {
        InitializeComponent();
        SourceInitialized += 关于窗口_源已初始化;

        var 信息版本 = typeof(关于窗口).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrEmpty(信息版本))
        {
            var 加号位置 = 信息版本.IndexOf('+');
            if (加号位置 > 0)
            {
                信息版本 = 信息版本[..加号位置];
            }
        }
        版本文本.Text = $"版本 {信息版本 ?? "1.0.0"}";
    }

    private void 关于窗口_源已初始化(object? sender, EventArgs e)
    {
        var 窗口句柄 = new WindowInteropHelper(this).Handle;
        var 启用暗色 = 1;
        var 结果 = 设置窗口属性(窗口句柄, 20, ref 启用暗色, Marshal.SizeOf<int>());
        if (结果 != 0)
        {
            设置窗口属性(窗口句柄, 19, ref 启用暗色, Marshal.SizeOf<int>());
        }
    }

    [DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute")]
    private static extern int 设置窗口属性(IntPtr 窗口句柄, int 属性, ref int 属性值, int 值长度);

    private void 项目链接_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        if (e.Uri.IsAbsoluteUri && e.Uri.Scheme == Uri.UriSchemeHttps)
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        e.Handled = true;
    }

    private void 确定_Click(object sender, RoutedEventArgs e) => Close();
}
