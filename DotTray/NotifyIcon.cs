namespace DotTray;

using DotTray.Internal;
using DotTray.Internal.Models;
using System.ComponentModel;
using System.Runtime.InteropServices;

/// <summary>
/// An icon in the notification area of the taskbar
/// </summary>
/// <remarks>
/// The icon runs on its own STA thread, which raises <see cref="Interacted"/> and calls the <see cref="Handler"/>. All members can be called from any thread.<br/>
/// If a callback throws, <see cref="UnhandledException"/> is raised. If it isn't handled, the icon is removed and the exception ends the process.<br/>
/// If the process exits or crashes without <see cref="Dispose"/>, the icon is removed as well
/// </remarks>
public sealed partial class NotifyIcon : IDisposable
{
    /// <summary>
    /// The maximum length of <see cref="ToolTip"/>
    /// </summary>
    public const int MaxToolTipLength = NOTIFYICONDATA.SZTIP_LENGTH - 1;

    internal bool IsOnIconThread => Thread.CurrentThread == _thread;

    /// <summary>
    /// The fixed identifier of the icon, or <see langword="null"/> if it is identified by its window and a number
    /// </summary>
    /// <remarks>
    /// Only set if the icon was created with an id that Windows accepted, see <see cref="Create(IconSource, INotifyIconHandler, Guid, CancellationToken)"/>
    /// </remarks>
    public Guid? Id => guid?.Value;

    /// <summary>
    /// The handle of the icon's window, or <see cref="nint.Zero"/> after it stopped
    /// </summary>
    /// <remarks>
    /// Can be used as the owner of other windows
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public nint NativeWindowHandle => hWnd;

    /// <summary>
    /// Handles the interactions with the icon
    /// </summary>
    /// <remarks>
    /// The handler is not disposed with the icon
    /// </remarks>
    public INotifyIconHandler Handler { get; }

    /// <summary>
    /// The current image of the icon
    /// </summary>
    /// <remarks>
    /// Changed with <see cref="SetIcon(IconSource)"/>
    /// </remarks>
    public IconSource Icon => iconSource;

    /// <summary>
    /// The tooltip text, or <see langword="null"/> if there is none
    /// </summary>
    public string? ToolTip => toolTip;

    /// <summary>
    /// Whether the icon is visible, <see langword="true"/> by default
    /// </summary>
    public bool IsVisible => isVisible;

    /// <summary>
    /// Raised for every interaction with the icon or its balloons, on the icon thread
    /// </summary>
    public event Action<NotifyIconInteractedEventArgs>? Interacted;

    /// <summary>
    /// Raised when a callback of the icon or its handler throws, on the thread that threw
    /// </summary>
    /// <remarks>
    /// Covers the icon thread, eg. <see cref="Interacted"/>, <see cref="Handler"/> and the items of <see cref="DefaultPopupMenuHandler"/>, and threads of handlers that report to the icon, like the popup thread of DotTray.Direct.<br/>
    /// Set <see cref="NotifyIconUnhandledExceptionEventArgs.Handled"/> to keep the icon running. Otherwise, or if a handler of this event throws, the icon is removed and the exception is thrown again on its thread, which ends the process
    /// </remarks>
    public event Action<NotifyIconUnhandledExceptionEventArgs>? UnhandledException;

    /// <summary>
    /// Changes the image of the icon
    /// </summary>
    /// <remarks>
    /// The image is loaded on the calling thread, so loading errors are thrown here
    /// </remarks>
    /// <param name="source">The new image</param>
    /// <exception cref="ObjectDisposedException"></exception>
    public void SetIcon(IconSource source)
    {
        ThrowIfStopped();

        var size = IconMetrics.SmallIconSize;
        var hIcon = source.CreateSmallHandle(size);
        iconSource = source;

        var replaced = Interlocked.Exchange(ref pendingIcon, new PendingIcon(hIcon, size));
        if (replaced is not null) PInvoke.DestroyIcon(replaced.Handle);

        try
        {
            Post(WM_APP_TRAYICON_ICON);
        }
        catch
        {
            var unused = Interlocked.Exchange(ref pendingIcon, null);
            if (unused is not null) PInvoke.DestroyIcon(unused.Handle);

            throw;
        }
    }

    /// <summary>
    /// Sets the <see cref="ToolTip"/>
    /// </summary>
    /// <remarks>
    /// Without a tooltip Windows raises <see cref="IconInteractionType.PopupOpen"/> and <see cref="IconInteractionType.PopupClose"/>, so a custom one can be shown
    /// </remarks>
    /// <param name="toolTip">The text, truncated to <see cref="MaxToolTipLength"/> characters, or <see langword="null"/> for no tooltip</param>
    /// <exception cref="ObjectDisposedException"></exception>
    public void SetToolTip(string? toolTip)
    {
        ThrowIfStopped();

        if (toolTip is not null) toolTip = NativeString.Truncate(toolTip, MaxToolTipLength);
        if (string.Equals(this.toolTip, toolTip, StringComparison.Ordinal)) return;

        this.toolTip = toolTip;
        Post(WM_APP_TRAYICON_TOOLTIP);
    }

    /// <summary>
    /// Hides the icon
    /// </summary>
    /// <exception cref="ObjectDisposedException"></exception>
    public void Hide() => SetVisibility(false);

    /// <summary>
    /// Shows the icon
    /// </summary>
    /// <exception cref="ObjectDisposedException"></exception>
    public void Show() => SetVisibility(true);

    /// <summary>
    /// Shows a balloon notification
    /// </summary>
    /// <remarks>
    /// Replaces a balloon that wasn't shown yet
    /// </remarks>
    /// <param name="balloon">The balloon to show</param>
    /// <exception cref="ObjectDisposedException"></exception>
    public void ShowBalloon(BalloonNotification balloon)
    {
        ThrowIfStopped();

        Volatile.Write(ref pendingBalloon, balloon);
        Post(WM_APP_TRAYICON_BALLOON);
    }

    /// <summary>
    /// Gets the screen rectangle of the icon
    /// </summary>
    /// <remarks>
    /// Fails while the icon is hidden or in the closed overflow area, or if the taskbar isn't running.<br/>
    /// In physical pixels on a per-monitor DPI aware thread, like the icon thread
    /// </remarks>
    /// <param name="bounds">The rectangle if this returns <see langword="true"/></param>
    /// <returns>Whether the rectangle could be read</returns>
    public bool TryGetBounds(out IconBounds bounds)
    {
        bounds = default;
        return !Volatile.Read(ref disposed) && isVisible && TryGetBoundsCore(out bounds);
    }

    /// <summary>
    /// Gives the keyboard focus back to the icon
    /// </summary>
    /// <remarks>
    /// Call this after closing a menu or window that was opened with the keyboard, so the user can continue in the notification area. Does nothing after the icon stopped
    /// </remarks>
    public void ReturnFocus()
    {
        var data = CreateData(0);
        if (data.hWnd != nint.Zero) Notify(PInvoke.NIM_SETFOCUS, ref data);
    }

    /// <summary>
    /// Waits until the icon has stopped and released everything
    /// </summary>
    /// <remarks>
    /// Only waits and never throws the exception of a callback, see <see cref="UnhandledException"/>
    /// </remarks>
    /// <param name="cancellationToken">Stops waiting</param>
    /// <exception cref="OperationCanceledException"></exception>
    public Task WaitForCompletionAsync(CancellationToken cancellationToken = default) => _stopped.Task.WaitAsync(cancellationToken);

    /// <summary>
    /// Blocks until the icon has stopped and released everything
    /// </summary>
    /// <remarks>
    /// Only waits and never throws the exception of a callback, see <see cref="UnhandledException"/>
    /// </remarks>
    /// <param name="cancellationToken">Stops waiting</param>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException">Called on the icon thread</exception>
    public void WaitForCompletion(CancellationToken cancellationToken = default)
    {
        if (IsOnIconThread) throw new InvalidOperationException("Can't wait for the icon on its own thread");

        _stopped.Task.Wait(cancellationToken);
    }

    /// <summary>
    /// Removes the icon at once, its thread releases the rest in the background
    /// </summary>
    /// <remarks>
    /// Never waits, so it can be called from any thread, also from callbacks. Use <see cref="WaitForCompletionAsync(CancellationToken)"/> to wait until everything is released
    /// </remarks>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, true)) return;

        if (hWnd != nint.Zero) DeleteIcon();
        ReleaseUid();
        ReleaseGuidClaim();
        RequestStop();
    }

    private void SetVisibility(bool visible)
    {
        ThrowIfStopped();

        if (isVisible == visible) return;

        isVisible = visible;
        Post(WM_APP_TRAYICON_VISIBILITY);
    }

    private void ThrowIfStopped() => ObjectDisposedException.ThrowIf(Volatile.Read(ref disposed) || hWnd == nint.Zero, this);

    private void Post(uint message)
    {
        var handle = hWnd;
        ObjectDisposedException.ThrowIf(Volatile.Read(ref disposed) || handle == nint.Zero, this);

        if (PInvoke.PostMessage(handle, message, nint.Zero, nint.Zero)) return;

        var error = Marshal.GetLastPInvokeError();
        ObjectDisposedException.ThrowIf(hWnd == nint.Zero, this);

        throw new Win32Exception(error);
    }
}