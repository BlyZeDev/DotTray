namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;
using System.Text;

/// <summary>
/// A mouse button was released on an item
/// </summary>
/// <remarks>
/// Releasing the left button raises <see cref="Activating"/> afterwards
/// </remarks>
public sealed class MouseUp : MouseInteraction
{
    /// <summary>
    /// The released button
    /// </summary>
    public required MouseButtons Button
    {
        get;
        init => field = Ensure.EnumFlagsAreValid(value);
    }

    private protected override void AppendMembers(StringBuilder builder)
    {
        builder.Append("Button = ").Append(Button).Append(", ");
        base.AppendMembers(builder);
    }
}
