namespace DotTray.Direct.Context;

/// <summary>
/// The widths of the shared columns an item needs, in DIPs
/// </summary>
/// <remarks>
/// Each column is as wide as the largest width of all items, see <see cref="ContextBase.LeadingColumnWidth"/> and <see cref="ContextBase.TrailingColumnWidth"/>
/// </remarks>
/// <param name="Leading">The width at the start, eg. for an icon or a check mark</param>
/// <param name="Trailing">The width at the end, eg. for a submenu arrow or a shortcut</param>
public readonly record struct ItemColumns(int Leading, int Trailing)
{
    /// <summary>
    /// No columns
    /// </summary>
    public static readonly ItemColumns None = default;

    internal static ItemColumns Max(ItemColumns a, ItemColumns b) => new ItemColumns(Math.Max(a.Leading, b.Leading), Math.Max(a.Trailing, b.Trailing));
}
