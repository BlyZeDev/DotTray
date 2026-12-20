namespace DotTray;

using DotTray.Internal;
using DotTray.Internal.Models;
using DotTray.Items;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

/// <summary>
/// Shows a native Win32 menu for the icon
/// </summary>
public class DefaultPopupMenuHandler : PopupMenuHandler, IDisposable
{
    private const uint WM_MENUREFRESH = PInvoke.WM_APP + 10;
    private const uint WM_MENUCLOSE = PInvoke.WM_APP + 11;

    private static readonly WindowClass HelperClass = CreateHelperClass();

    private nint helperHWnd;
    private bool isOpen;
    private int refreshPending;
    private bool endedForRefresh;
    private NotifyIcon? trackedOwner;
    private MenuNode? root;
    private readonly Dictionary<nuint, MenuItemBase> _itemsById = [];
    private uint nextId;
    private volatile bool requestedClose;
    private volatile bool disposed;

    /// <summary>
    /// The items of the menu
    /// </summary>
    /// <remarks>
    /// Can be changed from any thread, also while the menu is open. Submenus that aren't shown and checked or disabled states are updated in place, other changes to a shown menu reopen it
    /// </remarks>
    public MenuItemCollection Items { get; }

    /// <summary>
    /// Whether the menu is open
    /// </summary>
    public bool IsOpen => Volatile.Read(ref isOpen);

    /// <summary>
    /// Creates a handler with an empty menu
    /// </summary>
    public DefaultPopupMenuHandler()
    {
        Items = [];
        Items.Changed += Refresh;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Opens the menu by default
    /// </remarks>
    protected override void Show(NotifyIcon owner, MousePosition mousePosition, bool fromKeyboard) => RunMenu(owner, mousePosition, fromKeyboard);

    /// <inheritdoc/>
    /// <remarks>
    /// Opens the menu by default
    /// </remarks>
    protected override void ShowContext(NotifyIcon owner, MousePosition mousePosition, bool fromKeyboard) => RunMenu(owner, mousePosition, fromKeyboard);

    /// <summary>
    /// Opens the menu of <paramref name="owner"/> at <paramref name="position"/>
    /// </summary>
    /// <remarks>
    /// Can be called from any thread and returns right away, the menu runs on the icon thread. Does nothing if the menu is already open.<br/>
    /// Like every native menu it needs permission from Windows to take the focus, which it gets when the call follows user input like a click or a hotkey. Without it no menu is shown, because it couldn't be dismissed
    /// </remarks>
    /// <param name="owner">The icon that owns the menu</param>
    /// <param name="position">The screen position of the menu, in pixels, or <see langword="null"/> for the cursor position</param>
    /// <param name="fromKeyboard">Whether the menu is opened with the keyboard, eg. by a hotkey, which selects its first item</param>
    /// <exception cref="ObjectDisposedException">The handler or the icon is disposed</exception>
    public void Open(NotifyIcon owner, MousePosition? position = null, bool fromKeyboard = false)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        owner.BeginInvoke(() => RunMenu(owner, position ?? GetCursorPosition(), fromKeyboard));
    }

    /// <summary>
    /// Opens the menu and blocks until it is closed
    /// </summary>
    /// <remarks>
    /// Only for the icon thread, eg. inside <see cref="PopupMenuHandler.Show"/> or <see cref="PopupMenuHandler.ShowContext"/>. From other threads use <see cref="Open"/>
    /// </remarks>
    /// <param name="owner">The icon that owns the menu</param>
    /// <param name="mousePosition">The screen position of the menu</param>
    /// <param name="fromKeyboard">Whether the menu is opened with the keyboard, which selects its first item</param>
    /// <exception cref="InvalidOperationException">Not called on the icon thread</exception>
    protected void RunMenu(NotifyIcon owner, MousePosition mousePosition, bool fromKeyboard = false)
    {
        if (!owner.IsOnIconThread) throw new InvalidOperationException("The menu can only run on the thread of its notify icon, eg. inside Show or ShowContext. Use Open from other threads");

        var ownerHWnd = owner.NativeWindowHandle;
        if (disposed || ownerHWnd == nint.Zero) return;

        if (Interlocked.CompareExchange(ref isOpen, true, false)) return;

        var self = GCHandle.Alloc(this);
        var helper = nint.Zero;

        try
        {
            helper = PInvoke.CreateWindowEx(0, HelperClass.Ensure(), nint.Zero, 0, 0, 0, 0, 0, PInvoke.HWND_MESSAGE, nint.Zero, WindowClass.HInstance, nint.Zero);
            if (helper == nint.Zero) throw new Win32Exception(Marshal.GetLastPInvokeError());

            PInvoke.SetWindowLongPtr(helper, PInvoke.GWLP_USERDATA, GCHandle.ToIntPtr(self));

            requestedClose = false;
            trackedOwner = owner;
            Volatile.Write(ref refreshPending, 0);
            Volatile.Write(ref helperHWnd, helper);

            RunMenuLoop(owner, mousePosition, fromKeyboard);
        }
        finally
        {
            Volatile.Write(ref helperHWnd, nint.Zero);
            if (helper != nint.Zero) PInvoke.DestroyWindow(helper);
            trackedOwner = null;
            self.Free();

            requestedClose = false;
            Volatile.Write(ref isOpen, false);
        }
    }

    /// <summary>
    /// Closes the open menu
    /// </summary>
    /// <remarks>
    /// Can be called from any thread and returns right away
    /// </remarks>
    public void Close()
    {
        var helper = Volatile.Read(ref helperHWnd);
        if (helper == nint.Zero) return;

        requestedClose = true;
        PInvoke.PostMessage(helper, WM_MENUCLOSE, nint.Zero, nint.Zero);
    }

    /// <summary>
    /// Closes the open menu and stops watching <see cref="Items"/>
    /// </summary>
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
        if (disposed) return;
        disposed = true;

        if (!disposing) return;

        Items.Changed -= Refresh;
        Close();
    }

    private void Refresh()
    {
        var helper = Volatile.Read(ref helperHWnd);
        if (helper == nint.Zero) return;

        if (Interlocked.Exchange(ref refreshPending, 1) == 0) PInvoke.PostMessage(helper, WM_MENUREFRESH, nint.Zero, nint.Zero);
    }

    private void SyncOpenMenu(nint ownerHWnd)
    {
        Volatile.Write(ref refreshPending, 0);

        if (root is null || endedForRefresh) return;

        if (SyncMenu(root, Items.GetSnapshot(), FindShownMenus(ownerHWnd), true)) return;

        endedForRefresh = true;
        PInvoke.EndMenu();
    }

    private bool SyncMenu(MenuNode node, ItemBase[] items, Dictionary<nint, nint> shown, bool isRoot)
    {
        var isShown = shown.TryGetValue(node.Handle, out var window);

        if (!isShown && !isRoot)
        {
            if (!Matches(node, items)) Rebuild(node, items);
            return true;
        }

        var entries = Describe(items);
        if (entries.Length != node.Entries.Length) return false;

        var repaint = false;

        for (var i = 0; i < entries.Length; i++)
        {
            var current = node.Entries[i];
            var next = entries[i];

            if (!current.HasSameLayout(next)) return false;

            if (current.IsDisabled != next.IsDisabled)
            {
                _ = PInvoke.EnableMenuItem(node.Handle, (uint)i, PInvoke.MF_BYPOSITION | (next.IsDisabled ? PInvoke.MF_GRAYED : PInvoke.MF_ENABLED));
                repaint = true;
            }

            if (current.IsChecked != next.IsChecked)
            {
                _ = PInvoke.CheckMenuItem(node.Handle, (uint)i, PInvoke.MF_BYPOSITION | (next.IsChecked ? PInvoke.MF_CHECKED : PInvoke.MF_UNCHECKED));
                repaint = true;
            }

            node.Entries[i] = next;
        }

        if (repaint && window != nint.Zero) PInvoke.InvalidateRect(window, nint.Zero, true);

        for (var i = 0; i < items.Length; i++)
        {
            if (node.Children[i] is { } child && items[i] is SubmenuItem submenu && !SyncMenu(child, submenu.Items.GetSnapshot(), shown, false)) return false;
        }

        return true;
    }

    private static bool Matches(MenuNode node, ItemBase[] items)
    {
        var entries = Describe(items);
        if (entries.Length != node.Entries.Length) return false;

        for (var i = 0; i < entries.Length; i++)
        {
            if (entries[i] != node.Entries[i]) return false;
        }

        for (var i = 0; i < items.Length; i++)
        {
            if (node.Children[i] is { } child && items[i] is SubmenuItem submenu && !Matches(child, submenu.Items.GetSnapshot())) return false;
        }

        return true;
    }

    private static MenuEntry[] Describe(ItemBase[] items)
    {
        var entries = new MenuEntry[items.Length];

        for (var i = 0; i < items.Length; i++)
        {
            entries[i] = items[i] switch
            {
                SubmenuItem submenu when submenu.Items.Count > 0 => new MenuEntry(submenu, submenu.Text, submenu.IsDisabled, false, true),
                SubmenuItem submenu => new MenuEntry(submenu, submenu.Text, true, false, false),
                CheckItem check => new MenuEntry(check, check.Text, check.IsDisabled, check.IsChecked, false),
                MenuItemBase menuItem => new MenuEntry(menuItem, menuItem.Text, menuItem.IsDisabled, false, false),
                var other => new MenuEntry(other, null, false, false, false)
            };
        }

        return entries;
    }

    private static Dictionary<nint, nint> FindShownMenus(nint ownerHWnd)
    {
        var shown = new Dictionary<nint, nint>();
        var thread = PInvoke.GetWindowThreadProcessId(ownerHWnd, out _);
        var window = nint.Zero;

        while ((window = PInvoke.FindWindowEx(nint.Zero, window, PInvoke.MenuWindowClass, null)) != nint.Zero)
        {
            if (PInvoke.GetWindowThreadProcessId(window, out _) != thread || !PInvoke.IsWindowVisible(window)) continue;

            var hMenu = PInvoke.SendMessage(window, PInvoke.MN_GETHMENU, nint.Zero, nint.Zero);
            if (hMenu != nint.Zero) shown[hMenu] = window;
        }

        return shown;
    }

    private void RunMenuLoop(NotifyIcon owner, MousePosition mousePosition, bool fromKeyboard)
    {
        while (true)
        {
            var ownerHWnd = owner.NativeWindowHandle;
            if (ownerHWnd == nint.Zero) return;

            endedForRefresh = false;

            var clicked = TrackMenu(owner, ownerHWnd, mousePosition, fromKeyboard);
            if (clicked is not null)
            {
                if (clicked is CheckItem check) check.IsChecked = !check.IsChecked;
                clicked.RaiseClick();
                return;
            }

            if (!endedForRefresh || requestedClose || disposed || owner.NativeWindowHandle == nint.Zero) break;
        }

        if (!requestedClose && PInvoke.GetForegroundWindow() == owner.NativeWindowHandle) owner.ReturnFocus();
    }

    private MenuItemBase? TrackMenu(NotifyIcon owner, nint ownerHWnd, MousePosition mousePosition, bool fromKeyboard)
    {
        var hMenu = PInvoke.CreatePopupMenu();
        if (hMenu == nint.Zero) return null;

        nextId = 1u;
        root = new MenuNode(hMenu);
        Fill(root, Items.GetSnapshot());

        var themed = MenuTheme.Enter(ownerHWnd);

        try
        {
            PInvoke.SetForegroundWindow(ownerHWnd);
            if (PInvoke.GetForegroundWindow() != ownerHWnd) return null;

            var flags = PInvoke.TPM_BOTTOMALIGN | PInvoke.TPM_RIGHTBUTTON | PInvoke.TPM_RETURNCMD | PInvoke.TPM_NONOTIFY;
            flags |= PInvoke.GetSystemMetrics(PInvoke.SM_MENUDROPALIGNMENT) != 0 ? PInvoke.TPM_RIGHTALIGN : PInvoke.TPM_LEFTALIGN;

            if (fromKeyboard) PInvoke.PostMessage(ownerHWnd, PInvoke.WM_KEYDOWN, PInvoke.VK_DOWN, 1);

            int result;
            if (owner.TryGetBounds(out var bounds))
            {
                if (IsOnHorizontalTaskbar(bounds)) flags |= PInvoke.TPM_VERTICAL;

                var parameters = new TPMPARAMS
                {
                    cbSize = (uint)Unsafe.SizeOf<TPMPARAMS>(),
                    rcExclude = new RECT
                    {
                        Left = bounds.Left,
                        Top = bounds.Top,
                        Right = bounds.Right,
                        Bottom = bounds.Bottom
                    }
                };

                result = PInvoke.TrackPopupMenuEx(hMenu, flags, mousePosition.X, mousePosition.Y, ownerHWnd, ref parameters);
            }
            else result = PInvoke.TrackPopupMenuEx(hMenu, flags, mousePosition.X, mousePosition.Y, ownerHWnd, nint.Zero);

            PInvoke.PostMessage(ownerHWnd, PInvoke.WM_NULL, nint.Zero, nint.Zero);

            return result != 0 && _itemsById.TryGetValue((nuint)result, out var clicked) ? clicked : null;
        }
        finally
        {
            if (themed) MenuTheme.Exit();

            root = null;
            _itemsById.Clear();
            PInvoke.DestroyMenu(hMenu);
        }
    }

    private void Fill(MenuNode node, ItemBase[] items)
    {
        node.Entries = new MenuEntry[items.Length];
        node.Children = new MenuNode?[items.Length];
        node.Ids = new uint[items.Length];

        for (var i = 0; i < items.Length; i++)
        {
            switch (items[i])
            {
                case SeparatorItem separator:
                    PInvoke.AppendMenu(node.Handle, PInvoke.MF_SEPARATOR, 0, null);
                    node.Entries[i] = new MenuEntry(separator, null, false, false, false);
                    break;

                case SubmenuItem submenu:
                    node.Entries[i] = AppendSubmenu(node, i, submenu);
                    break;

                case MenuItemBase menuItem:
                    var id = nextId++;
                    _itemsById[id] = menuItem;
                    node.Ids[i] = id;

                    var isChecked = menuItem is CheckItem { IsChecked: true };

                    var flags = PInvoke.MF_STRING;
                    if (menuItem.IsDisabled) flags |= PInvoke.MF_GRAYED;
                    if (isChecked) flags |= PInvoke.MF_CHECKED;

                    PInvoke.AppendMenu(node.Handle, flags, id, menuItem.Text);
                    node.Entries[i] = new MenuEntry(menuItem, menuItem.Text, menuItem.IsDisabled, isChecked, false);
                    break;
            }
        }
    }

    private MenuEntry AppendSubmenu(MenuNode node, int index, SubmenuItem submenu)
    {
        var children = submenu.Items.GetSnapshot();
        var hSubmenu = children.Length > 0 ? PInvoke.CreatePopupMenu() : nint.Zero;

        if (hSubmenu != nint.Zero)
        {
            var flags = PInvoke.MF_STRING | PInvoke.MF_POPUP;
            if (submenu.IsDisabled) flags |= PInvoke.MF_GRAYED;

            if (PInvoke.AppendMenu(node.Handle, flags, (nuint)hSubmenu, submenu.Text))
            {
                var child = new MenuNode(hSubmenu);
                Fill(child, children);

                node.Children[index] = child;
                return new MenuEntry(submenu, submenu.Text, submenu.IsDisabled, false, true);
            }

            PInvoke.DestroyMenu(hSubmenu);
        }

        PInvoke.AppendMenu(node.Handle, PInvoke.MF_STRING | PInvoke.MF_GRAYED, 0, submenu.Text);
        return new MenuEntry(submenu, submenu.Text, true, false, false);
    }

    private void Rebuild(MenuNode node, ItemBase[] items)
    {
        Forget(node);

        for (var count = PInvoke.GetMenuItemCount(node.Handle); count > 0; count--)
        {
            if (!PInvoke.DeleteMenu(node.Handle, 0, PInvoke.MF_BYPOSITION)) break;
        }

        Fill(node, items);
    }

    private void Forget(MenuNode node)
    {
        for (var i = 0; i < node.Entries.Length; i++)
        {
            if (node.Children[i] is { } child) Forget(child);
        }

        foreach (var id in node.Ids)
        {
            if (id != 0) _itemsById.Remove(id);
        }
    }

    private static MousePosition GetCursorPosition() => PInvoke.GetCursorPos(out var point) ? new MousePosition(point.x, point.y) : default;

    private static bool IsOnHorizontalTaskbar(IconBounds bounds)
    {
        var rect = new RECT
        {
            Left = bounds.Left,
            Top = bounds.Top,
            Right = bounds.Right,
            Bottom = bounds.Bottom
        };

        var info = new MONITORINFO
        {
            cbSize = (uint)Unsafe.SizeOf<MONITORINFO>()
        };

        return !PInvoke.GetMonitorInfo(PInvoke.MonitorFromRect(ref rect, PInvoke.MONITOR_DEFAULTTONEAREST), ref info)
            || bounds.Top >= info.rcWork.Bottom || bounds.Bottom <= info.rcWork.Top;
    }

    private sealed class MenuNode(nint handle)
    {
        public nint Handle { get; } = handle;
        public MenuEntry[] Entries { get; set; } = [];
        public MenuNode?[] Children { get; set; } = [];
        public uint[] Ids { get; set; } = [];
    }

    private readonly record struct MenuEntry(ItemBase Item, string? Text, bool IsDisabled, bool IsChecked, bool HasChildren)
    {
        public bool HasSameLayout(MenuEntry other) => ReferenceEquals(Item, other.Item) && string.Equals(Text, other.Text, StringComparison.Ordinal) && HasChildren == other.HasChildren;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint HelperWndProc(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        switch (msg)
        {
            case WM_MENUCLOSE: PInvoke.EndMenu(); return 0;

            case WM_MENUREFRESH:
                var state = PInvoke.GetWindowLongPtr(hWnd, PInvoke.GWLP_USERDATA);
                if (state != nint.Zero && GCHandle.FromIntPtr(state).Target is DefaultPopupMenuHandler handler && handler.trackedOwner is not null) handler.SyncOpenMenu(handler.trackedOwner.NativeWindowHandle);
                return 0;
        }

        return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private static unsafe WindowClass CreateHelperClass() => new WindowClass($"{nameof(DotTray)}.{nameof(DefaultPopupMenuHandler)}", &HelperWndProc);
}