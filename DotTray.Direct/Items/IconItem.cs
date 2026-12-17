namespace DotTray.Direct.Items;

using DotTray.Direct.Context;
using DotTray.Direct.Imaging;
using DotTray.Direct.Primitives;

/// <summary>
/// A menu item with an icon in front of its text
/// </summary>
/// <remarks>
/// The icon is drawn in the leading column, so the texts of all items line up
/// </remarks>
public class IconItem : MenuItem
{
    private const float DisabledOpacity = 0.4f;

    /// <summary>
    /// The icon, or <see langword="null"/> to only reserve its space
    /// </summary>
    /// <remarks>
    /// The image is fitted into the icon box, keeping its aspect ratio
    /// </remarks>
    public DirectImage? Icon
    {
        get;
        set
        {
            if (ReferenceEquals(field, value)) return;

            field = value;
            Invalidate();
        }
    }

    /// <summary>
    /// The size of the square icon box in DIPs, or <see langword="null"/> to use <see cref="Styling.PopupStyle.IconSize"/>
    /// </summary>
    /// <remarks>
    /// A size of 0 or less is <see langword="null"/>
    /// </remarks>
    public int? IconSize
    {
        get;
        set
        {
            if (value is <= 0) value = null;
            if (field == value) return;

            field = value;
            Update();
        }
    }

    /// <summary>
    /// The options the icon is drawn with, the opacity is reduced while the item is disabled
    /// </summary>
    /// <exception cref="ArgumentNullException"></exception>
    public ImageOptions IconOptions
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (Equals(field, value)) return;

            field = value;
            Invalidate();
        }
    } = ImageOptions.Default;

    /// <summary>
    /// Creates an item without an icon
    /// </summary>
    public IconItem() { }

    /// <summary>
    /// Draws <paramref name="icon"/> fitted into <paramref name="box"/>
    /// </summary>
    /// <remarks>
    /// The box is square and centered in the leading column. Not called without an <see cref="Icon"/>
    /// </remarks>
    /// <param name="context">The drawing context</param>
    /// <param name="icon">The icon</param>
    /// <param name="box">The icon box</param>
    protected virtual void DrawIcon(DrawingContext context, DirectImage icon, RectF box)
    {
        var dimensions = icon.Dimensions;
        if (dimensions.Width <= 0 || dimensions.Height <= 0) return;

        var ratio = MathF.Min(box.Width / dimensions.Width, box.Height / dimensions.Height);
        var width = dimensions.Width * ratio;
        var height = dimensions.Height * ratio;

        var options = IconOptions;
        if (IsDisabled) options = options with { Opacity = options.Opacity * DisabledOpacity };

        context.DrawImage(icon, new RectF(box.X + (box.Width - width) / 2f, box.Y + (box.Height - height) / 2f, width, height), options);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The leading column is as wide as the icon box
    /// </remarks>
    internal protected override ItemColumns MeasureColumns(MeasuringContext context) => base.MeasureColumns(context) with { Leading = IconSize ?? context.Style.IconSize };

    /// <inheritdoc/>
    protected override void DrawLeadingColumn(DrawingContext context, Rect bounds)
    {
        if (Icon is null || bounds.Width <= 0) return;

        var size = Math.Min(Math.Min(IconSize ?? context.Style.IconSize, bounds.Width), bounds.Height);
        DrawIcon(context, Icon, new RectF(bounds.X + (bounds.Width - size) / 2f, bounds.Y + (bounds.Height - size) / 2f, size, size));
    }
}
