namespace DotTray.Direct.Interaction;

/// <summary>
/// Helpers for <see cref="ItemInteraction"/>
/// </summary>
public static class InteractionExtensions
{
    /// <summary>
    /// Whether <paramref name="interaction"/> activates the item, which is a release of the left button or a <see cref="KeyboardActivated"/>
    /// </summary>
    /// <remarks>
    /// This is what a click means for a menu item:
    /// <code>
    /// item.Interacted = interaction =&gt;
    /// {
    ///     if (interaction.IsActivation()) Save();
    /// };
    /// </code>
    /// </remarks>
    /// <param name="interaction">The interaction</param>
    /// <returns>Whether the item is activated</returns>
    public static bool IsActivation(this ItemInteraction interaction) => interaction is MouseUp { Button: MouseButtons.Left } or KeyboardActivated;
}
