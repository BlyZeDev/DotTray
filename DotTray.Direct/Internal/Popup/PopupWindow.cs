namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Animation;
using DotTray.Direct.Context;
using DotTray.Direct.Interaction;
using DotTray.Direct.Internal.Rendering;
using DotTray.Direct.Items;
using DotTray.Direct.Primitives;
using System.Runtime.InteropServices;

internal sealed class PopupWindow
{
    private const float BaseDpi = 96f;
    private const nint OpenTimerId = 1;
    private const nint CloseTimerId = 2;
    private const nint SettleTimerId = 3;
    private const nint HideTimerId = 4;

    private const double AnimationSlackMilliseconds = 20d;

    private const uint WM_APP_LAYOUT = PInvoke.WM_APP + 0x2000;

    private readonly PopupSession _session;
    private readonly PopupMenu _menu;
    private readonly Rect _anchor;
    private readonly bool _selectFirstItem;
    private readonly float _dpi;
    private readonly float _scale;
    private readonly DirectSurface _surface;
    private readonly HashSet<MenuItemBase> _prepared = new HashSet<MenuItemBase>(ReferenceEqualityComparer.Instance);
    private GCHandle handle;

    private PopupLayout layout = PopupLayout.Empty;
    private MenuItemBase? focused;
    private MenuItemBase? pointerItem;
    private MenuItemBase? scheduledSubmenu;
    private (PopupWindow? Window, MenuItemBase? Owner) openSubmenu;
    private bool openTimerActive;
    private bool closeTimerActive;
    private PointerState pointer;
    private PopupShadow shadow = PopupShadow.None;
    private PixelMargins margins;
    private PopupShadowWindow? shadowWindow;
    private Direction direction;
    private int layoutRequested;
    private bool menuPrepared;
    private bool destroyed;

    public nint HWnd { get; }

    public PopupWindow? Parent { get; }

    public Rect ScreenBounds { get; private set; }

    public PopupWindow(PopupSession session, PopupWindow? parent, PopupMenu menu, Rect anchorScreenRect, bool selectFirstItem)
    {
        _session = session;
        Parent = parent;
        _menu = menu;
        _anchor = anchorScreenRect;
        _selectFirstItem = selectFirstItem;

        handle = GCHandle.Alloc(this);

        try
        {
            var exStyle = PInvoke.WS_EX_TOOLWINDOW | PInvoke.WS_EX_TOPMOST | PInvoke.WS_EX_NOREDIRECTIONBITMAP;
            if (parent is not null) exStyle |= PInvoke.WS_EX_NOACTIVATE;

            HWnd = PopupWindowClass.CreatePopupWindow(GCHandle.ToIntPtr(handle), exStyle, anchorScreenRect.X, anchorScreenRect.Y, parent?.HWnd ?? nint.Zero);
        }
        catch
        {
            handle.Free();
            RaiseClosed();
            throw;
        }

        try
        {
            _dpi = PInvoke.GetDpiForWindow(HWnd);
            _scale = _dpi / BaseDpi;

            var borderColor = PInvoke.DWMWA_COLOR_NONE;
            PInvoke.DwmSetWindowAttribute(HWnd, PInvoke.DWMWA_BORDER_COLOR, ref borderColor, sizeof(uint));

            _surface = new DirectSurface(session.Device, HWnd, 1, 1, _dpi);

            _menu.Prepare();
            menuPrepared = true;

            var (content, window) = ComputeLayout();
            _surface.Resize(content.Width, content.Height, _dpi);

            _menu.Updated += RequestLayout;

            ApplyWindowPos(content, window);
        }
        catch
        {
            _menu.Updated -= RequestLayout;
            PInvoke.DestroyWindow(HWnd);
            throw;
        }
    }

    public void Show(bool activate)
    {
        if (Render())
        {
            var duration = StartAnimation(PopupAnimationPhase.Open);
            if (duration > TimeSpan.Zero) StartTimer(SettleTimerId, duration);
        }

        shadowWindow?.Show();
        PInvoke.ShowWindow(HWnd, activate ? PInvoke.SW_SHOW : PInvoke.SW_SHOWNOACTIVATE);
        Invalidate();

        if (_selectFirstItem) FocusEdge(true);
    }

    public void Close() => PInvoke.PostMessage(HWnd, PInvoke.WM_CLOSE, nint.Zero, nint.Zero);

    public TimeSpan BeginHide()
    {
        if (destroyed) return TimeSpan.Zero;

        PInvoke.KillTimer(HWnd, SettleTimerId);
        return _surface.IsLost ? TimeSpan.Zero : StartAnimation(PopupAnimationPhase.Close);
    }

    public void CloseAfter(TimeSpan delay)
    {
        if (delay <= TimeSpan.Zero) Close();
        else StartTimer(HideTimerId, delay);
    }

    public Pos ClientToScreen(int x, int y) => new Pos(ScreenBounds.X + x, ScreenBounds.Y + y);

    public void Invalidate() => PInvoke.InvalidateRect(HWnd, nint.Zero, false);

    public void RequestLayout()
    {
        if (Interlocked.Exchange(ref layoutRequested, 1) != 0) return;

        PInvoke.PostMessage(HWnd, WM_APP_LAYOUT, nint.Zero, nint.Zero);
    }

    public void OnChildClosed(PopupWindow child)
    {
        if (!ReferenceEquals(openSubmenu.Window, child)) return;

        openSubmenu = (null, null);
    }

    public void HandlePointerMove(Pos screen, MouseButtons buttons, KeyModifiers modifiers)
    {
        var pixel = ToClientPixel(screen);
        var state = new PointerState(screen, ToDipPoint(pixel), buttons, modifiers);
        var moved = state.Dip.X != pointer.Dip.X || state.Dip.Y != pointer.Dip.Y;
        pointer = state;

        var hit = HitItem(pixel);

        if (!ReferenceEquals(hit, pointerItem))
        {
            var previous = pointerItem;
            pointerItem = hit;

            if (previous is not null) Deliver(previous, MakeExited(previous, state));

            if (hit is not null) EnterItem(hit, state);
            else ClearFocus();
        }
        else if (hit is not null && moved)
        {
            Deliver(hit, MakeMoved(hit, state));
        }
    }

    public void HandlePointerLeft()
    {
        if (pointerItem is not null)
        {
            var previous = pointerItem;
            pointerItem = null;
            Deliver(previous, MakeExited(previous, pointer));
        }

        if (openSubmenu.Owner is not null)
        {
            var owner = openSubmenu.Owner;

            KillOpenTimer();
            KillCloseTimer();
            scheduledSubmenu = null;

            if (!ReferenceEquals(focused, owner) && !TryFocus(owner, FocusSource.Mouse)) ClearFocus();

            return;
        }

        ClearFocus();
    }

    public void HandlePointerButton(Pos screen, MouseButtons buttons, KeyModifiers modifiers, MouseButtons changed, bool down)
    {
        var pixel = ToClientPixel(screen);
        var state = new PointerState(screen, ToDipPoint(pixel), buttons, modifiers);
        pointer = state;

        var item = HitItem(pixel);
        if (item is null) return;

        MouseInteraction interaction = down ? MakeDown(item, state, changed) : MakeUp(item, state, changed);
        Deliver(item, interaction);

        if (!down && changed == MouseButtons.Left && !interaction.Handled) Activate(item, false);
    }

    public void HandlePointerWheel(Pos screen, MouseButtons buttons, KeyModifiers modifiers, int delta, bool horizontal)
    {
        var pixel = ToClientPixel(screen);
        var state = new PointerState(screen, ToDipPoint(pixel), buttons, modifiers);
        pointer = state;

        var item = HitItem(pixel);
        if (item is null) return;

        Deliver(item, new MouseWheel
        {
            Modifiers = state.Modifiers,
            Position = PositionIn(item, state),
            ScreenPosition = state.Screen,
            Buttons = state.Buttons,
            Delta = delta,
            IsHorizontal = horizontal
        });
    }

    public void HandleKeyDown(Key key, bool isRepeat, KeyModifiers modifiers)
    {
        if (focused is not null)
        {
            var item = focused;
            var interaction = new KeyDown
            {
                Modifiers = modifiers,
                Key = key,
                IsRepeat = isRepeat
            };
            Deliver(item, interaction);

            if (interaction.Handled) return;
        }

        switch (key)
        {
            case Key.Down: _session.ShowMnemonics(); MoveFocus(+1); break;
            case Key.Up: _session.ShowMnemonics(); MoveFocus(-1); break;
            case Key.Home: _session.ShowMnemonics(); FocusEdge(true); break;
            case Key.End: _session.ShowMnemonics(); FocusEdge(false); break;
            case Key.Right: _session.ShowMnemonics(); OpenFocusedSubmenu(); break;
            case Key.Left: _session.NavigateBack(); break;
            case Key.Enter: ActivateFocused(ActivationSource.Enter); break;
            case Key.Space: ActivateFocused(ActivationSource.Space); break;
            case Key.Escape: _session.CloseFromEscape(); break;
        }
    }

    public void HandleKeyUp(Key key, KeyModifiers modifiers)
    {
        if (focused is null) return;

        Deliver(focused, new KeyUp
        {
            Modifiers = modifiers,
            Key = key
        });
    }

    public void HandleChar(char character)
    {
        if (char.IsControl(character) || char.IsWhiteSpace(character)) return;

        var upper = char.ToUpperInvariant(character);
        var items = layout.Items;
        var focusedIndex = layout.IndexOf(focused);

        int first = -1, next = -1, count = 0;

        for (var i = 0; i < items.Length; i++)
        {
            var key = items[i].Mnemonic?.AccessKey;
            if (!key.HasValue || char.ToUpperInvariant(key.Value) != upper) continue;

            count++;
            if (first < 0) first = i;
            if (next < 0 && i > focusedIndex) next = i;
        }

        if (count == 0) return;

        _session.ShowMnemonics();

        if (count == 1)
        {
            if (TryFocus(items[first].Item, FocusSource.Mnemonic)) ActivateFocused(ActivationSource.Mnemonic);
            return;
        }

        TryFocus(items[next >= 0 ? next : first].Item, FocusSource.Mnemonic);
    }

    public nint HandleMessage(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        switch (msg)
        {
            case PInvoke.WM_NCACTIVATE: return 1;
            case PInvoke.WM_SETCURSOR:
                PInvoke.SetCursor(PopupWindowClass.ArrowCursor);
                return 1;
            case WM_APP_LAYOUT: return HandleLayoutRequest();
            case PInvoke.WM_TIMER: return HandleTimer(wParam);
            case PInvoke.WM_ERASEBKGND: return 1;
            case PInvoke.WM_PAINT: return HandlePaint(hWnd);

            case PInvoke.WM_MOUSEMOVE:
            case PInvoke.WM_LBUTTONDOWN:
            case PInvoke.WM_LBUTTONUP:
            case PInvoke.WM_RBUTTONDOWN:
            case PInvoke.WM_RBUTTONUP:
            case PInvoke.WM_MBUTTONDOWN:
            case PInvoke.WM_MBUTTONUP:
            case PInvoke.WM_XBUTTONDOWN:
            case PInvoke.WM_XBUTTONUP:
                _session.OnMouse(this, msg, wParam, lParam);
                return msg is PInvoke.WM_XBUTTONDOWN or PInvoke.WM_XBUTTONUP ? 1 : 0;

            case PInvoke.WM_MOUSEWHEEL:
            case PInvoke.WM_MOUSEHWHEEL:
                _session.OnMouseWheel(wParam, lParam, msg == PInvoke.WM_MOUSEHWHEEL);
                return 0;

            case PInvoke.WM_KEYDOWN:
                _session.OnKeyDown((int)wParam, lParam);
                return 0;

            case PInvoke.WM_KEYUP:
            case PInvoke.WM_SYSKEYUP:
                _session.OnKeyUp((int)wParam);
                return 0;

            case PInvoke.WM_CHAR:
                _session.OnChar((char)wParam);
                return 0;

            case PInvoke.WM_SYSCHAR: return 0;

            case PInvoke.WM_SYSKEYDOWN when (int)wParam == PInvoke.VK_MENU:
                _session.Dismiss();
                return 0;

            case PInvoke.WM_ACTIVATE when (int)(wParam & 0xFFFF) == PInvoke.WA_INACTIVE:
                _session.Dismiss();
                return 0;

            case PInvoke.WM_CAPTURECHANGED:
                _session.OnCaptureChanged(this, lParam);
                return 0;

            case PInvoke.WM_DISPLAYCHANGE or PInvoke.WM_DPICHANGED or PInvoke.WM_CANCELMODE: return Dismiss(hWnd, msg, wParam, lParam);
            case PInvoke.WM_SETTINGCHANGE when wParam == PInvoke.SPI_SETWORKAREA: return Dismiss(hWnd, msg, wParam, lParam);

            case PInvoke.WM_CLOSE: PInvoke.DestroyWindow(hWnd); return 0;
            case PInvoke.WM_DESTROY: return HandleDestroy();
            case PInvoke.WM_NCDESTROY: return HandleNcDestroy(hWnd, msg, wParam, lParam);
        }

        return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private (Rect Content, Rect Window) ComputeLayout()
    {
        var snapshot = _menu.Items.GetSnapshot();
        SyncItems(snapshot);

        layout = PopupLayout.Measure(snapshot, new MeasuringContext(_surface), _menu.ResolvePadding());
        DropStaleState();

        shadow = _menu.ResolveShadow();
        margins = ShadowRenderer.GetMargins(shadow, _scale);

        var pixelSize = new Dim(ToPixels(layout.Size.Width), ToPixels(layout.Size.Height));
        var position = CalculatePosition(pixelSize);

        var content = new Rect(position.X, position.Y, pixelSize.Width, pixelSize.Height);
        var window = new Rect(
            content.X - margins.Left,
            content.Y - margins.Top,
            content.Width + margins.Left + margins.Right,
            content.Height + margins.Top + margins.Bottom);

        return (content, window);
    }

    private void SyncItems(MenuItemBase[] snapshot)
    {
        foreach (var item in snapshot)
        {
            if (_prepared.Add(item)) item.Prepare();
        }

        if (_prepared.Count == snapshot.Length) return;

        var current = new HashSet<MenuItemBase>(snapshot, ReferenceEqualityComparer.Instance);

        foreach (var item in _prepared.ToArray())
        {
            if (current.Contains(item)) continue;

            _prepared.Remove(item);
            CleanupItem(item);
        }
    }

    private void DropStaleState()
    {
        if (openSubmenu.Owner is not null && layout.IndexOf(openSubmenu.Owner) < 0) CloseOpenSubmenu();
        if (focused is not null && layout.IndexOf(focused) < 0) focused = null;
        if (pointerItem is not null && layout.IndexOf(pointerItem) < 0) pointerItem = null;
        if (scheduledSubmenu is not null && layout.IndexOf(scheduledSubmenu) < 0) scheduledSubmenu = null;
    }

    private Pos CalculatePosition(Dim pixelSize)
    {
        var workArea = PopupPlacement.GetWorkArea(_anchor);

        if (Parent is null)
        {
            var root = PopupPlacement.ResolveRoot(_anchor, pixelSize.Width, pixelSize.Height, workArea);
            direction = root.Y + pixelSize.Height / 2 < _anchor.Y ? Direction.Up : Direction.Down;

            return root;
        }

        var submenu = PopupPlacement.ResolveSubmenu(_anchor, pixelSize.Width, pixelSize.Height, workArea, _session.GetOpenWindowRects(this));
        direction = submenu.X + pixelSize.Width / 2 < _anchor.X + _anchor.Width / 2 ? Direction.Left : Direction.Right;

        return submenu;
    }

    private void ApplyWindowPos(Rect content, Rect window)
    {
        ScreenBounds = content;
        PInvoke.SetWindowPos(HWnd, nint.Zero, content.X, content.Y, content.Width, content.Height, PInvoke.SWP_NOZORDER | PInvoke.SWP_NOACTIVATE | PInvoke.SWP_NOCOPYBITS);

        UpdateShadow(content, window);
    }

    private void UpdateShadow(Rect content, Rect window)
    {
        var wanted = content.Width > 0 && content.Height > 0 ? shadow : PopupShadow.None;

        if (shadowWindow is null)
        {
            if (!wanted.IsVisible) return;

            shadowWindow = new PopupShadowWindow(_session.Device, _dpi);
        }

        var radius = PopupCornerStyles.RadiusOf(_menu.CornerStyle) * _scale;
        shadowWindow.Update(window, margins, content, radius, wanted, HWnd);
    }

    private PosF GetAnchorPoint()
    {
        var width = layout.Size.Width;
        var height = layout.Size.Height;

        return direction switch
        {
            Direction.Right => new PosF(0f, ClampY(_anchor.Top)),
            Direction.Left => new PosF(width, ClampY(_anchor.Top)),
            Direction.Down => new PosF(ClampX(_anchor.X), 0f),
            _ => new PosF(ClampX(_anchor.X), height)
        };

        float ClampX(int screenX) => Math.Clamp((screenX - ScreenBounds.X) / _scale, 0f, width);
        float ClampY(int screenY) => Math.Clamp((screenY - ScreenBounds.Y) / _scale, 0f, height);
    }

    private TimeSpan StartAnimation(PopupAnimationPhase phase)
    {
        if (!PopupInput.AnimationsEnabled()) return TimeSpan.Zero;

        var animation = phase == PopupAnimationPhase.Open ? _menu.ResolveShowAnimation() : _menu.ResolveHideAnimation();
        if (ReferenceEquals(animation, NoAnimation.Instance)) return TimeSpan.Zero;

        var context = new PopupAnimationContext(phase, Parent is not null, layout.Size, direction, GetAnchorPoint());
        animation.Apply(context);

        if (!context.HasAnimations) return TimeSpan.Zero;

        _surface.Visual.Apply(context, _scale, 0f, 0f);
        shadowWindow?.Visual.Apply(context, _scale, margins.Left, margins.Top);
        return context.Duration;
    }

    private void StartTimer(nint id, TimeSpan delay)
    {
        var milliseconds = Math.Clamp(Math.Ceiling(delay.TotalMilliseconds + AnimationSlackMilliseconds), 1d, int.MaxValue);
        PInvoke.SetTimer(HWnd, id, (uint)milliseconds, nint.Zero);
    }

    private void DrawWindow(DrawingContext context)
    {
        var bounds = new Rect(0, 0, layout.Size.Width, layout.Size.Height);
        var radius = PopupCornerStyles.RadiusOf(_menu.CornerStyle);

        if (radius > 0f) _surface.PushRoundedClip(ScreenBounds.Width / _scale, ScreenBounds.Height / _scale, radius);

        try
        {
            _menu.RenderBackground(context, bounds);

            foreach (var entry in layout.Items)
            {
                using (context.Clip(entry.Bounds))
                {
                    context.ItemBounds = entry.Bounds;
                    entry.Item.Draw(context);
                }
            }
        }
        finally
        {
            if (radius > 0f) _surface.PopRoundedClip();
        }

        _menu.RenderBorder(context, bounds);
    }

    private MenuItemBase? HitItem(Pos clientPixel)
    {
        var index = layout.HitTest(clientPixel, _scale);
        return index >= 0 ? layout.Items[index].Item : null;
    }

    private nint HandleLayoutRequest()
    {
        Volatile.Write(ref layoutRequested, 0);

        var (content, window) = ComputeLayout();

        _surface.Resize(content.Width, content.Height, _dpi);

        if (_surface.IsLost)
        {
            _session.Dismiss();
            return 0;
        }

        ApplyWindowPos(content, window);
        Invalidate();

        return 0;
    }

    private nint HandlePaint(nint hWnd)
    {
        PInvoke.BeginPaint(hWnd, out var paint);

        try
        {
            if (!Render()) _session.Dismiss();
        }
        finally
        {
            PInvoke.EndPaint(hWnd, ref paint);
        }

        return 0;
    }

    private bool Render()
    {
        if (_surface.IsLost) return false;

        var context = new DrawingContext(_surface, layout.Size)
        {
            MnemonicsVisible = _session.MnemonicsVisible
        };

        using (_surface.BeginDraw())
        {
            DrawWindow(context);
        }

        return !_surface.IsLost;
    }

    private nint HandleTimer(nint wParam)
    {
        switch (wParam)
        {
            case OpenTimerId:
                KillOpenTimer();

                var item = scheduledSubmenu;

                if (item is not null && ReferenceEquals(item, focused) && HasSubmenu(item))
                {
                    scheduledSubmenu = null;
                    OpenSubmenu(item, false);
                }
                break;

            case CloseTimerId:
                KillCloseTimer();

                if (openSubmenu.Owner is not null && !ReferenceEquals(openSubmenu.Owner, focused)) CloseOpenSubmenu();
                break;

            case SettleTimerId:
                PInvoke.KillTimer(HWnd, SettleTimerId);
                _surface.Visual.Reset();
                shadowWindow?.Visual.Reset();
                break;

            case HideTimerId:
                PInvoke.KillTimer(HWnd, HideTimerId);
                Close();
                break;
        }

        return 0;
    }

    private nint HandleDestroy()
    {
        if (destroyed) return 0;
        destroyed = true;

        KillOpenTimer();
        KillCloseTimer();
        PInvoke.KillTimer(HWnd, SettleTimerId);
        PInvoke.KillTimer(HWnd, HideTimerId);
        _menu.Updated -= RequestLayout;

        try
        {
            CleanupAll();
        }
        finally
        {
            shadowWindow?.Dispose();
            _surface?.Dispose();
            _session.OnWindowDestroyed(this);
        }

        return 0;
    }

    private nint HandleNcDestroy(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        PInvoke.SetWindowLongPtr(hWnd, PInvoke.GWLP_USERDATA, nint.Zero);
        if (handle.IsAllocated) handle.Free();

        var result = PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);

        RaiseClosed();

        return result;
    }

    private nint Dismiss(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        _session.Dismiss();
        return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private void CleanupAll()
    {
        foreach (var item in _prepared.ToArray()) CleanupItem(item);
        _prepared.Clear();

        if (!menuPrepared) return;
        menuPrepared = false;

        try
        {
            _menu.Cleanup();
        }
        catch (Exception ex)
        {
            PopupThread.Fail(ex);
        }
    }

    private void CleanupItem(MenuItemBase item)
    {
        try
        {
            item.Cleanup();
        }
        catch (Exception ex)
        {
            PopupThread.Fail(ex);
        }
    }

    private void RaiseClosed()
    {
        try
        {
            _menu.RaiseClosed();
        }
        catch (Exception ex)
        {
            PopupThread.Fail(ex);
        }
    }

    private static void Deliver(MenuItemBase item, ItemInteraction interaction)
    {
        if (item is IInteractive interactive) interactive.OnInteraction(interaction);
    }

    private void EnterItem(MenuItemBase item, PointerState state)
    {
        var entered = MakeEntered(item, state);
        Deliver(item, entered);

        var scheduleSubmenu = !entered.Handled && HasSubmenu(item);

        if (!TryFocus(item, FocusSource.Mouse))
        {
            ClearFocus();
            return;
        }

        if (!scheduleSubmenu || ReferenceEquals(openSubmenu.Owner, item)) return;

        scheduledSubmenu = item;
        StartOpenTimer();
    }

    private bool TryFocus(MenuItemBase item, FocusSource source)
    {
        if (ReferenceEquals(item, focused)) return true;
        if (item is not IInteractive) return false;

        var gained = new FocusGained
        {
            Modifiers = PopupInput.GetModifiers(),
            Source = source
        };
        Deliver(item, gained);

        if (gained.Handled) return false;

        var previous = focused;
        focused = item;

        KillOpenTimer();
        scheduledSubmenu = null;

        if (previous is not null) Deliver(previous, new FocusLost { Modifiers = PopupInput.GetModifiers() });

        if (openSubmenu.Owner is not null)
        {
            if (ReferenceEquals(openSubmenu.Owner, item)) KillCloseTimer();
            else if (source == FocusSource.Mouse) StartCloseTimer();
            else CloseOpenSubmenu();
        }

        Invalidate();
        return true;
    }

    private void ClearFocus()
    {
        if (focused is null) return;

        var previous = focused;
        focused = null;
        KillOpenTimer();
        scheduledSubmenu = null;

        Deliver(previous, new FocusLost { Modifiers = PopupInput.GetModifiers() });

        if (openSubmenu.Owner is not null) StartCloseTimer();

        Invalidate();
    }

    private void MoveFocus(int direction)
    {
        var items = layout.Items;
        var index = layout.IndexOf(focused);

        for (var attempt = 0; attempt < items.Length; attempt++)
        {
            index = PopupNavigation.Step(items, index, direction);
            if (index < 0) return;

            if (TryFocus(items[index].Item, FocusSource.Keyboard)) return;
        }
    }

    private void FocusEdge(bool first)
    {
        var items = layout.Items;
        var index = first ? PopupNavigation.First(items) : PopupNavigation.Last(items);

        for (var attempt = 0; attempt < items.Length && index >= 0; attempt++)
        {
            if (TryFocus(items[index].Item, FocusSource.Keyboard)) return;

            index = PopupNavigation.Step(items, index, first ? +1 : -1);
        }
    }

    private void Activate(MenuItemBase item, bool viaKeyboard)
    {
        if (HasSubmenu(item))
        {
            KillOpenTimer();
            OpenSubmenu(item, viaKeyboard);
            return;
        }

        _session.Dismiss();
    }

    private void ActivateFocused(ActivationSource source)
    {
        if (focused is null) return;

        var item = focused;
        var activated = new KeyboardActivated
        {
            Modifiers = PopupInput.GetModifiers(),
            Source = source
        };
        Deliver(item, activated);

        if (!activated.Handled) Activate(item, true);
    }

    private void OpenFocusedSubmenu()
    {
        if (focused is null || !HasSubmenu(focused)) return;

        KillOpenTimer();
        OpenSubmenu(focused, true);
    }

    private static bool HasSubmenu(MenuItemBase item) => item is ISubmenuHost host && !host.Submenu.Items.IsEmpty;

    private void StartOpenTimer()
    {
        PInvoke.SystemParametersInfo(PInvoke.SPI_GETMENUSHOWDELAY, 0, out var delay, 0);
        PInvoke.SetTimer(HWnd, OpenTimerId, delay, nint.Zero);
        openTimerActive = true;
    }

    private void KillOpenTimer()
    {
        if (!openTimerActive) return;

        PInvoke.KillTimer(HWnd, OpenTimerId);
        openTimerActive = false;
    }

    private void StartCloseTimer()
    {
        if (closeTimerActive) return;

        PInvoke.SystemParametersInfo(PInvoke.SPI_GETMENUSHOWDELAY, 0, out var delay, 0);
        PInvoke.SetTimer(HWnd, CloseTimerId, delay, nint.Zero);
        closeTimerActive = true;
    }

    private void KillCloseTimer()
    {
        if (!closeTimerActive) return;

        PInvoke.KillTimer(HWnd, CloseTimerId);
        closeTimerActive = false;
    }

    private void OpenSubmenu(MenuItemBase item, bool selectFirstItem)
    {
        if (ReferenceEquals(openSubmenu.Owner, item) || item is not ISubmenuHost host) return;

        var child = _session.OpenChild(this, host.Submenu, ToScreenRect(layout.BoundsOf(item)), selectFirstItem);
        if (child is null) return;

        openSubmenu = (child, item);
    }

    private void CloseOpenSubmenu()
    {
        if (openSubmenu.Owner is null) return;

        KillCloseTimer();

        _session.CloseChildrenOf(this);
        openSubmenu = (null, null);
    }

    private MouseEntered MakeEntered(MenuItemBase item, PointerState state) => new MouseEntered
    {
        Modifiers = state.Modifiers,
        Position = PositionIn(item, state),
        ScreenPosition = state.Screen,
        Buttons = state.Buttons
    };

    private MouseExited MakeExited(MenuItemBase item, PointerState state) => new MouseExited
    {
        Modifiers = state.Modifiers,
        Position = PositionIn(item, state),
        ScreenPosition = state.Screen,
        Buttons = state.Buttons
    };

    private MouseMoved MakeMoved(MenuItemBase item, PointerState state) => new MouseMoved
    {
        Modifiers = state.Modifiers,
        Position = PositionIn(item, state),
        ScreenPosition = state.Screen,
        Buttons = state.Buttons
    };

    private MouseDown MakeDown(MenuItemBase item, PointerState state, MouseButtons button) => new MouseDown
    {
        Modifiers = state.Modifiers,
        Position = PositionIn(item, state),
        ScreenPosition = state.Screen,
        Buttons = state.Buttons,
        Button = button
    };

    private MouseUp MakeUp(MenuItemBase item, PointerState state, MouseButtons button) => new MouseUp
    {
        Modifiers = state.Modifiers,
        Position = PositionIn(item, state),
        ScreenPosition = state.Screen,
        Buttons = state.Buttons,
        Button = button
    };

    private Pos PositionIn(MenuItemBase item, PointerState state)
    {
        var bounds = layout.BoundsOf(item);
        return new Pos(state.Dip.X - bounds.X, state.Dip.Y - bounds.Y);
    }

    private Rect ToScreenRect(Rect localDips)
    {
        var left = ToPixels(localDips.Left);
        var top = ToPixels(localDips.Top);

        return new Rect(ScreenBounds.X + left, ScreenBounds.Y + top, ToPixels(localDips.Right) - left, ToPixels(localDips.Bottom) - top);
    }

    private Pos ToClientPixel(Pos screenPixel) => new Pos(screenPixel.X - ScreenBounds.X, screenPixel.Y - ScreenBounds.Y);

    private int ToPixels(int dips) => PixelGrid.ToPixel(dips, _scale);

    private Pos ToDipPoint(Pos pixel) => new Pos(PixelGrid.ToDip(pixel.X, _scale), PixelGrid.ToDip(pixel.Y, _scale));

    private readonly record struct PointerState(Pos Screen, Pos Dip, MouseButtons Buttons, KeyModifiers Modifiers);
}