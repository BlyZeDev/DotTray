namespace DotTray.Internal;

using System;
using System.Buffers.Binary;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;

internal static class IcoDecoder
{
    private const int HeaderSize = 6;
    private const int EntrySize = 16;
    private const int FallbackSize = 16;

    public static int SmallIconSize => GetIconSize(PInvoke.SM_CXSMICON, 16);

    public static int LargeIconSize => GetIconSize(PInvoke.SM_CXICON, 32);

    public static void Validate(ReadOnlySpan<byte> data) => _ = SelectImage(data, FallbackSize);

    public static unsafe nint CreateHandle(ReadOnlySpan<byte> data, int size)
    {
        var image = SelectImage(data, size);

        nint handle;
        fixed (byte* pointer = image)
        {
            handle = PInvoke.CreateIconFromResourceEx(pointer, (uint)image.Length, true, PInvoke.ICONRESOURCE_VERSION, size, size, PInvoke.LR_DEFAULTCOLOR);
        }

        return handle != nint.Zero
            ? handle
            : throw new InvalidDataException("Windows could not create an icon from the image data", new Win32Exception(Marshal.GetLastPInvokeError()));
    }

    private static ReadOnlySpan<byte> SelectImage(ReadOnlySpan<byte> data, int desiredSize)
    {
        if (data.Length < HeaderSize || BinaryPrimitives.ReadUInt16LittleEndian(data) != 0 || BinaryPrimitives.ReadUInt16LittleEndian(data[2..]) != 1)
        {
            throw new InvalidDataException("The data is not an .ico file");
        }

        var count = (int)BinaryPrimitives.ReadUInt16LittleEndian(data[4..]);
        if (count == 0 || data.Length < HeaderSize + count * EntrySize) throw new InvalidDataException("The .ico file contains no images or is truncated");

        var bestOffset = -1;
        var bestLength = 0;
        var bestSize = 0;
        var bestDepth = 0;

        for (var i = 0; i < count; i++)
        {
            var entry = data.Slice(HeaderSize + i * EntrySize, EntrySize);

            var size = entry[0] == 0 ? 256 : entry[0];
            var depth = (int)BinaryPrimitives.ReadUInt16LittleEndian(entry[6..]);
            if (depth == 0) depth = 32;

            var length = BinaryPrimitives.ReadUInt32LittleEndian(entry[8..]);
            var offset = BinaryPrimitives.ReadUInt32LittleEndian(entry[12..]);

            if (length == 0 || offset >= (uint)data.Length || length > (uint)data.Length - offset) continue;

            if (bestOffset < 0 || IsBetter(size, depth, bestSize, bestDepth, desiredSize))
            {
                bestOffset = (int)offset;
                bestLength = (int)length;
                bestSize = size;
                bestDepth = depth;
            }
        }

        return bestOffset < 0 ? throw new InvalidDataException("The .ico file contains no valid image") : data.Slice(bestOffset, bestLength);
    }

    private static bool IsBetter(int size, int depth, int bestSize, int bestDepth, int desiredSize)
    {
        if (size == bestSize) return depth > bestDepth;

        var fits = size >= desiredSize;
        if (fits != (bestSize >= desiredSize)) return fits;

        return fits ? size < bestSize : size > bestSize;
    }

    private static int GetIconSize(int metric, int fallback)
    {
        var size = PInvoke.GetSystemMetricsForDpi(metric, PInvoke.GetDpiForSystem());
        return size > 0 ? size : fallback;
    }
}