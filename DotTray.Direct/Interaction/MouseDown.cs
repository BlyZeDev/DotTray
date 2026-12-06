namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;

/// <summary>
/// A mouse button was pressed on an item
/// </summary>
public sealed record MouseDown : MouseInteraction
{
    /// <summary>
    /// The button that was pressed
    /// </summary>
    public required MouseButtons Button
    {
        get;
        init => field = Ensure.EnumFlagsAreValid(value);
    }
}