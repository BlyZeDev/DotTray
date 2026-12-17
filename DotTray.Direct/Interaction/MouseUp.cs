namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;
using System.Text;

/// <summary>
/// A mouse button was released on an item
/// </summary>
/// <remarks>
/// The left button activates the item: the default action opens its submenu, otherwise it closes the menu. If the menu closes, this is delivered afterwards, see <see cref="Items.IInteractive.StaysOpenOnActivation"/>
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
