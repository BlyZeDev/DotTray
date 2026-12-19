namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Internal.Models;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

internal static unsafe class PopupWindowClass
{
    private const string PopupClassName = $"{nameof(DotTray)}{nameof(Direct)}PopupMenuWindow";
    private const string ShadowClassName = $"{nameof(DotTray)}{nameof(Direct)}PopupShadowWindow";
    private const string DispatcherClassName = $"{nameof(DotTray)}{nameof(Direct)}PopupDispatcherWindow";

    private static readonly Lock SyncRoot = new Lock();

    private static nint curHInstance;
    private static nint curPopupClass;
    private static nint curShadowClass;
    private static nint curDispatcherClass;

    public static nint ArrowCursor { get; }

    static PopupWindowClass() => ArrowCursor = PInvoke.LoadCursor(nint.Zero, PInvoke.IDC_ARROW);

    public static void EnsureRegistered(out nint hInstance, out nint popupClass, out nint shadowClass, out nint dispatcherClass)
    {
        lock (SyncRoot)
        {
            if (curHInstance == nint.Zero) curHInstance = NativeLibrary.GetMainProgramHandle();
            if (curPopupClass == nint.Zero) curPopupClass = Register(PopupClassName, (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint>)&PopupWndProc, 0, true);
            if (curShadowClass == nint.Zero) curShadowClass = Register(ShadowClassName, (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint>)&ShadowWndProc, 0, false);
            if (curDispatcherClass == nint.Zero) curDispatcherClass = Register(DispatcherClassName, (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint>)&DispatcherWndProc, 0, false);

            hInstance = curHInstance;
            popupClass = curPopupClass;
            shadowClass = curShadowClass;
            dispatcherClass = curDispatcherClass;
        }
    }

    public static nint CreatePopupWindow(nint state, uint exStyle, int x, int y, nint ownerHWnd)
    {
        EnsureRegistered(out var instance, out var popup, out _, out _);

        var hWnd = PInvoke.CreateWindowEx(
            exStyle,
            popup, nint.Zero,
            PInvoke.WS_CLIPCHILDREN | PInvoke.WS_CLIPSIBLINGS | PInvoke.WS_POPUP,
            x, y, 1, 1,
            ownerHWnd, nint.Zero, instance, state);

        return hWnd == nint.Zero ? throw new Win32Exception(Marshal.GetLastPInvokeError(), "Creating the popup window failed") : hWnd;
    }

    public static nint CreateShadowWindow()
    {
        EnsureRegistered(out var instance, out _, out var shadow, out _);

        var hWnd = PInvoke.CreateWindowEx(
            PInvoke.WS_EX_TOOLWINDOW | PInvoke.WS_EX_TOPMOST | PInvoke.WS_EX_NOACTIVATE | PInvoke.WS_EX_NOREDIRECTIONBITMAP | PInvoke.WS_EX_LAYERED | PInvoke.WS_EX_TRANSPARENT,
            shadow, nint.Zero,
            PInvoke.WS_POPUP,
            0, 0, 1, 1,
            nint.Zero, nint.Zero, instance, nint.Zero);

        if (hWnd == nint.Zero) throw new Win32Exception(Marshal.GetLastPInvokeError(), "Creating the popup shadow window failed");

        if (!PInvoke.SetLayeredWindowAttributes(hWnd, 0, 255, PInvoke.LWA_ALPHA))
        {
            var error = Marshal.GetLastPInvokeError();
            PInvoke.DestroyWindow(hWnd);
            throw new Win32Exception(error, "Setting up the popup shadow window failed");
        }

        return hWnd;
    }

    public static nint CreateDispatcherWindow(nint state)
    {
        EnsureRegistered(out var instance, out _, out _, out var dispatcher);

        var hWnd = PInvoke.CreateWindowEx(PInvoke.WS_EX_TOOLWINDOW | PInvoke.WS_EX_NOACTIVATE, dispatcher, nint.Zero, PInvoke.WS_POPUP, 0, 0, 0, 0, nint.Zero, nint.Zero, instance, state);

        return hWnd == nint.Zero ? throw new Win32Exception(Marshal.GetLastPInvokeError(), "Creating the popup dispatcher window failed") : hWnd;
    }

    private static nint Register(string className, nint wndProc, uint style, bool useArrowCursor)
    {
        var name = Marshal.StringToHGlobalUni(className);
        var wndClassEx = new WNDCLASSEX
        {
            cbSize = (uint)Unsafe.SizeOf<WNDCLASSEX>(),
            lpfnWndProc = wndProc,
            hInstance = curHInstance,
            lpszClassName = name,
            hbrBackground = nint.Zero,
            hCursor = useArrowCursor ? ArrowCursor : nint.Zero,
            style = style
        };

        if (PInvoke.RegisterClassEx(ref wndClassEx) == 0)
        {
            var error = Marshal.GetLastPInvokeError();
            Marshal.FreeHGlobal(name);
            throw new Win32Exception(error, $"Registering the window class {className} failed");
        }

        return name;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint PopupWndProc(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        if (msg == PInvoke.WM_NCCREATE)
        {
            PInvoke.SetWindowLongPtr(hWnd, PInvoke.GWLP_USERDATA, Marshal.ReadIntPtr(lParam));
            return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
        }

        var state = PInvoke.GetWindowLongPtr(hWnd, PInvoke.GWLP_USERDATA);
        if (state == nint.Zero) return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);

        var window = (PopupWindow)GCHandle.FromIntPtr(state).Target!;

        try
        {
            return window.HandleMessage(hWnd, msg, wParam, lParam);
        }
        catch (Exception ex)
        {
            PopupThread.Fail(ex, window.Owner);
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint ShadowWndProc(nint hWnd, uint msg, nint wParam, nint lParam) => msg == PInvoke.WM_NCHITTEST ? PInvoke.HTTRANSPARENT : PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint DispatcherWndProc(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        if (msg == PInvoke.WM_NCCREATE)
        {
            PInvoke.SetWindowLongPtr(hWnd, PInvoke.GWLP_USERDATA, Marshal.ReadIntPtr(lParam));
            return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);
        }

        var state = PInvoke.GetWindowLongPtr(hWnd, PInvoke.GWLP_USERDATA);
        if (state == nint.Zero) return PInvoke.DefWindowProc(hWnd, msg, wParam, lParam);

        try
        {
            var thread = (PopupThread)GCHandle.FromIntPtr(state).Target!;
            return thread.HandleDispatcherMessage(hWnd, msg, wParam, lParam);
        }
        catch (Exception ex)
        {
            PopupThread.Fail(ex);
            return 0;
        }
    }
}