namespace DotTray.Direct.Primitives;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

/// <summary>
/// A position with floating point values
/// </summary>
[StructLayout(LayoutKind.Sequential, Size = 8)]
public readonly record struct PosF
{
    /// <summary>
    /// The position (0, 0)
    /// </summary>
    public static readonly PosF Empty = default;

    /// <summary>
    /// The x-coordinate
    /// </summary>
    public required readonly float X { get; init; }

    /// <summary>
    /// The y-coordinate
    /// </summary>
    public required readonly float Y { get; init; }

    /// <summary>
    /// Creates a position
    /// </summary>
    /// <param name="x">The x-coordinate</param>
    /// <param name="y">The y-coordinate</param>
    [SetsRequiredMembers]
    public PosF(float x, float y)
    {
        X = x;
        Y = y;
    }

    /// <summary>
    /// Converts a <see cref="Pos"/>
    /// </summary>
    /// <param name="pos">The position to convert</param>
    public static implicit operator PosF(Pos pos) => new PosF(pos.X, pos.Y);
}