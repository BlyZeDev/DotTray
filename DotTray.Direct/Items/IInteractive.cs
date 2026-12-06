namespace DotTray.Direct.Items;

using DotTray.Direct.Interaction;

/// <summary>
/// Implemented by items that take part in the interaction of a menu
/// </summary>
/// <remarks>
/// Items that do not implement this can not be focused, are skipped by the keyboard navigation and are ignored by the pointer
/// </remarks>
public interface IInteractive
{
    /// <summary>
    /// Called for every interaction aimed at the item
    /// </summary>
    /// <remarks>
    /// This is invoked on the popup thread of the <see cref="DirectPopupMenuHandler"/>
    /// </remarks>
    /// <param name="interaction">The interaction that occurred</param>
    void OnInteraction(ItemInteraction interaction);
}