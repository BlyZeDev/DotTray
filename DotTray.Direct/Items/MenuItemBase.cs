namespace DotTray.Direct.Items;

using DotTray.Direct.Context;
using DotTray.Direct.Primitives;

/// <summary>
/// The base of all popup menu items
/// </summary>
/// <remarks>
/// Sizes and bounds are in DIPs. An item derived from this is only drawn: implement <see cref="IInteractive"/> to interact with it, <see cref="ISubmenuHost"/> to open a submenu and <see cref="IMnemonicHost"/> for an access key
/// </remarks>
public abstract class MenuItemBase
{
    internal event Action? Updated;

    internal event Action? Invalidated;

    internal MenuItemCollection? Owner { get; set; }

    /// <summary>
    /// Lays out and redraws the menu, from any thread
    /// </summary>
    /// <remarks>
    /// For changes of the size, like a new text. Use the much cheaper <see cref="Invalidate"/> if only the look changes
    /// </remarks>
    internal protected void Update() => Updated?.Invoke();

    /// <summary>
    /// Redraws the menu without a new layout, from any thread
    /// </summary>
    /// <remarks>
    /// For changes of the look only, like another color while focused
    /// </remarks>
    internal protected void Invalidate() => Invalidated?.Invoke();

    /// <summary>
    /// Called when the item becomes part of an open menu, before it is measured
    /// </summary>
    /// <remarks>
    /// Items are reused whenever the menu opens, so this can reset their state. Every call is followed by one <see cref="Cleanup"/>
    /// </remarks>
    internal protected virtual void Prepare() { }

    /// <summary>
    /// Measures the widths of the shared columns the item needs, before <see cref="Measure(MeasuringContext)"/>
    /// </summary>
    /// <remarks>
    /// The menu uses the widest of each column, available as <see cref="ContextBase.LeadingColumnWidth"/> and <see cref="ContextBase.TrailingColumnWidth"/> while measuring and drawing
    /// </remarks>
    /// <param name="context">The measuring context</param>
    /// <returns>The widths, <see cref="ItemColumns.None"/> by default</returns>
    internal protected virtual ItemColumns MeasureColumns(MeasuringContext context) => ItemColumns.None;

    /// <summary>
    /// Measures the item
    /// </summary>
    /// <remarks>
    /// All items of a menu get the width of the widest one
    /// </remarks>
    /// <param name="context">The measuring context</param>
    /// <returns>The size, in DIPs</returns>
    internal protected abstract Dim Measure(MeasuringContext context);

    /// <summary>
    /// Draws the item
    /// </summary>
    /// <param name="context">The drawing context</param>
    internal protected abstract void Draw(DrawingContext context);

    /// <summary>
    /// Called when the item is no longer part of an open menu, because the menu closed or the item was removed
    /// </summary>
    internal protected virtual void Cleanup() { }
}
