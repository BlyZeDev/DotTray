namespace DotTray.Direct.Imaging;

using DotTray.Direct.Coloring;
using DotTray.Direct.Internal;
using DotTray.Direct.Primitives;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// A decoded image, drawn with <see cref="Context.DrawingContext.DrawImage(DirectImage, RectF, ImageOptions)"/>
/// </summary>
/// <remarks>
/// Decoded once, it can be shared by any number of items and popups
/// </remarks>
public sealed class DirectImage
{
    internal byte[] Pixels { get; }

    /// <summary>
    /// The size, in pixels
    /// </summary>
    public Dim Dimensions { get; }

    internal DirectImage(byte[] pixels, int width, int height)
    {
        Pixels = pixels;
        Dimensions = new Dim(width, height);
    }

    /// <summary>
    /// Saves the image as <c>.png</c>, <c>.jpg</c>, <c>.jpeg</c> or <c>.bmp</c>, depending on the extension of <paramref name="path"/>
    /// </summary>
    /// <param name="path">The path of the file</param>
    /// <param name="background">The color behind transparent pixels for formats without transparency, or <see langword="null"/> for <see cref="Rgba.White"/></param>
    /// <exception cref="ArgumentException">The extension is not supported</exception>
    /// <exception cref="InvalidDataException"></exception>
    public void SaveToFile(string path, Rgba? background = null) => Wic.Save(path, Pixels, Dimensions.Width, Dimensions.Height, background);

    /// <summary>
    /// Loads an image from a file
    /// </summary>
    /// <remarks>
    /// Supports every format Windows can decode, eg. PNG, JPEG, BMP, GIF (first frame), TIFF and ICO
    /// </remarks>
    /// <param name="path">The path of the file</param>
    /// <returns>The image</returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="FileNotFoundException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    public static DirectImage FromFile(string path)
    {
        var pixels = LoadPixels(path, out var width, out var height);
        return new DirectImage(pixels, width, height);
    }

    /// <summary>
    /// Tries to load an image from a file
    /// </summary>
    /// <param name="path">The path of the file</param>
    /// <param name="image">The image, or <see langword="null"/> if it couldn't be loaded</param>
    /// <returns>Whether the image was loaded</returns>
    public static bool TryFromFile(string path, [NotNullWhen(true)] out DirectImage? image)
    {
        try
        {
            image = FromFile(path);
            return true;
        }
        catch (Exception)
        {
            image = null;
            return false;
        }
    }

    /// <summary>
    /// Decodes an image from <paramref name="data"/>, eg. an embedded resource
    /// </summary>
    /// <remarks>
    /// Supports every format Windows can decode, eg. PNG, JPEG, BMP, GIF (first frame), TIFF and ICO
    /// </remarks>
    /// <param name="data">The encoded image</param>
    /// <returns>The image</returns>
    /// <exception cref="InvalidDataException"></exception>
    public static DirectImage FromBytes(ReadOnlySpan<byte> data)
    {
        var pixels = Wic.Load(data, out var width, out var height);
        return new DirectImage(pixels, width, height);
    }

    /// <summary>
    /// Decodes an image from the rest of <paramref name="stream"/>, eg. <see cref="System.Reflection.Assembly.GetManifestResourceStream(string)"/>
    /// </summary>
    /// <remarks>
    /// The stream is read to the end and not disposed. Supports every format Windows can decode, eg. PNG, JPEG, BMP, GIF (first frame), TIFF and ICO
    /// </remarks>
    /// <param name="stream">The stream with the encoded image</param>
    /// <returns>The image</returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    public static DirectImage FromStream(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead) throw new ArgumentException("The stream is not readable", nameof(stream));

        if (stream is MemoryStream memory && memory.TryGetBuffer(out var buffer)) return FromBytes(buffer.AsSpan((int)memory.Position));

        using (var copy = new MemoryStream())
        {
            stream.CopyTo(copy);
            return FromBytes(copy.GetBuffer().AsSpan(0, (int)copy.Length));
        }
    }

    /// <summary>
    /// Creates an image from an <see cref="IconSource"/>, eg. to show the tray icon in the menu
    /// </summary>
    /// <param name="source">The icon source</param>
    /// <param name="size">The width and height in pixels, the image of the source that fits best is used</param>
    /// <returns>The image</returns>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    /// <exception cref="FileNotFoundException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    public static DirectImage FromIconSource(IconSource source, int size = 32)
    {
        ArgumentNullException.ThrowIfNull(source);

        var hIcon = source.CreateHandle(size);

        try
        {
            var pixels = Wic.LoadIcon(hIcon, out var width, out var height);
            return new DirectImage(pixels, width, height);
        }
        finally
        {
            PInvoke.DestroyIcon(hIcon);
        }
    }

    internal static byte[] LoadPixels(string path, out int width, out int height)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath)) throw new FileNotFoundException("The image file was not found", fullPath);

        return Wic.Load(fullPath, out width, out height);
    }
}