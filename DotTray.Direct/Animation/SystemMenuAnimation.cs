namespace DotTray.Direct.Animation;

using DotTray.Direct.Internal;

/// <summary>
/// Animates like native menus: when the window opens it fades in or slides out, depending on the menu animation setting of Windows. Closing is not animated
/// </summary>
/// <remarks>
/// The setting is read every time a window opens
/// </remarks>
public sealed class SystemMenuAnimation : IAnimation
{
    private static readonly Fade FadeIn = new Fade
    {
        Duration = TimeSpan.FromMilliseconds(150),
        Easing = Easing.Linear
    };

    private static readonly Slide SlideOut = new Slide
    {
        Duration = TimeSpan.FromMilliseconds(200),
        Easing = Easing.EaseOut
    };

    /// <summary>
    /// The shared instance of this animation type
    /// </summary>
    public static readonly SystemMenuAnimation Instance = new SystemMenuAnimation();

    private SystemMenuAnimation() { }

    /// <inheritdoc/>
    public void Apply(PopupAnimationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Phase is not PopupAnimationPhase.Open || !IsEnabled(PInvoke.SPI_GETMENUANIMATION)) return;

        if (IsEnabled(PInvoke.SPI_GETMENUFADE)) FadeIn.Apply(context);
        else SlideOut.Apply(context);
    }

    private static bool IsEnabled(uint action) => PInvoke.SystemParametersInfo(action, 0, out var value, 0) && value != 0;
}