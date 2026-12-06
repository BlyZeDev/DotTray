namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;

/// <summary>
/// A key was pressed while an item has the focus
/// </summary>
/// <remarks>
/// The default action is the navigation of the menu: up, down, home and end move the focus, right opens the submenu of the item, left closes the submenu the item is in,
/// escape closes the menu or the submenu and enter and space activate the item
/// </remarks>
public sealed record KeyDown : ItemInteraction
{
    /// <summary>
    /// The key that was pressed
    /// </summary>
    public required Key Key
    {
        get;
        init => field = Ensure.EnumIsValid(value);
    }

    /// <summary>
    /// <see langword="true"/> if the key is being held down and repeats, otherwise <see langword="false"/>
    /// </summary>
    public required bool IsRepeat { get; init; }
}