namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;
using System.Text;

/// <summary>
/// A mouse button was released on an item
/// </summary>
/// <remarks>
/// The default action for the left and the right button raises <see cref="Activating"/> afterwards, like native menus opened from the notification area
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

    /// <summary>
    /// Set to <see langword="true"/> to prevent the default action for the button
    /// </summary>
    public bool Handled { get; set; }

    private protected override void AppendMembers(StringBuilder builder)
    {
        builder.Append("Button = ").Append(Button).Append(", Handled = ").Append(Handled).Append(", ");
        base.AppendMembers(builder);
    }
}
