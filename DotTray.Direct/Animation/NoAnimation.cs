namespace DotTray.Direct.Animation;

/// <summary>
/// An animation that does nothing, to turn off an animation that would otherwise be inherited
/// </summary>
public sealed class NoAnimation : IAnimation
{
    /// <summary>
    /// The shared instance of this animation type
    /// </summary>
    public static readonly NoAnimation Instance = new NoAnimation();

    private NoAnimation() { }

    /// <inheritdoc/>
    public void Apply(PopupAnimationContext context) { }
}