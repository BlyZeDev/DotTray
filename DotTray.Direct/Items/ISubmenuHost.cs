namespace DotTray.Direct.Items;

/// <summary>
/// Implemented by items that open a submenu
/// </summary>
/// <remarks>
/// The menu opens the submenu when the item is hovered, activated or the right arrow key is pressed, as long as <see cref="PopupMenu.Items"/> of the submenu is not empty
/// </remarks>
public interface ISubmenuHost : IInteractive
{
    /// <summary>
    /// The submenu of the item
    /// </summary>
    /// <remarks>
    /// The menu is read once when the item is added to a <see cref="MenuItemCollection"/>, so it has to be the same instance as long as the item is part of the collection.<br/>
    /// A <see cref="PopupMenu"/> can only belong to one item
    /// </remarks>
    PopupMenu Submenu { get; }
}