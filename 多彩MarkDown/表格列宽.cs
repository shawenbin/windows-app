using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace 多彩MarkDown;

/// <summary>
/// 按内容长度分配表格列宽。
///
/// Markdig.Wpf 给每列相同的宽度，于是“交易所/改造量”这类短列会和“说明”这类长列等宽，
/// 短列大量留白、长列被迫折行。这里按每列内容的实际文字宽度重新分配比例，
/// 并给窄列设下限，避免短列被压得读不出来。
/// </summary>
internal static class 表格列宽
{
    /// <summary>单元格左右内边距合计（与 预览样式 中的 12,6,12,6 对应）。</summary>
    private const double 单元格水平内边距 = 24;

    /// <summary>边框与安全余量。</summary>
    private const double 额外宽度 = 6;

    /// <summary>单列最小宽度，保证表头与短内容可读。</summary>
    private const double 最小列宽 = 84;

    /// <summary>单列最大宽度，避免单列独占整行。</summary>
    private const double 最大列宽 = 560;

    /// <summary>
    /// 重新分配文档中每张表格的列宽比例。
    /// </summary>
    /// <param name="文档">待处理的文档。</param>
    /// <param name="每像素Dip">渲染目标的 DPI 缩放比，用于文字测量。</param>
    public static void 应用(FlowDocument 文档, double 每像素Dip)
    {
        var 字体 = 文档.FontFamily ?? new FontFamily("Segoe UI Variable Text, Microsoft YaHei UI");
        var 字号 = 文档.FontSize > 0 ? 文档.FontSize : 18;

        foreach (var 表格 in 文档.Blocks.OfType<Table>())
        {
            调整表格(表格, 字体, 字号, 每像素Dip);
        }
    }

    private static void 调整表格(Table 表格, FontFamily 字体, double 字号, double 每像素Dip)
    {
        var 行列表 = 表格.RowGroups.SelectMany(组 => 组.Rows).ToArray();
        if (行列表.Length == 0)
        {
            return;
        }

        var 列数 = 行列表.Max(行 => 行.Cells.Count);
        if (列数 <= 1)
        {
            return;
        }

        var 需求 = new double[列数];
        foreach (var 行 in 行列表)
        {
            for (var 列 = 0; 列 < 行.Cells.Count; 列++)
            {
                var 文字宽 = 测量单元格(行.Cells[列], 字体, 字号, 每像素Dip);
                需求[列] = Math.Max(需求[列], 文字宽 + 单元格水平内边距 + 额外宽度);
            }
        }

        for (var 列 = 0; 列 < 列数; 列++)
        {
            需求[列] = Math.Clamp(需求[列], 最小列宽, 最大列宽);
        }

        // 用“需求值当星号权重”，让 Table 仍然占满可用宽度，但按内容比例分配。
        var 合计 = 需求.Sum();
        if (合计 <= 0)
        {
            return;
        }

        表格.Columns.Clear();
        for (var 列 = 0; 列 < 列数; 列++)
        {
            表格.Columns.Add(new TableColumn
            {
                Width = new GridLength(需求[列] / 合计, GridUnitType.Star)
            });
        }
    }

    private static double 测量单元格(TableCell 单元格, FontFamily 字体, double 字号, double 每像素Dip)
    {
        var 原文 = new TextRange(单元格.ContentStart, 单元格.ContentEnd).Text;
        if (string.IsNullOrWhiteSpace(原文))
        {
            return 0;
        }

        var 类型 = new Typeface(字体, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var 最大 = 0.0;
        foreach (var 行 in 原文.Split('\n'))
        {
            var 文本 = 行.TrimEnd('\r');
            if (文本.Length == 0)
            {
                continue;
            }

            var 测量 = new FormattedText(
                文本,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                类型,
                字号,
                Brushes.White,
                每像素Dip);

            // 单元格内的行内代码使用等宽字体，宽度略有差异，这里按正文测量后留出余量即可。
            最大 = Math.Max(最大, 测量.WidthIncludingTrailingWhitespace);
        }

        return 最大;
    }
}