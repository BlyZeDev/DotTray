namespace DotTray.Internal;

using System;
using System.Runtime.InteropServices;

internal static class NativeString
{
    public static unsafe void WriteFixed(char* destination, int capacity, string? value)
    {
        if (capacity <= 0) return;

        if (string.IsNullOrEmpty(value))
        {
            destination[0] = char.MinValue;
            return;
        }

        var destinationSpan = MemoryMarshal.CreateSpan(ref destination[0], capacity);
        var source = Truncate(value, capacity - 1).AsSpan();

        source.CopyTo(destinationSpan);
        destination[source.Length] = char.MinValue;
    }

    public static string Truncate(string value, int maxLength)
    {
        if (value.Length <= maxLength) return value;

        var length = maxLength;
        if (length > 0 && char.IsHighSurrogate(value[length - 1])) length--;

        return value[..length];
    }
}