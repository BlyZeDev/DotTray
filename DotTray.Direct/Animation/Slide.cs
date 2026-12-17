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
    public required TimeSpan Duration
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, TimeSpan.Zero);
            field = value;
        }
    }

    /// <summary>
    /// The easing
    /// </summary>
    public required Easing Easing { get; init; }

    /// <summary>
    /// The distance in DIPs, or <see langword="null"/> for the size of the menu in the direction it slides
    /// </summary>
    public float? Distance
    {
        get;
        init
        {
            if (value.HasValue && (!float.IsFinite(value.Value) || value.Value < 0f)) throw new ArgumentOutOfRangeException(nameof(value), value, "The distance has to be finite and not negative");
            field = value;
        }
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