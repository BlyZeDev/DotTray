namespace DotTray;

using System;
using System.ComponentModel;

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
            case IconInteractionType.Select or IconInteractionType.KeySelect: Show(owner, args.MousePosition); break;
            case IconInteractionType.ContextMenu: ShowContext(owner, args.MousePosition); break;
            case IconInteractionType.PopupOpen: ShowToolTip(owner, args.MousePosition); break;
            case IconInteractionType.PopupClose: HideToolTip(owner, args.MousePosition); break;
        }
    }

    /// <summary>
    /// Called when the menu is requested, eg. by a left click
    /// </summary>
    /// <param name="owner">The icon that owns this handler</param>
    /// <param name="mousePosition">The screen position of the cursor</param>
    protected abstract void Show(NotifyIcon owner, MousePosition mousePosition);

    /// <summary>
    /// Called when the context menu is requested, eg. by a right click
    /// </summary>
    /// <param name="owner">The icon that owns this handler</param>
    /// <param name="mousePosition">The screen position of the cursor</param>
    protected abstract void ShowContext(NotifyIcon owner, MousePosition mousePosition);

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

    /// <summary>
    /// Reports an exception of a callback to <see cref="NotifyIcon.UnhandledException"/> of <paramref name="owner"/>, on the calling thread
    /// </summary>
    /// <remarks>
    /// For handlers that run callbacks on an own thread, like a popup thread. Exceptions on the icon thread are reported by the icon itself.<br/>
    /// If this returns <see langword="false"/>, throw <paramref name="exception"/> again on the thread it came from, so it ends the process like every unhandled exception
    /// </remarks>
    /// <param name="owner">The icon the callback ran for</param>
    /// <param name="exception">The exception</param>
    /// <returns>Whether the exception was handled</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    protected static bool TryHandleException(NotifyIcon owner, Exception exception) => owner.TryHandleException(exception);
}