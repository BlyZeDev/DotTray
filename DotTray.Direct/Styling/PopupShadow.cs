namespace DotTray.Direct;

using DotTray.Direct.Coloring;
using DotTray.Direct.Primitives;

/// <summary>
/// The shadow of a popup window
/// </summary>
/// <remarks>
/// Drawn outside of the menu with its <see cref="P:DotTray.Direct.Styling.PopupStyle.CornerStyle"/>. A click on the shadow counts as a click outside of the menu
/// </remarks>
public sealed record PopupShadow
{
    internal bool IsVisible => Color.A > 0;

    /// <summary>
    /// No shadow, eg. to turn off an inherited one
    /// </summary>
    public static readonly PopupShadow None = new PopupShadow(Rgba.Transparent, 0f, PosF.Empty);

    /// <summary>
    /// The color, transparent shows no shadow
    /// </summary>
    public Rgba Color { get; }

    /// <summary>
    /// How far the shadow fades out in DIPs, 0 for a hard edge
    /// </summary>
    public float BlurRadius { get; }

    /// <summary>
    /// The offset from the menu in DIPs
    /// </summary>
    public PosF Offset { get; }

    /// <summary>
    /// Creates a shadow
    /// </summary>
    /// <param name="color">The color, transparent shows no shadow</param>
    /// <param name="blurRadius">How far the shadow fades out in DIPs, 0 for a hard edge</param>
    /// <param name="offset">The offset from the menu in DIPs</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="blurRadius"/> is negative or not finite, or <paramref name="offset"/> is not finite</exception>
    public PopupShadow(Rgba color, float blurRadius, PosF offset)
    {
        Color = color;
        BlurRadius = float.IsFinite(blurRadius) && blurRadius >= 0f ? blurRadius : throw new ArgumentOutOfRangeException(nameof(blurRadius), blurRadius, "The blur radius has to be finite and not negative");
        Offset = float.IsFinite(offset.X) && float.IsFinite(offset.Y) ? offset : throw new ArgumentOutOfRangeException(nameof(offset), offset, "The offset has to be finite");
    }
}