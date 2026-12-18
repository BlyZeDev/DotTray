namespace DotTray.Direct.Items;

/// <summary>
/// Implemented by items that open a submenu
/// </summary>
/// <remarks>
/// The submenu opens when the item is hovered or activated or the right arrow key is pressed, unless it has no items
/// </remarks>
public interface ISubmenuHost : IInteractive
{
    /// <summary>
    /// The submenu of the item
    /// </summary>
    /// <remarks>
    /// Read when the item is added to a <see cref="MenuItemCollection"/>, so it must not change while the item is in the collection. A <see cref="PopupMenu"/> can belong to only one item
    /// </remarks>
    PopupMenu Submenu { get; }
}