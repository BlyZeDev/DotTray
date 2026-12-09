namespace DotTray.Items;

/// <summary>
/// Represents a default Win32 menu item that can contain a submenu
/// </summary>
public sealed class SubmenuItem : MenuItemBase
{
    /// <summary>
    /// The submenu items of this instance
    /// </summary>
    public MenuItemCollection Items { get; }

    /// <summary>
    /// Initializes a <see cref="SubmenuItem"/> instance with the default configuration
    /// </summary>
    public SubmenuItem() : base()
    {
        Items = [];
        Items.Changed += Update;
    }

    internal override void RaiseClick() { }
}