namespace DotTray.Direct;

using DotTray.Direct.Coloring;
using DotTray.Direct.Primitives;

/// <summary>
/// Describes the shadow of a popup window
/// </summary>
/// <remarks>
/// The shadow follows the <see cref="PopupMenu.CornerStyle"/> and is drawn outside of the menu, it never takes part in hit testing.
/// Clicking on it counts as clicking outside of the menu
/// </remarks>
public sealed record PopupShadow
{
    internal bool IsVisible => Color.A > 0;

    /// <summary>
    /// No shadow, to turn off a shadow that would otherwise be inherited
    /// </summary>
    public static readonly PopupShadow None = new PopupShadow(Rgba.Transparent, 0f, PosF.Empty);

    /// <summary>
    /// The color of the shadow, a fully transparent color shows no shadow
    /// </summary>
    public Rgba Color { get; }

    /// <summary>
    /// How far the shadow fades out in DIPs, <c>0</c> for a hard edge
    /// </summary>
    public float BlurRadius { get; }

    /// <summary>
    /// How far the shadow is moved from the menu in DIPs
    /// </summary>
    public PosF Offset { get; }

    /// <summary>
    /// Initializes a new instance of <see cref="PopupShadow"/>
    /// </summary>
    /// <param name="color">The color of the shadow, a fully transparent color shows no shadow</param>
    /// <param name="blurRadius">How far the shadow fades out in DIPs, <c>0</c> for a hard edge</param>
    /// <param name="offset">How far the shadow is moved from the menu in DIPs</param>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public PopupShadow(Rgba color, float blurRadius, PosF offset)
    {
        Color = color;
        BlurRadius = float.IsFinite(blurRadius) && blurRadius >= 0f ? blurRadius : throw new ArgumentOutOfRangeException(nameof(blurRadius), blurRadius, "The blur radius has to be finite and not negative");
        Offset = float.IsFinite(offset.X) && float.IsFinite(offset.Y) ? offset : throw new ArgumentOutOfRangeException(nameof(offset), offset, "The offset has to be finite");
    }
}