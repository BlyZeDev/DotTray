namespace DotTray.Direct.Imaging;

using DotTray.Direct.Coloring;
using DotTray.Direct.Internal;
using DotTray.Direct.Primitives;

/// <summary>
/// The options a <see cref="DirectImage"/> is drawn with
/// </summary>
public sealed record ImageOptions
{
    /// <summary>
    /// Opaque with linear interpolation
    /// </summary>
    public static ImageOptions Default { get; } = new ImageOptions();

    /// <summary>
    /// The opacity, from 0 (invisible) to 1 (opaque)
    /// </summary>
    public float Opacity
    {
        get;
        init => field = Math.Clamp(value, 0f, 1f);
    } = 1f;

    /// <summary>
    /// The interpolation when the image is scaled
    /// </summary>
    public InterpolationMode InterpolationMode
    {
        get;
        init => field = Ensure.EnumIsValid(value);
    } = InterpolationMode.Linear;

    /// <summary>
    /// A brush that fills the shape of the image, or <see langword="null"/> to draw the image as it is
    /// </summary>
    /// <remarks>
    /// <see cref="InterpolationMode"/> is not applied while tinting
    /// </remarks>
    public IDirectBrush? Tint { get; init; }

    /// <summary>
    /// The part of the image to draw in image pixels, or <see langword="null"/> for the whole image
    /// </summary>
    /// <remarks>
    /// The part is stretched to the destination, so this crops the image
    /// </remarks>
    public Rect? SourceBounds { get; init; }
}