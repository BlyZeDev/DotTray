namespace DotTray.Direct.Animation;

using DotTray.Direct.Internal.Rendering;

/// <summary>
/// An animatable value of a popup window, see <see cref="PopupAnimationContext"/>
/// </summary>
/// <remarks>
/// A track holds one animation, animating it again replaces the previous one
/// </remarks>
public sealed class AnimationTrack
{
    internal Keyframe? Keyframe { get; private set; }

    internal TimeSpan End => Keyframe.HasValue ? Keyframe.Value.Delay + Keyframe.Value.Duration : TimeSpan.Zero;

    internal AnimationTrack() { }

    /// <summary>
    /// Animates the value from <paramref name="from"/> to <paramref name="to"/>
    /// </summary>
    /// <remarks>
    /// The value stays at <paramref name="from"/> during <paramref name="delay"/> and at <paramref name="to"/> after the animation
    /// </remarks>
    /// <param name="from">The start value</param>
    /// <param name="to">The end value</param>
    /// <param name="duration">The duration</param>
    /// <param name="easing">The easing, or <see langword="null"/> for <see cref="Easing.Linear"/></param>
    /// <param name="delay">The time before the animation starts</param>
    public void Animate(float from, float to, TimeSpan duration, Easing? easing = null, TimeSpan delay = default)
    {
        if (!float.IsFinite(from)) throw new ArgumentOutOfRangeException(nameof(from), from, "The value has to be finite");
        if (!float.IsFinite(to)) throw new ArgumentOutOfRangeException(nameof(to), to, "The value has to be finite");
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);

        Keyframe = new Keyframe(from, to, duration, delay, easing ?? Easing.Linear);
    }

    /// <summary>
    /// Sets the value without animating it
    /// </summary>
    /// <param name="value">The value</param>
    public void Set(float value) => Animate(value, value, TimeSpan.Zero);

    /// <summary>
    /// Removes the animation, the value stays at its default
    /// </summary>
    public void Clear() => Keyframe = null;
}