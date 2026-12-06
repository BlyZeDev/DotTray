namespace DotTray.Direct.Animation;

/// <summary>
/// Represents an animation of a popup window
/// </summary>
/// <remarks>
/// An animation does not run code per frame. <see cref="Apply(PopupAnimationContext)"/> describes the animated values once and the system compositor plays them,
/// so the animation stays smooth while the popup thread is busy.<br/>
/// No animation plays while the animation effects of Windows are turned off
/// </remarks>
public interface IAnimation
{
    /// <summary>
    /// Describes the animation by animating the tracks of <paramref name="context"/>
    /// </summary>
    /// <remarks>
    /// This is called every time a window opens or closes, on the popup thread. Check <see cref="PopupAnimationContext.Phase"/> to know which one it is
    /// </remarks>
    /// <param name="context">The window to animate</param>
    void Apply(PopupAnimationContext context);
}