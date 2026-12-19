namespace DotTray.Direct.Typography;

/// <summary>
/// The vertical metrics of a font at a size, in DIPs
/// </summary>
/// <remarks>
/// Values the font doesn't provide are <see langword="null"/>, the <c>...OrEstimate</c> members estimate them.<br/>
/// <see cref="UnderlinePosition"/> and <see cref="StrikethroughPosition"/> are offsets from the baseline (positive is up), everything else is measured from the top of the line
/// </remarks>
public readonly record struct FontMetrics
{
    private const float CapHeightEstimateRatio = 0.7f;
    private const float XHeightEstimateRatio = 0.5f;
    private const float StrokeEstimateRatio = 0.07f;
    private const float UnderlineEstimateRatio = 0.1f;

    /// <summary>The font size (the em height)</summary>
    public float Size { get; }

    /// <summary>The height of a single line of text, including the line gap</summary>
    public float LineHeight { get; }

    /// <summary>The distance from the top of the line to the baseline</summary>
    public float Baseline { get; }

    /// <summary>The font's ascent above the baseline, or <see langword="null"/> if unavailable</summary>
    public float? Ascent { get; }

    /// <summary>The font's descent below the baseline, or <see langword="null"/> if unavailable</summary>
    public float? Descent { get; }

    /// <summary>The extra spacing the font recommends between lines, or <see langword="null"/> if unavailable</summary>
    public float? LineGap { get; }

    /// <summary>The height of capital letters above the baseline, or <see langword="null"/> if unavailable</summary>
    public float? CapHeight { get; }

    /// <summary>The height of lowercase letters without ascenders above the baseline, or <see langword="null"/> if unavailable</summary>
    public float? XHeight { get; }

    /// <summary>The font's natural stroke weight (its underline thickness), or <see langword="null"/> if unavailable</summary>
    public float? StrokeThickness { get; }

    /// <summary>The offset of the underline from the baseline, or <see langword="null"/> if unavailable</summary>
    public float? UnderlinePosition { get; }

    /// <summary>The offset of the strikethrough from the baseline, or <see langword="null"/> if unavailable</summary>
    public float? StrikethroughPosition { get; }

    /// <summary><see cref="Ascent"/>, or the distance above the baseline derived from the line if unavailable</summary>
    public float AscentOrEstimate => Ascent ?? Baseline;

    /// <summary><see cref="Descent"/>, or the distance below the baseline derived from the line if unavailable</summary>
    public float DescentOrEstimate => Descent ?? Math.Max(0f, LineHeight - Baseline - (LineGap ?? 0f));

    /// <summary><see cref="LineGap"/>, or zero if unavailable</summary>
    public float LineGapOrEstimate => LineGap ?? 0f;

    /// <summary><see cref="CapHeight"/>, or a typical proportion of <see cref="Size"/> if unavailable</summary>
    public float CapHeightOrEstimate => CapHeight ?? Size * CapHeightEstimateRatio;

    /// <summary><see cref="XHeight"/>, or a typical proportion of <see cref="Size"/> if unavailable</summary>
    public float XHeightOrEstimate => XHeight ?? Size * XHeightEstimateRatio;

    /// <summary><see cref="StrokeThickness"/>, or a typical proportion of <see cref="Size"/> if unavailable</summary>
    public float StrokeThicknessOrEstimate => StrokeThickness ?? Size * StrokeEstimateRatio;

    /// <summary><see cref="UnderlinePosition"/>, or a typical offset below the baseline if unavailable</summary>
    public float UnderlinePositionOrEstimate => UnderlinePosition ?? -Size * UnderlineEstimateRatio;

    /// <summary><see cref="StrikethroughPosition"/>, or half of <see cref="XHeightOrEstimate"/> if unavailable</summary>
    public float StrikethroughPositionOrEstimate => StrikethroughPosition ?? XHeightOrEstimate / 2f;

    /// <summary>The distance from the top of the line to the vertical center of capital letters</summary>
    public float CapCenter => Baseline - CapHeightOrEstimate / 2f;

    /// <summary>The distance from the top of the line to the vertical center of lowercase letters</summary>
    public float XCenter => Baseline - XHeightOrEstimate / 2f;

    internal FontMetrics(
        float size,
        float lineHeight,
        float baseline,
        float? ascent,
        float? descent,
        float? lineGap,
        float? capHeight,
        float? xHeight,
        float? strokeThickness,
        float? underlinePosition,
        float? strikethroughPosition)
    {
        Size = size;
        LineHeight = lineHeight;
        Baseline = baseline;
        Ascent = ascent;
        Descent = descent;
        LineGap = lineGap;
        CapHeight = capHeight;
        XHeight = xHeight;
        StrokeThickness = strokeThickness;
        UnderlinePosition = underlinePosition;
        StrikethroughPosition = strikethroughPosition;
    }

    /// <summary>
    /// The distance from the top of a box to the top of a line centered in it
    /// </summary>
    /// <param name="boundsHeight">The height of the box</param>
    /// <returns>The distance</returns>
    public float LineTop(float boundsHeight) => (boundsHeight - LineHeight) / 2f;

    /// <summary>
    /// The distance from the top of a box to the baseline of a line centered in it
    /// </summary>
    /// <param name="boundsHeight">The height of the box</param>
    /// <returns>The distance</returns>
    public float BaselineIn(float boundsHeight) => LineTop(boundsHeight) + Baseline;

    /// <summary>
    /// The distance from the top of a box to the center of the capital letters of a line centered in it
    /// </summary>
    /// <param name="boundsHeight">The height of the box</param>
    /// <returns>The distance</returns>
    public float CapCenterIn(float boundsHeight) => LineTop(boundsHeight) + CapCenter;

    /// <summary>
    /// The distance from the top of a box to the center of the lowercase letters of a line centered in it
    /// </summary>
    /// <param name="boundsHeight">The height of the box</param>
    /// <returns>The distance</returns>
    public float XCenterIn(float boundsHeight) => LineTop(boundsHeight) + XCenter;
}