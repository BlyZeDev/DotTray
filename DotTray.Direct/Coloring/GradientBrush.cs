namespace DotTray.Direct.Coloring;

using DotTray.Direct.Context;
using DotTray.Direct.Primitives;
using System.Collections.Immutable;

/// <summary>
/// The base of gradient brushes
/// </summary>
public abstract class GradientBrush : IDirectBrush
{
    /// <summary>
    /// The stops, sorted by <see cref="GradientStop.Offset"/>
    /// </summary>
    public ImmutableArray<GradientStop> Stops { get; }

    /// <summary>
    /// How the gradient continues outside of its stops
    /// </summary>
    public GradientExtendMode ExtendMode { get; }

    private protected GradientBrush(IEnumerable<GradientStop> stops, GradientExtendMode extendMode)
    {
        Stops = ImmutableArray.CreateRange(stops.OrderBy(static x => x.Offset));
        if (Stops.IsEmpty) throw new ArgumentException("At least one gradient stop is required", nameof(stops));

        ExtendMode = extendMode;
    }

    private protected abstract DirectBrush CreateNativeBrush(DirectBrushContext context, RectF bounds);

    private protected bool GradientEquals(GradientBrush other) => ExtendMode == other.ExtendMode && Stops.SequenceEqual(other.Stops);

    private protected int GradientHashCode()
    {
        var hash = new HashCode();
        hash.Add(ExtendMode);

        foreach (var stop in Stops)
        {
            hash.Add(stop);
        }

        return hash.ToHashCode();
    }

    /// <inheritdoc/>
    public abstract bool Equals(IDirectBrush? other);

    /// <inheritdoc/>
    public sealed override bool Equals(object? obj) => obj is IDirectBrush other && Equals(other);
    /// <inheritdoc/>
    public abstract override int GetHashCode();

    DirectBrush IDirectBrush.Create(DirectBrushContext context, RectF bounds) => CreateNativeBrush(context, bounds);
}