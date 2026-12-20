namespace DotTray.Direct.Animation;

using DotTray.Direct.Primitives;

/// <summary>
/// Slides the window out of its anchor when it opens and back when it closes, see <see cref="PopupAnimationContext.Direction"/>
/// </summary>
public sealed class Slide : IAnimation
{
    /// <summary>
    /// The duration
    /// </summary>
    /// <remarks>
    /// Negative duration gets clamped to <see cref="TimeSpan.Zero"/>
    /// </remarks>
    public required TimeSpan Duration
    {
        get;
        init => field = value < TimeSpan.Zero ? TimeSpan.Zero : value;
    }

    /// <summary>
    /// The easing, <see cref="Easing.Linear"/> by default
    /// </summary>
    public Easing Easing { get; init; } = Easing.Linear;

    /// <summary>
    /// The distance in DIPs, or <see langword="null"/> for the size of the menu in the direction it slides, <see langword="null"/> by default
    /// </summary>
    /// <remarks>
    /// Negative distance is <c>0</c>, <see cref="float.NaN"/> and <see cref="float.PositiveInfinity"/> / <see cref="float.NegativeInfinity"/> are <see langword="null"/>
    /// </remarks>
    public float? Distance
    {
        get;
        init => field = value.HasValue && float.IsFinite(value.Value) ? MathF.Max(value.Value, 0f) : null;
    } = null;

    /// <summary>
    /// Whether the part of the window behind the edge facing the anchor is hidden, like in native menus, <see langword="true"/> by default
    /// </summary>
    public bool Reveal { get; init; } = true;

    /// <inheritdoc/>
    public void Apply(PopupAnimationContext context)
    {
        var horizontal = context.Direction is Direction.Left or Direction.Right;
        var distance = Distance ?? (horizontal ? context.Size.Width : context.Size.Height);

        var start = context.Direction is Direction.Right or Direction.Down ? -distance : distance;
        var track = horizontal ? context.OffsetX : context.OffsetY;

        if (context.Phase == PopupAnimationPhase.Open) track.Animate(start, 0f, Duration, Easing);
        else track.Animate(0f, start, Duration, Easing);

        if (!Reveal) return;

        switch (context.Direction)
        {
            case Direction.Down: context.ClipTop.Set(0f); break;
            case Direction.Up: context.ClipBottom.Set(context.Size.Height); break;
            case Direction.Right: context.ClipLeft.Set(0f); break;
            case Direction.Left: context.ClipRight.Set(context.Size.Width); break;
        }
    }
}