namespace DotTray.Direct.Items;

using DotTray.Direct.Context;
using DotTray.Direct.Primitives;

/// <summary>
/// Represents the base for a popup menu item
/// </summary>
/// <remarks>
/// All sizes and bounds an item works with are in DIPs (1 DIP = 1 pixel at 100% display scaling).<br/>
/// An item that derives directly from this is purely visual. To make it take part in the interaction of the menu, implement <see cref="IInteractive"/>,
/// to open a submenu implement <see cref="ISubmenuHost"/> and to make it react to a key implement <see cref="IMnemonicHost"/>
/// </remarks>
public abstract class MenuItemBase
{
    internal event Action? Updated;

    internal MenuItemCollection? Owner { get; set; }

    /// <summary>
    /// Invokes redrawing this instance when called
    /// </summary>
    internal protected void Update() => Updated?.Invoke();

    /// <summary>
    /// Called when this instance becomes part of an open menu, before it is measured for the first time
    /// </summary>
    /// <remarks>
    /// Since items are created once and reused across popup menu instances, this could be used to reset the items state for example.<br/>
    /// Every call is followed by exactly one <see cref="Cleanup"/>, also for items that are added to a menu that is already open
    /// </remarks>
    internal protected virtual void Prepare() { }

    /// <summary>
    /// Called when this instance needs to be measured
    /// </summary>
    /// <param name="context">Context for measuring this instance</param>
    /// <returns>The size this instance needs, in DIPs</returns>
    internal protected abstract Dim Measure(MeasuringContext context);

    /// <summary>
    /// Called when this instance needs to be drawn
    /// </summary>
    /// <param name="context">Context for drawing this instance</param>
    internal protected abstract void Draw(DrawingContext context);

    /// <summary>
    /// Called when this instance is no longer part of an open menu, because the menu closed or the item was removed
    /// </summary>
    /// <remarks>
    /// Since items are created once and reused across popup menu instances, this could be used to clean up resources for example
    /// </remarks>
    internal protected virtual void Cleanup() { }
}