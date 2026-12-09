namespace DotTray;

using DotTray.Internal;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

/// <summary>
/// Represents a Notification Icon that is displayed in the Taskbar
/// </summary>
/// <remarks>
/// The icon runs on its own STA thread, which raises <see cref="Interacted"/> and calls the <see cref="Handler"/>. All members can be called from any thread.<br/>
/// </remarks>
public sealed partial class NotifyIcon<THandler> : IDisposable where THandler : class, INotifyIconHandler
{
    internal bool IsOnIconThread => Thread.CurrentThread == _thread;

    /// <summary>
    /// The fixed identifier Windows uses for this <see cref="NotifyIcon{THandler}"/> instance, or <see langword="null"/> if it is identified by its window and a number that is unique within the process
    /// </summary>
    /// <remarks>
    /// This is only set if the icon was created with an id and Windows accepted it, see <see cref="NotifyIcon.Create{THandler}(IconSource, THandler, Guid, System.Threading.CancellationToken)"/>
    /// </remarks>
    public Guid? Id => guid?.Value;

    /// <summary>
    /// The underlying window handle used by this <see cref="NotifyIcon{THandler}"/> instance, or <see cref="nint.Zero"/> after it stopped
    /// </summary>
    /// <remarks>
    /// This can be used as owner handle for any child windows.<br/><br/>
    /// <b>Use with caution</b>
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public nint NativeWindowHandle => hWnd;

    /// <summary>
    /// The handler that used to handle interactions with this <see cref="NotifyIcon{THandler}"/> instance
    /// </summary>
    public THandler Handler { get; }

    /// <summary>
    /// The tooltip text of this <see cref="NotifyIcon{THandler}"/> instance, or <see langword="null"/> if no tooltip should be shown
    /// </summary>
    /// <remarks>
    /// The default value is <see langword="null"/>
    /// </remarks>
    public string? ToolTip => toolTip;

    /// <summary>
    /// The current visibility of this <see cref="NotifyIcon{THandler}"/>.<br/>
    /// <see langword="true"/> if it is visible, otherwise <see langword="false"/>
    /// </summary>
    /// <remarks>
    /// The default value is <see langword="true"/>
    /// </remarks>
    public bool IsVisible => isVisible;

    /// <summary>
    /// Fires whenever the user interacts with the <see cref="NotifyIcon{THandler}"/> or a <see cref="BalloonNotification"/>
    /// </summary>
    /// <remarks>
    /// <b>Note:</b> This event is raised on the <see cref="NotifyIcon{THandler}"/>'s own STA thread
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
    /// Sets the <see cref="ToolTip"/> for this <see cref="NotifyIcon{THandler}"/> instance
    /// </summary>
    /// <remarks>
    /// <paramref name="toolTip"/> is truncated to <see cref="NotifyIcon.MaxToolTipLength"/> characters
    /// </remarks>
    /// <param name="toolTip">The text to set as <see cref="ToolTip"/>, or <see langword="null"/> to show no tooltip</param>
    /// <exception cref="ObjectDisposedException"></exception>
    public void SetToolTip(string? toolTip)
    {
        ThrowIfStopped();

        if (toolTip is not null) toolTip = NativeString.Truncate(toolTip, NotifyIcon.MaxToolTipLength);
        if (string.Equals(this.toolTip, toolTip, StringComparison.Ordinal)) return;

        this.toolTip = toolTip;
        Post(WM_APP_TRAYICON_TOOLTIP);
    }

    /// <summary>
    /// Hides this <see cref="NotifyIcon{THandler}"/> instance
    /// </summary>
    /// <exception cref="ObjectDisposedException"></exception>
    public void Hide() => SetVisibility(false);

    /// <summary>
    /// Shows this <see cref="NotifyIcon{THandler}"/> instance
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
    /// Removes the icon and waits until its thread has ended
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, true)) return;

        RequestStop();

        if (!IsOnIconThread) _thread.Join();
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
