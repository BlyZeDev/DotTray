namespace DotTray.Internal;

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;

internal static class IcoDecoder
{
    private const int HeaderSize = 6;
    private const int EntrySize = 16;

    /// <summary>
    /// Decodes every image of the .ico file, because any of them can be picked later when the scaling changes
    /// </summary>
    public static void Validate(ReadOnlySpan<byte> data)
    {
        foreach (var entry in ReadEntries(data))
        {
            var handle = CreateIcon(data.Slice(entry.Offset, entry.Length), entry.Size);
            PInvoke.DestroyIcon(handle);
        }
    }

    public static nint CreateHandle(ReadOnlySpan<byte> data, int size)
    {
        var best = default(Entry);

        foreach (var entry in ReadEntries(data))
        {
            if (best.Length == 0 || IsBetter(entry, best, size)) best = entry;
        }

        return CreateIcon(data.Slice(best.Offset, best.Length), size);
    }

    private static unsafe nint CreateIcon(ReadOnlySpan<byte> image, int size)
    {
        nint handle;
        fixed (byte* pointer = image)
        {
            handle = PInvoke.CreateIconFromResourceEx(pointer, (uint)image.Length, true, PInvoke.ICONRESOURCE_VERSION, size, size, PInvoke.LR_DEFAULTCOLOR);
        }

        return handle != nint.Zero
            ? handle
            : throw new InvalidDataException("Windows could not create an icon from the image data", new Win32Exception(Marshal.GetLastPInvokeError()));
    }

    private static List<Entry> ReadEntries(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderSize || BinaryPrimitives.ReadUInt16LittleEndian(data) != 0 || BinaryPrimitives.ReadUInt16LittleEndian(data[2..]) != 1)
        {
            throw new InvalidDataException("The data is not an .ico file");
        }

        var count = (int)BinaryPrimitives.ReadUInt16LittleEndian(data[4..]);
        if (count == 0 || data.Length < HeaderSize + count * EntrySize) throw new InvalidDataException("The .ico file contains no images or is truncated");

        var entries = new List<Entry>(count);

        for (var i = 0; i < count; i++)
        {
            var entry = data.Slice(HeaderSize + i * EntrySize, EntrySize);

            var size = entry[0] == 0 ? 256 : entry[0];
            var depth = (int)BinaryPrimitives.ReadUInt16LittleEndian(entry[6..]);
            if (depth == 0) depth = 32;

            var length = BinaryPrimitives.ReadUInt32LittleEndian(entry[8..]);
            var offset = BinaryPrimitives.ReadUInt32LittleEndian(entry[12..]);

            if (length == 0 || offset >= (uint)data.Length || length > (uint)data.Length - offset) continue;

            entries.Add(new Entry((int)offset, (int)length, size, depth));
        }

        return entries.Count > 0 ? entries : throw new InvalidDataException("The .ico file contains no valid image");
    }

    private static bool IsBetter(Entry candidate, Entry best, int desiredSize)
    {
        if (candidate.Size == best.Size) return candidate.Depth > best.Depth;

        var fits = candidate.Size >= desiredSize;
        if (fits != (best.Size >= desiredSize)) return fits;

        return fits ? candidate.Size < best.Size : candidate.Size > best.Size;
    }

    private readonly record struct Entry(int Offset, int Length, int Size, int Depth);
}