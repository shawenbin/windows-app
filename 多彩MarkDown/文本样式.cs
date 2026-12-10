using System.Text.RegularExpressions;
using System.Windows.Controls;

namespace 多彩MarkDown;

/// <summary>
/// 在 TextBox 选区上添加、切换或清除 Markdown 样式。
/// </summary>
internal static partial class 文本样式
{
    [GeneratedRegex(@"^ {0,3}#{1,6}[ \t]+", RegexOptions.Compiled)]
    private static partial Regex 标题标记();

    [GeneratedRegex(@"^ {0,3}>[ \t]?", RegexOptions.Compiled)]
    private static partial Regex 引用标记();

    [GeneratedRegex(@"^ {0,3}[-+*][ \t]+", RegexOptions.Compiled)]
    private static partial Regex 无序列表标记();

    [GeneratedRegex(@"^ {0,3}\d+[.)][ \t]+", RegexOptions.Compiled)]
    private static partial Regex 有序列表标记();

    [GeneratedRegex(@"(\*\*\*|___|\*\*|__|~~|==|\*|_|`)([\s\S]+?)\1", RegexOptions.Compiled)]
    private static partial Regex 行内标记();

    public static void 应用行内样式(TextBox 编辑框, string 标记)
    {
        var 文本 = 编辑框.Text;
        var 起点 = 编辑框.SelectionStart;
        var 长度 = 编辑框.SelectionLength;
        var 选中文本 = 文本.Substring(起点, 长度);
        var 标记长度 = 标记.Length;

        if (长度 > 0 && 选中文本.Length >= 标记长度 * 2 &&
            选中文本.StartsWith(标记, StringComparison.Ordinal) &&
            选中文本.EndsWith(标记, StringComparison.Ordinal))
        {
            var 内部文本 = 选中文本.Substring(标记长度, 选中文本.Length - 标记长度 * 2);
            替换选区(编辑框, 起点, 长度, 内部文本, 起点, 内部文本.Length);
        }
        else if (长度 > 0 && 起点 >= 标记长度 && 起点 + 长度 + 标记长度 <= 文本.Length &&
                 文本.Substring(起点 - 标记长度, 标记长度) == 标记 &&
                 文本.Substring(起点 + 长度, 标记长度) == 标记)
        {
            替换选区(编辑框, 起点 - 标记长度, 长度 + 标记长度 * 2,
                选中文本, 起点 - 标记长度, 长度);
        }
        else
        {
            var 新文本 = $"{标记}{选中文本}{标记}";
            var 新起点 = 起点 + 标记长度;
            替换选区(编辑框, 起点, 长度, 新文本, 新起点, 长度);
        }

        编辑框.Focus();
    }

    public static void 应用块级样式(TextBox 编辑框, string 样式)
    {
        修改选区行(编辑框, 行列表 =>
        {
            switch (样式)
            {
                case "一级标题":
                    return 切换标题(行列表, "# ");
                case "二级标题":
                    return 切换标题(行列表, "## ");
                case "三级标题":
                    return 切换标题(行列表, "### ");
                case "正文":
                    return 行列表.Select(行 => 标题标记().Replace(行, string.Empty)).ToArray();
                case "引用":
                    return 切换行前缀(行列表, "> ", 引用标记());
                case "无序列表":
                    return 切换无序列表(行列表);
                case "有序列表":
                    return 切换有序列表(行列表);
                default:
                    return 行列表;
            }
        });
    }

    public static void 清除样式(TextBox 编辑框)
    {
        修改选区行(编辑框, 行列表 => 行列表.Select(行 =>
        {
            var 结果 = 标题标记().Replace(行, string.Empty);
            结果 = 引用标记().Replace(结果, string.Empty);
            结果 = 无序列表标记().Replace(结果, string.Empty);
            结果 = 有序列表标记().Replace(结果, string.Empty);

            for (var 次数 = 0; 次数 < 4; 次数++)
            {
                var 清理结果 = 行内标记().Replace(结果, "$2");
                if (清理结果 == 结果)
                {
                    break;
                }

                结果 = 清理结果;
            }

            return 结果;
        }).ToArray());
    }

    private static string[] 切换标题(IReadOnlyList<string> 行列表, string 前缀)
    {
        var 内容行 = 行列表.Where(行 => 行.Length > 0).ToArray();
        var 全部已是目标 = 内容行.Length > 0 && 内容行.All(行 => 行.StartsWith(前缀, StringComparison.Ordinal));

        return 行列表.Select(行 =>
        {
            if (行.Length == 0)
            {
                return 行;
            }

            if (全部已是目标)
            {
                return 行[前缀.Length..];
            }

            return 前缀 + 标题标记().Replace(行, string.Empty);
        }).ToArray();
    }

    private static string[] 切换行前缀(IReadOnlyList<string> 行列表, string 前缀, Regex 现有标记)
    {
        var 内容行 = 行列表.Where(行 => 行.Length > 0).ToArray();
        var 全部已有前缀 = 内容行.Length > 0 && 内容行.All(现有标记.IsMatch);
        return 行列表.Select(行 =>
        {
            if (行.Length == 0)
            {
                return 行;
            }

            return 全部已有前缀 ? 现有标记.Replace(行, string.Empty) : 前缀 + 行;
        }).ToArray();
    }

    private static string[] 切换无序列表(IReadOnlyList<string> 行列表)
    {
        var 内容行 = 行列表.Where(行 => 行.Length > 0).ToArray();
        var 全部已是列表 = 内容行.Length > 0 && 内容行.All(无序列表标记().IsMatch);

        return 行列表.Select(行 =>
        {
            if (行.Length == 0)
            {
                return 行;
            }

            if (全部已是列表)
            {
                return 无序列表标记().Replace(行, string.Empty);
            }

            var 内容 = 有序列表标记().Replace(行, string.Empty);
            return "- " + 内容;
        }).ToArray();
    }

    private static string[] 切换有序列表(IReadOnlyList<string> 行列表)
    {
        var 内容行 = 行列表.Where(行 => 行.Length > 0).ToArray();
        var 全部已是列表 = 内容行.Length > 0 && 内容行.All(有序列表标记().IsMatch);
        var 序号 = 1;

        return 行列表.Select(行 =>
        {
            if (行.Length == 0)
            {
                return 行;
            }

            if (全部已是列表)
            {
                return 有序列表标记().Replace(行, string.Empty);
            }

            var 内容 = 无序列表标记().Replace(行, string.Empty);
            return $"{序号++}. {内容}";
        }).ToArray();
    }

    private static void 修改选区行(TextBox 编辑框, Func<string[], string[]> 修改方法)
    {
        var 文本 = 编辑框.Text;
        var 选择起点 = 编辑框.SelectionStart;
        var 选择终点 = 选择起点 + 编辑框.SelectionLength;

        var 行起点 = 选择起点 == 0 ? 0 : 文本.LastIndexOf('\n', 选择起点 - 1) + 1;
        if (编辑框.SelectionLength > 0 && 选择终点 > 行起点 && 文本[选择终点 - 1] == '\n')
        {
            选择终点--;
        }

        var 下一换行 = 选择终点 < 文本.Length ? 文本.IndexOf('\n', 选择终点) : -1;
        var 行终点 = 下一换行 >= 0 ? 下一换行 : 文本.Length;
        if (行终点 > 行起点 && 文本[行终点 - 1] == '\r')
        {
            行终点--;
        }

        var 原块 = 文本.Substring(行起点, 行终点 - 行起点);
        var 行列表 = 原块.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
        var 新块 = string.Join(Environment.NewLine, 修改方法(行列表));

        替换选区(编辑框, 行起点, 原块.Length, 新块, 行起点, 新块.Length);
        编辑框.Focus();
    }

    private static void 替换选区(TextBox 编辑框, int 起点, int 长度, string 新文本, int 新起点, int 新长度)
    {
        编辑框.Select(起点, 长度);
        编辑框.SelectedText = 新文本;
        编辑框.Select(新起点, 新长度);
    }
}
