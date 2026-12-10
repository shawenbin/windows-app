using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace 多彩MarkDown;

/// <summary>
/// 将 FlowDocument 的块、行内语义和本地编辑格式还原为 Markdown。
/// </summary>
internal static class Markdown序列化
{
    private static readonly 行内格式 无格式 = new(false, false, false, false, false);

    /// <summary>
    /// 序列化文档；内部统一使用 LF，返回前再统一为 CRLF。
    /// </summary>
    public static string 转换(FlowDocument 文档)
    {
        if (文档 is null)
        {
            return string.Empty;
        }

        var 结果 = 规范化换行(序列化块集合(文档.Blocks)).TrimEnd('\n');
        if (string.IsNullOrWhiteSpace(结果))
        {
            return string.Empty;
        }

        // RichTextBox 的空尾段落和末尾硬换行不应成为下一次解析时的额外内容。
        结果 = 结果.TrimEnd(' ', '\t');
        return 结果.Replace("\n", "\r\n", StringComparison.Ordinal);
    }

    private static string 序列化块集合(IEnumerable<Block> 块集合)
    {
        var 块文本列表 = new List<string>();
        foreach (var 块 in 块集合)
        {
            var 文本 = 规范化换行(序列化块(块)).Trim('\n');
            if (!string.IsNullOrWhiteSpace(文本))
            {
                块文本列表.Add(文本);
            }
        }

        return string.Join("\n\n", 块文本列表);
    }

    private static string 序列化块(Block 块)
    {
        return 块 switch
        {
            Paragraph 段落 => 序列化段落(段落),
            Section 节 => 序列化节(节),
            List 列表 => 序列化列表(列表),
            Table 表格 => 序列化表格(表格),
            BlockUIContainer 容器 => 转换UI元素(容器.Child),
            _ => 序列化未知块(块),
        };
    }

    private static string 序列化段落(Paragraph 段落)
    {
        if (是分隔线段落(段落))
        {
            return "---";
        }

        var 标记 = 段落.Tag as string;
        if (标记 == "代码块")
        {
            return 序列化代码块(段落);
        }

        var 内容 = 序列化内联集合(段落.Inlines, 无格式);
        if (尝试取标题级别(标记, out var 级别))
        {
            return new string('#', 级别) + " " + 内容;
        }

        return 标记 == "引用段落" ? 添加引用前缀(内容) : 转义块级歧义(内容);
    }

    private static string 转义块级歧义(string 内容)
    {
        var 行列表 = 规范化换行(内容).Split('\n');
        for (var 行索引 = 0; 行索引 < 行列表.Length; 行索引++)
        {
            var 行 = 行列表[行索引];
            var 起点 = 0;
            while (起点 < 行.Length && 起点 < 3 && 行[起点] == ' ')
            {
                起点++;
            }

            if (起点 >= 行.Length)
            {
                continue;
            }

            var 字符 = 行[起点];
            if (字符 == '>')
            {
                行列表[行索引] = 行.Insert(起点, "\\");
                continue;
            }

            if (字符 == '#')
            {
                var 标记终点 = 起点;
                while (标记终点 < 行.Length && 标记终点 < 起点 + 6 && 行[标记终点] == '#')
                {
                    标记终点++;
                }

                if (标记终点 == 行.Length || 行[标记终点] is ' ' or '\t')
                {
                    行列表[行索引] = 行.Insert(起点, "\\");
                }

                continue;
            }

            if (字符 is '-' or '+' or '*')
            {
                var 是列表 = 起点 + 1 == 行.Length || 行[起点 + 1] is ' ' or '\t';
                var 是分隔线 = 字符 == '-' && 行.Count(项 => 项 == '-') >= 3 &&
                               行.All(项 => 项 is '-' or ' ' or '\t');
                if (是列表 || 是分隔线)
                {
                    行列表[行索引] = 行.Insert(起点, "\\");
                }

                continue;
            }

            if (字符 is >= '0' and <= '9')
            {
                var 数字终点 = 起点;
                while (数字终点 < 行.Length && 数字终点 < 起点 + 9 && 行[数字终点] is >= '0' and <= '9')
                {
                    数字终点++;
                }

                if (数字终点 < 行.Length && 行[数字终点] is '.' or ')' &&
                    (数字终点 + 1 == 行.Length || 行[数字终点 + 1] is ' ' or '\t'))
                {
                    行列表[行索引] = 行.Insert(数字终点, "\\");
                }
            }
        }

        return string.Join("\n", 行列表);
    }

    private static bool 尝试取标题级别(string? 标记, out int 级别)
    {
        级别 = 标记 switch
        {
            "标题1" => 1,
            "标题2" => 2,
            "标题3" => 3,
            "标题4" => 4,
            "标题5" => 5,
            "标题6" => 6,
            _ => 0,
        };
        return 级别 != 0;
    }

    private static bool 是分隔线段落(Paragraph 段落)
    {
        var 已找到分隔线 = false;
        foreach (var 内联 in 段落.Inlines)
        {
            if (内联 is InlineUIContainer { Child: Line } && !已找到分隔线)
            {
                已找到分隔线 = true;
            }
            else if (内联 is Run 运行 && string.IsNullOrWhiteSpace(运行.Text))
            {
                // 忽略分隔线前后不产生文本的空白 Run。
            }
            else
            {
                return false;
            }
        }

        return 已找到分隔线;
    }

    private static string 序列化节(Section 节)
    {
        var 内容 = 序列化块集合(节.Blocks);
        return Equals(节.Tag, "引用") ? 添加引用前缀(内容) : 内容;
    }

    private static string 添加引用前缀(string 内容)
    {
        var 行列表 = 规范化换行(内容).Split('\n');
        return string.Join("\n", 行列表.Select(行 => "> " + 行));
    }

    private static string 序列化代码块(Paragraph 段落)
    {
        var 内容 = 提取代码文本(段落.Inlines);
        var 围栏 = new string('`', Math.Max(3, 最长反引号序列(内容) + 1));
        var 结果 = new StringBuilder(围栏).Append('\n').Append(内容);
        if (内容.Length > 0 && !内容.EndsWith('\n'))
        {
            结果.Append('\n');
        }

        return 结果.Append(围栏).ToString();
    }

    private static string 提取代码文本(IEnumerable<Inline> 内联集合)
    {
        var 结果 = new StringBuilder();
        foreach (var 内联 in 内联集合)
        {
            switch (内联)
            {
                case Run 运行:
                    结果.Append(规范化换行(运行.Text));
                    break;
                case LineBreak:
                    结果.Append('\n');
                    break;
                case Span 跨度:
                    结果.Append(提取代码文本(跨度.Inlines));
                    break;
                case InlineUIContainer 容器:
                    结果.Append(转换UI元素(容器.Child));
                    break;
                default:
                    结果.Append(提取未知内联文本(内联, 转义: false));
                    break;
            }
        }

        return 结果.ToString();
    }

    private static string 序列化列表(List 列表)
    {
        var 有序 = 列表.MarkerStyle == TextMarkerStyle.Decimal;
        var 序号 = 列表.StartIndex;
        var 项列表 = new List<string>();

        foreach (ListItem 项 in 列表.ListItems)
        {
            var 标记 = 有序 ? 序号.ToString(CultureInfo.InvariantCulture) + ". " : "- ";
            var 内容 = 序列化列表项内容(项);
            var 行列表 = 规范化换行(内容).Split('\n');
            var 缩进 = new string(' ', 标记.Length);
            var 结果 = new StringBuilder(标记).Append(行列表[0]);

            for (var 索引 = 1; 索引 < 行列表.Length; 索引++)
            {
                结果.Append('\n');
                if (行列表[索引].Length > 0)
                {
                    结果.Append(缩进).Append(行列表[索引]);
                }
            }

            项列表.Add(结果.ToString());
            序号++;
        }

        return string.Join("\n", 项列表);
    }

    private static string 序列化列表项内容(ListItem 项)
    {
        var 块文本列表 = new List<string>();
        var 是第一个块 = true;
        foreach (var 块 in 项.Blocks)
        {
            string 文本;
            if (是第一个块 && 块 is Paragraph 段落 && 尝试转换任务段落(段落, out var 任务文本))
            {
                文本 = 任务文本;
            }
            else
            {
                文本 = 序列化块(块);
            }

            文本 = 规范化换行(文本).Trim('\n');
            if (!string.IsNullOrWhiteSpace(文本))
            {
                块文本列表.Add(文本);
            }

            是第一个块 = false;
        }

        return string.Join("\n\n", 块文本列表);
    }

    private static bool 尝试转换任务段落(Paragraph 段落, out string 内容)
    {
        if (段落.Inlines.FirstInline is not InlineUIContainer { Child: CheckBox 复选框 } 容器)
        {
            内容 = string.Empty;
            return false;
        }

        var 结果 = new StringBuilder();
        foreach (var 内联 in 段落.Inlines)
        {
            if (!ReferenceEquals(内联, 容器))
            {
                结果.Append(序列化内联(内联, 无格式));
            }
        }

        var 任务标记 = 复选框.IsChecked == true ? "[x] " : "[ ] ";
        内容 = 任务标记 + 结果.ToString().TrimStart(' ', '\t');
        return true;
    }

    private static string 序列化表格(Table 表格)
    {
        var 原始行列表 = new List<TableRow>();
        foreach (var 行组 in 表格.RowGroups)
        {
            foreach (var 行 in 行组.Rows)
            {
                原始行列表.Add(行);
            }
        }

        if (原始行列表.Count == 0)
        {
            return "<!-- 无法还原：表格没有行。 -->";
        }

        var 内容行列表 = new List<List<string>>();
        // Markdig.Wpf 0.5 的 Columns 可能比实际单元格多一个定义，列数以行内容为准。
        var 列数 = 0;
        var 存在跨行跨列 = false;

        foreach (var 行 in 原始行列表)
        {
            var 内容行 = new List<string>();
            foreach (var 单元格 in 行.Cells)
            {
                var 跨列 = Math.Max(1, 单元格.ColumnSpan);
                存在跨行跨列 |= 跨列 > 1 || 单元格.RowSpan > 1;
                内容行.Add(转换表格单元格(序列化块集合(单元格.Blocks)));
                for (var 补充列 = 1; 补充列 < 跨列; 补充列++)
                {
                    内容行.Add(string.Empty);
                }
            }

            列数 = Math.Max(列数, 内容行.Count);
            内容行列表.Add(内容行);
        }

        if (列数 == 0)
        {
            return "<!-- 无法还原：表格没有单元格。 -->";
        }

        foreach (var 行 in 内容行列表)
        {
            while (行.Count < 列数)
            {
                行.Add(string.Empty);
            }
        }

        var 结果 = new StringBuilder();
        if (存在跨行跨列)
        {
            结果.AppendLine("<!-- 表格跨行或跨列无法直接表示，已展开为普通单元格。 -->");
        }

        追加表格行(结果, 内容行列表[0]);
        结果.Append('\n').Append('|');
        for (var 列 = 0; 列 < 列数; 列++)
        {
            var 分隔符 = 取表格列对齐(原始行列表, 列) switch
            {
                TextAlignment.Center => " :---: ",
                TextAlignment.Right => " ---: ",
                _ => " --- ",
            };
            结果.Append(分隔符).Append('|');
        }

        for (var 行 = 1; 行 < 内容行列表.Count; 行++)
        {
            结果.Append('\n');
            追加表格行(结果, 内容行列表[行]);
        }

        return 结果.ToString();
    }

    private static void 追加表格行(StringBuilder 结果, List<string> 内容行)
    {
        结果.Append('|');
        foreach (var 单元格 in 内容行)
        {
            结果.Append(' ').Append(单元格).Append(" |");
        }
    }

    private static TextAlignment 取表格列对齐(List<TableRow> 行列表, int 目标列)
    {
        foreach (var 行 in 行列表)
        {
            var 当前列 = 0;
            foreach (var 单元格 in 行.Cells)
            {
                var 跨列 = Math.Max(1, 单元格.ColumnSpan);
                if (目标列 >= 当前列 && 目标列 < 当前列 + 跨列 &&
                    单元格.TextAlignment is TextAlignment.Center or TextAlignment.Right)
                {
                    return 单元格.TextAlignment;
                }

                当前列 += 跨列;
            }
        }

        return TextAlignment.Left;
    }

    private static string 转换表格单元格(string 内容)
    {
        内容 = 规范化换行(内容).Trim('\n');
        var 结果 = new StringBuilder(内容.Length);
        foreach (var 字符 in 内容)
        {
            switch (字符)
            {
                case '|':
                    结果.Append("\\|");
                    break;
                case '\n':
                    while (结果.Length > 0 && 结果[^1] is ' ' or '\t')
                    {
                        结果.Length--;
                    }

                    结果.Append("<br>");
                    break;
                default:
                    结果.Append(字符);
                    break;
            }
        }

        return 结果.ToString();
    }

    private static string 序列化内联集合(IEnumerable<Inline> 内联集合, 行内格式 继承格式)
    {
        var 结果 = new StringBuilder();
        foreach (var 内联 in 内联集合)
        {
            if (内联 is LineBreak)
            {
                while (结果.Length > 0 && 结果[^1] is ' ' or '\t')
                {
                    结果.Length--;
                }
            }

            结果.Append(序列化内联(内联, 继承格式));
        }

        return 结果.ToString();
    }

    private static string 序列化内联(Inline 内联, 行内格式 继承格式)
    {
        var 跨度标记 = (内联 as Span)?.Tag as string;
        var 当前格式 = new 行内格式(
            行内语义.读取粗体(内联) ?? (继承格式.粗体 || 内联 is Bold || 是本地粗体(内联)),
            行内语义.读取斜体(内联) ?? (继承格式.斜体 || 内联 is Italic || 是本地斜体(内联)),
            行内语义.读取删除线(内联) ?? (继承格式.删除线 || 跨度标记 == "删除线" || 是本地删除线(内联)),
            行内语义.读取高亮(内联) ??
                (继承格式.高亮 || 跨度标记 == "高亮" || 内联 is Run 高亮运行 && 是本地高亮(高亮运行)),
            行内语义.读取行内代码(内联) ??
                (继承格式.行内代码 || Equals(内联.Tag, "行内代码") || 内联 is Run 代码运行 && 是本地行内代码(代码运行)));

        string 内容;
        switch (内联)
        {
            case Run 运行:
                内容 = 当前格式.行内代码 ? 转换行内代码(运行.Text) : 转义普通文本(运行.Text);
                break;
            case LineBreak:
                return "  \n";
            case InlineUIContainer 容器:
                内容 = 转换UI元素(容器.Child);
                break;
            case Hyperlink 链接:
                var 链接文本 = 序列化内联集合(链接.Inlines, 当前格式);
                内容 = 转换超链接(链接, 链接文本);
                break;
            case Span 跨度:
                内容 = 序列化内联集合(跨度.Inlines, 当前格式);
                内容 = 应用跨度语义(跨度标记, 内容);
                break;
            default:
                内容 = 提取未知内联文本(内联, 转义: true);
                break;
        }

        return 应用新增格式(内容, 继承格式, 当前格式);
    }

    private static string 应用跨度语义(string? 标记, string 内容)
    {
        return 标记 switch
        {
            "插入" => 包围(内容, "++"),
            "下标" => 包围(内容, "~"),
            "上标" => 包围(内容, "^"),
            _ => 内容,
        };
    }

    private static string 应用新增格式(string 内容, 行内格式 继承格式, 行内格式 当前格式)
    {
        if (当前格式.高亮 && !继承格式.高亮)
        {
            内容 = 包围(内容, "==");
        }

        if (当前格式.删除线 && !继承格式.删除线)
        {
            内容 = 包围(内容, "~~");
        }

        if (当前格式.粗体 && !继承格式.粗体)
        {
            内容 = 包围(内容, "**");
        }

        if (当前格式.斜体 && !继承格式.斜体)
        {
            内容 = 包围(内容, "*");
        }

        return 内容;
    }

    private static string 包围(string 内容, string 标记)
    {
        if (内容.Length == 0)
        {
            return 内容;
        }

        var 起点 = 0;
        while (起点 < 内容.Length && 内容[起点] is ' ' or '\t' or '\n')
        {
            起点++;
        }

        var 终点 = 内容.Length - 1;
        while (终点 >= 起点 && 内容[终点] is ' ' or '\t' or '\n')
        {
            终点--;
        }

        if (终点 < 起点)
        {
            return 内容;
        }

        return 内容[..起点] + 标记 + 内容[起点..(终点 + 1)] + 标记 + 内容[(终点 + 1)..];
    }

    private static bool 是本地粗体(Inline 内联)
    {
        return DependencyPropertyHelper.GetValueSource(内联, TextElement.FontWeightProperty).BaseValueSource ==
               BaseValueSource.Local &&
               内联.FontWeight.ToOpenTypeWeight() >= FontWeights.SemiBold.ToOpenTypeWeight();
    }

    private static bool 是本地斜体(Inline 内联)
    {
        return DependencyPropertyHelper.GetValueSource(内联, TextElement.FontStyleProperty).BaseValueSource ==
               BaseValueSource.Local &&
               (内联.FontStyle == FontStyles.Italic || 内联.FontStyle == FontStyles.Oblique);
    }

    private static bool 是本地删除线(Inline 内联)
    {
        if (DependencyPropertyHelper.GetValueSource(内联, TextBlock.TextDecorationsProperty).BaseValueSource !=
            BaseValueSource.Local)
        {
            return false;
        }

        return 内联.GetValue(TextBlock.TextDecorationsProperty) is TextDecorationCollection 装饰集合 &&
               装饰集合.Any(装饰 => 装饰.Location == TextDecorationLocation.Strikethrough);
    }

    private static bool 是本地高亮(Run 运行)
    {
        return 是本地背景色(运行, Color.FromRgb(0x3D, 0x2F, 0x00));
    }

    private static bool 是本地行内代码(Run 运行)
    {
        if (是本地背景色(运行, Color.FromRgb(0x0D, 0x11, 0x17)))
        {
            return true;
        }

        return DependencyPropertyHelper.GetValueSource(运行, TextElement.FontFamilyProperty).BaseValueSource ==
               BaseValueSource.Local &&
               运行.FontFamily.Source.StartsWith("Cascadia Mono", StringComparison.OrdinalIgnoreCase);
    }

    private static bool 是本地背景色(Run 运行, Color 颜色)
    {
        return DependencyPropertyHelper.GetValueSource(运行, TextElement.BackgroundProperty).BaseValueSource ==
               BaseValueSource.Local &&
               运行.Background is SolidColorBrush 画刷 && 画刷.Color == 颜色;
    }

    private static string 转换行内代码(string 内容)
    {
        内容 = 规范化换行(内容).Replace('\n', ' ');
        var 分隔符 = new string('`', 最长反引号序列(内容) + 1);
        var 全是空格 = 内容.All(字符 => 字符 == ' ');
        var 需要衬垫 = 内容.Length > 0 && !全是空格 &&
                       (内容[0] is '`' or ' ' || 内容[^1] is '`' or ' ');
        return 需要衬垫
            ? 分隔符 + " " + 内容 + " " + 分隔符
            : 分隔符 + 内容 + 分隔符;
    }

    private static int 最长反引号序列(string 内容)
    {
        var 最长 = 0;
        var 当前 = 0;
        foreach (var 字符 in 内容)
        {
            if (字符 == '`')
            {
                当前++;
                最长 = Math.Max(最长, 当前);
            }
            else
            {
                当前 = 0;
            }
        }

        return 最长;
    }

    private static string 转换超链接(Hyperlink 链接, string 内容)
    {
        var 地址 = 取Uri文本(链接.NavigateUri) ?? 取对象文本(链接.CommandParameter);
        if (string.IsNullOrEmpty(地址))
        {
            return 内容;
        }

        if (内容.Length == 0)
        {
            内容 = 转义普通文本(地址);
        }

        var 标题 = 链接.ToolTip as string;
        var 标题文本 = string.IsNullOrEmpty(标题)
            ? string.Empty
            : " \"" + 规范化换行(标题).Replace("\n", " ", StringComparison.Ordinal)
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
        return "[" + 内容 + "](" + 转义链接地址(地址) + 标题文本 + ")";
    }

    private static string 转义链接地址(string 地址)
    {
        地址 = 规范化换行(地址).Replace("\n", string.Empty, StringComparison.Ordinal);
        if (地址.Any(char.IsWhiteSpace) || 地址.Contains('<') || 地址.Contains('>'))
        {
            return "<" + 地址.Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("<", "\\<", StringComparison.Ordinal)
                .Replace(">", "\\>", StringComparison.Ordinal) + ">";
        }

        return 地址.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("(", "\\(", StringComparison.Ordinal)
            .Replace(")", "\\)", StringComparison.Ordinal);
    }

    private static string 转换UI元素(UIElement? 元素)
    {
        switch (元素)
        {
            case null:
                return "<!-- 无法还原：空 UI 容器。 -->";
            case CheckBox 复选框:
                return 复选框.IsChecked == true ? "[x]" : "[ ]";
            case Line:
                return "---";
            case Image 图片:
                return 转换图片(图片.ToolTip as string, 取图片地址(图片));
            case Button 按钮:
                return 转换按钮(按钮);
            case TextBlock 文本块:
                return 转义普通文本(文本块.Text);
            case ContentControl 内容控件 when 内容控件.Content is string 文本:
                return 转义普通文本(文本);
            default:
                return "<!-- 无法还原的 UI 元素：" + 元素.GetType().Name + " -->";
        }
    }

    private static string 转换按钮(Button 按钮)
    {
        var 地址 = 取对象文本(按钮.CommandParameter);
        var 文本 = 按钮.Content as string;
        if (!string.IsNullOrEmpty(文本))
        {
            var 内容 = 转义普通文本(文本);
            return string.IsNullOrEmpty(地址)
                ? 内容
                : "[" + 内容 + "](" + 转义链接地址(地址) + ")";
        }

        if (!string.IsNullOrEmpty(地址))
        {
            // Markdig.Wpf 将图片包装为 CommandParameter 保存地址的 Button。
            return 转换图片(按钮.ToolTip as string, 地址);
        }

        return "<!-- 无法还原：按钮没有可用文本或链接。 -->";
    }

    private static string? 取图片地址(Image 图片)
    {
        return 图片.Source is BitmapImage 位图 ? 取Uri文本(位图.UriSource) : null;
    }

    private static string 转换图片(string? 替代文本, string? 地址)
    {
        if (string.IsNullOrEmpty(地址))
        {
            return "<!-- 无法还原：图片缺少源地址。 -->";
        }

        替代文本 = string.IsNullOrEmpty(替代文本) ? "图片" : 替代文本;
        替代文本 = 规范化换行(替代文本).Replace('\n', ' ')
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal)
            .Replace("]", "\\]", StringComparison.Ordinal);
        return "![" + 替代文本 + "](" + 转义链接地址(地址) + ")";
    }

    private static string? 取对象文本(object? 值)
    {
        return 值 switch
        {
            Uri 地址 => 取Uri文本(地址),
            string 文本 => 文本,
            _ => null,
        };
    }

    private static string? 取Uri文本(Uri? 地址)
    {
        return 地址?.OriginalString;
    }

    private static string 序列化未知块(Block 块)
    {
        const string 注释前缀 = "<!-- 无法完整还原的块：";
        try
        {
            var 文本 = 规范化换行(new TextRange(块.ContentStart, 块.ContentEnd).Text).Trim('\n');
            var 注释 = 注释前缀 + 块.GetType().Name + " -->";
            return string.IsNullOrWhiteSpace(文本) ? 注释 : 注释 + "\n" + 转义普通文本(文本);
        }
        catch (Exception)
        {
            return 注释前缀 + 块.GetType().Name + " -->";
        }
    }

    private static string 提取未知内联文本(Inline 内联, bool 转义)
    {
        var 注释 = "<!-- 无法完整还原的行内元素：" + 内联.GetType().Name + " -->";
        try
        {
            var 文本 = 规范化换行(new TextRange(内联.ContentStart, 内联.ContentEnd).Text).Trim('\n');
            if (文本.Length == 0)
            {
                return 注释;
            }

            return 注释 + (转义 ? 转义普通文本(文本) : 文本);
        }
        catch (Exception)
        {
            return 注释;
        }
    }

    private static string 转义普通文本(string 文本)
    {
        文本 = 规范化换行(文本);
        var 结果 = new StringBuilder(文本.Length);
        for (var 索引 = 0; 索引 < 文本.Length; 索引++)
        {
            var 字符 = 文本[索引];
            if (字符 == '\n')
            {
                while (结果.Length > 0 && 结果[^1] is ' ' or '\t')
                {
                    结果.Length--;
                }

                结果.Append("  \n");
                continue;
            }

            var 成对扩展标记 = 字符 is '+' or '=' &&
                              (索引 + 1 < 文本.Length && 文本[索引 + 1] == 字符 ||
                               索引 > 0 && 文本[索引 - 1] == 字符);
            if (字符 is '\\' or '`' or '*' or '_' or '~' or '[' or ']' or '^' || 成对扩展标记)
            {
                结果.Append('\\');
            }

            结果.Append(字符);
        }

        return 结果.ToString();
    }

    private static string 规范化换行(string? 文本)
    {
        return string.IsNullOrEmpty(文本)
            ? string.Empty
            : 文本.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    }

    private readonly record struct 行内格式(bool 粗体, bool 斜体, bool 删除线, bool 高亮, bool 行内代码);
}
