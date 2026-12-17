namespace DotTray.Items;

/// <summary>
/// A native menu item that opens a submenu
/// </summary>
public sealed class SubmenuItem : MenuItemBase
{
    /// <summary>
    /// The items of the submenu
    /// </summary>
    /// <remarks>
    /// Adding this item, or a submenu that contains it, throws an <see cref="InvalidOperationException"/>
    /// </remarks>
    public MenuItemCollection Items { get; }

    /// <summary>
    /// Creates an item with an empty submenu
    /// </summary>
    public SubmenuItem() : base()
    {
        Items = new MenuItemCollection(this);
        Items.Changed += Update;
    }

    internal override void RaiseClick() { }
}