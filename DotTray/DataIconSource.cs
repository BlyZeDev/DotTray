namespace DotTray;

using DotTray.Internal;
using System;
using System.IO;

/// <summary>
/// Represents an icon created from the bytes of an .ico file held in memory
/// </summary>
public sealed class DataIconSource : IconSource
{
    private readonly byte[] _data;

    /// <summary>
    /// The bytes of the .ico file
    /// </summary>
    public ReadOnlyMemory<byte> Data => _data;

    /// <summary>
    /// Initializes a new <see cref="DataIconSource"/> instance from a copy of <paramref name="data"/>
    /// </summary>
    /// <param name="data">The bytes of an .ico file</param>
    /// <exception cref="InvalidDataException"></exception>
    public DataIconSource(ReadOnlySpan<byte> data)
    {
        _data = data.ToArray();
        IcoDecoder.Validate(_data);
    }

    /// <summary>
    /// Initializes a new <see cref="DataIconSource"/> instance from the remaining content of <paramref name="stream"/>
    /// </summary>
    /// <remarks>
    /// The stream is read to the end and copied, it is not disposed and not needed afterwards
    /// </remarks>
    /// <param name="stream">The stream containing an .ico file</param>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    public DataIconSource(Stream stream)
    {
        _data = ReadAll(stream);
        IcoDecoder.Validate(_data);
    }

    private protected override nint CreateHandle(int size) => IcoDecoder.CreateHandle(_data, size);
}