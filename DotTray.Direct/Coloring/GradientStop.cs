namespace DotTray.Direct.Coloring;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// A color at a position of a gradient
/// </summary>
public readonly record struct GradientStop
{
    /// <summary>
    /// The color
    /// </summary>
    public required readonly Rgba Color { get; init; }

    /// <summary>
    /// The position, clamped to 0 to 1
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is NaN</exception>
    public required readonly float Offset
    {
        get;
        init
        {
            if (float.IsNaN(value)) throw new ArgumentOutOfRangeException(nameof(Offset), $"Offset must not be {nameof(float.NaN)}");

            field = Math.Clamp(value, 0f, 1f);
        }
    }

    /// <summary>
    /// Creates a gradient stop
    /// </summary>
    /// <param name="color">The color</param>
    /// <param name="offset">The position, clamped to 0 to 1</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="offset"/> is NaN</exception>
    [SetsRequiredMembers]
    public GradientStop(Rgba color, float offset)
    {
        Color = color;
        Offset = offset;
    }
}