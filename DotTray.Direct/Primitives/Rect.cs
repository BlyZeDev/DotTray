namespace DotTray.Direct.Primitives;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

/// <summary>
/// A rectangle with integer values
/// </summary>
[StructLayout(LayoutKind.Sequential, Size = 16)]
public readonly record struct Rect
{
    /// <summary>
    /// An empty rectangle at (0, 0)
    /// </summary>
    public static readonly Rect Empty = default;

    /// <summary>
    /// The x-coordinate of the left edge
    /// </summary>
    public required readonly int X { get; init; }
    /// <summary>
    /// The y-coordinate of the top edge
    /// </summary>
    public required readonly int Y { get; init; }
    /// <summary>
    /// The width
    /// </summary>
    public required readonly int Width { get; init; }
    /// <summary>
    /// The height
    /// </summary>
    public required readonly int Height { get; init; }

    /// <summary>
    /// The top left corner
    /// </summary>
    public readonly Pos Position => new Pos(X, Y);
    /// <summary>
    /// The size
    /// </summary>
    public readonly Dim Dimensions => new Dim(Width, Height);

    /// <summary>
    /// The x-coordinate of the left edge, same as <see cref="X"/>
    /// </summary>
    public readonly int Left => X;
    /// <summary>
    /// The y-coordinate of the top edge, same as <see cref="Y"/>
    /// </summary>
    public readonly int Top => Y;
    /// <summary>
    /// The x-coordinate of the right edge, exclusive
    /// </summary>
    public readonly int Right => unchecked(X + Width);
    /// <summary>
    /// The y-coordinate of the bottom edge, exclusive
    /// </summary>
    public readonly int Bottom => unchecked(Y + Height);

    /// <summary>
    /// Creates a rectangle
    /// </summary>
    /// <param name="x">The x-coordinate of the left edge</param>
    /// <param name="y">The y-coordinate of the top edge</param>
    /// <param name="width">The width</param>
    /// <param name="height">The height</param>
    [SetsRequiredMembers]
    public Rect(int x, int y, int width, int height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    /// <summary>
    /// Creates a rectangle
    /// </summary>
    /// <param name="position">The top left corner</param>
    /// <param name="dimensions">The size</param>
    [SetsRequiredMembers]
    public Rect(Pos position, Dim dimensions) : this(position.X, position.Y, dimensions.Width, dimensions.Height) { }
}