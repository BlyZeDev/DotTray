namespace DotTray;

using System.ComponentModel;

/// <summary>
/// Handles the interactions with a <see cref="NotifyIcon"/>, eg. by showing a menu
/// </summary>
public interface INotifyIconHandler
{
    /// <summary>
    /// A handler that does nothing, eg. for icons that only show a tooltip or balloons, or react through <see cref="NotifyIcon.Interacted"/>
    /// </summary>
    static readonly INotifyIconHandler None = new NullHandler();

    /// <summary>
    /// Called for every interaction, directly after <see cref="NotifyIcon.Interacted"/>
    /// </summary>
    /// <param name="owner">The icon that was interacted with</param>
    /// <param name="args">The interaction</param>
    void HandleInteraction(NotifyIcon owner, NotifyIconInteractedEventArgs args);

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
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected static bool TryHandleException(NotifyIcon owner, Exception exception) => owner.TryHandleException(exception);

    private sealed class NullHandler : INotifyIconHandler
    {
        void INotifyIconHandler.HandleInteraction(NotifyIcon owner, NotifyIconInteractedEventArgs args) { }
    }
}