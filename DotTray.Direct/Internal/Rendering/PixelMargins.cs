namespace DotTray.Direct.Internal.Rendering;

internal readonly record struct PixelMargins
{
    public static readonly PixelMargins None = default;

    public readonly int Left { get; }
    public readonly int Top { get; }
    public readonly int Right { get; }
    public readonly int Bottom { get; }

    public PixelMargins(int left, int top, int right, int bottom)
    {
        Left = left;
        Top = top;
        Right = right;
        Bottom = bottom;
    }
}