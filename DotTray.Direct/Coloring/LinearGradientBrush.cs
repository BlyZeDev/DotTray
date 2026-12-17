namespace DotTray.Direct.Coloring;

using DotTray.Direct.Context;
using DotTray.Direct.Internal.Models;
using DotTray.Direct.Primitives;


/// <summary>
/// A linear gradient
/// </summary>
public sealed class LinearGradientBrush : IDirectBrush
{
    private readonly GradientStop[] _stops;

    /// <summary>
    /// The stops, sorted by <see cref="GradientStop.Offset"/>
    /// </summary>
    public IReadOnlyList<GradientStop> Stops => _stops;

    /// <summary>
    /// The start point, relative to the painted area (0 to 1)
    /// </summary>
    public PosF Start { get; }

    /// <summary>
    /// The end point, relative to the painted area (0 to 1)
    /// </summary>
    public PosF End { get; }

    /// <summary>
    /// How the gradient continues outside of its stops
    /// </summary>
    public GradientExtendMode ExtendMode { get; }

    /// <summary>
    /// Creates a linear gradient
    /// </summary>
    /// <param name="stops">The stops, at least one</param>
    /// <param name="start">The start point relative to the painted area, the top left by default</param>
    /// <param name="end">The end point relative to the painted area, the bottom right by default</param>
    /// <param name="extendMode">How the gradient continues outside of its stops</param>
    /// <exception cref="ArgumentException"><paramref name="stops"/> is empty</exception>
    public LinearGradientBrush(IEnumerable<GradientStop> stops, PosF? start = null, PosF? end = null, GradientExtendMode extendMode = GradientExtendMode.Clamp)
    {
        _stops = Sort(stops);
        Start = start ?? new PosF(0, 0);
        End = end ?? new PosF(1, 1);
        ExtendMode = extendMode;
    }

    /// <inheritdoc/>
    public bool Equals(IDirectBrush? other) => other is LinearGradientBrush gradient
        && Start.Equals(gradient.Start)
        && End.Equals(gradient.End)
        && ExtendMode == gradient.ExtendMode
        && _stops.SequenceEqual(gradient._stops);

    /// <inheritdoc/>
    public DirectBrush Create(DirectBrushContext context, RectF bounds)
    {
        var start = new PointF
        {
            X = bounds.X + Start.X * bounds.Width,
            Y = bounds.Y + Start.Y * bounds.Height
        };
        var end = new PointF
        {
            X = bounds.X + End.X * bounds.Width,
            Y = bounds.Y + End.Y * bounds.Height
        };

        return new DirectBrush(context._surface.CreateLinearGradientBrush(_stops, start, end, ExtendMode));
    }

    /// <summary>
    /// Creates a gradient in the direction of <paramref name="degrees"/>, like CSS
    /// </summary>
    /// <remarks>
    /// 0 runs from bottom to top, 90 from left to right and 180 from top to bottom
    /// </remarks>
    /// <param name="stops">The stops, at least one</param>
    /// <param name="degrees">The angle in degrees</param>
    /// <param name="extendMode">How the gradient continues outside of its stops</param>
    /// <returns>The gradient</returns>
    /// <exception cref="ArgumentException"><paramref name="stops"/> is empty</exception>
    public static LinearGradientBrush FromAngle(IEnumerable<GradientStop> stops, float degrees, GradientExtendMode extendMode = GradientExtendMode.Clamp)
    {
        var radius = degrees * MathF.PI / 180f;
        var dx = MathF.Sin(radius) * 0.5f;
        var dy = -MathF.Cos(radius) * 0.5f;

        return new LinearGradientBrush(stops, new PosF(0.5f - dx, 0.5f - dy), new PosF(0.5f + dx, 0.5f + dy), extendMode);
    }

    /// <summary>
    /// Creates a gradient from top to bottom
    /// </summary>
    /// <param name="top">The top color</param>
    /// <param name="bottom">The bottom color</param>
    /// <returns>The gradient</returns>
    public static LinearGradientBrush Vertical(Rgba top, Rgba bottom)
    {
        var stops = new GradientStop[]
        {
            new GradientStop(top, 0f),
            new GradientStop(bottom, 1f)
        };

        return new LinearGradientBrush(stops, new PosF(0f, 0f), new PosF(0f, 1f));
    }

    /// <summary>
    /// Creates a gradient from left to right
    /// </summary>
    /// <param name="left">The left color</param>
    /// <param name="right">The right color</param>
    /// <returns>The gradient</returns>
    public static LinearGradientBrush Horizontal(Rgba left, Rgba right)
    {
        var stops = new GradientStop[]
        {
            new GradientStop(left, 0f),
            new GradientStop(right, 1f)
        };

        return new LinearGradientBrush(stops, new PosF(0f, 0f), new PosF(1f, 0f));
    }

    private static GradientStop[] Sort(IEnumerable<GradientStop> stops)
    {
        var array = stops.OrderBy(static x => x.Offset).ToArray();
        return array.Length == 0 ? throw new ArgumentException("At least one gradient stop is required", nameof(stops)) : array;
    }
}