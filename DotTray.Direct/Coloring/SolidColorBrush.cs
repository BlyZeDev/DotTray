namespace DotTray.Direct.Coloring;

using DotTray.Direct.Context;
using DotTray.Direct.Primitives;

/// <summary>
/// A single color
/// </summary>
public sealed class SolidColorBrush : IDirectBrush
{
    /// <inheritdoc cref="Rgba.Transparent"/>
    public static readonly SolidColorBrush Transparent = new SolidColorBrush(Rgba.Transparent);
    /// <inheritdoc cref="Rgba.Black"/>
    public static readonly SolidColorBrush Black = new SolidColorBrush(Rgba.Black);
    /// <inheritdoc cref="Rgba.White"/>
    public static readonly SolidColorBrush White = new SolidColorBrush(Rgba.White);
    /// <inheritdoc cref="Rgba.Red"/>
    public static readonly SolidColorBrush Red = new SolidColorBrush(Rgba.Red);
    /// <inheritdoc cref="Rgba.Green"/>
    public static readonly SolidColorBrush Green = new SolidColorBrush(Rgba.Green);
    /// <inheritdoc cref="Rgba.Blue"/>
    public static readonly SolidColorBrush Blue = new SolidColorBrush(Rgba.Blue);

    /// <summary>
    /// The color
    /// </summary>
    public Rgba Color { get; }

    /// <summary>
    /// Creates a brush of <paramref name="color"/>
    /// </summary>
    /// <param name="color">The color</param>
    public SolidColorBrush(Rgba color) => Color = color;

    /// <inheritdoc/>
    public bool Equals(IDirectBrush? other) => other is SolidColorBrush solid && Color.Equals(solid.Color);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is IDirectBrush other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => Color.GetHashCode();

    /// <inheritdoc/>
    public DirectBrush Create(DirectBrushContext context, RectF bounds) => new DirectBrush(context._surface.GetSolidBrush(Color), owned: false);
}