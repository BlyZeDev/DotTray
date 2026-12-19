namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Internal.Rendering;
using DotTray.Direct.Primitives;
using DotTray.Direct.Styling;
using System.Runtime.InteropServices;

internal sealed class PopupShadowWindow : IDisposable
{
    private readonly DirectDevice _device;
    private readonly DirectSurface _surface;
    private readonly float _dpi;
    private readonly float _scale;

    private nint bitmap;
    private ShadowKey key;
    private Rect placement;
    private bool ready;
    private bool shown;
    private bool visible;
    private bool disposed;

    public nint HWnd { get; }

    public PopupVisual Visual => _surface.Visual;

    public PopupShadowWindow(DirectDevice device, float dpi)
    {
        _device = device;
        _dpi = dpi;
        _scale = dpi / 96f;

        HWnd = PopupWindowClass.CreateShadowWindow();

        try
        {
            var borderColor = PInvoke.DWMWA_COLOR_NONE;
            PInvoke.DwmSetWindowAttribute(HWnd, PInvoke.DWMWA_BORDER_COLOR, ref borderColor, sizeof(uint));

            _surface = new DirectSurface(device, HWnd, 1, 1, dpi);
        }
        catch
        {
            PInvoke.DestroyWindow(HWnd);
            throw;
        }
    }

    public void Update(Rect window, PixelMargins margins, Rect content, float radius, PopupShadow shadow, nint popup)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (!shadow.IsVisible)
        {
            ready = false;
            Sync();
            return;
        }

        _surface.Resize(window.Width, window.Height, _dpi);
        if (_surface.IsLost) return;

        var next = new ShadowKey(window.Width, window.Height, margins, radius, shadow);
        if (!ready || next != key) Draw(next, margins, content, radius, shadow);

        if (window != placement)
        {
            PInvoke.SetWindowPos(HWnd, popup, window.X, window.Y, window.Width, window.Height, PInvoke.SWP_NOACTIVATE | PInvoke.SWP_NOCOPYBITS);
            placement = window;
        }

        ready = true;
        Sync();
    }

    public void Show()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        shown = true;
        Sync();
    }

    public void Hide()
    {
        if (disposed) return;

        shown = false;
        Sync();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;

        try
        {
            _surface.Dispose();
        }
        finally
        {
            if (bitmap != nint.Zero) Marshal.Release(bitmap);
            bitmap = nint.Zero;

            PInvoke.DestroyWindow(HWnd);
        }
    }

    private void Sync()
    {
        var wanted = ready && shown;
        if (wanted == visible) return;

        PInvoke.ShowWindow(HWnd, wanted ? PInvoke.SW_SHOWNOACTIVATE : PInvoke.SW_HIDE);
        visible = wanted;
    }

    private void Draw(ShadowKey next, PixelMargins margins, Rect content, float radius, PopupShadow shadow)
    {
        if (bitmap == nint.Zero || next != key)
        {
            if (bitmap != nint.Zero) Marshal.Release(bitmap);
            bitmap = nint.Zero;

            var pixels = ShadowRenderer.Render(next.Width, next.Height, margins.Left, margins.Top, content.Width, content.Height, radius, shadow, _scale);

            bitmap = _device.CreateBitmap(pixels, next.Width, next.Height, _dpi);
            key = next;
        }

        using (_surface.BeginDraw())
        {
            _surface.DrawBitmap(bitmap, new RectF(0f, 0f, next.Width / _scale, next.Height / _scale));
        }
    }

    private readonly record struct ShadowKey(int Width, int Height, PixelMargins Margins, float Radius, PopupShadow Shadow);
}