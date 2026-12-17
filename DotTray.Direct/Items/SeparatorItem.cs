namespace DotTray.Direct.Items;

using DotTray.Direct.Coloring;
using DotTray.Direct.Context;
using DotTray.Direct.Primitives;
using DotTray.Direct.Styling;

/// <summary>
/// A horizontal line between items
/// </summary>
public class SeparatorItem : MenuItemBase
{
    /// <summary>
    /// The brush of the line, or <see langword="null"/> to use <see cref="PopupStyle.SeparatorBrush"/>
    /// </summary>
    public IDirectBrush? Brush
    {
        get;
        set
        {
            if (EqualityComparer<IDirectBrush?>.Default.Equals(field, value)) return;

            field = value;
            Invalidate();
        }
    }

    /// <summary>
    /// The thickness in DIPs, at least 1, or <see langword="null"/> to use <see cref="PopupStyle.SeparatorThickness"/>
    /// </summary>
    public int? Thickness
    {
        get;
        set
        {
            if (value.HasValue) value = Math.Max(1, value.Value);
            if (field == value) return;

            field = value;
            Update();
        }
    }

    /// <summary>
    /// The space above and below the line in DIPs, or <see langword="null"/> to use <see cref="PopupStyle.SeparatorSpacing"/>
    /// </summary>
    public int? Spacing
    {
        get;
        set
        {
            if (value.HasValue) value = Math.Max(0, value.Value);
            if (field == value) return;

            field = value;
            Update();
        }
    }

    /// <summary>
    /// Whether the line has round ends, <see langword="true"/> by default
    /// </summary>
    public bool IsRounded
    {
        get;
        set
        {
            if (field == value) return;

            field = value;
            Invalidate();
        }
    } = true;

    /// <summary>
    /// Creates a separator
    /// </summary>
    public SeparatorItem() { }

    /// <inheritdoc/>
    internal protected override Dim Measure(MeasuringContext context)
        => new Dim(0, (Thickness ?? context.Style.SeparatorThickness) + (Spacing ?? context.Style.SeparatorSpacing) * 2);

    /// <inheritdoc/>
    internal protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;
        var brush = Brush ?? context.Style.SeparatorBrush;

        var topPx = context.ToPixels(bounds.Top);
        var heightPx = Math.Max(1, context.ToPixels(bounds.Bottom) - topPx);
        var linePx = Math.Clamp(context.ToPixels(Thickness ?? context.Style.SeparatorThickness), 1, heightPx);
        var lineTopPx = topPx + (heightPx - linePx) / 2;

        var line = new RectF(bounds.X, lineTopPx / context.Scale, Math.Max(0, bounds.Width), linePx / context.Scale);

        if (IsRounded) context.FillRoundedRect(line, linePx / context.Scale / 2f, brush);
        else context.FillRect(line, brush);
    }
}
