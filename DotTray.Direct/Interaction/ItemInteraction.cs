namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;
using System.Text;

/// <summary>
/// Something that happened to a menu item, like the pointer entering it or a key press while it has the focus
/// </summary>
/// <remarks>
/// Delivered on the popup thread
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

    /// <summary>
    /// Set to <see langword="true"/> to prevent the default action of the menu
    /// </summary>
    /// <remarks>
    /// For <see cref="FocusGained"/> this refuses the focus. Interactions without a default action ignore it, like an activation that is delivered after the menu closed
    /// </remarks>
    public bool Handled { get; set; }

    private protected ItemInteraction() { }

    /// <inheritdoc/>
    public override string ToString()
    {
        var builder = new StringBuilder(GetType().Name).Append(" { ");
        AppendMembers(builder);
        builder.Append("Modifiers = ").Append(Modifiers).Append(", Handled = ").Append(Handled).Append(" }");

        return builder.ToString();
    }

    private protected virtual void AppendMembers(StringBuilder builder) { }
}
