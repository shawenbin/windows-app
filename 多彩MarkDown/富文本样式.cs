using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Markdig.Wpf;

namespace 多彩MarkDown;

/// <summary>
/// 对渲染模式中的 RichTextBox 选区应用可视化样式，并记录可组合的 Markdown 语义。
/// </summary>
internal static class 富文本样式
{
    private static readonly FontFamily 正文字体 = new("Segoe UI Variable Text, Microsoft YaHei UI");
    private static readonly FontFamily 代码字体 = new("Cascadia Mono, Consolas, Microsoft YaHei UI");
    private static readonly Color 高亮背景色 = Color.FromRgb(61, 47, 0);

    public static void 应用行内样式(RichTextBox 编辑器, string 标记)
    {
        switch (标记)
        {
            case "**":
                切换粗体(编辑器);
                break;
            case "*":
                切换斜体(编辑器);
                break;
            case "***":
                切换粗斜体(编辑器);
                break;
            case "~~":
                切换删除线(编辑器);
                break;
            case "==":
                切换高亮(编辑器);
                break;
            case "`":
                切换行内代码(编辑器);
                break;
        }

        编辑器.Focus();
    }

    public static void 应用块级样式(RichTextBox 编辑器, string 样式)
    {
        switch (样式)
        {
            case "一级标题":
                设置段落样式(编辑器, Styles.Heading1StyleKey, "标题1");
                break;
            case "二级标题":
                设置段落样式(编辑器, Styles.Heading2StyleKey, "标题2");
                break;
            case "三级标题":
                设置段落样式(编辑器, Styles.Heading3StyleKey, "标题3");
                break;
            case "正文":
                设置段落样式(编辑器, Styles.ParagraphStyleKey, "正文段落");
                break;
            case "引用":
                切换引用(编辑器);
                break;
            case "无序列表":
                EditingCommands.ToggleBullets.Execute(null, 编辑器);
                break;
            case "有序列表":
                EditingCommands.ToggleNumbering.Execute(null, 编辑器);
                break;
        }

        编辑器.Focus();
    }

    public static void 清除样式(RichTextBox 编辑器)
    {
        var 选区 = 编辑器.Selection;
        选区.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Normal);
        选区.ApplyPropertyValue(TextElement.FontStyleProperty, FontStyles.Normal);
        选区.ApplyPropertyValue(TextElement.FontFamilyProperty, 正文字体);
        选区.ApplyPropertyValue(TextElement.ForegroundProperty, Application.Current.FindResource("正文画刷"));
        选区.ApplyPropertyValue(TextElement.BackgroundProperty, Brushes.Transparent);
        选区.ApplyPropertyValue(TextBlock.TextDecorationsProperty, new TextDecorationCollection());

        foreach (var 内联 in 枚举选区内联(编辑器))
        {
            行内语义.设置粗体(内联, false);
            行内语义.设置斜体(内联, false);
            行内语义.设置删除线(内联, false);
            行内语义.设置高亮(内联, false);
            行内语义.设置行内代码(内联, false);
        }

        设置段落样式(编辑器, Styles.ParagraphStyleKey, "正文段落");
        解除引用与列表(编辑器);
        编辑器.Focus();
    }

    private static void 切换粗体(RichTextBox 编辑器)
    {
        var 已启用 = 是粗体(编辑器.Selection);
        EditingCommands.ToggleBold.Execute(null, 编辑器);
        foreach (var 内联 in 枚举选区内联(编辑器))
        {
            行内语义.设置粗体(内联, !已启用);
        }
    }

    private static void 切换斜体(RichTextBox 编辑器)
    {
        var 已启用 = 是斜体(编辑器.Selection);
        EditingCommands.ToggleItalic.Execute(null, 编辑器);
        foreach (var 内联 in 枚举选区内联(编辑器))
        {
            行内语义.设置斜体(内联, !已启用);
        }
    }

    private static void 切换粗斜体(RichTextBox 编辑器)
    {
        var 已粗体 = 是粗体(编辑器.Selection);
        var 已斜体 = 是斜体(编辑器.Selection);
        EditingCommands.ToggleBold.Execute(null, 编辑器);
        EditingCommands.ToggleItalic.Execute(null, 编辑器);
        foreach (var 内联 in 枚举选区内联(编辑器))
        {
            行内语义.设置粗体(内联, !已粗体);
            行内语义.设置斜体(内联, !已斜体);
        }
    }

    private static bool 是粗体(TextRange 选区) =>
        选区.GetPropertyValue(TextElement.FontWeightProperty) is FontWeight 字重 && 字重 >= FontWeights.SemiBold;

    private static bool 是斜体(TextRange 选区) =>
        选区.GetPropertyValue(TextElement.FontStyleProperty) is FontStyle 字体风格 && 字体风格 == FontStyles.Italic;

    private static void 切换删除线(RichTextBox 编辑器)
    {
        var 选区 = 编辑器.Selection;
        var 现有 = 选区.GetPropertyValue(TextBlock.TextDecorationsProperty) as TextDecorationCollection;
        var 已有删除线 = 现有?.Any(装饰 => 装饰.Location == TextDecorationLocation.Strikethrough) == true;
        var 新装饰 = 现有 is null ? new TextDecorationCollection() : new TextDecorationCollection(现有);

        if (已有删除线)
        {
            foreach (var 装饰 in 新装饰.Where(项 => 项.Location == TextDecorationLocation.Strikethrough).ToArray())
            {
                新装饰.Remove(装饰);
            }
        }
        else
        {
            新装饰.Add(TextDecorations.Strikethrough[0]);
        }

        选区.ApplyPropertyValue(TextBlock.TextDecorationsProperty, 新装饰);
        foreach (var 内联 in 枚举选区内联(编辑器))
        {
            行内语义.设置删除线(内联, !已有删除线);
        }
    }

    private static void 切换高亮(RichTextBox 编辑器)
    {
        var 选区 = 编辑器.Selection;
        var 当前背景 = 选区.GetPropertyValue(TextElement.BackgroundProperty) as SolidColorBrush;
        var 已是高亮 = 当前背景?.Color == 高亮背景色;
        选区.ApplyPropertyValue(TextElement.BackgroundProperty,
            已是高亮 ? Brushes.Transparent : new SolidColorBrush(高亮背景色));
        选区.ApplyPropertyValue(TextElement.ForegroundProperty,
            Application.Current.FindResource(已是高亮 ? "正文画刷" : "高亮画刷"));

        foreach (var 内联 in 枚举选区内联(编辑器))
        {
            行内语义.设置高亮(内联, !已是高亮);
        }
    }

    private static void 切换行内代码(RichTextBox 编辑器)
    {
        var 选区 = 编辑器.Selection;
        var 当前字体 = 选区.GetPropertyValue(TextElement.FontFamilyProperty) as FontFamily;
        var 已是代码 = 当前字体?.Source == 代码字体.Source;
        选区.ApplyPropertyValue(TextElement.FontFamilyProperty, 已是代码 ? 正文字体 : 代码字体);
        选区.ApplyPropertyValue(TextElement.ForegroundProperty,
            Application.Current.FindResource(已是代码 ? "正文画刷" : "代码画刷"));
        选区.ApplyPropertyValue(TextElement.BackgroundProperty,
            已是代码 ? Brushes.Transparent : Application.Current.FindResource("代码背景画刷"));

        foreach (var 内联 in 枚举选区内联(编辑器))
        {
            行内语义.设置行内代码(内联, !已是代码);
        }
    }

    private static void 设置段落样式(RichTextBox 编辑器, object 资源键, string 语义标记)
    {
        if (编辑器.Document.Resources[资源键] is not Style 样式)
        {
            return;
        }

        foreach (var 段落 in 获取选中段落(编辑器))
        {
            段落.Style = 样式;
            段落.Tag = 语义标记;
            段落.ClearValue(TextElement.ForegroundProperty);
            段落.ClearValue(TextElement.BackgroundProperty);
            段落.ClearValue(Block.BorderBrushProperty);
            段落.ClearValue(Block.BorderThicknessProperty);
            段落.ClearValue(Block.PaddingProperty);
        }
    }

    private static void 切换引用(RichTextBox 编辑器)
    {
        var 段落列表 = 获取选中段落(编辑器).ToArray();
        var 引用节列表 = 段落列表.Select(查找引用节).Where(节 => 节 is not null)
            .Distinct().Cast<Section>().ToArray();

        if (引用节列表.Length > 0)
        {
            foreach (var 节 in 引用节列表)
            {
                解除引用(节);
            }
            return;
        }

        foreach (var 组 in 段落列表.GroupBy(段落 => 段落.Parent))
        {
            if (获取块集合(组.Key) is not { } 父块集合 || 组.First() is not { } 第一段)
            {
                continue;
            }

            var 节 = new Section
            {
                Tag = "引用",
                Style = (Style)编辑器.Document.Resources[Styles.QuoteBlockStyleKey]
            };
            父块集合.InsertBefore(第一段, 节);
            foreach (var 段落 in 组)
            {
                父块集合.Remove(段落);
                节.Blocks.Add(段落);
            }
            预览样式.应用类型颜色(节);
        }
    }

    private static void 解除引用(Section 节)
    {
        if (获取块集合(节.Parent) is not { } 父块集合)
        {
            return;
        }

        while (节.Blocks.Count > 0)
        {
            var 块 = 节.Blocks.FirstBlock;
            节.Blocks.Remove(块);
            父块集合.InsertBefore(节, 块);
            清除引用视觉(块);
        }
        父块集合.Remove(节);
    }

    private static void 清除引用视觉(Block 块)
    {
        if (块 is Paragraph 段落 && (Equals(段落.Tag, "正文段落") || Equals(段落.Tag, "引用段落")))
        {
            if (块.FindResource(Styles.ParagraphStyleKey) is Style 正文样式)
            {
                段落.Style = 正文样式;
            }
            段落.Tag = "正文段落";
            段落.ClearValue(TextElement.ForegroundProperty);
            段落.ClearValue(TextElement.BackgroundProperty);
            段落.ClearValue(Block.BorderBrushProperty);
            段落.ClearValue(Block.BorderThicknessProperty);
            段落.ClearValue(Block.PaddingProperty);
        }
    }

    private static void 解除引用与列表(RichTextBox 编辑器)
    {
        var 段落列表 = 获取选中段落(编辑器).ToArray();
        foreach (var 节 in 段落列表.Select(查找引用节).Where(节 => 节 is not null).Distinct().Cast<Section>().ToArray())
        {
            解除引用(节);
        }

        var 列表项列表 = 段落列表.Select(查找列表项).Where(项 => 项 is not null).Distinct().Cast<ListItem>().ToArray();
        foreach (var 列表项 in 列表项列表)
        {
            if (列表项.Parent is not List 列表 || 获取块集合(列表.Parent) is not { } 父块集合)
            {
                continue;
            }

            拆分并解除列表项(列表, 列表项, 父块集合);
        }
    }

    private static void 拆分并解除列表项(List 列表, ListItem 目标项, BlockCollection 父块集合)
    {
        var 原列表项 = 列表.ListItems.Cast<ListItem>().ToArray();
        var 目标索引 = Array.IndexOf(原列表项, 目标项);
        if (目标索引 < 0)
        {
            return;
        }

        List? 前段列表 = null;
        List? 后段列表 = null;
        if (目标索引 > 0)
        {
            前段列表 = 创建同型列表(列表, 列表.StartIndex);
            foreach (var 项 in 原列表项.Take(目标索引).ToArray())
            {
                列表.ListItems.Remove(项);
                前段列表.ListItems.Add(项);
            }
        }

        if (目标索引 < 原列表项.Length - 1)
        {
            后段列表 = 创建同型列表(列表, 列表.StartIndex + 目标索引 + 1);
            foreach (var 项 in 原列表项.Skip(目标索引 + 1).ToArray())
            {
                列表.ListItems.Remove(项);
                后段列表.ListItems.Add(项);
            }
        }

        if (前段列表 is not null)
        {
            父块集合.InsertBefore(列表, 前段列表);
        }

        foreach (var 块 in 目标项.Blocks.ToArray())
        {
            目标项.Blocks.Remove(块);
            父块集合.InsertBefore(列表, 块);
        }

        if (后段列表 is not null)
        {
            父块集合.InsertBefore(列表, 后段列表);
        }

        列表.ListItems.Remove(目标项);
        if (列表.ListItems.Count == 0)
        {
            父块集合.Remove(列表);
        }
    }

    private static List 创建同型列表(List 原列表, int 起始序号) => new()
    {
        Style = 原列表.Style,
        Tag = 原列表.Tag,
        MarkerStyle = 原列表.MarkerStyle,
        StartIndex = 起始序号,
        Foreground = 原列表.Foreground,
        Margin = 原列表.Margin,
        Padding = 原列表.Padding
    };

    private static Section? 查找引用节(DependencyObject 元素)
    {
        for (DependencyObject? 当前 = 元素; 当前 is not null; 当前 = LogicalTreeHelper.GetParent(当前))
        {
            if (当前 is Section 节 && Equals(节.Tag, "引用"))
            {
                return 节;
            }
        }
        return null;
    }

    private static ListItem? 查找列表项(DependencyObject 元素)
    {
        for (DependencyObject? 当前 = 元素; 当前 is not null; 当前 = LogicalTreeHelper.GetParent(当前))
        {
            if (当前 is ListItem 列表项)
            {
                return 列表项;
            }
        }
        return null;
    }

    private static BlockCollection? 获取块集合(DependencyObject? 父元素) => 父元素 switch
    {
        FlowDocument 文档 => 文档.Blocks,
        Section 节 => 节.Blocks,
        ListItem 列表项 => 列表项.Blocks,
        TableCell 单元格 => 单元格.Blocks,
        _ => null
    };

    private static IEnumerable<Inline> 枚举选区内联(RichTextBox 编辑器)
    {
        var 选区 = 编辑器.Selection;
        if (选区.IsEmpty)
        {
            return Array.Empty<Inline>();
        }

        return 枚举段落(编辑器.Document.Blocks)
            .SelectMany(枚举内联)
            .Where(内联 =>
            {
                var 与选区重叠 = 内联.ContentStart.CompareTo(选区.End) < 0 && 内联.ContentEnd.CompareTo(选区.Start) > 0;
                if (内联 is not Span)
                {
                    return 与选区重叠;
                }

                // 容器只部分重叠时，仅标记 WPF 已拆分的叶级内联，避免扩大到整个链接或跨度。
                return 内联.ContentStart.CompareTo(选区.Start) >= 0 && 内联.ContentEnd.CompareTo(选区.End) <= 0;
            })
            .ToArray();
    }

    private static IEnumerable<Inline> 枚举内联(Paragraph 段落) => 枚举内联(段落.Inlines);

    private static IEnumerable<Inline> 枚举内联(IEnumerable<Inline> 内联集合)
    {
        foreach (var 内联 in 内联集合)
        {
            yield return 内联;
            if (内联 is Span 跨度)
            {
                foreach (var 子内联 in 枚举内联(跨度.Inlines))
                {
                    yield return 子内联;
                }
            }
        }
    }

    private static IEnumerable<Paragraph> 获取选中段落(RichTextBox 编辑器)
    {
        var 选区 = 编辑器.Selection;
        if (选区.IsEmpty)
        {
            var 当前段落 = 选区.Start.Paragraph;
            return 当前段落 is null ? Array.Empty<Paragraph>() : new[] { 当前段落 };
        }

        return 枚举段落(编辑器.Document.Blocks).Where(段落 =>
            段落.ContentStart.CompareTo(选区.End) < 0 && 段落.ContentEnd.CompareTo(选区.Start) > 0).ToArray();
    }

    private static IEnumerable<Paragraph> 枚举段落(IEnumerable<Block> 块集合)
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
