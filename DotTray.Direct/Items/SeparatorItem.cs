namespace DotTray.Direct.Items;

using DotTray.Direct.Coloring;
using DotTray.Direct.Context;
using DotTray.Direct.Primitives;

/// <summary>
/// Represents a purely visual popup menu item that draws a horizontal separator line
/// </summary>
public class SeparatorItem : MenuItemBase
{
    /// <summary>
    /// The background color, or <see langword="null"/> to inherit from <see cref="DirectDefaultStyles.ItemBackgroundDisabled"/>
    /// </summary>
    public virtual IDirectBrush? Background
    {
        get;
        set
        {
            if (EqualityComparer<IDirectBrush?>.Default.Equals(field, value)) return;

            field = value;
            Update();
        }
    } = null;

    /// <summary>
    /// The color of the separator line, or <see langword="null"/> to inherit from <see cref="DirectDefaultStyles.ItemForegroundDisabled"/>
    /// </summary>
    public virtual IDirectBrush? Foreground
    {
        get;
        set
        {
            if (EqualityComparer<IDirectBrush?>.Default.Equals(field, value)) return;

            field = value;
            Update();
        }
    } = null;

    /// <summary>
    /// The thickness of the separator line, in DIPs
    /// </summary>
    public virtual int Thickness
    {
        get;
        set
        {
            value = Math.Max(1, value);
            if (field == value) return;

            field = value;
            Update();
        }
    } = 1;

    /// <summary>
    /// The empty space above and below the separator line, in DIPs
    /// </summary>
    public virtual int VerticalPadding
    {
        get;
        set
        {
            value = Math.Max(0, value);
            if (field == value) return;

            field = value;
            Update();
        }
    } = 0;

    /// <summary>
    /// The empty space left and right of the separator line, in DIPs
    /// </summary>
    public virtual int HorizontalPadding
    {
        get;
        set
        {
            value = Math.Max(0, value);
            if (field == value) return;

            field = value;
            Update();
        }
    } = 0;

    /// <summary>
    /// <see langword="true"/> to draw the separator line with rounded ends, otherwise <see langword="false"/>
    /// </summary>
    public virtual bool IsRounded
    {
        get;
        set
        {
            if (field.Equals(value)) return;

            field = value;
            Update();
        }
    } = true;

    /// <summary>
    /// Default configuration for <see cref="SeparatorItem"/>
    /// </summary>
    public SeparatorItem() { }

    /// <inheritdoc/>
    internal protected override Dim Measure(MeasuringContext context) => new Dim(0, Thickness + VerticalPadding * 2);

    /// <inheritdoc/>
    internal protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;

        context.FillRect(bounds, Background ?? DirectDefaultStyles.ItemBackgroundDisabled);

        var topPx = context.ToPixels(bounds.Top);
        var heightPx = Math.Max(1, context.ToPixels(bounds.Bottom) - topPx);
        var linePx = Math.Clamp(context.ToPixels(Thickness), 1, heightPx);
        var lineTopPx = topPx + (heightPx - linePx) / 2;

        var line = new RectF(bounds.X + HorizontalPadding, lineTopPx / context.Scale, Math.Max(0, bounds.Width - HorizontalPadding * 2), linePx / context.Scale);

        if (IsRounded) context.FillRoundedRect(line, linePx / context.Scale / 2f, Foreground ?? DirectDefaultStyles.ItemForegroundDisabled);
        else context.FillRect(line, Foreground ?? DirectDefaultStyles.ItemForegroundDisabled);
    }
}