namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;

/// <summary>
/// The focus of the menu is about to move to an item
/// </summary>
/// <remarks>
/// The focus is the single highlighted item of a menu and receives the keyboard input.<br/>
/// Set <see cref="ItemInteraction.Handled"/> to refuse it: the keyboard navigation skips the item, and the pointer over it does not focus anything
/// </remarks>
public sealed record FocusGained : ItemInteraction
{
    /// <summary>
    /// What moves the focus to the item
    /// </summary>
    public required FocusSource Source
    {
        get;
        init => field = Ensure.EnumIsValid(value);
    }
}