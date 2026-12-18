namespace DotTray.Direct.Coloring;

using DotTray.Direct.Context;
using DotTray.Direct.Internal.Models;
using DotTray.Direct.Primitives;

/// <summary>
/// A radial gradient
/// </summary>
public sealed class RadialGradientBrush : GradientBrush
{
    /// <summary>
    /// The center, relative to the painted area (0 to 1)
    /// </summary>
    public PosF Center { get; }

    /// <summary>
    /// The radii, relative to the width and height of the painted area (0.5 is half of it)
    /// </summary>
    public PosF Radius { get; }

    /// <summary>
    /// The offset of the gradient origin from the center, relative to the painted area
    /// </summary>
    public PosF OriginOffset { get; }

    /// <summary>
    /// Creates a radial gradient
    /// </summary>
    /// <param name="stops">The stops, at least one</param>
    /// <param name="center">The center relative to the painted area, the middle by default</param>
    /// <param name="radius">The radii relative to the width and height of the painted area, half of them by default</param>
    /// <param name="originOffset">The offset of the gradient origin from the center</param>
    /// <param name="extendMode">How the gradient continues outside of its stops</param>
    /// <exception cref="ArgumentException"><paramref name="stops"/> is empty</exception>
    public RadialGradientBrush(IEnumerable<GradientStop> stops, PosF? center = null, PosF? radius = null, PosF? originOffset = null, GradientExtendMode extendMode = GradientExtendMode.Clamp) : base(stops, extendMode)
    {
        Center = center ?? new PosF(0.5f, 0.5f);
        Radius = radius ?? new PosF(0.5f, 0.5f);
        OriginOffset = originOffset ?? new PosF(0f, 0f);
    }

    private protected override DirectBrush CreateNativeBrush(DirectBrushContext context, RectF bounds)
    {
        var center = new PointF
        {
            X = bounds.X + Center.X * bounds.Width,
            Y = bounds.Y + Center.Y * bounds.Height
        };
        var offset = new PointF
        {
            X = OriginOffset.X * bounds.Width,
            Y = OriginOffset.Y * bounds.Height
        };

        return new DirectBrush(context._surface.CreateRadialGradientBrush(Stops.AsSpan(), center, offset, Radius.X * bounds.Width, Radius.Y * bounds.Height, ExtendMode));
    }

    /// <inheritdoc/>
    public override bool Equals(IDirectBrush? other) => other is RadialGradientBrush gradient
        && Center.Equals(gradient.Center)
        && Radius.Equals(gradient.Radius)
        && OriginOffset.Equals(gradient.OriginOffset)
        && GradientEquals(gradient);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Center, Radius, OriginOffset, GradientHashCode());
}