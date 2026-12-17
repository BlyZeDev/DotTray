namespace DotTray;

using DotTray.Internal;
using System;
using System.ComponentModel;
using System.IO;

/// <summary>
/// The source of the image of a <see cref="NotifyIcon"/>
/// </summary>
/// <remarks>
/// A source can be reused, eg. to switch between status icons with <see cref="NotifyIcon.SetIcon(IconSource)"/>
/// </remarks>
public abstract class IconSource
{
    private protected IconSource() { }

    private protected abstract nint CreateHandleCore(int size);

    internal nint CreateHandle() => CreateHandleCore(IcoDecoder.SmallIconSize);
    internal nint CreateLargeHandle() => CreateHandleCore(IcoDecoder.LargeIconSize);

    /// <summary>
    /// Creates an icon handle (<c>HICON</c>) of the image that fits <paramref name="size"/> best
    /// </summary>
    /// <remarks>
    /// For extension libraries. The caller owns the handle and has to destroy it with <c>DestroyIcon</c>
    /// </remarks>
    /// <param name="size">The width and height, in pixels</param>
    /// <returns>The new icon handle</returns>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    /// <exception cref="FileNotFoundException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    /// <exception cref="Win32Exception"></exception>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public nint CreateHandle(int size)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        return CreateHandleCore(size);
    }

    /// <summary>
    /// Creates a source from an .ico file
    /// </summary>
    /// <remarks>
    /// The file is read whenever the icon is applied, so it has to exist as long as the source is used
    /// </remarks>
    /// <param name="path">The path of the .ico file</param>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="FileNotFoundException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    public static FileIconSource FromFile(string path) => new FileIconSource(path);

    /// <summary>
    /// Creates a source from the rest of <paramref name="stream"/>
    /// </summary>
    /// <remarks>
    /// The stream is read to the end and copied, it is not disposed
    /// </remarks>
    /// <param name="stream">A stream containing an .ico file</param>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    public static DataIconSource FromStream(Stream stream) => new DataIconSource(stream);

    /// <summary>
    /// Creates a source from a copy of <paramref name="data"/>
    /// </summary>
    /// <param name="data">The bytes of an .ico file</param>
    /// <exception cref="InvalidDataException"></exception>
    public static DataIconSource FromBytes(ReadOnlySpan<byte> data) => new DataIconSource(data);

    /// <summary>
    /// Creates a source from an existing icon handle (<c>HICON</c>)
    /// </summary>
    /// <remarks>
    /// The handle is copied whenever the icon is applied and is never destroyed, so it has to stay valid as long as the source is used
    /// </remarks>
    /// <param name="handle">The icon handle</param>
    /// <exception cref="ArgumentException"></exception>
    public static HandleIconSource FromHandle(nint handle) => new HandleIconSource(handle);

    private protected static byte[] ReadAll(Stream stream)
    {
        if (!stream.CanRead) throw new ArgumentException("The stream is not readable", nameof(stream));

        using (var buffer = new MemoryStream())
        {
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
    }
}