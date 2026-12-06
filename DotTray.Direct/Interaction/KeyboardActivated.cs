namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;

/// <summary>
/// An item was activated with the keyboard
/// </summary>
/// <remarks>
/// The default action is the same as for a click with the left mouse button, which is opening the submenu of the item if it has one, otherwise closing the menu
/// </remarks>
public sealed record KeyboardActivated : ItemInteraction
{
    /// <summary>
    /// What activated the item
    /// </summary>
    public required ActivationSource Source
    {
        get;
        init => field = Ensure.EnumIsValid(value);
    }
}