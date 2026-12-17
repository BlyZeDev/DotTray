namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;
using System.Text;

/// <summary>
/// A mouse button was pressed on an item
/// </summary>
public sealed class MouseDown : MouseInteraction
{
    /// <summary>
    /// The pressed button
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
