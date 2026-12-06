namespace DotTray.Direct.Internal;

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

internal static class HR
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsError(int hr) => hr < 0;

    public static void ThrowIfError(int hr)
    {
        if (IsError(hr)) Marshal.ThrowExceptionForHR(hr);
    }
}