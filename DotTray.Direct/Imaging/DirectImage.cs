namespace DotTray.Direct.Imaging;

using DotTray.Direct.Internal;
using DotTray.Direct.Primitives;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// A decoded image, drawn with <see cref="Context.DrawingContext.DrawImage(DirectImage, RectF, ImageOptions)"/>
/// </summary>
/// <remarks>
/// Decoded once, it can be shared by any number of items and popups.<br/>
/// Images with several sizes, like ICO files and images of an <see cref="IconSource"/>, are drawn with the size that fits the scale of the screen, so they stay sharp
/// </remarks>
public sealed class DirectImage
{
    private const int MaxRasterizedSizes = 8;

    private readonly Lock _lock = new Lock();
    private readonly IconSource? _source;
    private readonly List<ImageFrame> _frames;

    internal ImageFrame Primary { get; }

    /// <summary>
    /// The size, in pixels
    /// </summary>
    /// <remarks>
    /// The largest size of an image with several sizes
    /// </remarks>
    public Dim Dimensions { get; }

    private DirectImage(IEnumerable<ImageFrame> frames, IconSource? source)
    {
        _frames = [.. frames];
        _frames.Sort(CompareArea);
        _source = source;

        Primary = _frames[^1];
        Dimensions = new Dim(Primary.Width, Primary.Height);
    }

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
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath)) throw new FileNotFoundException("The image file was not found", fullPath);

        return new DirectImage(Wic.Load(fullPath), null);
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
    public static DirectImage FromBytes(ReadOnlySpan<byte> data) => new DirectImage(Wic.Load(data), null);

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
        if (!stream.CanRead) throw new ArgumentException("The stream is not readable", nameof(stream));

        if (stream is MemoryStream memory && memory.TryGetBuffer(out var buffer))
        {
            var image = FromBytes(buffer.AsSpan((int)memory.Position));
            memory.Position = memory.Length;

            return image;
        }

        using (var copy = new MemoryStream())
        {
            stream.CopyTo(copy);
            return FromBytes(copy.GetBuffer().AsSpan(0, (int)copy.Length));
        }
    }

    /// <summary>
    /// Creates an image from an <see cref="IconSource"/>, eg. to show the tray icon in the menu
    /// </summary>
    /// <remarks>
    /// The source is read again for every size the image is drawn with, so it stays sharp at every scale
    /// </remarks>
    /// <param name="source">The icon source</param>
    /// <param name="size">The width and height in pixels, the image of the source that fits best is used</param>
    /// <returns>The image</returns>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    /// <exception cref="FileNotFoundException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    public static DirectImage FromIconSource(IconSource source, int size = 32) => new DirectImage([Rasterize(source, size)], source);

    internal ImageFrame GetFrame(int width, int height)
    {
        lock (_lock)
        {
            if (_source is not null) return GetRasterizedFrame(Math.Max(1, Math.Max(width, height)));

            foreach (var frame in _frames)
            {
                if (frame.Covers(width, height)) return frame;
            }

            return Primary;
        }
    }

    private ImageFrame GetRasterizedFrame(int size)
    {
        foreach (var frame in _frames)
        {
            if (frame.Width == size && frame.Height == size) return frame;
        }

        ImageFrame created;

        try
        {
            created = Rasterize(_source!, size);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or Win32Exception)
        {
            return _frames.Find(frame => frame.Covers(size, size)) ?? Primary;
        }

        if (_frames.Count >= MaxRasterizedSizes) _frames.Remove(_frames.Find(frame => !ReferenceEquals(frame, Primary))!);

        _frames.Add(created);
        _frames.Sort(CompareArea);

        return created;
    }

    private static int CompareArea(ImageFrame left, ImageFrame right) => ((long)left.Width * left.Height).CompareTo((long)right.Width * right.Height);

    private static ImageFrame Rasterize(IconSource source, int size)
    {
        var hIcon = source.CreateHandle(size);

        try
        {
            return Wic.LoadIcon(hIcon);
        }
        finally
        {
            PInvoke.DestroyIcon(hIcon);
        }
    }
}