namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;
using System.Text;

/// <summary>
/// Something that happened to a menu item, like the pointer entering it or a key press while it has the focus
/// </summary>
/// <remarks>
/// Delivered on the popup thread. Interactions with a default action of the menu have a <c>Handled</c> property to prevent it
/// </remarks>
public abstract class ItemInteraction
{
    /// <summary>
    /// The modifier keys that were held down
    /// </summary>
    public required KeyModifiers Modifiers
    {
        get;
        init => field = Ensure.EnumFlagsAreValid(value);
    }

    private protected ItemInteraction() { }

    /// <inheritdoc/>
    public override string ToString()
    {
        var builder = new StringBuilder(GetType().Name).Append(" { ");
        AppendMembers(builder);
        builder.Append("Modifiers = ").Append(Modifiers).Append(" }");

        return builder.ToString();
    }

    private protected virtual void AppendMembers(StringBuilder builder) { }
}
