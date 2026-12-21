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
    /// All properties set to their default values
    /// </summary>
    public static readonly ImageOptions Default = new ImageOptions();

    /// <summary>
    /// The opacity, from 0 (invisible) to 1 (opaque)
    /// </summary>
    public float Opacity
    {
        get;
        init => field = Math.Clamp(value, 0f, 1f);
    } = 1f;

    /// <summary>
    /// The interpolation when the image is scaled, <see cref="InterpolationMode.HighQualityCubic"/> by default
    /// </summary>
    public InterpolationMode InterpolationMode
    {
        get;
        init => field = Ensure.EnumIsValid(value);
    } = InterpolationMode.HighQualityCubic;

    /// <summary>
    /// A brush drawn over the image within its shape, or <see langword="null"/> for none
    /// </summary>
    public IDirectBrush? Tint { get; init; }

    /// <summary>
    /// The part of the image to draw in image pixels, or <see langword="null"/> for the whole image
    /// </summary>
    /// <remarks>
    /// The part is stretched to the destination, so this crops the image
    /// </remarks>
    public Rect? SourceBounds { get; init; }
}