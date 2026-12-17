namespace DotTray.Internal.Models;

using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
internal struct TPMPARAMS
{
    public uint cbSize;
    public RECT rcExclude;
}
