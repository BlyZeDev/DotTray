namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;
using DotTray.Direct.Primitives;
using System.Text;

/// <summary>
/// An interaction with the mouse
/// </summary>
public abstract class MouseInteraction : ItemInteraction
{
    /// <summary>
    /// The position of the pointer relative to the item, in DIPs
    /// </summary>
    public required PosF Position { get; init; }

    /// <summary>
    /// The position of the pointer on the screen, in pixels
    /// </summary>
    public required Pos ScreenPosition { get; init; }

    /// <summary>
    /// The buttons that were held down
    /// </summary>
    public required MouseButtons Buttons
    {
        get;
        init => field = Ensure.EnumFlagsAreValid(value);
    }

    private protected MouseInteraction() { }

    private protected override void AppendMembers(StringBuilder builder)
        => builder.Append("Position = ").Append(Position).Append(", ScreenPosition = ").Append(ScreenPosition).Append(", Buttons = ").Append(Buttons).Append(", ");
}
