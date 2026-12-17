namespace DotTray.Items;

/// <summary>
/// A native menu item with a check mark
/// </summary>
public sealed class CheckItem : MenuItemBase<CheckItem>
{
    /// <summary>
    /// Whether the item is checked
    /// </summary>
    public bool IsChecked
    {
        get;
        set
        {
            if (field.Equals(value)) return;

            field = value;
            Update();
        }
    }

    /// <summary>
    /// Creates an unchecked item
    /// </summary>
    public CheckItem() : base() => IsChecked = false;
}