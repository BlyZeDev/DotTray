namespace DotTray;

using DotTray.Internal;
using DotTray.Internal.Models;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Represents a Notification Icon that is displayed in the Taskbar
/// </summary>
/// <remarks>
/// The icon runs on its own STA thread, which raises <see cref="Interacted"/> and calls the <see cref="Handler"/>.<br/>
/// All members can be called from any thread.<br/>
/// If a callback throws, the icon is removed. The exception is thrown by <see cref="WaitForCompletionAsync(CancellationToken)"/> / <see cref="WaitForCompletion(CancellationToken)"/> if something is waiting there; otherwise it is rethrown on the icon thread, which ends the process.
/// </remarks>
public sealed partial class NotifyIcon : IDisposable
{
    /// <summary>
    /// The maximum length of <see cref="ToolTip"/>, longer texts are truncated
    /// </summary>
    public const int MaxToolTipLength = NOTIFYICONDATA.SZTIP_LENGTH - 1;

    internal bool IsOnIconThread => Thread.CurrentThread == _thread;

    /// <summary>
    /// The fixed identifier Windows uses for this <see cref="NotifyIcon"/> instance, or <see langword="null"/> if it is identified by its window and a number that is unique within the process
    /// </summary>
    /// <remarks>
    /// This is only set if the icon was created with an id and Windows accepted it, see <see cref="Create(IconSource, INotifyIconHandler, Guid, CancellationToken)"/>
    /// </remarks>
    public Guid? Id => guid?.Value;

    /// <summary>
    /// The underlying window handle used by this <see cref="NotifyIcon"/> instance, or <see cref="nint.Zero"/> after it stopped
    /// </summary>
    /// <remarks>
    /// This can be used as owner handle for any child windows.<br/><br/>
    /// <b>Use with caution</b>
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public nint NativeWindowHandle => hWnd;

    /// <summary>
    /// The handler that handles interactions with this <see cref="NotifyIcon"/> instance
    /// </summary>
    /// <remarks>
    /// The handler is not disposed together with the icon. If it is <see cref="IDisposable"/>, dispose it yourself after the icon
    /// </remarks>
    public INotifyIconHandler Handler { get; }

    /// <summary>
    /// The tooltip text of this <see cref="NotifyIcon"/> instance, or <see langword="null"/> if no tooltip should be shown
    /// </summary>
    /// <remarks>
    /// The default value is <see langword="null"/>
    /// </remarks>
    public string? ToolTip => toolTip;

    /// <summary>
    /// The current visibility of this <see cref="NotifyIcon"/>.<br/>
    /// <see langword="true"/> if it is visible, otherwise <see langword="false"/>
    /// </summary>
    /// <remarks>
    /// The default value is <see langword="true"/>
    /// </remarks>
    public bool IsVisible => isVisible;

    /// <summary>
    /// Fires whenever the user interacts with the <see cref="NotifyIcon"/> or a <see cref="BalloonNotification"/>
    /// </summary>
    /// <remarks>
    /// <b>Note:</b> This event is raised on the <see cref="NotifyIcon"/>'s own STA thread
    /// </remarks>
    public event Action<NotifyIconInteractedEventArgs>? Interacted;

    /// <summary>
    /// Replaces the displayed icon
    /// </summary>
    /// <remarks>
    /// The icon is loaded on the calling thread, so loading errors are thrown here. The same <paramref name="source"/> can be applied any number of times
    /// </remarks>
    /// <param name="source">The source of the new icon</param>
    /// <exception cref="ObjectDisposedException"></exception>
    public void SetIcon(IconSource source)
    {
        ThrowIfStopped();

        var hIcon = source.CreateHandle();
        iconSource = source;

        var replaced = Interlocked.Exchange(ref pendingIcon, hIcon);
        if (replaced != nint.Zero) PInvoke.DestroyIcon(replaced);

        try
        {
            Post(WM_APP_TRAYICON_ICON);
        }
        catch
        {
            var unused = Interlocked.Exchange(ref pendingIcon, nint.Zero);
            if (unused != nint.Zero) PInvoke.DestroyIcon(unused);

            throw;
        }
    }

    /// <summary>
    /// Sets the <see cref="ToolTip"/> for this <see cref="NotifyIcon"/> instance
    /// </summary>
    /// <remarks>
    /// <paramref name="toolTip"/> is truncated to <see cref="MaxToolTipLength"/> characters
    /// </remarks>
    /// <param name="toolTip">The text to set as <see cref="ToolTip"/>, or <see langword="null"/> to show no tooltip</param>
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
    /// Hides this <see cref="NotifyIcon"/> instance
    /// </summary>
    /// <exception cref="ObjectDisposedException"></exception>
    public void Hide() => SetVisibility(false);

    /// <summary>
    /// Shows this <see cref="NotifyIcon"/> instance
    /// </summary>
    /// <exception cref="ObjectDisposedException"></exception>
    public void Show() => SetVisibility(true);

    /// <summary>
    /// Shows a balloon notification
    /// </summary>
    /// <remarks>
    /// A balloon that was not shown yet is replaced by the newer one
    /// </remarks>
    /// <param name="balloon">The balloon notification to show</param>
    /// <exception cref="ObjectDisposedException"></exception>
    public void ShowBalloon(BalloonNotification balloon)
    {
        ThrowIfStopped();

        Volatile.Write(ref pendingBalloon, balloon);
        Post(WM_APP_TRAYICON_BALLOON);
    }

    /// <summary>
    /// Waits until this <see cref="NotifyIcon"/> has stopped and its thread has released everything
    /// </summary>
    /// <param name="cancellationToken">Stops waiting</param>
    /// <exception cref="OperationCanceledException"></exception>
    public async Task WaitForCompletionAsync(CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref waiters);

        try
        {
            await _stopped.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            Interlocked.Decrement(ref waiters);
        }
    }

    /// <summary>
    /// Blocks until this <see cref="NotifyIcon"/> has stopped and its thread has released everything
    /// </summary>
    /// <param name="cancellationToken">Stops waiting</param>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    public void WaitForCompletion(CancellationToken cancellationToken = default)
    {
        if (IsOnIconThread) throw new InvalidOperationException("Can't wait for the icon on its own thread");

        WaitForCompletionAsync(cancellationToken).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Removes the icon immediately, its thread releases the remaining resources in the background
    /// </summary>
    /// <remarks>
    /// This never waits for the icon thread, so it can be called from any thread, including from callbacks of this icon.<br/>
    /// Use <see cref="WaitForCompletionAsync(CancellationToken)"/> to wait until everything is released
    /// </remarks>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, true)) return;

        if (hWnd != nint.Zero) DeleteIcon();
        ReleaseUid();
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