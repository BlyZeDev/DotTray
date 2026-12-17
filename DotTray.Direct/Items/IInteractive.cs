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
    /// Whether the menu stays open when the item is activated, otherwise it closes like a native menu
    /// </summary>
    /// <remarks>
    /// If the menu closes, it closes first and the activation is delivered afterwards, like a native menu sends its command after closing. <see cref="ItemInteraction.Handled"/> has no effect then.<br/>
    /// Items with a submenu open it instead and never close the menu
    /// </remarks>
    bool StaysOpenOnActivation => false;

    /// <summary>
    /// Called on the popup thread for every interaction with the item
    /// </summary>
    /// <param name="interaction">The interaction</param>
    void OnInteraction(ItemInteraction interaction);
}
