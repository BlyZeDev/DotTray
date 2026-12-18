namespace DotTray.Direct.Items;

using DotTray.Direct.Interaction;

/// <summary>
/// Implemented by items that can be focused and interacted with
/// </summary>
/// <remarks>
/// Other items are skipped by the keyboard navigation and ignored by the pointer
/// </remarks>
public interface IInteractive
{
    /// <summary>
    /// Called on the popup thread for every interaction with the item
    /// </summary>
    /// <param name="interaction">The interaction</param>
    void OnInteraction(ItemInteraction interaction);
}
