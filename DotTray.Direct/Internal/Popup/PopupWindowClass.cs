namespace DotTray.Direct.Internal.Popup;

using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

internal static unsafe class PopupWindowClass
{
    public static nint ArrowCursor { get; } = PInvoke.LoadCursor(nint.Zero, PInvoke.IDC_ARROW);

    private static readonly WindowClass PopupClass = new WindowClass($"{nameof(DotTray)}.{nameof(Direct)}.PopupMenu", &PopupWndProc, ArrowCursor);
    private static readonly WindowClass ShadowClass = new WindowClass($"{nameof(DotTray)}.{nameof(Direct)}.PopupShadow", &ShadowWndProc);
    private static readonly WindowClass DispatcherClass = new WindowClass($"{nameof(DotTray)}.{nameof(Direct)}.PopupDispatcher", &DispatcherWndProc);

    public static nint CreatePopupWindow(nint state, uint exStyle, int x, int y, nint ownerHWnd)
    {
        var hWnd = PInvoke.CreateWindowEx(
            exStyle,
            PopupClass.Ensure(), nint.Zero,
            PInvoke.WS_CLIPCHILDREN | PInvoke.WS_CLIPSIBLINGS | PInvoke.WS_POPUP,
            x, y, 1, 1,
            ownerHWnd, nint.Zero, WindowClass.HInstance, state);

        return hWnd == nint.Zero ? throw new Win32Exception(Marshal.GetLastPInvokeError(), "Creating the popup window failed") : hWnd;
    }

    public static nint CreateShadowWindow()
    {
        var hWnd = PInvoke.CreateWindowEx(
            PInvoke.WS_EX_TOOLWINDOW | PInvoke.WS_EX_TOPMOST | PInvoke.WS_EX_NOACTIVATE | PInvoke.WS_EX_NOREDIRECTIONBITMAP | PInvoke.WS_EX_LAYERED | PInvoke.WS_EX_TRANSPARENT,
            ShadowClass.Ensure(), nint.Zero,
            PInvoke.WS_POPUP,
            0, 0, 1, 1,
            nint.Zero, nint.Zero, WindowClass.HInstance, nint.Zero);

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
        var hWnd = PInvoke.CreateWindowEx(PInvoke.WS_EX_TOOLWINDOW | PInvoke.WS_EX_NOACTIVATE, DispatcherClass.Ensure(), nint.Zero, PInvoke.WS_POPUP, 0, 0, 0, 0, nint.Zero, nint.Zero, WindowClass.HInstance, state);

        return hWnd == nint.Zero ? throw new Win32Exception(Marshal.GetLastPInvokeError(), "Creating the popup dispatcher window failed") : hWnd;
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