namespace DotTray.Direct.Animation;

/// <summary>
/// No animation, eg. to turn off an inherited one
/// </summary>
public sealed class NoAnimation : IAnimation
{
    /// <summary>
    /// The shared instance
    /// </summary>
    public static readonly NoAnimation Instance = new NoAnimation();

    private NoAnimation() { }

    /// <inheritdoc/>
    public void Apply(PopupAnimationContext context) { }
}