namespace DotTray;

using DotTray.Internal;
using System;
using System.IO;

/// <summary>
/// Represents the source of the icon shown by a <see cref="NotifyIcon{THandler}"/>
/// </summary>
/// <remarks>
/// The derived types are <see cref="FileIconSource"/>, <see cref="DataIconSource"/> and <see cref="HandleIconSource"/>.<br/>
/// A source can be reused any number of times, eg. to switch between status icons with <see cref="NotifyIcon{THandler}.SetIcon(IconSource)"/>
/// </remarks>
public abstract class IconSource
{
    private protected IconSource() { }

    private protected abstract nint CreateHandle(int size);

    internal nint CreateHandle() => CreateHandle(IcoDecoder.SmallIconSize);
    internal nint CreateLargeHandle() => CreateHandle(IcoDecoder.LargeIconSize);

    /// <summary>
    /// Creates a source that loads an .ico file from disk
    /// </summary>
    /// <remarks>
    /// The file is read every time the icon is applied, so it has to exist as long as the source is used
    /// </remarks>
    /// <param name="path">The path of the .ico file</param>
    /// <returns><see cref="FileIconSource"/></returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="FileNotFoundException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    public static FileIconSource FromFile(string path) => new FileIconSource(path);

    /// <summary>
    /// Creates a source from the .ico data in <paramref name="stream"/>
    /// </summary>
    /// <remarks>
    /// The stream is read from its current position to the end and copied, it is not disposed and not needed afterwards
    /// </remarks>
    /// <param name="stream">The stream containing an .ico file</param>
    /// <returns><see cref="DataIconSource"/></returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    public static DataIconSource FromStream(Stream stream) => new DataIconSource(stream);

    /// <summary>
    /// Creates a source from the bytes of an .ico file
    /// </summary>
    /// <remarks>
    /// The bytes are copied
    /// </remarks>
    /// <param name="data">The bytes of an .ico file</param>
    /// <returns><see cref="DataIconSource"/></returns>
    /// <exception cref="InvalidDataException"></exception>
    public static DataIconSource FromBytes(ReadOnlySpan<byte> data) => new DataIconSource(data);

    /// <summary>
    /// Creates a source from an existing icon handle (<c>HICON</c>)
    /// </summary>
    /// <remarks>
    /// The handle is copied every time the icon is applied and is never destroyed by this library. The caller keeps the ownership and has to keep it valid as long as the source is used
    /// </remarks>
    /// <param name="handle">The icon handle</param>
    /// <returns><see cref="HandleIconSource"/></returns>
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