namespace DotTray.Direct;

using DotTray.Direct.Internal.Popup;
using DotTray.Direct.Primitives;

/// <summary>
/// The default popup behaviour handler, rendering with Direct2D and DirectWrite
/// </summary>
/// <remarks>
/// One instance can be shared by multiple <see cref="NotifyIcon{THandler}"/> instances, only one popup is open at a time.<br/>
/// The popups run on a dedicated background thread that is owned by this instance
/// </remarks>
public class DirectPopupMenuHandler : PopupMenuHandler, IDisposable
{
    private readonly PopupThread _thread;
    private PopupMenu menu;

    /// <summary>
    /// The root menu of this instance
    /// </summary>
    /// <remarks>
    /// This is a plain <see cref="PopupMenu"/> until <see cref="UseMenu{TMenu}(Action{TMenu}?)"/> is used
    /// </remarks>
    public PopupMenu Menu => Volatile.Read(ref menu);

    /// <summary>
    /// Whether a popup of this instance is currently open
    /// </summary>
    public bool IsOpen => _thread.IsOpen;

    /// <summary>
    /// Initializes a new <see cref="DirectPopupMenuHandler"/> instance
    /// </summary>
    /// <remarks>
    /// This starts the popup thread and creates the rendering device, so the first popup opens without delay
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
    /// The new menu is used the next time a popup opens, an open popup is not affected. The previous menu and its items are discarded
    /// </remarks>
    /// <typeparam name="TMenu">The type of the menu</typeparam>
    /// <param name="configure">The configuration of the menu</param>
    /// <returns>The created menu</returns>
    public TMenu UseMenu<TMenu>(Action<TMenu>? configure = null) where TMenu : PopupMenu, new()
    {
        var created = new TMenu();
        configure?.Invoke(created);

        created.AttachToHandler(this);
        Interlocked.Exchange(ref menu, created).DetachFromHandler();

        return created;
    }

    /// <summary>
    /// Opens the popup menu with its bottom left corner at the given screen position, replacing an already open popup immediately
    /// </summary>
    /// <remarks>
    /// This can be called from any thread and returns immediately.<br/>
    /// Like every native popup menu it needs the permission of Windows to take the focus, which is given when the call is a result of user input like a click or a hotkey.
    /// Without it the popup is not shown, because it couldn't be dismissed
    /// </remarks>
    /// <param name="anchor">The screen position in pixels</param>
    public void Open(Pos anchor) => _thread.Open(anchor, nint.Zero);

    /// <summary>
    /// Closes the open popup
    /// </summary>
    /// <remarks>
    /// This can be called from any thread and returns immediately
    /// </remarks>
    public void Close() => _thread.Close();

    /// <inheritdoc/>
    /// <remarks>
    /// By default this opens the popup menu at the position of the mouse.<br/>
    /// Like native tray menus the popup hands the foreground back to the window of the notify icon when it closes, so Windows also closes the hidden icons flyout.<br/>
    /// If you don't want this behaviour override <see cref="Show{THandler}(NotifyIcon{THandler}, MousePosition)"/> and don't call the <see langword="base"/> implementation
    /// </remarks>
    protected override void Show<THandler>(NotifyIcon<THandler> owner, MousePosition mousePosition) => _thread.Open(new Pos(mousePosition.X, mousePosition.Y), owner.NativeWindowHandle);

    /// <inheritdoc/>
    /// <remarks>
    /// By default this opens the popup menu at the position of the mouse.<br/>
    /// Like native tray menus the popup hands the foreground back to the window of the notify icon when it closes, so Windows also closes the hidden icons flyout.<br/>
    /// If you don't want this behaviour override <see cref="ShowContext{THandler}(NotifyIcon{THandler}, MousePosition)"/> and don't call the <see langword="base"/> implementation
    /// </remarks>
    protected override void ShowContext<THandler>(NotifyIcon<THandler> owner, MousePosition mousePosition) => Show(owner, mousePosition);

    /// <summary>
    /// Closes the open popup, stops the popup thread and releases the rendering device
    /// </summary>
    /// <remarks>
    /// This can be called from any thread
    /// </remarks>
    public void Dispose()
    {
        _thread.Dispose();

        GC.SuppressFinalize(this);
    }

    internal void ForceUpdate() => _thread?.ForceUpdate();
}