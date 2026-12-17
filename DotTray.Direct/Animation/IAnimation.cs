namespace DotTray.Direct.Animation;

/// <summary>
/// An animation of a popup window
/// </summary>
/// <remarks>
/// An animation doesn't run code per frame: <see cref="Apply(PopupAnimationContext)"/> describes the values once and the compositor plays them, so it stays smooth while the popup thread is busy.<br/>
/// Nothing is animated while Windows has its animation effects turned off
/// </remarks>
public interface IAnimation
{
    /// <summary>
    /// Describes the animation with the tracks of <paramref name="context"/>
    /// </summary>
    /// <remarks>
    /// Called on the popup thread whenever a window opens or closes, see <see cref="PopupAnimationContext.Phase"/>
    /// </remarks>
    /// <param name="context">The window to animate</param>
    void Apply(PopupAnimationContext context);
}