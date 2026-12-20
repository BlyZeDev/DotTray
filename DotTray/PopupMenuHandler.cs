namespace DotTray;

/// <summary>
/// A handler that shows a popup menu for the icon
/// </summary>
public abstract class PopupMenuHandler : INotifyIconHandler
{
    void INotifyIconHandler.HandleInteraction(NotifyIcon owner, NotifyIconInteractedEventArgs args) => HandleInteraction(owner, args);

    /// <summary>
    /// Called for every interaction with the icon
    /// </summary>
    /// <param name="owner">The icon that was interacted with</param>
    /// <param name="args">The interaction</param>
    protected virtual void HandleInteraction(NotifyIcon owner, NotifyIconInteractedEventArgs args)
    {
        switch (args.Type)
        {
            case IconInteractionType.Select: Show(owner, args.MousePosition, false); break;
            case IconInteractionType.KeySelect: Show(owner, args.MousePosition, true); break;
            case IconInteractionType.ContextMenu: ShowContext(owner, args.MousePosition, args.FromKeyboard); break;
            case IconInteractionType.PopupOpen: ShowToolTip(owner, args.MousePosition); break;
            case IconInteractionType.PopupClose: HideToolTip(owner, args.MousePosition); break;
        }
    }

    /// <summary>
    /// Called when the menu is requested, eg. by a left click or by selecting the icon with the keyboard
    /// </summary>
    /// <param name="owner">The icon that owns this handler</param>
    /// <param name="mousePosition">The screen position of the cursor, or of the icon if <paramref name="fromKeyboard"/> is <see langword="true"/></param>
    /// <param name="fromKeyboard">Whether the icon was selected with the keyboard, so the menu should be ready for keyboard navigation</param>
    protected abstract void Show(NotifyIcon owner, MousePosition mousePosition, bool fromKeyboard);

    /// <summary>
    /// Called when the context menu is requested, eg. by a right click or by Shift+F10 or the menu key on the focused icon
    /// </summary>
    /// <param name="owner">The icon that owns this handler</param>
    /// <param name="mousePosition">The screen position of the cursor, or of the icon if <paramref name="fromKeyboard"/> is <see langword="true"/></param>
    /// <param name="fromKeyboard">Whether the context menu was requested with the keyboard, so the menu should be ready for keyboard navigation</param>
    protected abstract void ShowContext(NotifyIcon owner, MousePosition mousePosition, bool fromKeyboard);

    /// <summary>
    /// Called when a custom tooltip should be shown
    /// </summary>
    /// <remarks>
    /// Only called while the icon has no tooltip, see <see cref="NotifyIcon.SetToolTip(string?)"/>
    /// </remarks>
    /// <param name="owner">The icon that owns this handler</param>
    /// <param name="mousePosition">The screen position of the cursor</param>
    protected virtual void ShowToolTip(NotifyIcon owner, MousePosition mousePosition) { }

    /// <summary>
    /// Called when the custom tooltip should be hidden
    /// </summary>
    /// <remarks>
    /// Only called while the icon has no tooltip, see <see cref="NotifyIcon.SetToolTip(string?)"/>
    /// </remarks>
    /// <param name="owner">The icon that owns this handler</param>
    /// <param name="mousePosition">The screen position of the cursor</param>
    protected virtual void HideToolTip(NotifyIcon owner, MousePosition mousePosition) { }
}