using System.IO;
using System.Windows;

namespace 多彩MarkDown;

/// <summary>
/// 应用程序入口，负责创建主窗口并打开启动参数指定的文档。
/// </summary>
public partial class 应用 : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var 主窗口实例 = new 主窗口();
        主窗口实例.Show();

        if (e.Args.Length > 0)
        {
            var 启动路径 = Path.GetFullPath(e.Args[0]);
            主窗口实例.打开启动文档(启动路径);
        }
    }
}
