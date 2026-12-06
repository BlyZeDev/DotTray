namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;

/// <summary>
/// Describes something that happened to a menu item, like the pointer entering it or a key being pressed while it has the focus
/// </summary>
public abstract record ItemInteraction
{
    /// <summary>
    /// The modifier keys that were held down while the interaction happened
    /// </summary>
    public required KeyModifiers Modifiers
    {
        get;
        init => field = Ensure.EnumFlagsAreValid(value);
    }

    /// <summary>
    /// Set this to <see langword="true"/> to take over the interaction, so the menu does not perform its default action for it
    /// </summary>
    /// <remarks>
    /// For <see cref="FocusGained"/> this refuses the focus, so keyboard navigation skips the item and the pointer does not focus it.<br/>
    /// Interactions without a default action ignore this
    /// </remarks>
    public bool Handled { get; set; }
}