namespace DotTray.Direct.Primitives;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

/// <summary>
/// A size with floating point values
/// </summary>
[StructLayout(LayoutKind.Sequential, Size = 8)]
public readonly record struct DimF
{
    /// <summary>
    /// A size of 0 by 0
    /// </summary>
    public static readonly DimF Empty = default;

    /// <summary>
    /// The width
    /// </summary>
    public required readonly float Width { get; init; }

    /// <summary>
    /// The height
    /// </summary>
    public required readonly float Height { get; init; }

    /// <summary>
    /// Creates a size
    /// </summary>
    /// <param name="width">The width</param>
    /// <param name="height">The height</param>
    [SetsRequiredMembers]
    public DimF(float width, float height)
    {
        Width = width;
        Height = height;
    }

    /// <summary>
    /// Converts a <see cref="Dim"/>
    /// </summary>
    /// <param name="dim">The size to convert</param>
    public static implicit operator DimF(Dim dim) => new DimF(dim.Width, dim.Height);
}