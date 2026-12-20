namespace DotTray.Direct.Context;

using DotTray.Direct.Internal.Popup;
using DotTray.Direct.Internal.Rendering;
using DotTray.Direct.Primitives;
using DotTray.Direct.Styling;
using DotTray.Direct.Typography;
using System.ComponentModel;

/// <summary>
/// The base of the contexts items are measured and drawn with
/// </summary>
/// <remarks>
/// A context can only be used on the popup thread during the call it was passed to, using it later throws an <see cref="InvalidOperationException"/>.<br/>
/// All sizes and positions are in DIPs, one DIP is one pixel at 100% display scaling
/// </remarks>
public abstract class ContextBase
{
    private readonly int _threadId;
    private readonly SharedValues _shared;
    private protected readonly DirectSurface _surface;
    private bool ended;

    internal bool IsAvailable => !ended && Environment.CurrentManagedThreadId == _threadId;

    /// <summary>
    /// The native <c>ID2D1DeviceContext*</c> of the window
    /// </summary>
    /// <remarks>
    /// Borrowed: don't release it and don't use it after the call
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public nint NativeContext
    {
        get
        {
            ThrowIfUnavailable();
            return _surface.GetContextPointer();
        }
    }

    /// <summary>
    /// The display scale of the monitor of the menu, 1 is 96 DPI
    /// </summary>
    /// <remarks>
    /// Everything is measured and drawn in DIPs, so this is rarely needed
    /// </remarks>
    public float Scale
    {
        get
        {
            ThrowIfUnavailable();
            return _surface.Scale;
        }
    }

    /// <summary>
    /// The style of the menu
    /// </summary>
    public PopupStyle Style
    {
        get
        {
            ThrowIfUnavailable();
            return field;
        }
    }

    /// <summary>
    /// The direction the content of the menu flows in
    /// </summary>
    /// <remarks>
    /// Use <see cref="DrawingContext.Mirror(RectF)"/> to support both directions
    /// </remarks>
    public FlowDirection FlowDirection
    {
        get
        {
            ThrowIfUnavailable();
            return field;
        }
    }

    /// <summary>
    /// Whether <see cref="FlowDirection"/> is <see cref="FlowDirection.RightToLeft"/>
    /// </summary>
    public bool IsRightToLeft => FlowDirection is FlowDirection.RightToLeft;

    internal ContextBase(DirectSurface surface, PopupStyle style, SharedValues shared)
    {
        _threadId = Environment.CurrentManagedThreadId;
        _shared = shared;
        _surface = surface;

        Style = style;
        FlowDirection = style.FlowDirection;
    }

    /// <summary>
    /// Snaps <paramref name="dips"/> to the nearest physical pixel edge
    /// </summary>
    /// <param name="dips">The value to snap</param>
    /// <returns>The snapped value, in DIPs</returns>
    public float SnapToPixel(float dips) => PixelGrid.Snap(dips, Scale);

    /// <summary>
    /// Snaps the edges of <paramref name="bounds"/> to physical pixels
    /// </summary>
    /// <param name="bounds">The bounds to snap</param>
    /// <returns>The snapped bounds, in DIPs</returns>
    public RectF SnapToPixels(RectF bounds)
    {
        ThrowIfUnavailable();
        return _surface.SnapToPixels(bounds);
    }

    /// <summary>
    /// Converts <paramref name="dips"/> to physical pixels
    /// </summary>
    /// <param name="dips">The value to convert</param>
    /// <returns>The value in pixels</returns>
    public int ToPixels(float dips) => PixelGrid.ToPixel(dips, Scale);

    /// <summary>
    /// Gets the metrics of the font of <paramref name="textInfo"/>
    /// </summary>
    /// <param name="textInfo">The text style</param>
    /// <returns>The font metrics</returns>
    public FontMetrics GetFontMetrics(TextInfo textInfo)
    {
        ThrowIfUnavailable();
        return _surface.GetFontMetrics(textInfo);
    }

    /// <summary>
    /// Measures the size of <paramref name="text"/>
    /// </summary>
    /// <param name="text">The text to measure</param>
    /// <param name="textInfo">The text style</param>
    /// <returns>The size, in DIPs</returns>
    public DimF MeasureText(string text, TextInfo textInfo)
    {
        ThrowIfUnavailable();
        return _surface.MeasureText(text, textInfo);
    }

    /// <summary>
    /// Gets the value of <paramref name="measure"/> for the menu, computed once per layout
    /// </summary>
    /// <remarks>
    /// Returns the same value while measuring and drawing, until the menu is laid out again
    /// </remarks>
    /// <typeparam name="T">The type of the value</typeparam>
    /// <param name="measure">The shared measure</param>
    /// <returns>The value</returns>
    /// <exception cref="InvalidOperationException">The measure depends on itself</exception>
    public T GetShared<T>(SharedMeasure<T> measure)
    {
        ThrowIfUnavailable();
        return _shared.Get(measure, this);
    }

    internal void End() => ended = true;

    internal void ThrowIfUnavailable()
    {
        if (!IsAvailable) throw new InvalidOperationException("A context can only be used on the popup thread, during the call it was passed to");
    }
}