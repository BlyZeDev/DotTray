namespace DotTray.Direct.Interaction;

using DotTray.Direct.Items;

/// <summary>
/// Shortcuts for handling interactions in <see cref="MenuItem.Interacted"/>
/// </summary>
/// <remarks>
/// Eg. <c>item.Interacted = interaction => interaction.OnActivated(_ => ...);</c>. Several shortcuts can be combined in one handler
/// </remarks>
public static class InteractionExtensions
{
    /// <param name="interaction">The interaction</param>
    extension(ItemInteraction interaction)
    {
        /// <summary>
        /// Calls <paramref name="action"/> if the interaction is an <see cref="Activated"/>, so the item was clicked or activated with the keyboard
        /// </summary>
        /// <remarks>
        /// Runs on the popup thread after the menu closed, or right away while the menu stays open if <paramref name="keepOpen"/> is <see langword="true"/>.<br/>
        /// A <see cref="CheckItem"/> is already toggled when <paramref name="action"/> runs
        /// </remarks>
        /// <param name="action">Called with the activation</param>
        /// <param name="keepOpen">Whether the menu stays open, see <see cref="KeepOpen"/></param>
        public void OnActivated(Action<Activated> action, bool keepOpen = false)
        {
            switch (interaction)
            {
                case Activating activating when keepOpen: activating.Handled = true; break;
                case Activated activated: action(activated); break;
            }
        }

        /// <summary>
        /// Keeps the menu open if the interaction is an <see cref="Activating"/>
        /// </summary>
        /// <remarks>
        /// Sets <see cref="Activating.Handled"/>, so <see cref="Activated"/> arrives while the menu is still open. An item with a submenu no longer opens it when activated, the pointer and the arrow keys still do
        /// </remarks>
        public void KeepOpen()
        {
            if (interaction is Activating activating) activating.Handled = true;
        }

        /// <summary>
        /// Calls <paramref name="handler"/> if the interaction is of type <typeparamref name="TInteraction"/>
        /// </summary>
        /// <remarks>
        /// Eg. <c>interaction.On&lt;MouseWheel&gt;(wheel => ...)</c>
        /// </remarks>
        /// <typeparam name="TInteraction">The type of interaction</typeparam>
        /// <param name="handler">Called with the interaction</param>
        public void On<TInteraction>(Action<TInteraction> handler) where TInteraction : ItemInteraction
        {
            if (interaction is TInteraction typed) handler(typed);
        }
    }
}
