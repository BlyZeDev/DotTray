namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;

/// <summary>
/// A mouse button was released on an item
/// </summary>
/// <remarks>
/// The default action for the left button is opening the submenu of the item if it has one, otherwise closing the menu
/// </remarks>
public sealed record MouseUp : MouseInteraction
{
    /// <summary>
    /// The button that was released
    /// </summary>
    public required MouseButtons Button
    {
        get;
        init => field = Ensure.EnumFlagsAreValid(value);
    }
}