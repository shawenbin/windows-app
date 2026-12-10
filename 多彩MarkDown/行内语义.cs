using System.Windows;

namespace 多彩MarkDown;

/// <summary>
/// 附加到具体 Run/Span 上的可组合语义；null 表示沿用 Markdig 原始标记，false 表示明确取消。
/// </summary>
internal static class 行内语义
{
    public static readonly DependencyProperty 粗体Property = 注册("粗体");
    public static readonly DependencyProperty 斜体Property = 注册("斜体");
    public static readonly DependencyProperty 删除线Property = 注册("删除线");
    public static readonly DependencyProperty 高亮Property = 注册("高亮");
    public static readonly DependencyProperty 行内代码Property = 注册("行内代码");

    public static bool? 读取粗体(DependencyObject 元素) => 读取(元素, 粗体Property);
    public static bool? 读取斜体(DependencyObject 元素) => 读取(元素, 斜体Property);
    public static bool? 读取删除线(DependencyObject 元素) => 读取(元素, 删除线Property);
    public static bool? 读取高亮(DependencyObject 元素) => 读取(元素, 高亮Property);
    public static bool? 读取行内代码(DependencyObject 元素) => 读取(元素, 行内代码Property);

    public static void 设置粗体(DependencyObject 元素, bool? 值) => 元素.SetValue(粗体Property, 值);
    public static void 设置斜体(DependencyObject 元素, bool? 值) => 元素.SetValue(斜体Property, 值);
    public static void 设置删除线(DependencyObject 元素, bool? 值) => 元素.SetValue(删除线Property, 值);
    public static void 设置高亮(DependencyObject 元素, bool? 值) => 元素.SetValue(高亮Property, 值);
    public static void 设置行内代码(DependencyObject 元素, bool? 值) => 元素.SetValue(行内代码Property, 值);

    private static DependencyProperty 注册(string 名称) =>
        DependencyProperty.RegisterAttached(名称, typeof(bool?), typeof(行内语义),
            new PropertyMetadata(null));

    private static bool? 读取(DependencyObject 元素, DependencyProperty 属性) =>
        (bool?)元素.GetValue(属性);
}
