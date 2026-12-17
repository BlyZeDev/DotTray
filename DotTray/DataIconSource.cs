namespace DotTray;

using DotTray.Internal;
using System;
using System.IO;

/// <summary>
/// An icon from the bytes of an .ico file
/// </summary>
public sealed class DataIconSource : IconSource
{
    private readonly byte[] _data;

    /// <summary>
    /// The bytes of the .ico file
    /// </summary>
    public ReadOnlyMemory<byte> Data => _data;

    /// <summary>
    /// Creates a source from a copy of <paramref name="data"/>
    /// </summary>
    /// <param name="data">The bytes of an .ico file</param>
    /// <exception cref="InvalidDataException"></exception>
    public DataIconSource(ReadOnlySpan<byte> data)
    {
        _data = data.ToArray();
        IcoDecoder.Validate(_data);
    }

    /// <summary>
    /// Creates a source from the rest of <paramref name="stream"/>
    /// </summary>
    /// <remarks>
    /// The stream is read to the end and copied, it is not disposed
    /// </remarks>
    /// <param name="stream">A stream containing an .ico file</param>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    public DataIconSource(Stream stream)
    {
        _data = ReadAll(stream);
        IcoDecoder.Validate(_data);
    }

    private protected override nint CreateHandleCore(int size) => IcoDecoder.CreateHandle(_data, size);
}