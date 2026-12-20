namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Animation;
using DotTray.Direct.Context;
using DotTray.Direct.Interaction;
using DotTray.Direct.Internal.Rendering;
using DotTray.Direct.Items;
using DotTray.Direct.Primitives;
using DotTray.Direct.Styling;
using System.Runtime.InteropServices;

internal sealed class PopupWindow : IDisposable
{
    private const float BaseDpi = 96f;
    private const nint OpenTimerId = 1;
    private const nint CloseTimerId = 2;
    private const nint SettleTimerId = 3;
    private const nint HideTimerId = 4;
    private const nint ScrollTimerId = 5;

    private const double AnimationSlackMilliseconds = 20d;
    private const uint ScrollIntervalMilliseconds = 60;
    private const int ScrollButtonHeight = 16;
    private const int WheelDelta = 120;
    private const uint WheelPageScroll = uint.MaxValue;

    private const uint WM_APP_LAYOUT = PInvoke.WM_APP + 0x2000;
    private const uint WM_APP_SYNC = PInvoke.WM_APP + 0x2001;

    private readonly PopupSession _session;
    private readonly PopupMenu _menu;
    private readonly Rect _anchor;
    private readonly Rect? _exclude;
    private readonly bool _selectFirstItem;
    private readonly float _dpi;
    private readonly float _scale;
    private readonly int _threadId = Environment.CurrentManagedThreadId;
    private readonly DirectSurface _surface;
    private readonly HashSet<MenuItemBase> _prepared = new HashSet<MenuItemBase>(ReferenceEqualityComparer.Instance);
    private GCHandle handle;

    private PopupStyle style = null!;
    private PopupLayout layout = PopupLayout.Empty;
    private SharedValues shared = null!;
    private Dim windowSize;
    private ScrollState scroll;
    private int scrollHover;
    private int wheelRemainder;
    private MenuItemBase? focused;
    private MenuItemBase? pointerItem;
    private MenuItemBase? refusedPointerItem;
    private MenuItemBase? scheduledSubmenu;
    private (PopupWindow? Window, MenuItemBase? Owner) openSubmenu;
    private bool openTimerActive;
    private bool closeTimerActive;
    private bool scrollTimerActive;
    private PointerState pointer;
    private PopupShadow shadow = PopupShadow.None;
    private PixelMargins margins;
    private PopupShadowWindow? shadowWindow;
    private Direction direction;
    private int layoutRequested;
    private int syncRequested;
    private bool syncing;
    private bool menuPrepared;
    private bool destroyed;

    private Rect Viewport => scroll.Enabled
        ? new Rect(0, scroll.ViewportTop, windowSize.Width, scroll.ViewportBottom - scroll.ViewportTop)
        : new Rect(0, 0, windowSize.Width, windowSize.Height);

    public nint HWnd { get; }

    public PopupWindow? Parent { get; }

    public Rect ScreenBounds { get; private set; }

    public bool IsRightToLeft => style.FlowDirection is FlowDirection.RightToLeft;

    public NotifyIcon Owner => _session.Owner;

    public PopupWindow(PopupSession session, PopupWindow? parent, PopupMenu menu, Rect anchorScreenRect, Rect? exclude, bool selectFirstItem)
    {
        _session = session;
        Parent = parent;
        _menu = menu;
        _anchor = anchorScreenRect;
        _exclude = exclude;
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
            _menu.Invalidated += OnMenuInvalidated;

            ApplyWindowPos(content, window);
        }
        catch
        {
            Dispose();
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

    public void Dispose()
    {
        if (destroyed) return;

        PInvoke.DestroyWindow(HWnd);

        if (!destroyed) HandleDestroy();
    }

    public TimeSpan BeginHide()
    {
        if (destroyed) return TimeSpan.Zero;

        PInvoke.KillTimer(HWnd, SettleTimerId);
        KillScrollTimer();

        var duration = _surface.IsLost ? TimeSpan.Zero : StartAnimation(PopupAnimationPhase.Close);
        if (duration > TimeSpan.Zero) return duration;

        shadowWindow?.Hide();
        PInvoke.ShowWindow(HWnd, PInvoke.SW_HIDE);

        return TimeSpan.Zero;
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

    private void OnMenuInvalidated()
    {
        Invalidate();

        if (syncing && Environment.CurrentManagedThreadId == _threadId) return;

        if (Interlocked.Exchange(ref syncRequested, 1) != 0) return;

        PInvoke.PostMessage(HWnd, WM_APP_SYNC, nint.Zero, nint.Zero);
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

        UpdateScrollHover(ScrollButtonAt(state.Dip));

        var hit = HitItem(state.Dip);

        if (!ReferenceEquals(hit, pointerItem))
        {
            var previous = pointerItem;
            pointerItem = hit;
            refusedPointerItem = null;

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
        UpdateScrollHover(0);
        refusedPointerItem = null;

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

        var button = ScrollButtonAt(state.Dip);
        if (button != 0)
        {
            if (down && changed is MouseButtons.Left) ScrollByItems(button);
            return;
        }

        var item = HitItem(state.Dip);
        if (item is null) return;

        if (down)
        {
            Deliver(item, MakeDown(item, state, changed));
            return;
        }

        var up = MakeUp(item, state, changed);
        Deliver(item, up);

        if (!up.Handled && changed is (MouseButtons.Left or MouseButtons.Right) && TryFocus(item, FocusSource.Mouse)) Activate(item, ActivationSource.Mouse, state.Modifiers, false);
    }

    public void HandlePointerWheel(Pos screen, MouseButtons buttons, KeyModifiers modifiers, int delta, bool horizontal)
    {
        var pixel = ToClientPixel(screen);
        var state = new PointerState(screen, ToDipPoint(pixel), buttons, modifiers);
        pointer = state;

        var item = HitItem(state.Dip);

        if (item is not null)
        {
            var wheel = new MouseWheel
            {
                Modifiers = state.Modifiers,
                Position = PositionIn(item, state),
                ScreenPosition = state.Screen,
                Buttons = state.Buttons,
                Delta = delta,
                IsHorizontal = horizontal
            };
            Deliver(item, wheel);

            if (wheel.Handled) return;
        }

        if (!horizontal) ScrollByWheel(delta);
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

        var forward = IsRightToLeft ? Key.Left : Key.Right;
        var back = IsRightToLeft ? Key.Right : Key.Left;

        switch (key)
        {
            case Key.Down: _session.ShowMnemonics(); MoveFocus(+1); break;
            case Key.Up: _session.ShowMnemonics(); MoveFocus(-1); break;
            case Key.Home: _session.ShowMnemonics(); FocusEdge(true); break;
            case Key.End: _session.ShowMnemonics(); FocusEdge(false); break;
            case Key.PageDown: _session.ShowMnemonics(); MoveFocusByPage(+1); break;
            case Key.PageUp: _session.ShowMnemonics(); MoveFocusByPage(-1); break;
            case Key.Enter: ActivateFocused(ActivationSource.Enter); break;
            case Key.Space: ActivateFocused(ActivationSource.Space); break;
            case Key.Escape: _session.CloseFromEscape(); break;
            default:
                if (key == forward)
                {
                    _session.ShowMnemonics();
                    OpenFocusedSubmenu();
                }
                else if (key == back) _session.NavigateBack();
                break;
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
            if (TryFocusVisible(first, FocusSource.Mnemonic)) ActivateFocused(ActivationSource.Mnemonic);
            return;
        }

        TryFocusVisible(next >= 0 ? next : first, FocusSource.Mnemonic);
    }

    public nint HandleMessage(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        switch (msg)
        {
            case PInvoke.WM_NCACTIVATE: return 1;
            case PInvoke.WM_SETCURSOR: PInvoke.SetCursor(PopupWindowClass.ArrowCursor); return 1;
            case WM_APP_LAYOUT: return HandleLayoutRequest();
            case WM_APP_SYNC: return HandleSync();
            case PInvoke.WM_TIMER: return HandleTimer(wParam);
            case PInvoke.WM_ERASEBKGND: return 1;
            case PInvoke.WM_PAINT: return HandlePaint(hWnd);

            case PInvoke.WM_MOUSEMOVE
            or PInvoke.WM_LBUTTONDOWN
            or PInvoke.WM_LBUTTONUP
            or PInvoke.WM_RBUTTONDOWN
            or PInvoke.WM_RBUTTONUP
            or PInvoke.WM_MBUTTONDOWN
            or PInvoke.WM_MBUTTONUP
            or PInvoke.WM_XBUTTONDOWN
            or PInvoke.WM_XBUTTONUP:
                _session.OnMouse(this, msg, wParam, lParam);
                return msg is PInvoke.WM_XBUTTONDOWN or PInvoke.WM_XBUTTONUP ? 1 : 0;

            case PInvoke.WM_MOUSEWHEEL or PInvoke.WM_MOUSEHWHEEL:
                _session.OnMouseWheel(wParam, lParam, msg == PInvoke.WM_MOUSEHWHEEL);
                return 0;

            case PInvoke.WM_KEYDOWN:
                _session.OnKeyDown((int)wParam, lParam);
                return 0;

            case PInvoke.WM_KEYUP or PInvoke.WM_SYSKEYUP:
                _session.OnKeyUp((int)wParam);
                return 0;

            case PInvoke.WM_CHAR:
                _session.OnChar((char)wParam);
                return 0;

            case PInvoke.WM_SYSCHAR: return 0;

            case PInvoke.WM_SYSKEYDOWN when (int)wParam == PInvoke.VK_MENU:
                _session.DismissFromKeyboard();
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
        UseStyle(_menu.ResolveStyle());

        var snapshot = _menu.Items.GetSnapshot();
        SyncItems(snapshot);

        shared = new SharedValues(snapshot, _surface, style);
        var measuring = new MeasuringContext(_surface, style, shared);
        try
        {
            layout = PopupLayout.Measure(snapshot, measuring, style.Padding);
        }
        finally
        {
            measuring.End();
        }

        DropStaleState();

        shadow = style.Shadow;
        margins = ShadowRenderer.GetMargins(shadow, _scale);

        var workArea = PopupPlacement.GetWorkArea(_exclude ?? _anchor);
        UpdateScrollState(PixelGrid.ToDip(workArea.Height, _scale));

        var pixelSize = new Dim(Math.Min(ToPixels(windowSize.Width), workArea.Width), Math.Min(ToPixels(windowSize.Height), workArea.Height));
        var position = CalculatePosition(pixelSize, workArea);

        var content = new Rect(position.X, position.Y, pixelSize.Width, pixelSize.Height);
        var window = new Rect(content.X - margins.Left, content.Y - margins.Top, content.Width + margins.Left + margins.Right, content.Height + margins.Top + margins.Bottom);

        return (content, window);
    }

    private void UseStyle(PopupStyle resolved)
    {
        if (ReferenceEquals(style, resolved)) return;

        style?.Changed -= RequestLayout;
        style = resolved;
        style.Changed += RequestLayout;
    }

    private void UpdateScrollState(int maxHeight)
    {
        var padding = style.Padding;
        var contentHeight = layout.Size.Height;

        if (contentHeight <= maxHeight || layout.Items.Length == 0)
        {
            scroll = default;
            windowSize = layout.Size;
            return;
        }

        var viewportTop = padding + ScrollButtonHeight;
        var viewportBottom = Math.Max(viewportTop + 1, maxHeight - padding - ScrollButtonHeight);
        var itemsHeight = contentHeight - padding * 2;
        var maxOffset = Math.Max(0, itemsHeight - (viewportBottom - viewportTop));

        scroll = new ScrollState(true, Math.Clamp(scroll.Offset, 0, maxOffset), maxOffset, viewportTop, viewportBottom);
        windowSize = new Dim(layout.Size.Width, maxHeight);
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
        if (refusedPointerItem is not null && layout.IndexOf(refusedPointerItem) < 0) refusedPointerItem = null;
    }

    private Pos CalculatePosition(Dim pixelSize, Rect workArea)
    {
        if (Parent is null)
        {
            var root = PopupPlacement.ResolveRoot(_anchor, _exclude, pixelSize.Width, pixelSize.Height, workArea, IsRightToLeft);

            var reference = _exclude is { } icon ? icon.Top + icon.Height / 2 : _anchor.Y;
            direction = root.Y + pixelSize.Height / 2 < reference ? Direction.Up : Direction.Down;

            return root;
        }

        var submenu = PopupPlacement.ResolveSubmenu(_anchor, pixelSize.Width, pixelSize.Height, workArea, _session.GetOpenWindowRects(this), IsRightToLeft);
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

        var radius = PopupCornerStyles.RadiusOf(style.CornerStyle) * _scale;
        shadowWindow.Update(window, margins, content, radius, wanted, HWnd);
    }

    private PosF GetAnchorPoint()
    {
        var width = windowSize.Width;
        var height = windowSize.Height;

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

        var animation = phase is PopupAnimationPhase.Open ? style.ShowAnimation : style.HideAnimation;
        if (ReferenceEquals(animation, NoAnimation.Instance)) return TimeSpan.Zero;

        var context = new PopupAnimationContext(phase, Parent is not null, windowSize, direction, GetAnchorPoint());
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
        var bounds = new Rect(0, 0, windowSize.Width, windowSize.Height);
        var radius = PopupCornerStyles.RadiusOf(style.CornerStyle);

        if (radius > 0f) _surface.PushRoundedClip(ScreenBounds.Width / _scale, ScreenBounds.Height / _scale, radius);

        try
        {
            var baseline = _surface.ClipDepth;
            _menu.RenderBackground(context, bounds);
            _surface.PopClipsTo(baseline);

            var viewport = Viewport;

            using (context.Clip(viewport))
            {
                for (var i = 0; i < layout.Items.Length; i++)
                {
                    var itemBounds = VisualBounds(i);
                    if (itemBounds.Bottom <= viewport.Top || itemBounds.Top >= viewport.Bottom) continue;

                    using (context.Clip(itemBounds))
                    {
                        context.ItemBounds = itemBounds;
                        layout.Items[i].Item.Draw(context);
                    }
                }
            }

            if (scroll.Enabled) DrawScrollButtons(context);
        }
        finally
        {
            if (radius > 0f) _surface.PopRoundedClip();
        }

        _menu.RenderBorder(context, bounds);
    }

    private void DrawScrollButtons(DrawingContext context)
    {
        var metrics = context.GetFontMetrics(style.TextInfo);
        var height = MathF.Max(3f, metrics.CapHeightOrEstimate * 0.5f);
        var width = height * 2f;
        var stroke = metrics.StrokeThicknessOrEstimate * 1.5f;
        var centerX = windowSize.Width / 2f;

        var upCenter = style.Padding + ScrollButtonHeight / 2f;
        var downCenter = windowSize.Height - style.Padding - ScrollButtonHeight / 2f;

        var upBrush = scroll.Offset > 0 ? style.ItemForeground : style.ItemForegroundDisabled;
        var downBrush = scroll.Offset < scroll.MaxOffset ? style.ItemForeground : style.ItemForegroundDisabled;

        context.DrawChevron(new RectF(centerX - width / 2f, upCenter - height / 2f, width, height), upBrush, Direction.Up, stroke);
        context.DrawChevron(new RectF(centerX - width / 2f, downCenter - height / 2f, width, height), downBrush, Direction.Down, stroke);
    }

    private Rect VisualBounds(int index)
    {
        var bounds = layout.Items[index].Bounds;
        return scroll.Enabled ? new Rect(bounds.X, bounds.Y + ScrollButtonHeight - scroll.Offset, bounds.Width, bounds.Height) : bounds;
    }

    private Rect VisualBoundsOf(MenuItemBase item)
    {
        var index = layout.IndexOf(item);
        return index >= 0 ? VisualBounds(index) : Rect.Empty;
    }

    private MenuItemBase? HitItem(Pos dip)
    {
        var viewport = Viewport;
        if (dip.Y < viewport.Top || dip.Y >= viewport.Bottom) return null;

        for (var i = 0; i < layout.Items.Length; i++)
        {
            if (layout.Items[i].Interactive is null) continue;

            var bounds = VisualBounds(i);
            if (dip.X >= bounds.Left && dip.X < bounds.Right && dip.Y >= bounds.Top && dip.Y < bounds.Bottom) return layout.Items[i].Item;
        }

        return null;
    }

    private int ScrollButtonAt(Pos dip)
    {
        if (!scroll.Enabled || dip.X < 0 || dip.X >= windowSize.Width) return 0;

        if (dip.Y >= 0 && dip.Y < scroll.ViewportTop) return -1;
        if (dip.Y >= scroll.ViewportBottom && dip.Y < windowSize.Height) return 1;

        return 0;
    }

    private void UpdateScrollHover(int button)
    {
        if (scrollHover == button) return;

        scrollHover = button;

        if (button != 0 && CanScroll(button))
        {
            PInvoke.SetTimer(HWnd, ScrollTimerId, ScrollIntervalMilliseconds, nint.Zero);
            scrollTimerActive = true;
        }
        else KillScrollTimer();
    }

    private void KillScrollTimer()
    {
        if (!scrollTimerActive) return;

        PInvoke.KillTimer(HWnd, ScrollTimerId);
        scrollTimerActive = false;
    }

    private bool CanScroll(int direction) => scroll.Enabled && (direction < 0 ? scroll.Offset > 0 : scroll.Offset < scroll.MaxOffset);

    private void ScrollByWheel(int delta)
    {
        if (!scroll.Enabled) return;

        PInvoke.SystemParametersInfo(PInvoke.SPI_GETWHEELSCROLLLINES, 0, out var lines, 0);

        wheelRemainder += delta;
        var notches = wheelRemainder / WheelDelta;
        if (notches == 0) return;

        wheelRemainder -= notches * WheelDelta;

        if (lines == WheelPageScroll)
        {
            ScrollTo(scroll.Offset - notches * (scroll.ViewportBottom - scroll.ViewportTop));
            return;
        }

        ScrollByItems(-notches * (int)Math.Max(1u, lines));
    }

    private void ScrollByItems(int steps)
    {
        if (!scroll.Enabled || steps == 0) return;

        var offset = scroll.Offset;
        var padding = style.Padding;
        var items = layout.Items;

        for (var step = 0; step < Math.Abs(steps); step++)
        {
            var next = steps > 0 ? scroll.MaxOffset : 0;

            for (var i = 0; i < items.Length; i++)
            {
                var top = items[i].Bounds.Top - padding;

                if (steps > 0 && top > offset)
                {
                    next = Math.Min(top, scroll.MaxOffset);
                    break;
                }

                if (steps < 0 && top < offset) next = top;
            }

            offset = next;
        }

        ScrollTo(offset);
    }

    private void ScrollTo(int offset)
    {
        offset = Math.Clamp(offset, 0, scroll.MaxOffset);
        if (offset == scroll.Offset) return;

        scroll = scroll with { Offset = offset };

        CloseOpenSubmenu();
        Invalidate();

        if (!CanScroll(scrollHover)) KillScrollTimer();

        if (pointer != default && IsInside(pointer.Screen)) HandlePointerMove(pointer.Screen, pointer.Buttons, pointer.Modifiers);
    }

    private void EnsureVisible(int index)
    {
        if (!scroll.Enabled || index < 0) return;

        var bounds = VisualBounds(index);

        if (bounds.Top < scroll.ViewportTop) ScrollTo(scroll.Offset - (scroll.ViewportTop - bounds.Top));
        else if (bounds.Bottom > scroll.ViewportBottom) ScrollTo(scroll.Offset + (bounds.Bottom - scroll.ViewportBottom));
    }

    private bool IsInside(Pos screen) => screen.X >= ScreenBounds.Left && screen.X < ScreenBounds.Right && screen.Y >= ScreenBounds.Top && screen.Y < ScreenBounds.Bottom;

    private nint HandleLayoutRequest()
    {
        Volatile.Write(ref layoutRequested, 0);

        var (content, window) = ComputeLayout();

        if (layout.Items.Length == 0)
        {
            if (Parent is null) _session.Dismiss();
            else _session.CloseChildrenOf(Parent);

            return 0;
        }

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

    private nint HandleSync()
    {
        Volatile.Write(ref syncRequested, 0);

        if (destroyed || !_session.IsActive) return 0;

        syncing = true;

        try
        {
            if (openSubmenu.Owner is { } owner && !HasSubmenu(owner)) CloseOpenSubmenu();

            if (focused is null && refusedPointerItem is { } item && ReferenceEquals(item, pointerItem) && TryFocus(item, FocusSource.Mouse) && HasSubmenu(item))
            {
                scheduledSubmenu = item;
                StartOpenTimer();
            }
        }
        finally
        {
            syncing = false;
        }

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

        var context = new DrawingContext(_surface, windowSize, style, shared)
        {
            MnemonicsVisible = _session.MnemonicsVisible
        };

        try
        {
            using (_surface.BeginDraw())
            {
                DrawWindow(context);
            }
        }
        catch (COMException ex) when (_session.Device.TryMarkLost(ex.HResult))
        {
            return false;
        }
        finally
        {
            context.End();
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

            case ScrollTimerId:
                if (CanScroll(scrollHover)) ScrollByItems(scrollHover);
                else KillScrollTimer();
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
        KillScrollTimer();
        PInvoke.KillTimer(HWnd, SettleTimerId);
        PInvoke.KillTimer(HWnd, HideTimerId);

        _menu.Updated -= RequestLayout;
        _menu.Invalidated -= OnMenuInvalidated;
        style?.Changed -= RequestLayout;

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
        foreach (var item in _prepared.ToArray())
        {
            CleanupItem(item);
        }
        _prepared.Clear();

        if (!menuPrepared) return;
        menuPrepared = false;

        try
        {
            _menu.Cleanup();
        }
        catch (Exception ex)
        {
            PopupThread.Fail(ex, Owner);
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
            PopupThread.Fail(ex, Owner);
        }
    }

    private void EnterItem(MenuItemBase item, PointerState state)
    {
        var entered = MakeEntered(item, state);
        Deliver(item, entered);

        var scheduleSubmenu = !entered.Handled && HasSubmenu(item);

        if (!TryFocus(item, FocusSource.Mouse))
        {
            ClearFocus();
            refusedPointerItem = item;

            return;
        }

        if (!scheduleSubmenu || ReferenceEquals(openSubmenu.Owner, item)) return;

        scheduledSubmenu = item;
        StartOpenTimer();
    }

    private bool TryFocusVisible(int index, FocusSource source)
    {
        if (!TryFocus(layout.Items[index].Item, source)) return false;

        EnsureVisible(index);
        return true;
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
        refusedPointerItem = null;

        KillOpenTimer();
        scheduledSubmenu = null;

        if (previous is not null)
        {
            Deliver(previous, new FocusLost
            {
                Modifiers = PopupInput.GetModifiers()
            });
        }

        if (openSubmenu.Owner is not null)
        {
            if (ReferenceEquals(openSubmenu.Owner, item)) KillCloseTimer();
            else if (source is FocusSource.Mouse) StartCloseTimer();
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

        Deliver(previous, new FocusLost
        {
            Modifiers = PopupInput.GetModifiers()
        });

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

            if (TryFocusVisible(index, FocusSource.Keyboard)) return;
        }
    }

    private void MoveFocusByPage(int direction)
    {
        if (!scroll.Enabled)
        {
            FocusEdge(direction < 0);
            return;
        }

        var items = layout.Items;
        var index = layout.IndexOf(focused);
        var start = index >= 0 ? VisualBounds(index).Top : (direction > 0 ? scroll.ViewportTop : scroll.ViewportBottom);
        var target = start + direction * (scroll.ViewportBottom - scroll.ViewportTop);

        var best = -1;
        for (var i = 0; i < items.Length; i++)
        {
            if (items[i].Interactive is null) continue;

            var top = VisualBounds(i).Top;
            if (direction > 0 ? top <= target : top >= target) best = i;
            if (direction < 0 && top >= target) break;
        }

        if (best < 0) best = direction > 0 ? PopupNavigation.Last(items) : PopupNavigation.First(items);

        for (var attempt = 0; attempt < items.Length && best >= 0; attempt++)
        {
            if (TryFocusVisible(best, FocusSource.Keyboard)) return;

            best = PopupNavigation.Step(items, best, -direction);
        }
    }

    private void FocusEdge(bool first)
    {
        var items = layout.Items;
        var index = first ? PopupNavigation.First(items) : PopupNavigation.Last(items);

        for (var attempt = 0; attempt < items.Length && index >= 0; attempt++)
        {
            if (TryFocusVisible(index, FocusSource.Keyboard)) return;

            index = PopupNavigation.Step(items, index, first ? +1 : -1);
        }
    }

    private void Activate(MenuItemBase item, ActivationSource source, KeyModifiers modifiers, bool viaKeyboard)
    {
        if (item is not IInteractive interactive) return;

        var activating = new Activating
        {
            Modifiers = modifiers,
            Source = source
        };
        interactive.OnInteraction(activating);

        var activated = new Activated
        {
            Modifiers = modifiers,
            Source = source
        };

        if (activating.Handled)
        {
            interactive.OnInteraction(activated);
            return;
        }

        if (HasSubmenu(item))
        {
            KillOpenTimer();
            OpenSubmenu(item, viaKeyboard);
            return;
        }

        _session.DismissThenDeliver(interactive, activated);
    }

    private void ActivateFocused(ActivationSource source)
    {
        if (focused is null) return;

        Activate(focused, source, PopupInput.GetModifiers(), true);
    }

    private void OpenFocusedSubmenu()
    {
        if (focused is null || !HasSubmenu(focused)) return;

        KillOpenTimer();
        OpenSubmenu(focused, true);
    }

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

        var child = _session.OpenChild(this, host.Submenu, ToScreenRect(VisualBoundsOf(item)), selectFirstItem);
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
        var bounds = VisualBoundsOf(item);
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

    private void CleanupItem(MenuItemBase item)
    {
        try
        {
            item.Cleanup();
        }
        catch (Exception ex)
        {
            PopupThread.Fail(ex, Owner);
        }
    }

    private static void Deliver(MenuItemBase item, ItemInteraction interaction)
    {
        if (item is IInteractive interactive) interactive.OnInteraction(interaction);
    }

    private static bool HasSubmenu(MenuItemBase item) => item is ISubmenuHost host && host.CanOpenSubmenu && !host.Submenu.Items.IsEmpty;

    private readonly record struct PointerState(Pos Screen, Pos Dip, MouseButtons Buttons, KeyModifiers Modifiers);

    private readonly record struct ScrollState(bool Enabled, int Offset, int MaxOffset, int ViewportTop, int ViewportBottom);
}