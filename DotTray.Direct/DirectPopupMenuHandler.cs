namespace DotTray.Direct;

using DotTray.Direct.Internal.Popup;
using DotTray.Direct.Primitives;
using DotTray.Direct.Styling;

/// <summary>
/// Shows custom popup menus for the icon, drawn with Direct2D and DirectWrite
/// </summary>
/// <remarks>
/// One handler can be shared by several icons, only one popup is open at a time.<br/>
/// Popups run on a background thread owned by the handler, which starts with the first popup. The rendering device is released when no popup was open for a while.<br/>
/// All callbacks of menus and items, like <see cref="Items.MenuItem.Interacted"/> or <see cref="PopupMenu.Opening"/>, run on that thread. If one throws, the popup closes and <see cref="NotifyIcon.UnhandledException"/> of the icon the popup is open for is raised on that thread. If it isn't handled, the icon is removed, the handler stops and the exception ends the process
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
    /// The base style of all menus of this handler
    /// </summary>
    /// <remarks>
    /// Applies to menus whose <see cref="PopupMenu.Style"/> is <see langword="null"/>, unless inherited from a parent menu.<br/>
    /// Follows the theme of Windows, values set on it are kept when the theme changes, see <see cref="PopupStyle.AdaptToSystemTheme(Action{PopupStyle, SystemTheme}?)"/>
    /// </remarks>
    public PopupStyle Style { get; }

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
        Style = new PopupStyle();
        Style.AdaptToSystemTheme();

        menu = new PopupMenu();
        menu.AttachToHandler(this);

        _thread = new PopupThread(this);
    }

    /// <summary>
    /// Replaces <see cref="Menu"/> with a new menu of type <typeparamref name="TMenu"/>
    /// </summary>
    /// <remarks>
    /// An open popup of the old menu is replaced by the new one at the same position right away, otherwise the new menu is used from the next opening
    /// </remarks>
    /// <typeparam name="TMenu">The type of the menu</typeparam>
    /// <param name="configure">Configures the menu</param>
    /// <returns>The new menu</returns>
    public TMenu UseMenu<TMenu>(Action<TMenu>? configure = null) where TMenu : PopupMenu, new()
    {
        var created = new TMenu();
        configure?.Invoke(created);

        created.AttachToHandler(this);
        _thread.ReplaceMenu(Interlocked.Exchange(ref menu, created));

        return created;
    }

    /// <summary>
    /// Opens the menu of <paramref name="owner"/> at <paramref name="position"/>, replacing an open popup
    /// </summary>
    /// <remarks>
    /// Can be called from any thread and returns right away, the popup runs on the popup thread.<br/>
    /// Like every native menu the popup needs permission from Windows to take the focus, which it gets when the call follows user input like a click or a hotkey. Without it no popup is shown, because it couldn't be dismissed
    /// </remarks>
    /// <param name="owner">The icon that owns the popup and gets the exceptions of its callbacks</param>
    /// <param name="position">The screen position of the popup, in pixels, or <see langword="null"/> for the cursor position</param>
    /// <param name="fromKeyboard">Whether the popup is opened with the keyboard, eg. by a hotkey, which selects its first item and underlines the access keys</param>
    /// <exception cref="ObjectDisposedException"></exception>
    public void Open(NotifyIcon owner, MousePosition? position = null, bool fromKeyboard = false)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref disposed), this);

        Pos? anchor = position.HasValue ? position.Value : null;
        _thread.Open(new OpenRequest(anchor, null, owner, FromIcon: false, FromKeyboard: fromKeyboard));
    }

    /// <summary>
    /// Closes the open popup
    /// </summary>
    /// <remarks>
    /// Can be called from any thread and returns right away
    /// </remarks>
    public void Close() => _thread.Close();

    /// <inheritdoc/>
    protected override void Show(NotifyIcon owner, MousePosition mousePosition, bool fromKeyboard)
    {
        if (Volatile.Read(ref disposed)) return;

        Rect? exclude = owner.TryGetBounds(out var bounds) ? new Rect(bounds.Left, bounds.Top, bounds.Width, bounds.Height) : null;
        _thread.Open(new OpenRequest(mousePosition, exclude, owner, FromIcon: true, FromKeyboard: fromKeyboard));
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Calls <see cref="Show(NotifyIcon, MousePosition, bool)"/>
    /// </remarks>
    protected override void ShowContext(NotifyIcon owner, MousePosition mousePosition, bool fromKeyboard) => Show(owner, mousePosition, fromKeyboard);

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

    internal static bool TryReportException(NotifyIcon? owner, Exception exception) => owner is not null && INotifyIconHandler.TryHandleException(owner, exception);
}