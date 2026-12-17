namespace DotTray;

/// <summary>
/// The screen rectangle of a <see cref="NotifyIcon"/>
/// </summary>
/// <remarks>
/// In physical pixels on a per-monitor DPI aware thread, otherwise Windows scales it for the calling thread
/// </remarks>
/// <param name="Left">The left edge</param>
/// <param name="Top">The top edge</param>
/// <param name="Right">The right edge, exclusive</param>
/// <param name="Bottom">The bottom edge, exclusive</param>
public readonly record struct IconBounds(int Left, int Top, int Right, int Bottom)
{
    /// <summary>
    /// The width
    /// </summary>
    public readonly int Width => Right - Left;

    /// <summary>
    /// The height
    /// </summary>
    public readonly int Height => Bottom - Top;

    /// <summary>
    /// Whether the rectangle has no area
    /// </summary>
    public readonly bool IsEmpty => Width <= 0 || Height <= 0;
}
