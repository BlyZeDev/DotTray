namespace DotTray.Direct.Primitives;

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

/// <summary>
/// A rectangle with floating point values
/// </summary>
[StructLayout(LayoutKind.Sequential, Size = 16)]
public readonly record struct RectF
{
    /// <summary>
    /// An empty rectangle at (0, 0)
    /// </summary>
    public static readonly RectF Empty = default;

    /// <summary>
    /// The x-coordinate of the left edge
    /// </summary>
    public required readonly float X { get; init; }
    /// <summary>
    /// The y-coordinate of the top edge
    /// </summary>
    public required readonly float Y { get; init; }
    /// <summary>
    /// The width
    /// </summary>
    public required readonly float Width { get; init; }
    /// <summary>
    /// The height
    /// </summary>
    public required readonly float Height { get; init; }

    /// <summary>
    /// The top left corner
    /// </summary>
    public readonly PosF Position => new PosF(X, Y);
    /// <summary>
    /// The size
    /// </summary>
    public readonly DimF Dimensions => new DimF(Width, Height);

    /// <summary>
    /// The x-coordinate of the left edge, same as <see cref="X"/>
    /// </summary>
    public readonly float Left => X;
    /// <summary>
    /// The y-coordinate of the top edge, same as <see cref="Y"/>
    /// </summary>
    public readonly float Top => Y;
    /// <summary>
    /// The x-coordinate of the right edge
    /// </summary>
    public readonly float Right => unchecked(X + Width);
    /// <summary>
    /// The y-coordinate of the bottom edge
    /// </summary>
    public readonly float Bottom => unchecked(Y + Height);

    /// <summary>
    /// Creates a rectangle
    /// </summary>
    /// <param name="x">The x-coordinate of the left edge</param>
    /// <param name="y">The y-coordinate of the top edge</param>
    /// <param name="width">The width</param>
    /// <param name="height">The height</param>
    [SetsRequiredMembers]
    public RectF(float x, float y, float width, float height)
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
    public RectF(PosF position, DimF dimensions) : this(position.X, position.Y, dimensions.Width, dimensions.Height) { }

    /// <summary>
    /// Converts a <see cref="Rect"/>
    /// </summary>
    /// <param name="rect">The rectangle to convert</param>
    public static implicit operator RectF(Rect rect) => new RectF(rect.X, rect.Y, rect.Width, rect.Height);
}