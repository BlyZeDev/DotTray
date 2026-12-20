namespace DotTray.Internal;

using System.Runtime.InteropServices;

internal static partial class PInvoke
{
    [LibraryImport(Shcore, SetLastError = true)]
    public static partial int GetDpiForMonitor(nint hMonitor, int dpiType, out uint dpiX, out uint dpiY);
}