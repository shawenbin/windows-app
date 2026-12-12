using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Markdig.Wpf;

namespace 多彩MarkDown;

/// <summary>
/// 渲染模式下对 Markdown 表格进行行列增删。
/// </summary>
internal static class 表格编辑
{
    /// <summary>
    /// 从文档位置向上查找所在单元格；不在表格内时返回 null。
    /// </summary>
    public static 单元格位置? 定位单元格(TextPointer? 位置)
    {
        var 段落 = 位置?.Paragraph;
        if (段落 is null)
        {
            return null;
        }

        var 单元格 = 查找祖先<TableCell>(段落);
        var 行 = 查找祖先<TableRow>(单元格);
        var 行组 = 查找祖先<TableRowGroup>(单元格);
        var 表格 = 查找祖先<Table>(单元格);
        if (单元格 is null || 行 is null || 行组 is null || 表格 is null)
        {
            return null;
        }

        var 行号 = 行组.Rows.IndexOf(行);
        var 单元格号 = 行.Cells.IndexOf(单元格);
        if (行号 < 0 || 单元格号 < 0)
        {
            return null;
        }

        return new 单元格位置(表格, 行组, 行, 行号, 单元格号, 单元格, 段落);
    }

    /// <summary>
    /// 沿逻辑树查找指定类型的最近祖先。
    /// </summary>
    public static T? 查找祖先<T>(DependencyObject? 起点) where T : DependencyObject
    {
        for (var 当前 = 起点; 当前 is not null; 当前 = 获取父级(当前))
        {
            if (当前 is T 目标)
            {
                return 目标;
            }
        }

        return null;
    }

    private static DependencyObject? 获取父级(DependencyObject 元素) =>
        元素 is FrameworkContentElement 内容元素
            ? 内容元素.Parent
            : LogicalTreeHelper.GetParent(元素);

    /// <summary>
    /// 删除当前行；若已是最后一行则移除整个表格。
    /// </summary>
    public static void 删除行(单元格位置 位置)
    {
        if (位置.行组.Rows.Count <= 1)
        {
            移除表格(位置.表格);
            return;
        }

        位置.行组.Rows.Remove(位置.行);
    }

    public static void 插入行(单元格位置 位置, bool 在上方)
    {
        var 列数 = 计算列数(位置.表格);
        var 新行 = new TableRow();
        for (var 序号 = 0; 序号 < 列数; 序号++)
        {
            新行.Cells.Add(创建单元格(位置.表格));
        }

        var 目标序号 = 在上方 ? 位置.行号 : 位置.行号 + 1;
        位置.行组.Rows.Insert(目标序号, 新行);
    }

    /// <summary>
    /// 删除当前列；若只剩一列则移除整个表格。
    /// </summary>
    public static void 删除列(单元格位置 位置)
    {
        if (计算列数(位置.表格) <= 1)
        {
            移除表格(位置.表格);
            return;
        }

        foreach (var 行 in 获取全部行(位置.表格))
        {
            if (位置.单元格号 < 行.Cells.Count)
            {
                行.Cells.RemoveAt(位置.单元格号);
            }
        }

        if (位置.单元格号 < 位置.表格.Columns.Count)
        {
            位置.表格.Columns.RemoveAt(位置.单元格号);
        }
    }

    public static void 插入列(单元格位置 位置, bool 在左侧)
    {
        var 插入序号 = 在左侧 ? 位置.单元格号 : 位置.单元格号 + 1;
        var 现有列数 = 位置.表格.Columns.Count;
        var 表格列 = new TableColumn { Width = new GridLength(1, GridUnitType.Star) };
        位置.表格.Columns.Insert(Math.Min(插入序号, 现有列数), 表格列);

        foreach (var 行 in 获取全部行(位置.表格))
        {
            行.Cells.Insert(Math.Min(插入序号, 行.Cells.Count), 创建单元格(位置.表格));
        }
    }

    private static void 移除表格(Table 表格)
    {
        switch (表格.Parent)
        {
            case FlowDocument 文档:
                文档.Blocks.Remove(表格);
                break;
            case Section 节:
                节.Blocks.Remove(表格);
                break;
        }
    }

    private static IEnumerable<TableRow> 获取全部行(Table 表格) =>
        表格.RowGroups.SelectMany(组 => 组.Rows).ToArray();

    private static int 计算列数(Table 表格)
    {
        var 最大 = 0;
        foreach (var 行 in 获取全部行(表格))
        {
            最大 = Math.Max(最大, 行.Cells.Count);
        }

        return Math.Max(1, 最大);
    }

    private static TableCell 创建单元格(Table 表格)
    {
        var 单元格 = new TableCell(new Paragraph(new Run(" ")));
        if (表格.FindResource(Styles.TableCellStyleKey) is Style 样式)
        {
            单元格.Style = 样式;
        }

        预览样式.紧凑化单元格段落(单元格);
        return 单元格;
    }
}

/// <summary>
/// 描述鼠标所在单元格及其在表格中的位置。
/// </summary>
internal sealed record 单元格位置(
    Table 表格,
    TableRowGroup 行组,
    TableRow 行,
    int 行号,
    int 单元格号,
    TableCell 单元格,
    Paragraph 段落);