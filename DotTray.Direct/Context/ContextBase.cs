namespace DotTray.Direct.Context;

using DotTray.Direct.Internal.Rendering;
using DotTray.Direct.Primitives;
using DotTray.Direct.Styling;
using DotTray.Direct.Typography;
using System.ComponentModel;

/// <summary>
/// The base of the contexts items are measured and drawn with
/// </summary>
/// <remarks>
/// All sizes and positions are in DIPs, one DIP is one pixel at 100% display scaling
/// </remarks>
public abstract class ContextBase
{
    private protected readonly DirectSurface _surface;

    /// <summary>
    /// The native <c>ID2D1DeviceContext*</c> of the window
    /// </summary>
    /// <remarks>
    /// Borrowed: don't release it and don't use it after the call
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public nint NativeContext => _surface.GetContextPointer();

    /// <summary>
    /// The display scale of the monitor of the menu, 1 is 96 DPI
    /// </summary>
    /// <remarks>
    /// Everything is measured and drawn in DIPs, so this is rarely needed
    /// </remarks>
    public float Scale => _surface.Scale;

    /// <summary>
    /// The style of the menu
    /// </summary>
    public PopupStyle Style { get; }

    /// <summary>
    /// The direction the content of the menu flows in
    /// </summary>
    /// <remarks>
    /// Use <see cref="DrawingContext.Mirror(RectF)"/> to support both directions
    /// </remarks>
    public FlowDirection FlowDirection { get; }

    /// <summary>
    /// Whether <see cref="FlowDirection"/> is <see cref="FlowDirection.RightToLeft"/>
    /// </summary>
    public bool IsRightToLeft => FlowDirection == FlowDirection.RightToLeft;

    /// <summary>
    /// The width of the column at the start of the items, for icons and check marks, or 0 if no item needs it
    /// </summary>
    /// <remarks>
    /// The largest <see cref="ItemColumns.Leading"/> of all items, so their texts line up. It is 0 during <see cref="Items.MenuItemBase.MeasureColumns(MeasuringContext)"/>
    /// </remarks>
    public int LeadingColumnWidth { get; internal set; }

    /// <summary>
    /// The width of the column at the end of the items, for submenu arrows and shortcuts, or 0 if no item needs it
    /// </summary>
    /// <remarks>
    /// The largest <see cref="ItemColumns.Trailing"/> of all items. It is 0 during <see cref="Items.MenuItemBase.MeasureColumns(MeasuringContext)"/>
    /// </remarks>
    public int TrailingColumnWidth { get; internal set; }

    internal ContextBase(DirectSurface surface, PopupStyle style)
    {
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
    public RectF SnapToPixels(RectF bounds) => _surface.SnapToPixels(bounds);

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
    public FontMetrics GetFontMetrics(TextInfo textInfo) => _surface.GetFontMetrics(textInfo);

    /// <summary>
    /// Measures the size of <paramref name="text"/>
    /// </summary>
    /// <param name="text">The text to measure</param>
    /// <param name="textInfo">The text style</param>
    /// <returns>The size, in DIPs</returns>
    public DimF MeasureText(string text, TextInfo textInfo) => _surface.MeasureText(text, textInfo);
}