using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Markdig.Wpf;

namespace 多彩MarkDown;

/// <summary>
/// 为 Markdig.Wpf 的语义样式键提供纯黑、按元素着色的阅读主题。
/// </summary>
internal static class 预览样式
{
    private static readonly FontFamily 正文字体 = new("Segoe UI Variable Text, Microsoft YaHei UI");
    private static readonly FontFamily 代码字体 = new("Cascadia Mono, Consolas, Microsoft YaHei UI");

    public static void 配置文档(FlowDocument 文档)
    {
        文档.FontFamily = 正文字体;
        文档.FontSize = 18;
        文档.Foreground = 取画刷("正文画刷");
        文档.Background = 取画刷("窗口背景画刷");
        文档.PagePadding = new Thickness(48, 36, 48, 56);
        文档.ColumnWidth = 960;
        文档.IsColumnWidthFlexible = true;
        文档.TextAlignment = TextAlignment.Left;

        文档.Resources[Styles.DocumentStyleKey] = 创建样式(typeof(FlowDocument), "文档",
            (TextElement.FontFamilyProperty, 正文字体),
            (FlowDocument.TextAlignmentProperty, TextAlignment.Left));

        文档.Resources[Styles.ParagraphStyleKey] = 创建样式(typeof(Paragraph), "正文段落",
            (TextElement.ForegroundProperty, 取画刷("正文画刷")),
            (TextElement.FontSizeProperty, 18.0),
            (Block.LineHeightProperty, 31.0),
            (Block.MarginProperty, new Thickness(0, 0, 0, 16)));

        添加标题(文档, Styles.Heading1StyleKey, 1, 36, 48, 8, 22, true);
        添加标题(文档, Styles.Heading2StyleKey, 2, 29, 40, 26, 18, true);
        添加标题(文档, Styles.Heading3StyleKey, 3, 24, 34, 22, 14, false);
        添加标题(文档, Styles.Heading4StyleKey, 4, 21, 30, 18, 12, false);
        添加标题(文档, Styles.Heading5StyleKey, 5, 19, 28, 16, 10, false);
        添加标题(文档, Styles.Heading6StyleKey, 6, 18, 27, 14, 10, false);

        文档.Resources[Styles.CodeStyleKey] = 创建样式(typeof(Run), "行内代码",
            (TextElement.ForegroundProperty, 取画刷("代码画刷")),
            (TextElement.BackgroundProperty, 取画刷("代码背景画刷")),
            (TextElement.FontFamilyProperty, 代码字体),
            (TextElement.FontSizeProperty, 16.0));

        文档.Resources[Styles.CodeBlockStyleKey] = 创建样式(typeof(Paragraph), "代码块",
            (TextElement.ForegroundProperty, 取画刷("代码画刷")),
            (TextElement.BackgroundProperty, 取画刷("代码背景画刷")),
            (TextElement.FontFamilyProperty, 代码字体),
            (TextElement.FontSizeProperty, 15.0),
            // 行高不宜远大于字号：多出的高度会全部落在文字下方，看起来“下间距过大”。
            (Block.LineHeightProperty, 22.0),
            (Block.PaddingProperty, new Thickness(18, 12, 18, 9)),
            (Block.MarginProperty, new Thickness(0, 10, 0, 16)),
            (Block.BorderBrushProperty, 取画刷("边框画刷")),
            (Block.BorderThicknessProperty, new Thickness(1)));

        文档.Resources[Styles.QuoteBlockStyleKey] = 创建样式(typeof(Section), "引用",
            (TextElement.ForegroundProperty, 取画刷("引用画刷")),
            (TextElement.BackgroundProperty, new SolidColorBrush(Color.FromRgb(5, 9, 14))),
            (Block.BorderBrushProperty, 取画刷("链接画刷")),
            (Block.BorderThicknessProperty, new Thickness(3, 0, 0, 0)),
            (Block.PaddingProperty, new Thickness(18, 6, 12, 3)),
            (Block.MarginProperty, new Thickness(0, 10, 0, 16)));

        文档.Resources[Styles.HyperlinkStyleKey] = 创建样式(typeof(Hyperlink), "链接",
            (TextElement.ForegroundProperty, 取画刷("链接画刷")),
            (TextBlock.TextDecorationsProperty, TextDecorations.Underline));

        文档.Resources[Styles.StrikeThroughStyleKey] = 创建样式(typeof(Span), "删除线",
            (TextElement.ForegroundProperty, 取画刷("次要文字画刷")),
            (TextBlock.TextDecorationsProperty, TextDecorations.Strikethrough));

        文档.Resources[Styles.MarkedStyleKey] = 创建样式(typeof(Span), "高亮",
            (TextElement.ForegroundProperty, 取画刷("高亮画刷")),
            (TextElement.BackgroundProperty, new SolidColorBrush(Color.FromRgb(61, 47, 0))));

        文档.Resources[Styles.InsertedStyleKey] = 创建样式(typeof(Span), "插入",
            (TextElement.ForegroundProperty, 取画刷("代码画刷")),
            (TextBlock.TextDecorationsProperty, TextDecorations.Underline));

        文档.Resources[Styles.SubscriptStyleKey] = 创建样式(typeof(Span), "下标",
            (TextElement.ForegroundProperty, 取画刷("斜体画刷")),
            (Typography.VariantsProperty, FontVariants.Subscript));

        文档.Resources[Styles.SuperscriptStyleKey] = 创建样式(typeof(Span), "上标",
            (TextElement.ForegroundProperty, 取画刷("斜体画刷")),
            (Typography.VariantsProperty, FontVariants.Superscript));

        文档.Resources[Styles.TableStyleKey] = 创建样式(typeof(Table), "表格",
            (Block.BorderBrushProperty, 取画刷("边框画刷")),
            (Block.BorderThicknessProperty, new Thickness(1)),
            (Block.MarginProperty, new Thickness(0, 4, 0, 20)),
            (Table.CellSpacingProperty, 0.0));

        文档.Resources[Styles.TableCellStyleKey] = 创建样式(typeof(TableCell), "表格单元格",
            (Block.BorderBrushProperty, 取画刷("边框画刷")),
            (Block.BorderThicknessProperty, new Thickness(0, 0, 1, 1)),
            (Block.PaddingProperty, new Thickness(12, 6, 12, 6)));

        文档.Resources[Styles.TableHeaderStyleKey] = 创建样式(typeof(TableRow), "表头",
            (TextElement.ForegroundProperty, 取画刷("标题画刷")),
            (TextElement.FontWeightProperty, FontWeights.SemiBold),
            (TableRow.BackgroundProperty, new SolidColorBrush(Color.FromRgb(10, 17, 26))));

        文档.Resources[Styles.ThematicBreakStyleKey] = 创建样式(typeof(Line), "分隔线",
            (Shape.StretchProperty, Stretch.Fill),
            (Shape.StrokeProperty, 取画刷("边框画刷")),
            (Shape.StrokeThicknessProperty, 1.0));

        文档.Resources[Styles.TaskListStyleKey] = 创建样式(typeof(CheckBox), "任务列表",
            (Control.MarginProperty, new Thickness(0, 0, 6, -2)),
            (Control.ForegroundProperty, 取画刷("代码画刷")));
    }

    /// <summary>
    /// 引用块内部的段落不能沿用正文的 16px 段后距，否则底部的实际留白会比顶部大出一截。
    /// 引用内可能嵌列表，列表项里的段落同样会带来 16px 段后距，必须一并清零。
    /// </summary>
    public static void 应用区块间距(FlowDocument 文档)
    {
        foreach (var 节 in 文档.Blocks.OfType<Section>().Where(节 => Equals(节.Tag, "引用")))
        {
            foreach (var 段落 in 枚举全部段落(节.Blocks))
            {
                段落.Margin = new Thickness(0);
                段落.LineHeight = 28;
            }

            // 列表在引用内会带上主题默认的左右外边距与内边距：垂直方向必须归零，
            // 否则引用块底部会多出一截空白；水平方向保留缩进，避免圆点贴住左侧竖线。
            foreach (var 列表 in 节.Blocks.OfType<List>())
            {
                列表.Margin = new Thickness(18, 0, 0, 0);
                列表.Padding = new Thickness(0);
                列表.LineHeight = 28;
            }
        }
    }

    private static IEnumerable<Paragraph> 枚举全部段落(IEnumerable<System.Windows.Documents.Block> 块集合)
    {
        foreach (var 块 in 块集合)
        {
            switch (块)
            {
                case Paragraph 段落:
                    yield return 段落;
                    break;
                case Section 节:
                    foreach (var 段落 in 枚举全部段落(节.Blocks))
                    {
                        yield return 段落;
                    }
                    break;
                case List 列表:
                    foreach (var 段落 in 列表.ListItems.SelectMany(项 => 枚举全部段落(项.Blocks)))
                    {
                        yield return 段落;
                    }
                    break;
                case Table 表格:
                    foreach (var 段落 in 表格.RowGroups.SelectMany(组 => 组.Rows)
                                 .SelectMany(行 => 行.Cells)
                                 .SelectMany(单元格 => 枚举全部段落(单元格.Blocks)))
                    {
                        yield return 段落;
                    }
                    break;
            }
        }
    }

    /// <summary>
    /// 统一有序/无序列表的正文起点。
    ///
    /// WPF 的列表标记宽度由字形决定（`•` 比 `1.` 窄），因此两类列表的正文起点天然不同
    /// （实测 52.9 与 76.8，相差约 24px）。这里给所有列表设定一致的水平内边距，
    /// 并按标记类型补偿 MarkerOffset，使两类列表的第一列文字落在同一垂直线上。
    /// </summary>
    public static void 统一列表缩进(FlowDocument 文档)
    {
        foreach (var 列表 in 文档.Blocks.OfType<List>())
        {
            应用列表缩进(列表);
        }
    }

    private static void 应用列表缩进(List 列表)
    {
        // 统一左缩进，使外层容器与正文段落保持同一左边界。
        列表.Margin = new Thickness(0);
        列表.Padding = new Thickness(24, 0, 0, 0);

        // MarkerOffset 表示标记与正文之间的距离；取同一正值即可让两类列表的
        // 正文起点一致，同时都保留标记与文字之间的空隙。
        列表.MarkerOffset = 8;

        foreach (var 项 in 列表.ListItems)
        {
            项.Margin = new Thickness(0);
            项.Padding = new Thickness(0);

            foreach (var 子列表 in 项.Blocks.OfType<List>())
            {
                应用列表缩进(子列表);
            }
        }
    }
    /// <summary>
    /// 表格内段落使用紧凑排版：清零段后距并把行高压到 26，配合单元格 6px 上下内边距，
    /// 使每行视觉高度约为 40px。正文段落样式是全局共用的，故只在单元格内做本地覆盖。
    /// </summary>
    public static void 紧凑化单元格段落(TableCell 单元格)
    {
        foreach (var 段落 in 单元格.Blocks.OfType<Paragraph>())
        {
            段落.Margin = new Thickness(0);
            段落.LineHeight = 26;
        }
    }

    /// <summary>
    /// 遍历文档内所有表格，统一应用紧凑行距。
    /// </summary>
    public static void 应用表格紧凑排版(FlowDocument 文档)
    {
        foreach (var 表格 in 文档.Blocks.OfType<Table>().ToArray())
        {
            foreach (var 单元格 in 表格.RowGroups.SelectMany(组 => 组.Rows).SelectMany(行 => 行.Cells))
            {
                紧凑化单元格段落(单元格);
            }
        }
    }

    /// <summary>
    /// 补充没有专用资源键的 WPF 类型，并处理引用和表头中的继承关系。
    /// </summary>
    public static void 应用类型颜色(DependencyObject 当前元素, bool 位于引用 = false, bool 位于表头 = false)
    {
        switch (当前元素)
        {
            case Bold 粗体:
                粗体.Foreground = 取画刷("粗体画刷");
                break;
            case Italic 斜体:
                斜体.Foreground = 取画刷("斜体画刷");
                break;
            case Hyperlink 链接:
                链接.Foreground = 取画刷("链接画刷");
                break;
            case ListItem 列表项:
                // 子段落会覆盖正文颜色，列表符号则继承此处的粉色。
                列表项.Foreground = 取画刷("列表画刷");
                break;
            case Section 节 when Equals(节.Tag, "引用"):
                位于引用 = true;
                break;
            case TableRow 行 when Equals(行.Tag, "表头"):
                位于表头 = true;
                break;
            case Paragraph 段落 when Equals(段落.Tag, "正文段落") && 位于引用:
                段落.Foreground = 取画刷("引用画刷");
                break;
            case Paragraph 段落 when Equals(段落.Tag, "正文段落") && 位于表头:
                段落.Foreground = 取画刷("标题画刷");
                break;
        }

        foreach (var 子元素 in LogicalTreeHelper.GetChildren(当前元素))
        {
            if (子元素 is DependencyObject 依赖对象)
            {
                应用类型颜色(依赖对象, 位于引用, 位于表头);
            }
        }
    }

    private static void 添加标题(FlowDocument 文档, object 键, int 级别, double 字号, double 行高,
        double 上间距, double 下间距, bool 显示下划线)
    {
        var 样式 = 创建样式(typeof(Paragraph), $"标题{级别}",
            (TextElement.ForegroundProperty, 取画刷("标题画刷")),
            (TextElement.FontSizeProperty, 字号),
            (TextElement.FontWeightProperty, 级别 <= 2 ? FontWeights.Bold : FontWeights.SemiBold),
            (Block.LineHeightProperty, 行高),
            (Block.MarginProperty, new Thickness(0, 上间距, 0, 下间距)),
            (Block.PaddingProperty, 显示下划线 ? new Thickness(0, 0, 0, 10) : new Thickness(0)),
            (Block.BorderBrushProperty, 取画刷("边框画刷")),
            (Block.BorderThicknessProperty, 显示下划线 ? new Thickness(0, 0, 0, 1) : new Thickness(0)));
        文档.Resources[键] = 样式;
    }

    private static Style 创建样式(Type 目标类型, string 语义标记,
        params (DependencyProperty 属性, object 值)[] 设置列表)
    {
        var 样式 = new Style(目标类型);
        var 标记属性 = typeof(FrameworkElement).IsAssignableFrom(目标类型)
            ? FrameworkElement.TagProperty
            : FrameworkContentElement.TagProperty;
        样式.Setters.Add(new Setter(标记属性, 语义标记));

        foreach (var (属性, 值) in 设置列表)
        {
            样式.Setters.Add(new Setter(属性, 值));
        }

        return 样式;
    }

    private static Brush 取画刷(string 键) => (Brush)Application.Current.FindResource(键);
}


