namespace DotTray.Internal;

using DotTray.Internal.Models;
using System.ComponentModel;
using System.Runtime.InteropServices;

internal sealed unsafe class WindowClass
{
    private readonly Lock _lock = new Lock();
    private readonly string _name;
    private readonly delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint> _wndProc;

    private nint atom;

    public static nint HInstance => NativeLibrary.GetMainProgramHandle();

    public WindowClass(string name, delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint> wndProc)
    {
        _name = $"{name}.{Guid.CreateVersion7():N}";
        _wndProc = wndProc;
    }

    public nint Ensure()
    {
        lock (_lock)
        {
            if (atom != nint.Zero) return atom;

            fixed (char* className = _name)
            {
                var wndClass = new WNDCLASS
                {
                    lpfnWndProc = (nint)_wndProc,
                    hInstance = HInstance,
                    lpszClassName = (nint)className
                };

                var registered = PInvoke.RegisterClass(ref wndClass);
                if (registered == 0) throw new Win32Exception(Marshal.GetLastPInvokeError());

                atom = registered;
                return atom;
            }
        }
    }
}