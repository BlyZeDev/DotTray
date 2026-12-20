namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Interaction;
using DotTray.Direct.Items;
using DotTray.Direct.Internal.Rendering;
using DotTray.Direct.Primitives;

internal sealed class PopupSession
{
    private readonly PopupThread _owner;
    private readonly List<PopupWindow> _windows = [];

    private PopupWindow? hoverWindow;
    private bool active;
    private bool captured;
    private bool announced;
    private nint rootHWnd;
    private nint ownerHWnd;
    private bool returnFocus;
    private bool pointerActive;
    private Pos initialCursor;
    private Action? pendingDelivery;

    public DirectPopupMenuHandler Handler => _owner.Handler;

    public DirectDevice Device => _owner.Device;

    public bool IsActive => Volatile.Read(ref active);

    public bool MnemonicsVisible { get; private set; }

    public OpenRequest Request { get; private set; }

    public PopupMenu Menu { get; }

    public NotifyIcon Owner => Request.Owner;

    public PopupSession(PopupThread owner, OpenRequest request)
    {
        _owner = owner;

        Request = request;
        Menu = owner.Handler.Menu;
    }

    public bool TryOpen(PopupSession? replaced)
    {
        try
        {
            ownerHWnd = Request.FromIcon ? Owner.NativeWindowHandle : nint.Zero;

            RaiseOpening(Menu);

            if (Menu.Items.IsEmpty)
            {
                Menu.RaiseClosed();
                _owner.OnSessionEnded(this);
                return false;
            }

            Volatile.Write(ref active, true);

            MnemonicsVisible = Request.FromKeyboard || PopupInput.KeyboardCuesAlwaysVisible();

            PInvoke.GetCursorPos(out var cursor);
            initialCursor = new Pos(cursor.X, cursor.Y);

            var anchor = Request.Anchor ?? initialCursor;
            Request = Request with { Anchor = anchor };

            var root = new PopupWindow(this, null, Menu, new Rect(anchor.X, anchor.Y, 0, 0), Request.Exclude, Request.FromKeyboard);
            _windows.Add(root);

            root.Show(true);

            PInvoke.SetForegroundWindow(root.HWnd);
            if (PInvoke.GetForegroundWindow() != root.HWnd)
            {
                Abort();
                return false;
            }

            replaced?.Abort();
            replaced = null;

            PInvoke.SetCapture(root.HWnd);
            captured = true;

            PInvoke.SetCursor(PopupWindowClass.ArrowCursor);

            rootHWnd = root.HWnd;
            announced = true;
            Announce(PInvoke.EVENT_SYSTEM_MENUSTART, rootHWnd);
            Announce(PInvoke.EVENT_SYSTEM_MENUPOPUPSTART, rootHWnd);

            return true;
        }
        finally
        {
            replaced?.Abort();
        }
    }

    public PopupWindow? OpenChild(PopupWindow owner, PopupMenu menu, Rect anchorScreenRect, bool selectFirstItem)
    {
        CloseChildrenOf(owner);

        RaiseOpening(menu);

        if (menu.Items.IsEmpty)
        {
            menu.RaiseClosed();
            return null;
        }

        var child = new PopupWindow(this, owner, menu, anchorScreenRect, null, selectFirstItem);
        _windows.Add(child);

        child.Show(false);
        Announce(PInvoke.EVENT_SYSTEM_MENUPOPUPSTART, child.HWnd);

        return child;
    }

    public void ShowMnemonics()
    {
        if (MnemonicsVisible) return;

        MnemonicsVisible = true;

        foreach (var window in _windows)
        {
            window.Invalidate();
        }
    }

    public void CloseChildrenOf(PopupWindow window)
    {
        if (!_windows.Contains(window)) return;

        while (_windows.Count > 0 && !ReferenceEquals(_windows[^1], window))
        {
            CloseLeaf();
        }
    }

    public void NavigateBack()
    {
        if (_windows.Count <= 1) return;

        CloseLeaf();
    }

    public void CloseFromEscape()
    {
        if (_windows.Count <= 1) DismissFromKeyboard();
        else CloseLeaf();
    }

    /// <summary>
    /// Dismisses like <see cref="Dismiss"/> and gives the keyboard focus back to the icon, like a native menu closed with Escape or Alt
    /// </summary>
    public void DismissFromKeyboard()
    {
        if (IsActive) returnFocus = true;
        Dismiss();
    }

    public void Dismiss()
    {
        if (!Deactivate(true)) return;
        if (_windows.Count == 0) return;

        var longest = TimeSpan.Zero;

        foreach (var window in _windows.ToArray())
        {
            var duration = window.BeginHide();
            if (duration > longest) longest = duration;
        }

        _windows[0].CloseAfter(longest);
    }

    public void DismissThenDeliver(IInteractive item, ItemInteraction interaction)
    {
        pendingDelivery = () => item.OnInteraction(interaction);
        Dismiss();
    }

    public void Abort()
    {
        Deactivate(false);

        if (_windows.Count > 0) _windows[0].Dispose();
        else _owner.OnSessionEnded(this);
    }

    public void RequestRelayoutAll()
    {
        foreach (var window in _windows.ToArray())
        {
            window.RequestLayout();
        }
    }

    public IReadOnlyCollection<Rect> GetOpenWindowRects(PopupWindow exclude)
    {
        var rects = new List<Rect>(_windows.Count);

        foreach (var window in _windows)
        {
            if (!ReferenceEquals(window, exclude)) rects.Add(window.ScreenBounds);
        }

        return rects;
    }

    public void OnMouse(PopupWindow source, uint msg, nint wParam, nint lParam)
    {
        if (!IsActive) return;

        var value = (int)lParam.ToInt64();
        var x = unchecked((short)(value & 0xFFFF));
        var y = unchecked((short)((value >> 16) & 0xFFFF));

        var screen = source.ClientToScreen(x, y);
        var target = WindowAt(screen);
        var buttons = PopupInput.GetButtons(wParam);
        var modifiers = PopupInput.GetModifiers();

        if (msg == PInvoke.WM_MOUSEMOVE)
        {
            if (!pointerActive)
            {
                if (screen.X == initialCursor.X && screen.Y == initialCursor.Y) return;

                pointerActive = true;
            }

            UpdateHover(target);
            target?.HandlePointerMove(screen, buttons, modifiers);
            return;
        }

        pointerActive = true;

        var changed = PopupInput.GetChangedButton(msg, wParam);
        var down = PopupInput.IsButtonDown(msg);

        if (down && target is null)
        {
            Dismiss();
            return;
        }

        target?.HandlePointerButton(screen, buttons, modifiers, changed, down);
    }

    public void OnMouseWheel(nint wParam, nint lParam, bool horizontal)
    {
        if (!IsActive) return;

        var value = (int)lParam.ToInt64();
        var screen = new Pos(unchecked((short)(value & 0xFFFF)), unchecked((short)((value >> 16) & 0xFFFF)));
        var delta = unchecked((short)((wParam.ToInt64() >> 16) & 0xFFFF));

        WindowAt(screen)?.HandlePointerWheel(screen, PopupInput.GetButtons(wParam), PopupInput.GetModifiers(), delta, horizontal);
    }

    public void OnKeyDown(int vkCode, nint lParam)
    {
        if (!IsActive || _windows.Count == 0) return;

        _windows[^1].HandleKeyDown((Key)(ushort)vkCode, PopupInput.IsRepeat(lParam), PopupInput.GetModifiers());
    }

    public void OnKeyUp(int vkCode)
    {
        if (!IsActive || _windows.Count == 0) return;

        _windows[^1].HandleKeyUp((Key)(ushort)vkCode, PopupInput.GetModifiers());
    }

    public void OnChar(char character)
    {
        if (!IsActive || _windows.Count == 0) return;

        _windows[^1].HandleChar(character);
    }

    public void OnCaptureChanged(PopupWindow source, nint newCapture)
    {
        if (!IsActive || _windows.Count == 0) return;
        if (!ReferenceEquals(source, _windows[0]) || newCapture == source.HWnd) return;

        Dismiss();
    }

    public void OnWindowDestroyed(PopupWindow window)
    {
        _windows.Remove(window);

        if (ReferenceEquals(hoverWindow, window)) hoverWindow = null;

        if (window.Parent is not null) return;

        Deactivate(false);
        _owner.OnSessionEnded(this);

        var delivery = Interlocked.Exchange(ref pendingDelivery, null);
        if (delivery is not null) _owner.Defer(delivery, Owner);
    }

    private void CloseLeaf()
    {
        var leaf = _windows[^1];
        _windows.RemoveAt(_windows.Count - 1);

        if (ReferenceEquals(hoverWindow, leaf)) hoverWindow = null;

        leaf.Parent?.OnChildClosed(leaf);
        Announce(PInvoke.EVENT_SYSTEM_MENUPOPUPEND, leaf.HWnd);
        leaf.Close();
    }

    private PopupWindow? WindowAt(Pos screen)
    {
        for (var i = _windows.Count - 1; i >= 0; i--)
        {
            var bounds = _windows[i].ScreenBounds;

            if (screen.X >= bounds.Left && screen.X < bounds.Right && screen.Y >= bounds.Top && screen.Y < bounds.Bottom) return _windows[i];
        }

        return null;
    }

    private void UpdateHover(PopupWindow? target)
    {
        if (ReferenceEquals(target, hoverWindow)) return;

        var previous = hoverWindow;
        hoverWindow = target;

        previous?.HandlePointerLeft();
    }

    private bool Deactivate(bool handOffForeground)
    {
        if (!Interlocked.Exchange(ref active, false)) return false;

        if (captured)
        {
            captured = false;
            PInvoke.ReleaseCapture();
        }

        if (handOffForeground && ownerHWnd != nint.Zero && OwnsForeground())
        {
            PInvoke.SetForegroundWindow(ownerHWnd);
            if (returnFocus) Owner.ReturnFocus();
        }

        if (announced)
        {
            announced = false;

            for (var i = _windows.Count - 1; i >= 0; i--)
            {
                Announce(PInvoke.EVENT_SYSTEM_MENUPOPUPEND, _windows[i].HWnd);
            }

            if (_windows.Count == 0) Announce(PInvoke.EVENT_SYSTEM_MENUPOPUPEND, rootHWnd);

            Announce(PInvoke.EVENT_SYSTEM_MENUEND, rootHWnd);
        }

        return true;
    }

    private bool OwnsForeground()
    {
        var foreground = PInvoke.GetForegroundWindow();
        if (foreground == nint.Zero) return false;
        if (foreground == rootHWnd) return true;

        foreach (var window in _windows)
        {
            if (window.HWnd == foreground) return true;
        }

        return false;
    }

    private static void RaiseOpening(PopupMenu menu)
    {
        try
        {
            menu.RaiseOpening();
        }
        catch
        {
            menu.RaiseClosed();
            throw;
        }
    }

    private static void Announce(uint winEvent, nint hWnd) => PInvoke.NotifyWinEvent(winEvent, hWnd, PInvoke.OBJID_CLIENT, PInvoke.CHILDID_SELF);
}