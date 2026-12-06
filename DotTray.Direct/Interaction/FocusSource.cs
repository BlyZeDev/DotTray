namespace DotTray.Direct.Interaction;

/// <summary>
/// What moved the focus of a menu to an item
/// </summary>
public enum FocusSource
{
    /// <summary>The pointer entered the item</summary>
    Mouse,
    /// <summary>The keyboard navigation reached the item</summary>
    Keyboard,
    /// <summary>The access key of the item was pressed</summary>
    Mnemonic
}