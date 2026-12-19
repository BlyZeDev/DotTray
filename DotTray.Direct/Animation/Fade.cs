namespace DotTray.Direct.Animation;

/// <summary>
/// Fades the window in when it opens and out when it closes
/// </summary>
public sealed class Fade : IAnimation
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

    /// <inheritdoc/>
    public void Apply(PopupAnimationContext context)
    {
        if (context.Phase is PopupAnimationPhase.Open) context.Opacity.Animate(0f, 1f, Duration, Easing);
        else context.Opacity.Animate(1f, 0f, Duration, Easing);
    }
}