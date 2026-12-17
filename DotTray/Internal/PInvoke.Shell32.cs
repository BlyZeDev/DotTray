namespace DotTray.Internal;

using DotTray.Internal.Models;
using System.Runtime.InteropServices;

internal static partial class PInvoke
{
    [LibraryImport(Shell32, EntryPoint = "Shell_NotifyIconW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool Shell_NotifyIcon(uint message, ref NOTIFYICONDATA data);

    [LibraryImport(Shell32, SetLastError = true)]
    public static partial int Shell_NotifyIconGetRect(ref NOTIFYICONIDENTIFIER identifier, out RECT iconLocation);
}
