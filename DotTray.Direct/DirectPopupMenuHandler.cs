namespace DotTray.Direct;

using DotTray.Direct.Internal.Popup;
using DotTray.Direct.Primitives;

/// <summary>
/// Shows custom popup menus for the icon, drawn with Direct2D and DirectWrite
/// </summary>
/// <remarks>
/// One handler can be shared by several icons, only one popup is open at a time.<br/>
/// Popups run on a background thread owned by the handler, which starts with the first popup. The rendering device is released when no popup was open for a while.<br/>
/// All callbacks of menus and items, like <see cref="Items.MenuItem.Interacted"/> or <see cref="PopupMenu.Opening"/>, run on that thread. If one throws, the popup closes and <see cref="NotifyIcon.UnhandledException"/> of the icon the popup is open for is raised on that thread. If it isn't handled, or the popup has no icon, the handler stops and the exception ends the process
/// </remarks>
public class DirectPopupMenuHandler : PopupMenuHandler, IDisposable
{
    private readonly PopupThread _thread;
    private PopupMenu menu;
    private bool disposed;

    /// <summary>
    /// The root menu
    /// </summary>
    /// <remarks>
    /// A plain <see cref="PopupMenu"/> until <see cref="UseMenu{TMenu}(Action{TMenu}?)"/> replaces it
    /// </remarks>
    public PopupMenu Menu => Volatile.Read(ref menu);

    /// <summary>
    /// Whether a popup is open
    /// </summary>
    public bool IsOpen => _thread.IsOpen;

    /// <summary>
    /// Creates a handler with an empty menu
    /// </summary>
    /// <remarks>
    /// Cheap, the popup thread and the rendering device are created with the first popup
    /// </remarks>
    public DirectPopupMenuHandler()
    {
        menu = new PopupMenu();
        menu.AttachToHandler(this);

        _thread = new PopupThread(this);
    }

    /// <summary>
    /// Replaces <see cref="Menu"/> with a new menu of type <typeparamref name="TMenu"/>
    /// </summary>
    /// <remarks>
    /// The new menu is used from the next opening
    /// </remarks>
    /// <typeparam name="TMenu">The type of the menu</typeparam>
    /// <param name="configure">Configures the menu</param>
    /// <returns>The new menu</returns>
    public TMenu UseMenu<TMenu>(Action<TMenu>? configure = null) where TMenu : PopupMenu, new()
    {
        var created = new TMenu();
        configure?.Invoke(created);

        created.AttachToHandler(this);
        Interlocked.Exchange(ref menu, created).DetachFromHandler();

        return created;
    }

    /// <summary>
    /// Opens the menu at <paramref name="anchor"/>, replacing an open popup
    /// </summary>
    /// <remarks>
    /// Can be called from any thread and returns right away.<br/>
    /// Like every native menu the popup needs permission from Windows to take the focus, which it gets when the call follows user input like a click or a hotkey. Without it no popup is shown, because it couldn't be dismissed.<br/>
    /// Exceptions of the popup's callbacks are raised by <see cref="NotifyIcon.UnhandledException"/> of <paramref name="owner"/>. Without an owner they end the process
    /// </remarks>
    /// <param name="anchor">The screen position, in pixels</param>
    /// <param name="owner">The icon that gets the exceptions of the popup's callbacks, or <see langword="null"/> for none</param>
    /// <exception cref="ObjectDisposedException"></exception>
    public void Open(Pos anchor, NotifyIcon? owner = null)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref disposed), this);
        _thread.Open(anchor, null, owner, fromIcon: false);
    }

    /// <summary>
    /// Closes the open popup
    /// </summary>
    /// <remarks>
    /// Can be called from any thread and returns right away
    /// </remarks>
    public void Close() => _thread.Close();

    /// <inheritdoc/>
    /// <remarks>
    /// Opens the menu at the cursor, next to the icon so it never covers it. When the popup closes, the foreground goes back to the icon like with native menus, so Windows also closes the hidden icons flyout. Closing it with Escape or Alt gives the keyboard focus back to the icon
    /// </remarks>
    protected override void Show(NotifyIcon owner, MousePosition mousePosition)
    {
        if (Volatile.Read(ref disposed)) return;

        Rect? exclude = owner.TryGetBounds(out var bounds) ? new Rect(bounds.Left, bounds.Top, bounds.Width, bounds.Height) : null;
        _thread.Open(mousePosition, exclude, owner, fromIcon: true);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Calls <see cref="Show(NotifyIcon, MousePosition)"/>
    /// </remarks>
    protected override void ShowContext(NotifyIcon owner, MousePosition mousePosition) => Show(owner, mousePosition);

    /// <summary>
    /// Closes the open popup and stops the popup thread, which releases the rendering device in the background
    /// </summary>
    /// <remarks>
    /// Never waits, so it can be called from any thread, also from callbacks
    /// </remarks>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases the resources of this handler
    /// </summary>
    /// <param name="disposing">Whether this is called from <see cref="Dispose()"/></param>
    protected virtual void Dispose(bool disposing)
    {
        if (Interlocked.Exchange(ref disposed, true)) return;

        if (disposing) _thread.Dispose();
    }

    internal void ForceUpdate() => _thread.ForceUpdate();

    internal static bool TryReportException(NotifyIcon? owner, Exception exception) => owner is not null && TryHandleException(owner, exception);
}