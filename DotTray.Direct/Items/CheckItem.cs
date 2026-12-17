namespace DotTray.Direct.Items;

using DotTray.Direct.Context;
using DotTray.Direct.Interaction;
using DotTray.Direct.Primitives;

/// <summary>
/// A menu item with a check mark
/// </summary>
/// <remarks>
/// The check mark is drawn in the leading column, so the texts of all items line up
/// </remarks>
public class CheckItem : MenuItem
{
    private const float WidthRatio = 4f / 3f;
    private const float StrokeScale = 1.75f;

    /// <summary>
    /// Whether the item is checked
    /// </summary>
    public virtual bool IsChecked
    {
        get;
        set
        {
            if (field == value) return;

            field = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Creates an unchecked item
    /// </summary>
    public CheckItem() { }

    /// <summary>
    /// Whether <paramref name="interaction"/> toggles <see cref="IsChecked"/>, which is every activation by default
    /// </summary>
    /// <remarks>
    /// Override to change which interactions toggle the item, or return <see langword="false"/> to set <see cref="IsChecked"/> yourself
    /// </remarks>
    /// <param name="interaction">The interaction</param>
    /// <returns>Whether <see cref="IsChecked"/> is toggled</returns>
    protected virtual bool ShouldToggle(ItemInteraction interaction) => interaction.IsActivation();

    /// <summary>
    /// Draws the indicator of a checked item, a check mark by default
    /// </summary>
    /// <remarks>
    /// The box is as tall as the capital letters and centered in the leading column
    /// </remarks>
    /// <param name="context">The drawing context</param>
    /// <param name="box">The bounds of the indicator</param>
    protected virtual void DrawCheckedIndicator(DrawingContext context, RectF box)
        => context.DrawCheckmark(box, GetCurrentForeground(context.Style), context.GetFontMetrics(GetTextInfo(context.Style)).StrokeThicknessOrEstimate * StrokeScale);

    /// <summary>
    /// Draws the indicator of an unchecked item, nothing by default
    /// </summary>
    /// <param name="context">The drawing context</param>
    /// <param name="box">The bounds of the indicator</param>
    protected virtual void DrawUncheckedIndicator(DrawingContext context, RectF box) { }

    /// <inheritdoc/>
    /// <remarks>
    /// The leading column is <see cref="Styling.PopupStyle.IconSize"/> wide
    /// </remarks>
    internal protected override ItemColumns MeasureColumns(MeasuringContext context) => base.MeasureColumns(context) with { Leading = context.Style.IconSize };

    /// <inheritdoc/>
    protected override void DrawLeadingColumn(DrawingContext context, Rect bounds)
    {
        if (bounds.Width <= 0) return;

        var metrics = context.GetFontMetrics(GetTextInfo(context.Style));

        var height = MathF.Min(metrics.CapHeightOrEstimate, bounds.Height);
        var width = MathF.Min(height * WidthRatio, bounds.Width);
        var center = bounds.Top + metrics.CapCenterIn(bounds.Height);

        var box = new RectF(bounds.X + (bounds.Width - width) / 2f, center - height / 2f, width, height);

        if (IsChecked) DrawCheckedIndicator(context, box);
        else DrawUncheckedIndicator(context, box);
    }

    /// <inheritdoc/>
    protected override void OnInteraction(ItemInteraction interaction)
    {
        if (ShouldToggle(interaction)) IsChecked = !IsChecked;

        base.OnInteraction(interaction);
    }
}
