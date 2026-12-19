namespace DotTray.Direct.Interaction;

using DotTray.Direct.Items;

/// <summary>
/// Shortcuts for common interactions with menu items
/// </summary>
/// <remarks>
/// Every shortcut adds to <see cref="MenuItem.Interacted"/> instead of replacing it, so they can be combined with each other and with own handlers
/// </remarks>
public static class InteractionExtensions
{
    /// <typeparam name="TItem">The type of the item</typeparam>
    /// <param name="item">The item</param>
    extension<TItem>(TItem item) where TItem : MenuItem
    {
        /// <summary>
        /// Calls <paramref name="action"/> when the item is clicked or activated with the keyboard
        /// </summary>
        /// <remarks>
        /// Runs on the popup thread after the menu closed, or right away while the menu stays open if <paramref name="keepOpen"/> is <see langword="true"/>.<br/>
        /// A <see cref="CheckItem"/> is already toggled when <paramref name="action"/> runs
        /// </remarks>
        /// <param name="action">Called with the item</param>
        /// <param name="keepOpen">Whether the menu stays open, see <see cref="KeepOpen"/></param>
        /// <returns>The item</returns>
        public TItem OnActivated(Action<TItem> action, bool keepOpen = false)
        {
            ArgumentNullException.ThrowIfNull(action);

            if (keepOpen) item.KeepOpen();

            item.Interacted += interaction =>
            {
                if (interaction is Activated) action(item);
            };

            return item;
        }

        /// <summary>
        /// Keeps the menu open when the item is activated
        /// </summary>
        /// <remarks>
        /// Sets <see cref="Activating.Handled"/>, so <see cref="Activated"/> arrives while the menu is still open. An item with a submenu no longer opens it when activated, the pointer and the arrow keys still do
        /// </remarks>
        /// <returns>The item</returns>
        public TItem KeepOpen()
        {
            item.Interacted += static interaction =>
            {
                if (interaction is Activating activating) activating.Handled = true;
            };

            return item;
        }

        /// <summary>
        /// Calls <paramref name="handler"/> for every interaction of type <typeparamref name="TInteraction"/>
        /// </summary>
        /// <remarks>
        /// Eg. <c>item.On&lt;MouseWheel&gt;((item, wheel) => ...)</c>. Runs on the popup thread
        /// </remarks>
        /// <typeparam name="TInteraction">The type of interaction</typeparam>
        /// <param name="handler">Called with the item and the interaction</param>
        /// <returns>The item</returns>
        public TItem On<TInteraction>(Action<TItem, TInteraction> handler) where TInteraction : ItemInteraction
        {
            ArgumentNullException.ThrowIfNull(handler);

            item.Interacted += interaction =>
            {
                if (interaction is TInteraction typed) handler(item, typed);
            };

            return item;
        }
    }
}
