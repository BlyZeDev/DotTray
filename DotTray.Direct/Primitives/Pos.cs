namespace DotTray.Direct.Primitives;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

/// <summary>
/// A position with integer values
/// </summary>
[StructLayout(LayoutKind.Sequential, Size = 8)]
public readonly record struct Pos
{
    /// <summary>
    /// The position (0, 0)
    /// </summary>
    public static readonly Pos Empty = default;

    /// <summary>
    /// The x-coordinate
    /// </summary>
    public required readonly int X { get; init; }

    /// <summary>
    /// The y-coordinate
    /// </summary>
    public required readonly int Y { get; init; }

    /// <summary>
    /// Creates a position
    /// </summary>
    /// <param name="x">The x-coordinate</param>
    /// <param name="y">The y-coordinate</param>
    [SetsRequiredMembers]
    public Pos(int x, int y)
    {
        X = x;
        Y = y;
    }
}