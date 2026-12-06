namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;
using DotTray.Direct.Primitives;

/// <summary>
/// Describes an interaction with the mouse
/// </summary>
public abstract record MouseInteraction : ItemInteraction
{
    /// <summary>
    /// The position of the pointer relative to the top left corner of the item, in DIPs
    /// </summary>
    public required Pos Position { get; init; }

    /// <summary>
    /// The position of the pointer on the screen, in pixels
    /// </summary>
    public required Pos ScreenPosition { get; init; }

    /// <summary>
    /// The buttons that were held down while the interaction happened
    /// </summary>
    public required MouseButtons Buttons
    {
        get;
        init => field = Ensure.EnumFlagsAreValid(value);
    }
}