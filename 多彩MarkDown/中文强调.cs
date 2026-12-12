using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Documents;
using System.Windows.Media;

namespace 多彩MarkDown;

/// <summary>
/// 兼容中文排版的强调定界符修正。
///
/// CommonMark 规定闭合强调符必须“右翼”：前面是标点时必须跟着空白或标点。
/// 中文句末常写成 <c>**句子。**下一句</c>，闭合的 ** 后面紧跟汉字，不满足该条件，
/// 于是整对 ** 被当作字面文本。GitHub 等 CommonMark 渲染器表现相同。
///
/// 这里只在“确实是闭合符”的位置临时插入“空格 + 私有区哨兵”，使其满足右翼条件；
/// 解析完成后再从文档中删除该临时序列，文本内容与原文完全一致，不影响保存。
/// </summary>
internal static partial class 中文强调
{
    private const char 哨兵 = '\uE000';
    private const string 临时序列 = " " + "\uE000";

    [GeneratedRegex(@"(\*{1,3}|~~|==|\|\|)", RegexOptions.Compiled)]
    private static partial Regex 定界符匹配();

    [GeneratedRegex(@"[\p{L}\p{N}]", RegexOptions.Compiled)]
    private static partial Regex 字母或数字();

    [GeneratedRegex(@"\p{P}", RegexOptions.Compiled)]
    private static partial Regex 标点符号();

    /// <summary>
    /// 解析前调用：为“中文紧邻、CommonMark 无法闭合”的闭合定界符补上临时分隔。
    ///
    /// 只处理同时满足三点的位置：已配对为闭合符、前一个字符是标点、后一个字符是文字。
    /// 这样不会误伤 <c>：**重点**</c> 这类紧跟在标点后的开启符。
    /// </summary>
    public static string 预处理(string markdown)
    {
        var 插入位置 = new List<int>();
        var 未闭合 = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (Match 匹配 in 定界符匹配().Matches(markdown))
        {
            var 符号 = 匹配.Value;
            var 前一个 = 匹配.Index > 0 ? markdown[匹配.Index - 1] : '\0';
            var 后一个 = 匹配.Index + 匹配.Length < markdown.Length
                ? markdown[匹配.Index + 匹配.Length]
                : '\0';

            if (未闭合.TryGetValue(符号, out var 起点) && 起点 < 匹配.Index)
            {
                // 已配对：这是闭合符。
                未闭合.Remove(符号);
                var 前是标点 = 前一个 != '\0' && 标点符号().IsMatch(前一个.ToString());
                var 后是文字 = 后一个 != '\0' && 字母或数字().IsMatch(后一个.ToString());
                if (前是标点 && 后是文字)
                {
                    插入位置.Add(匹配.Index + 匹配.Length);
                }
            }
            else
            {
                未闭合[符号] = 匹配.Index;
            }
        }

        if (插入位置.Count == 0)
        {
            return markdown;
        }

        var 结果 = new StringBuilder(markdown.Length + 插入位置.Count * 2);
        var 上次 = 0;
        foreach (var 位置 in 插入位置)
        {
            结果.Append(markdown, 上次, 位置 - 上次);
            结果.Append(临时序列);
            上次 = 位置;
        }

        结果.Append(markdown, 上次, markdown.Length - 上次);
        return 结果.ToString();
    }

    /// <summary>
    /// 解析后调用：从文档中彻底清除临时序列，保证文本与原文一致。
    /// </summary>
    public static void 清理(FlowDocument 文档)
    {
        // Run.Text 的 setter 会替换内联元素本身，必须在枚举结束后再改，避免“集合被修改”异常。
        var 待清理 = 枚举段落(文档.Blocks)
            .SelectMany(段落 => 枚举内联(段落.Inlines))
            .OfType<Run>()
            .Where(运行 => 运行.Text.Contains(哨兵))
            .ToArray();

        foreach (var 运行 in 待清理)
        {
            运行.Text = 运行.Text.Replace(临时序列, string.Empty).Replace(哨兵.ToString(), string.Empty);
        }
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
}