namespace DotTray.Direct.Context;

using DotTray.Direct.Coloring;
using DotTray.Direct.Imaging;
using DotTray.Direct.Internal.Models;
using DotTray.Direct.Internal.Popup;
using DotTray.Direct.Internal.Rendering;
using DotTray.Direct.Primitives;
using DotTray.Direct.Styling;
using DotTray.Direct.Typography;
using System.Runtime.CompilerServices;

/// <summary>
/// The context items are drawn with
/// </summary>
public sealed class DrawingContext : ContextBase
{
    private readonly DirectBrushContext _brushContext;

    /// <summary>
    /// The size of the window
    /// </summary>
    public Dim WindowSize
    {
        get
        {
            ThrowIfUnavailable();
            return field;
        }
    }

    /// <summary>
    /// The bounds of the item that is drawn, in window coordinates
    /// </summary>
    public Rect ItemBounds
    {
        get
        {
            ThrowIfUnavailable();
            return field;
        }
        internal set;
    }

    /// <summary>
    /// Whether items show their access keys
    /// </summary>
    /// <remarks>
    /// <see langword="true"/> once the keyboard is used in the menu, or always if Windows is set to always show keyboard cues
    /// </remarks>
    public bool MnemonicsVisible
    {
        get
        {
            ThrowIfUnavailable();
            return field;
        }
        internal set;
    }

    internal DrawingContext(DirectSurface surface, Dim windowSize, PopupStyle style, SharedValues shared) : base(surface, style, shared)
    {
        _brushContext = new DirectBrushContext(this, _surface);
        WindowSize = windowSize;
    }

    /// <inheritdoc cref="Mirror(Rect)"/>
    public RectF Mirror(RectF bounds)
    {
        if (!IsRightToLeft) return bounds;

        var item = ItemBounds;
        return new RectF(item.Left + item.Right - bounds.Right, bounds.Y, bounds.Width, bounds.Height);
    }

    /// <summary>
    /// Mirrors <paramref name="bounds"/> inside <see cref="ItemBounds"/> if the menu flows from right to left
    /// </summary>
    /// <remarks>
    /// Lay out the content from left to right and pass every rectangle through this to support both directions
    /// </remarks>
    /// <param name="bounds">The bounds, laid out from left to right</param>
    /// <returns>The bounds for the current <see cref="ContextBase.FlowDirection"/></returns>
    public Rect Mirror(Rect bounds)
    {
        if (!IsRightToLeft) return bounds;

        var item = ItemBounds;
        return new Rect(item.Left + item.Right - bounds.Right, bounds.Y, bounds.Width, bounds.Height);
    }

    /// <summary>
    /// Clips drawing to <paramref name="bounds"/> until the returned scope is disposed
    /// </summary>
    /// <param name="bounds">The area to clip to</param>
    /// <returns>The scope to dispose</returns>
    public ClipScope Clip(Rect bounds)
    {
        ThrowIfUnavailable();
        return new ClipScope(this, _surface, _surface.PushClip(bounds));
    }

    /// <summary>
    /// Fills a rectangle
    /// </summary>
    /// <typeparam name="TBrush">The brush type</typeparam>
    /// <param name="bounds">The rectangle</param>
    /// <param name="brush">The brush</param>
    public void FillRect<TBrush>(RectF bounds, TBrush brush) where TBrush : IDirectBrush
    {
        ThrowIfUnavailable();

        bounds = _surface.SnapToPixels(bounds);

        using (var scope = brush.Create(_brushContext, bounds))
        {
            _surface.FillRect(bounds, scope.Native);
        }
    }

    /// <summary>
    /// Draws the outline of a rectangle
    /// </summary>
    /// <typeparam name="TBrush">The brush type</typeparam>
    /// <param name="bounds">The rectangle</param>
    /// <param name="brush">The brush</param>
    /// <param name="thickness">The stroke thickness, in DIPs</param>
    public void DrawRect<TBrush>(RectF bounds, TBrush brush, float thickness = 1f) where TBrush : IDirectBrush
    {
        ThrowIfUnavailable();

        bounds = _surface.SnapToPixels(bounds);

        using (var scope = brush.Create(_brushContext, bounds))
        {
            _surface.DrawRect(bounds, scope.Native, thickness);
        }
    }

    /// <summary>
    /// Fills a rounded rectangle
    /// </summary>
    /// <typeparam name="TBrush">The brush type</typeparam>
    /// <param name="bounds">The rectangle</param>
    /// <param name="radius">The corner radius, in DIPs</param>
    /// <param name="brush">The brush</param>
    public void FillRoundedRect<TBrush>(RectF bounds, float radius, TBrush brush) where TBrush : IDirectBrush
    {
        ThrowIfUnavailable();

        bounds = _surface.SnapToPixels(bounds);

        using (var scope = brush.Create(_brushContext, bounds))
        {
            _surface.FillRoundedRect(bounds, radius, scope.Native);
        }
    }

    /// <summary>
    /// Draws the outline of a rounded rectangle
    /// </summary>
    /// <typeparam name="TBrush">The brush type</typeparam>
    /// <param name="bounds">The rectangle</param>
    /// <param name="radius">The corner radius, in DIPs</param>
    /// <param name="brush">The brush</param>
    /// <param name="thickness">The stroke thickness, in DIPs</param>
    public void DrawRoundedRect<TBrush>(RectF bounds, float radius, TBrush brush, float thickness = 1f) where TBrush : IDirectBrush
    {
        ThrowIfUnavailable();

        bounds = _surface.SnapToPixels(bounds);

        using (var scope = brush.Create(_brushContext, bounds))
        {
            _surface.DrawRoundedRect(bounds, radius, scope.Native, thickness);
        }
    }

    /// <summary>
    /// Fills the ellipse inside <paramref name="bounds"/>
    /// </summary>
    /// <typeparam name="TBrush">The brush type</typeparam>
    /// <param name="bounds">The bounds of the ellipse</param>
    /// <param name="brush">The brush</param>
    public void FillEllipse<TBrush>(RectF bounds, TBrush brush) where TBrush : IDirectBrush
    {
        ThrowIfUnavailable();

        using (var scope = brush.Create(_brushContext, bounds))
        {
            _surface.FillEllipse(bounds, scope.Native);
        }
    }

    /// <summary>
    /// Draws the outline of the ellipse inside <paramref name="bounds"/>
    /// </summary>
    /// <typeparam name="TBrush">The brush type</typeparam>
    /// <param name="bounds">The bounds of the ellipse</param>
    /// <param name="brush">The brush</param>
    /// <param name="thickness">The stroke thickness, in DIPs</param>
    public void DrawEllipse<TBrush>(RectF bounds, TBrush brush, float thickness = 1f) where TBrush : IDirectBrush
    {
        ThrowIfUnavailable();

        using (var scope = brush.Create(_brushContext, bounds))
        {
            _surface.DrawEllipse(bounds, scope.Native, thickness);
        }
    }

    /// <summary>
    /// Draws a line
    /// </summary>
    /// <typeparam name="TBrush">The brush type</typeparam>
    /// <param name="start">The start point</param>
    /// <param name="end">The end point</param>
    /// <param name="brush">The brush</param>
    /// <param name="thickness">The stroke thickness, in DIPs</param>
    public void DrawLine<TBrush>(PosF start, PosF end, TBrush brush, float thickness = 1f) where TBrush : IDirectBrush
    {
        ThrowIfUnavailable();

        var bounds = BoundsOf(start, end, thickness);

        using (var scope = brush.Create(_brushContext, bounds))
        {
            _surface.DrawLine(start, end, Math.Max(0.5f, thickness), scope.Native);
        }
    }

    /// <summary>
    /// Draws connected lines through <paramref name="points"/>
    /// </summary>
    /// <typeparam name="TBrush">The brush type</typeparam>
    /// <param name="points">The points, at least two</param>
    /// <param name="brush">The brush</param>
    /// <param name="thickness">The stroke thickness, in DIPs</param>
    public void DrawPolyline<TBrush>(ReadOnlySpan<PosF> points, TBrush brush, float thickness = 1f) where TBrush : IDirectBrush
    {
        ThrowIfUnavailable();

        if (points.Length < 2) return;

        float minX = points[0].X, minY = points[0].Y, maxX = minX, maxY = minY;

        var native = new PointF[points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            native[i] = new PointF
            {
                X = points[i].X,
                Y = points[i].Y
            };

            minX = Math.Min(minX, points[i].X);
            minY = Math.Min(minY, points[i].Y);
            maxX = Math.Max(maxX, points[i].X);
            maxY = Math.Max(maxY, points[i].Y);
        }

        using (var scope = brush.Create(_brushContext, BoundsOf(new PosF(minX, minY), new PosF(maxX, maxY), thickness)))
        {
            _surface.DrawPolyline(native, Math.Max(0.5f, thickness), scope.Native);
        }
    }

    /// <summary>
    /// Draws a check mark stretched to <paramref name="bounds"/>
    /// </summary>
    /// <remarks>
    /// Looks best in bounds with an aspect ratio of about 4:3
    /// </remarks>
    /// <typeparam name="TBrush">The brush type</typeparam>
    /// <param name="bounds">The bounds of the check mark</param>
    /// <param name="brush">The brush</param>
    /// <param name="thickness">The stroke thickness, or 0 to derive it from the size</param>
    public void DrawCheckmark<TBrush>(RectF bounds, TBrush brush, float thickness = 0f) where TBrush : IDirectBrush
    {
        ThrowIfUnavailable();

        bounds = SnapToPixels(bounds);

        var limit = Math.Max(1f, Math.Min(bounds.Height, bounds.Width * 0.75f) / 4.5f);
        var stroke = Math.Min(thickness > 0f ? thickness : Math.Max(1.5f, bounds.Height / 7f), limit);
        var half = stroke / 2f;

        var left = bounds.X + half;
        var top = bounds.Y + half;
        var width = Math.Max(1f, bounds.Width - stroke);
        var height = Math.Max(1f, bounds.Height - stroke);

        var start = Point(left, top + height * 0.5f);
        var tip = Point(left + width * 0.38f, top + height);
        var end = Point(left + width, top);

        using (var scope = brush.Create(_brushContext, bounds))
        {
            _surface.DrawPolyline([start, tip, end], stroke, scope.Native);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static PointF Point(float x, float y) => new PointF
        {
            X = x,
            Y = y
        };
    }

    /// <summary>
    /// Draws a chevron stretched to <paramref name="bounds"/>
    /// </summary>
    /// <typeparam name="TBrush">The brush type</typeparam>
    /// <param name="bounds">The bounds of the chevron</param>
    /// <param name="brush">The brush</param>
    /// <param name="direction">The direction the chevron points to</param>
    /// <param name="thickness">The stroke thickness, or 0 to derive it from the size</param>
    public void DrawChevron<TBrush>(RectF bounds, TBrush brush, Direction direction = Direction.Right, float thickness = 0f) where TBrush : IDirectBrush
    {
        ThrowIfUnavailable();

        var span = direction is Direction.Left or Direction.Right ? bounds.Height : bounds.Width;
        var stroke = thickness > 0f ? thickness : Math.Max(1f, span / 10f);
        var half = stroke / 2f;

        var left = bounds.X + half;
        var top = bounds.Y + half;
        var right = bounds.X + bounds.Width - half;
        var bottom = bounds.Y + bounds.Height - half;
        var centerX = (left + right) / 2f;
        var centerY = (top + bottom) / 2f;

        var (start, tip, end) = direction switch
        {
            Direction.Left => (Point(right, top), Point(left, centerY), Point(right, bottom)),
            Direction.Up => (Point(left, bottom), Point(centerX, top), Point(right, bottom)),
            Direction.Down => (Point(left, top), Point(centerX, bottom), Point(right, top)),
            _ => (Point(left, top), Point(right, centerY), Point(left, bottom))
        };

        using (var scope = brush.Create(_brushContext, bounds))
        {
            _surface.DrawPolyline([start, tip, end], stroke, scope.Native);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static PointF Point(float x, float y) => new PointF
        {
            X = x,
            Y = y
        };
    }

    /// <summary>
    /// Draws <paramref name="image"/> stretched to <paramref name="bounds"/>
    /// </summary>
    /// <remarks>
    /// The aspect ratio is not kept, use <see cref="DirectImage.Dimensions"/> to compute fitting bounds
    /// </remarks>
    /// <param name="image">The image</param>
    /// <param name="bounds">The bounds of the image</param>
    /// <param name="options">The options, or <see langword="null"/> for <see cref="ImageOptions.Default"/></param>
    public void DrawImage(DirectImage image, RectF bounds, ImageOptions? options = null)
    {
        ThrowIfUnavailable();
        _surface.DrawImage(image, bounds, options ?? ImageOptions.Default, _brushContext);
    }

    /// <summary>
    /// Writes <paramref name="text"/> into <see cref="ItemBounds"/>
    /// </summary>
    /// <typeparam name="TBrush">The brush type</typeparam>
    /// <param name="text">The text</param>
    /// <param name="textInfo">The text style</param>
    /// <param name="brush">The brush</param>
    public void DrawText<TBrush>(string text, TextInfo textInfo, TBrush brush) where TBrush : IDirectBrush => DrawText(ItemBounds, text, textInfo, brush);

    /// <summary>
    /// Writes <paramref name="text"/> into <paramref name="bounds"/>
    /// </summary>
    /// <typeparam name="TBrush">The brush type</typeparam>
    /// <param name="bounds">The bounds of the text</param>
    /// <param name="text">The text</param>
    /// <param name="textInfo">The text style</param>
    /// <param name="brush">The brush</param>
    /// <param name="underlineIndex">The index of the underlined character, or <see langword="null"/> for none</param>
    public void DrawText<TBrush>(RectF bounds, string text, TextInfo textInfo, TBrush brush, int? underlineIndex = null) where TBrush : IDirectBrush
    {
        ThrowIfUnavailable();
        _surface.DrawText(text, textInfo, bounds, brush, _brushContext, underlineIndex, IsRightToLeft);
    }

    private static RectF BoundsOf(PosF start, PosF end, float thickness)
    {
        var pad = thickness / 2f;

        var left = MathF.Floor(Math.Min(start.X, end.X) - pad);
        var top = MathF.Floor(Math.Min(start.Y, end.Y) - pad);
        var right = MathF.Ceiling(Math.Max(start.X, end.X) + pad);
        var bottom = MathF.Ceiling(Math.Max(start.Y, end.Y) + pad);

        return new RectF(left, top, Math.Max(1, right - left), Math.Max(1, bottom - top));
    }
}