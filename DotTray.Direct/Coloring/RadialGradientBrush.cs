namespace DotTray.Direct.Coloring;

using DotTray.Direct.Context;
using DotTray.Direct.Internal.Models;
using DotTray.Direct.Primitives;

/// <summary>
/// A radial gradient
/// </summary>
public sealed class RadialGradientBrush : IDirectBrush
{
    private readonly GradientStop[] _stops;

    /// <summary>
    /// The stops, sorted by <see cref="GradientStop.Offset"/>
    /// </summary>
    public IReadOnlyList<GradientStop> Stops => _stops;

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
    /// How the gradient continues outside of its stops
    /// </summary>
    public GradientExtendMode ExtendMode { get; }

    /// <summary>
    /// Creates a radial gradient
    /// </summary>
    /// <param name="stops">The stops, at least one</param>
    /// <param name="center">The center relative to the painted area, the middle by default</param>
    /// <param name="radius">The radii relative to the width and height of the painted area, half of them by default</param>
    /// <param name="originOffset">The offset of the gradient origin from the center</param>
    /// <param name="extendMode">How the gradient continues outside of its stops</param>
    /// <exception cref="ArgumentException"><paramref name="stops"/> is empty</exception>
    public RadialGradientBrush(IEnumerable<GradientStop> stops, PosF? center = null, PosF? radius = null, PosF? originOffset = null, GradientExtendMode extendMode = GradientExtendMode.Clamp)
    {
        _stops = Sort(stops);
        Center = center ?? new PosF(0.5f, 0.5f);
        Radius = radius ?? new PosF(0.5f, 0.5f);
        OriginOffset = originOffset ?? new PosF(0f, 0f);
        ExtendMode = extendMode;
    }

    /// <inheritdoc/>
    public bool Equals(IDirectBrush? other) => other is RadialGradientBrush gradient
        && Center.Equals(gradient.Center)
        && Radius.Equals(gradient.Radius)
        && OriginOffset.Equals(gradient.OriginOffset)
        && ExtendMode == gradient.ExtendMode
        && _stops.SequenceEqual(gradient._stops);

    /// <inheritdoc/>
    public DirectBrush Create(DirectBrushContext context, RectF bounds)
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

        return new DirectBrush(context._surface.CreateRadialGradientBrush(_stops, center, offset, Radius.X * bounds.Width, Radius.Y * bounds.Height, ExtendMode));
    }

    private static GradientStop[] Sort(IEnumerable<GradientStop> stops)
    {
        var array = stops.OrderBy(static x => x.Offset).ToArray();
        return array.Length == 0 ? throw new ArgumentException("At least one gradient stop is required", nameof(stops)) : array;
    }
}