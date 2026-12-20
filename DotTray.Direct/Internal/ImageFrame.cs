namespace DotTray.Direct.Internal;

internal sealed class ImageFrame
{
    public byte[] Pixels { get; }

    public int Width { get; }

    public int Height { get; }

    public ImageFrame(byte[] pixels, int width, int height)
    {
        Pixels = pixels;
        Width = width;
        Height = height;
    }

    public bool Covers(int width, int height) => Width >= width && Height >= height;
}