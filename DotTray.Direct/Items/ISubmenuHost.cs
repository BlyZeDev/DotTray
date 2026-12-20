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
    /// Whether <see cref="Submenu"/> can open right now, <see langword="true"/> by default
    /// </summary>
    /// <remarks>
    /// While it is <see langword="false"/>, the item behaves like an item with an empty submenu: activating it closes the menu and delivers <see cref="Interaction.Activated"/>, unless <see cref="Interaction.Activating"/> is handled
    /// </remarks>
    bool CanOpenSubmenu => true;


    /// <summary>
    /// The submenu of the item
    /// </summary>
    /// <remarks>
    /// Read when the item is added to a <see cref="MenuItemCollection"/>, so it must not change while the item is in the collection. A <see cref="PopupMenu"/> can belong to only one item
    /// </remarks>
    PopupMenu Submenu { get; }
}