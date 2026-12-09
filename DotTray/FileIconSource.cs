namespace DotTray;

using DotTray.Internal;
using System;
using System.IO;

/// <summary>
/// Represents an icon loaded from an .ico file on disk
/// </summary>
public sealed class FileIconSource : IconSource
{
    /// <summary>
    /// The full path of the .ico file
    /// </summary>
    public string FilePath { get; }

    /// <summary>
    /// Initializes a new <see cref="FileIconSource"/> instance
    /// </summary>
    /// <remarks>
    /// The file is validated now and read again every time the icon is applied
    /// </remarks>
    /// <param name="path">The path of the .ico file</param>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="FileNotFoundException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    public FileIconSource(string path)
    {
        FilePath = Path.GetFullPath(path);
        if (!File.Exists(FilePath)) throw new FileNotFoundException("The .ico file could not be found", FilePath);

        IcoDecoder.Validate(File.ReadAllBytes(FilePath));
    }

    private protected override nint CreateHandle(int size) => File.Exists(FilePath)
        ? IcoDecoder.CreateHandle(File.ReadAllBytes(FilePath), size)
        : throw new FileNotFoundException("The .ico file could not be found", FilePath);

    /// <inheritdoc/>
    public override string ToString() => FilePath;
}