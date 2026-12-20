namespace DotTray.Direct.Internal;

using DotTray.Direct.Internal.Models;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

internal sealed unsafe class WindowClass
{
    private readonly Lock _lock = new Lock();
    private readonly string _name;
    private readonly delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint> _wndProc;
    private readonly nint _cursor;

    private nint atom;

    public static nint HInstance => NativeLibrary.GetMainProgramHandle();

    public WindowClass(string name, delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint> wndProc, nint cursor = 0)
    {
        _name = $"{name}.{Guid.CreateVersion7():N}";
        _wndProc = wndProc;
        _cursor = cursor;
    }

    public nint Ensure()
    {
        lock (_lock)
        {
            if (atom != nint.Zero) return atom;

            fixed (char* className = _name)
            {
                var wndClassEx = new WNDCLASSEX
                {
                    cbSize = (uint)Unsafe.SizeOf<WNDCLASSEX>(),
                    lpfnWndProc = (nint)_wndProc,
                    hInstance = HInstance,
                    hCursor = _cursor,
                    lpszClassName = (nint)className
                };

                var registered = PInvoke.RegisterClassEx(ref wndClassEx);
                if (registered == 0) throw new Win32Exception(Marshal.GetLastPInvokeError(), $"Registering the window class {_name} failed");

                atom = registered;
                return atom;
            }
        }
    }
}