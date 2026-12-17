namespace DotTray;

using DotTray.Internal;
using DotTray.Internal.Models;
using DotTray.Items;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

/// <summary>
/// Shows a native Win32 menu for the icon
/// </summary>
public class DefaultPopupMenuHandler : PopupMenuHandler, IDisposable
{
    private const uint WM_MENUREFRESH = PInvoke.WM_APP + 10;

    private static readonly Lock HelperClassLock = new Lock();
    private static nint helperClassName;
    private static bool appModeInitialized;

    private nint helperHWnd;
    private bool isOpen;
    private volatile bool requestedReopen;
    private volatile bool requestedClose;
    private volatile bool disposed;

    /// <summary>
    /// The items of the menu
    /// </summary>
    /// <remarks>
    /// Can be changed from any thread, an open menu is rebuilt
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
    protected override void Show(NotifyIcon owner, MousePosition mousePosition) => OpenMenu(owner, mousePosition);

    /// <inheritdoc/>
    /// <remarks>
    /// Opens the menu by default
    /// </remarks>
    protected override void ShowContext(NotifyIcon owner, MousePosition mousePosition) => OpenMenu(owner, mousePosition);

    /// <summary>
    /// Opens the menu and blocks until it is closed
    /// </summary>
    /// <param name="owner">The icon that owns the menu</param>
    /// <param name="mousePosition">The screen position of the menu</param>
    /// <exception cref="InvalidOperationException">Not called on the icon thread</exception>
    protected void OpenMenu(NotifyIcon owner, MousePosition mousePosition)
    {
        if (!owner.IsOnIconThread) throw new InvalidOperationException("The menu can only be opened on the thread of its notify icon, eg. inside Show or ShowContext");

        var ownerHWnd = owner.NativeWindowHandle;
        if (disposed || ownerHWnd == nint.Zero) return;

        if (Interlocked.CompareExchange(ref isOpen, true, false)) return;

        var helper = nint.Zero;

        try
        {
            helper = PInvoke.CreateWindowEx(0, EnsureHelperClass(), nint.Zero, 0, 0, 0, 0, 0, PInvoke.HWND_MESSAGE, nint.Zero, NativeLibrary.GetMainProgramHandle(), nint.Zero);
            if (helper == nint.Zero) throw new Win32Exception(Marshal.GetLastPInvokeError());

            requestedClose = false;
            Volatile.Write(ref helperHWnd, helper);

            RunMenuLoop(owner, mousePosition);
        }
        finally
        {
            Volatile.Write(ref helperHWnd, nint.Zero);
            if (helper != nint.Zero) PInvoke.DestroyWindow(helper);

            requestedReopen = false;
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
    public void CloseMenu()
    {
        var helper = Volatile.Read(ref helperHWnd);
        if (helper == nint.Zero) return;

        requestedClose = true;
        PInvoke.PostMessage(helper, WM_MENUREFRESH, nint.Zero, nint.Zero);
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
        CloseMenu();
    }

    private void Refresh()
    {
        var helper = Volatile.Read(ref helperHWnd);
        if (helper == nint.Zero) return;

        requestedReopen = true;
        PInvoke.PostMessage(helper, WM_MENUREFRESH, nint.Zero, nint.Zero);
    }

    private void RunMenuLoop(NotifyIcon owner, MousePosition mousePosition)
    {
        while (true)
        {
            requestedReopen = false;

            var ownerHWnd = owner.NativeWindowHandle;
            if (ownerHWnd == nint.Zero) return;

            var clicked = TrackMenu(owner, ownerHWnd, mousePosition);
            if (clicked is not null)
            {
                if (clicked is CheckItem check) check.IsChecked = !check.IsChecked;
                clicked.RaiseClick();
                return;
            }

            if (!requestedReopen || requestedClose || disposed || owner.NativeWindowHandle == nint.Zero) break;

            DiscardPendingRefreshes();

            if (requestedClose) break;
        }

        if (!requestedClose && PInvoke.GetForegroundWindow() == owner.NativeWindowHandle) owner.ReturnFocus();
    }

    private void DiscardPendingRefreshes()
    {
        var helper = Volatile.Read(ref helperHWnd);
        if (helper == nint.Zero) return;

        while (PInvoke.PeekMessage(out _, helper, WM_MENUREFRESH, WM_MENUREFRESH, PInvoke.PM_REMOVE)) { }
    }

    private MenuItemBase? TrackMenu(NotifyIcon owner, nint ownerHWnd, MousePosition mousePosition)
    {
        var itemsById = new Dictionary<nuint, MenuItemBase>();

        var nextId = 1u;
        var hMenu = BuildMenu(Items.GetSnapshot(), itemsById, ref nextId);
        if (hMenu == nint.Zero) return null;

        try
        {
            ApplyMenuTheme(ownerHWnd);
            PInvoke.SetForegroundWindow(ownerHWnd);

            var flags = PInvoke.TPM_BOTTOMALIGN | PInvoke.TPM_RIGHTBUTTON | PInvoke.TPM_RETURNCMD | PInvoke.TPM_NONOTIFY;
            flags |= PInvoke.GetSystemMetrics(PInvoke.SM_MENUDROPALIGNMENT) != 0 ? PInvoke.TPM_RIGHTALIGN : PInvoke.TPM_LEFTALIGN;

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

            return result != 0 && itemsById.TryGetValue((nuint)result, out var clicked) ? clicked : null;
        }
        finally
        {
            PInvoke.DestroyMenu(hMenu);
        }
    }

    private static nint BuildMenu(ItemBase[] items, Dictionary<nuint, MenuItemBase> itemsById, ref uint nextId)
    {
        var hMenu = PInvoke.CreatePopupMenu();
        if (hMenu == nint.Zero) return nint.Zero;

        foreach (var item in items)
        {
            switch (item)
            {
                case SeparatorItem: PInvoke.AppendMenu(hMenu, PInvoke.MF_SEPARATOR, 0, null); break;

                case SubmenuItem submenu:
                    var children = submenu.Items.GetSnapshot();
                    var hSubmenu = children.Length > 0 ? BuildMenu(children, itemsById, ref nextId) : nint.Zero;

                    if (hSubmenu == nint.Zero)
                    {
                        PInvoke.AppendMenu(hMenu, PInvoke.MF_STRING | PInvoke.MF_GRAYED, 0, submenu.Text);
                        break;
                    }

                    var submenuFlags = PInvoke.MF_STRING | PInvoke.MF_POPUP;
                    if (submenu.IsDisabled) submenuFlags |= PInvoke.MF_GRAYED;

                    if (!PInvoke.AppendMenu(hMenu, submenuFlags, (nuint)hSubmenu, submenu.Text)) PInvoke.DestroyMenu(hSubmenu);
                    break;

                case MenuItemBase menuItem: AppendItem(hMenu, menuItem, itemsById, ref nextId); break;
            }
        }

        return hMenu;
    }

    private static void AppendItem(nint hMenu, MenuItemBase item, Dictionary<nuint, MenuItemBase> itemsById, ref uint nextId)
    {
        var id = nextId++;
        itemsById[id] = item;

        var flags = PInvoke.MF_STRING;
        if (item.IsDisabled) flags |= PInvoke.MF_GRAYED;
        if (item is CheckItem check && check.IsChecked) flags |= PInvoke.MF_CHECKED;

        PInvoke.AppendMenu(hMenu, flags, id, item.Text);
    }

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

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint HelperWndProc(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        if (msg == WM_MENUREFRESH)
        {
            PInvoke.EndMenu();
            return 0;
        }

        return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private static unsafe nint EnsureHelperClass()
    {
        lock (HelperClassLock)
        {
            if (helperClassName != nint.Zero) return helperClassName;

            var name = Marshal.StringToHGlobalUni($"{nameof(DotTray)}.{nameof(DefaultPopupMenuHandler)}");

            var wndClass = new WNDCLASS
            {
                lpfnWndProc = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint>)&HelperWndProc,
                hInstance = NativeLibrary.GetMainProgramHandle(),
                lpszClassName = name
            };

            if (PInvoke.RegisterClass(ref wndClass) == 0)
            {
                var error = Marshal.GetLastPInvokeError();
                if (error != PInvoke.ERROR_CLASS_ALREADY_EXISTS)
                {
                    Marshal.FreeHGlobal(name);
                    throw new Win32Exception(error);
                }
            }

            helperClassName = name;
            return name;
        }
    }

    private static void ApplyMenuTheme(nint ownerHWnd)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, PInvoke.Windows10Build1809)) return;

        try
        {
            if (!Interlocked.Exchange(ref appModeInitialized, true)) AllowDarkModeForApp();

            PInvoke.RefreshImmersiveColorPolicyState();

            PInvoke.AllowDarkModeForWindow(ownerHWnd, true);
            PInvoke.FlushMenuThemes();
        }
        catch (EntryPointNotFoundException) { }
    }

    private static void AllowDarkModeForApp()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, PInvoke.Windows10Build1903))
        {
            _ = PInvoke.SetPreferredAppMode(1);
            return;
        }

        var previous = PInvoke.SetPreferredAppMode(PInvoke.PreferredAppModeAllowDark);
        if (previous != PInvoke.PreferredAppModeDefault) _ = PInvoke.SetPreferredAppMode(previous);
    }
}