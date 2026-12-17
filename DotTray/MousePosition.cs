namespace DotTray;

/// <summary>
/// A position on the screen, in pixels
/// </summary>
public readonly record struct MousePosition
{
    /// <summary>
    /// The x-coordinate
    /// </summary>
    public readonly int X { get; init; }

    /// <summary>
    /// The y-coordinate
    /// </summary>
    public readonly int Y { get; init; }

    /// <summary>
    /// Creates a position
    /// </summary>
    /// <param name="x">The x-coordinate</param>
    /// <param name="y">The y-coordinate</param>
    public MousePosition(int x, int y)
    {
        X = x;
        Y = y;
    }
}