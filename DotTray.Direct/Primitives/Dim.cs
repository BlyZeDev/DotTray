namespace DotTray.Direct.Primitives;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

/// <summary>
/// A size with integer values
/// </summary>
[StructLayout(LayoutKind.Sequential, Size = 8)]
public readonly record struct Dim
{
    /// <summary>
    /// A size of 0 by 0
    /// </summary>
    public static readonly Dim Empty = default;

    /// <summary>
    /// The width
    /// </summary>
    public required readonly int Width { get; init; }

    /// <summary>
    /// The height
    /// </summary>
    public required readonly int Height { get; init; }

    /// <summary>
    /// Creates a size
    /// </summary>
    /// <param name="width">The width</param>
    /// <param name="height">The height</param>
    [SetsRequiredMembers]
    public Dim(int width, int height)
    {
        Width = width;
        Height = height;
    }
}