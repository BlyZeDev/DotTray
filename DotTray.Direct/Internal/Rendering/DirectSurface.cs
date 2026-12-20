namespace DotTray.Direct.Internal.Rendering;

using DotTray.Direct.Coloring;
using DotTray.Direct.Context;
using DotTray.Direct.Imaging;
using DotTray.Direct.Internal.COM;
using DotTray.Direct.Internal.Models;
using DotTray.Direct.Primitives;
using DotTray.Direct.Typography;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

internal sealed class DirectSurface : IDisposable
{
    private const float BaseDpi = 96f;

    private static readonly Guid IID_IDXGISurface = new Guid("cafcb56c-6ac3-4889-bf47-9e23bbd260ec");
    private static readonly Matrix3x2 Identity = new Matrix3x2
    {
        M11 = 1,
        M22 = 1
    };

    private readonly DirectDevice _device;
    private readonly ID2D1DeviceContext _context;
    private readonly IDXGISwapChain1 _swapChain;
    private readonly PopupVisual _visual;

    private ID2D1RoundedRectangleGeometry? maskGeometry;
    private nint maskPointer;
    private float maskWidth;
    private float maskHeight;
    private float maskRadius;
    private int clipDepth;
    private int layerClipDepth;
    private uint curPixWidth;
    private uint curPixHeight;
    private float curDpi;
    private bool disposed;

    public int ClipDepth => clipDepth;

    public float Scale => curDpi / BaseDpi;

    public bool IsLost => _device.IsLost;

    public PopupVisual Visual
    {
        get
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return _visual;
        }
    }

    public DirectSurface(DirectDevice device, nint hWnd, int pixelWidth, int pixelHeight, float dpi)
    {
        _device = device;
        curPixWidth = ToPixels(pixelWidth);
        curPixHeight = ToPixels(pixelHeight);
        curDpi = dpi;

        _context = _device.CreateDeviceContext();

        try
        {
            _context.SetTextAntialiasMode(PInvoke.D2D1_TEXT_ANTIALIAS_MODE_GRAYSCALE);

            _swapChain = _device.CreateSwapChain(curPixWidth, curPixHeight);
            _visual = _device.CreatePopupVisual(hWnd, _swapChain);

            CreateTarget();
        }
        catch
        {
            _visual?.Dispose();
            Com.Release(_swapChain);
            Com.Release(_context);
            throw;
        }
    }

    public unsafe nint GetContextPointer()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        var pointer = ComInterfaceMarshaller<ID2D1DeviceContext>.ConvertToUnmanaged(_context);
        ComInterfaceMarshaller<ID2D1DeviceContext>.Free(pointer);

        return (nint)pointer;
    }

    public DrawScope BeginDraw()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        clipDepth = 0;
        layerClipDepth = 0;

        _context.BeginDraw();
        _context.SetTransform(Identity);
        _context.Clear(new ColorF());

        return new DrawScope(this);
    }

    public void EndDraw()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        PopClipsTo(0);

        var hr = _context.EndDraw(nint.Zero, nint.Zero);
        if (hr >= 0) hr = _swapChain.Present(1, 0);

        if (_device.TryMarkLost(hr)) return;

        HR.ThrowIfError(hr);
    }

    public void DrawBitmap(nint bitmap, RectF destination)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        _context.DrawBitmapDc(bitmap, new RECTF
        {
            Left = destination.Left,
            Top = destination.Top,
            Right = destination.Right,
            Bottom = destination.Bottom
        }, 1f, PInvoke.D2D1_INTERPOLATION_MODE_NEAREST_NEIGHBOR, nint.Zero, nint.Zero);
    }

    public unsafe void PushRoundedClip(float width, float height, float radius)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (maskGeometry is null || maskWidth != width || maskHeight != height || maskRadius != radius)
        {
            ReleaseMask();

            maskGeometry = _device.CreateRoundedRectangleGeometry(new RoundedRectF
            {
                Rect = new RECTF
                {
                    Left = 0f,
                    Top = 0f,
                    Right = width,
                    Bottom = height
                },
                RadiusX = radius,
                RadiusY = radius
            });
            maskPointer = (nint)ComInterfaceMarshaller<ID2D1Geometry>.ConvertToUnmanaged(maskGeometry);
            maskWidth = width;
            maskHeight = height;
            maskRadius = radius;
        }

        var parameters = new LayerParameters1
        {
            ContentBounds = new RECTF
            {
                Left = float.MinValue,
                Top = float.MinValue,
                Right = float.MaxValue,
                Bottom = float.MaxValue
            },
            GeometricMask = maskPointer,
            MaskAntialiasMode = PInvoke.D2D1_ANTIALIAS_MODE_PER_PRIMITIVE,
            MaskTransform = Identity,
            Opacity = 1f,
            OpacityBrush = nint.Zero,
            LayerOptions = 0
        };

        _context.PushLayerDc(in parameters, nint.Zero);
        layerClipDepth = clipDepth;
    }

    public void PopRoundedClip()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        PopClipsTo(layerClipDepth);
        _context.PopLayer();

        layerClipDepth = 0;
    }

    public void Resize(int pixelWidth, int pixelHeight, float dpi)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        var width = ToPixels(pixelWidth);
        var height = ToPixels(pixelHeight);
        if (width == curPixWidth && height == curPixHeight && dpi == curDpi) return;

        curPixWidth = width;
        curPixHeight = height;
        curDpi = dpi;

        try
        {
            _context.SetTarget(nint.Zero);
            _swapChain.ResizeBuffers(0, width, height, 0, 0);

            CreateTarget();
        }
        catch (COMException ex) when (_device.TryMarkLost(ex.HResult)) { }
    }

    public ID2D1Brush GetSolidBrush(Rgba color)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        return _device.GetSolidBrush(color);
    }

    public ID2D1Brush CreateLinearGradientBrush(ReadOnlySpan<GradientStop> stops, PointF start, PointF end, GradientExtendMode extendMode)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        return _device.CreateLinearGradientBrush(stops, start, end, extendMode);
    }

    public ID2D1Brush CreateRadialGradientBrush(ReadOnlySpan<GradientStop> stops, PointF center, PointF originOffset, float radiusX, float radiusY, GradientExtendMode extendMode)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        return _device.CreateRadialGradientBrush(stops, center, originOffset, radiusX, radiusY, extendMode);
    }

    public void FillRect(RectF rect, ID2D1Brush brush)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        _context.FillRectangle(Snap(rect), brush);
    }

    public void DrawRect(RectF rect, ID2D1Brush brush, float strokeWidth)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        _context.DrawRectangle(Snap(rect), brush, strokeWidth, nint.Zero);
    }

    public void FillRoundedRect(RectF rect, float radius, ID2D1Brush brush)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        _context.FillRoundedRectangle(new RoundedRectF
        {
            Rect = Snap(rect),
            RadiusX = radius,
            RadiusY = radius
        }, brush);
    }

    public void DrawRoundedRect(RectF rect, float radius, ID2D1Brush brush, float strokeWidth)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        _context.DrawRoundedRectangle(new RoundedRectF
        {
            Rect = Snap(rect),
            RadiusX = radius,
            RadiusY = radius
        }, brush, strokeWidth, nint.Zero);
    }

    public void FillEllipse(RectF rect, ID2D1Brush brush)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        _context.FillEllipse(new EllipseF
        {
            Point = new PointF
            {
                X = rect.X + rect.Width / 2f,
                Y = rect.Y + rect.Height / 2f
            },
            RadiusX = rect.Width / 2f,
            RadiusY = rect.Height / 2f
        }, brush);
    }

    public void DrawEllipse(RectF rect, ID2D1Brush brush, float strokeWidth)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        _context.DrawEllipse(new EllipseF
        {
            Point = new PointF
            {
                X = rect.X + rect.Width / 2f,
                Y = rect.Y + rect.Height / 2f
            },
            RadiusX = rect.Width / 2f,
            RadiusY = rect.Height / 2f
        }, brush, strokeWidth, nint.Zero);
    }

    public void DrawLine(PosF start, PosF end, float strokeWidth, ID2D1Brush brush)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        _context.DrawLine(new PointF
        {
            X = start.X,
            Y = start.Y
        }, new PointF
        {
            X = end.X,
            Y = end.Y
        }, brush, strokeWidth, nint.Zero);
    }

    public void DrawPolyline(ReadOnlySpan<PointF> points, float strokeWidth, ID2D1Brush brush)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        var geometry = _device.CreatePolyline(points);

        try
        {
            _context.DrawGeometry(geometry, brush, strokeWidth, _device.RoundStroke);
        }
        finally
        {
            Com.Release(geometry);
        }
    }

    public unsafe void DrawImage(DirectImage image, RectF destination, ImageOptions options, DirectBrushContext brushContext)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        var target = Snap(destination);

        var frame = options.SourceBounds.HasValue
            ? image.Primary
            : image.GetFrame((int)MathF.Round((target.Right - target.Left) * Scale), (int)MathF.Round((target.Bottom - target.Top) * Scale));

        var bitmap = _device.GetBitmap(frame);

        var source = options.SourceBounds.HasValue
            ? new RECTF
            {
                Left = options.SourceBounds.Value.Left,
                Top = options.SourceBounds.Value.Top,
                Right = options.SourceBounds.Value.Right,
                Bottom = options.SourceBounds.Value.Bottom
            }
            : new RECTF
            {
                Left = 0f,
                Top = 0f,
                Right = frame.Width,
                Bottom = frame.Height
            };

        if (options.Tint is null)
        {
            _context.DrawBitmapDc(bitmap, target, options.Opacity, (uint)options.InterpolationMode, (nint)(&source), nint.Zero);
            return;
        }

        var sourceWidth = source.Right - source.Left;
        var sourceHeight = source.Bottom - source.Top;
        if (sourceWidth <= 0f || sourceHeight <= 0f) return;

        var layer = new LayerParameters1
        {
            ContentBounds = target,
            GeometricMask = nint.Zero,
            MaskAntialiasMode = PInvoke.D2D1_ANTIALIAS_MODE_PER_PRIMITIVE,
            MaskTransform = Identity,
            Opacity = options.Opacity,
            OpacityBrush = nint.Zero,
            LayerOptions = 0
        };

        _context.GetTransform(out var current);

        var scaleX = (target.Right - target.Left) / sourceWidth;
        var scaleY = (target.Bottom - target.Top) / sourceHeight;

        var imageTransform = new Matrix3x2
        {
            M11 = scaleX * current.M11,
            M12 = scaleX * current.M12,
            M21 = scaleY * current.M21,
            M22 = scaleY * current.M22,
            M31 = target.Left * current.M11 + target.Top * current.M21 + current.M31,
            M32 = target.Left * current.M12 + target.Top * current.M22 + current.M32
        };

        using (var brush = options.Tint.Create(brushContext, new RectF(target.Left, target.Top, target.Right - target.Left, target.Bottom - target.Top)))
        {
            _context.PushLayerDc(in layer, nint.Zero);

            try
            {
                _context.FillRectangle(target, brush.Native);

                _context.SetTransform(imageTransform);
                _context.DrawImage(bitmap, nint.Zero, in source, (uint)options.InterpolationMode, PInvoke.D2D1_COMPOSITE_MODE_DESTINATION_ATOP);
            }
            finally
            {
                _context.SetTransform(current);
                _context.PopLayer();
            }
        }
    }

    public FontMetrics GetFontMetrics(TextInfo info)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        return _device.GetFontMetrics(info);
    }

    public RectF SnapToPixels(RectF rect)
    {
        var snapped = Snap(rect);
        return new RectF(snapped.Left, snapped.Top, snapped.Right - snapped.Left, snapped.Bottom - snapped.Top);
    }

    public DimF MeasureText(string text, TextInfo info)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        return _device.MeasureText(text, info);
    }

    public void DrawText(string text, TextInfo info, RectF bounds, IDirectBrush brush, DirectBrushContext context, int? underlineIndex, bool rightToLeft)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (text.Length == 0) return;

        bounds = SnapToPixels(bounds);

        var cached = _device.GetTextLayout(text, info, bounds.Width, bounds.Height, underlineIndex ?? -1, rightToLeft);
        var textBounds = new RectF(bounds.X + cached.BrushBounds.X, bounds.Y + cached.BrushBounds.Y, cached.BrushBounds.Width, cached.BrushBounds.Height);

        using (var native = brush.Create(context, textBounds))
        {
            _context.DrawTextLayout(new PointF
            {
                X = bounds.X,
                Y = bounds.Y
            }, cached.Layout, native.Native, PInvoke.D2D1_DRAW_TEXT_OPTIONS_CLIP | PInvoke.D2D1_DRAW_TEXT_OPTIONS_ENABLE_COLOR_FONT);
        }
    }

    public int PushClip(Rect rect)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        _context.PushAxisAlignedClip(Snap(rect), PInvoke.D2D1_ANTIALIAS_MODE_ALIASED);
        return ++clipDepth;
    }

    public void PopClipsTo(int depth)
    {
        if (disposed) return;

        while (clipDepth > Math.Max(depth, layerClipDepth))
        {
            _context.PopAxisAlignedClip();
            clipDepth--;
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;

        _context.SetTarget(nint.Zero);

        ReleaseMask();
        _visual.Dispose();
        Com.Release(_swapChain);
        Com.Release(_context);
    }

    private unsafe void ReleaseMask()
    {
        if (maskPointer != nint.Zero) ComInterfaceMarshaller<ID2D1Geometry>.Free((void*)maskPointer);
        if (maskGeometry is not null) Com.Release(maskGeometry);

        maskPointer = nint.Zero;
        maskGeometry = null;
    }

    private void CreateTarget()
    {
        _swapChain.GetBuffer(0, IID_IDXGISurface, out var surface);
        var bitmap = nint.Zero;

        try
        {
            var properties = new BitmapProperties1
            {
                Format = PInvoke.DXGI_FORMAT_B8G8R8A8_UNORM,
                AlphaMode = PInvoke.D2D1_ALPHA_MODE_PREMULTIPLIED,
                DpiX = curDpi,
                DpiY = curDpi,
                Options = PInvoke.D2D1_BITMAP_OPTIONS_TARGET | PInvoke.D2D1_BITMAP_OPTIONS_CANNOT_DRAW
            };

            _context.CreateBitmapFromDxgiSurface(surface, properties, out bitmap);
            _context.SetTarget(bitmap);
        }
        finally
        {
            if (bitmap != nint.Zero) Marshal.Release(bitmap);
            Marshal.Release(surface);
        }

        _context.SetDpi(curDpi, curDpi);
    }

    private RECTF Snap(RectF rect) => new RECTF
    {
        Left = SnapEdge(rect.Left),
        Top = SnapEdge(rect.Top),
        Right = SnapEdge(rect.Right),
        Bottom = SnapEdge(rect.Bottom)
    };

    private float SnapEdge(float dips) => PixelGrid.Snap(dips, Scale);

    private static uint ToPixels(int value) => (uint)int.Max(1, value);
}