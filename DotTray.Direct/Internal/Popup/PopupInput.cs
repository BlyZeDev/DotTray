namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Interaction;

internal static class PopupInput
{
    private const int MK_LBUTTON = 0x0001;
    private const int MK_RBUTTON = 0x0002;
    private const int MK_MBUTTON = 0x0010;
    private const int MK_XBUTTON1 = 0x0020;
    private const int MK_XBUTTON2 = 0x0040;

    public static KeyModifiers GetModifiers()
    {
        var modifiers = KeyModifiers.None;

        if (IsDown(PInvoke.VK_SHIFT)) modifiers |= KeyModifiers.Shift;
        if (IsDown(PInvoke.VK_CONTROL)) modifiers |= KeyModifiers.Control;
        if (IsDown(PInvoke.VK_MENU)) modifiers |= KeyModifiers.Alt;
        if (IsDown(PInvoke.VK_LWIN) || IsDown(PInvoke.VK_RWIN)) modifiers |= KeyModifiers.Windows;

        return modifiers;
    }

    public static MouseButtons GetButtons(nint keyState)
    {
        var state = (int)(keyState.ToInt64() & 0xFFFF);
        var buttons = MouseButtons.None;

        if ((state & MK_LBUTTON) != 0) buttons |= MouseButtons.Left;
        if ((state & MK_RBUTTON) != 0) buttons |= MouseButtons.Right;
        if ((state & MK_MBUTTON) != 0) buttons |= MouseButtons.Middle;
        if ((state & MK_XBUTTON1) != 0) buttons |= MouseButtons.X1;
        if ((state & MK_XBUTTON2) != 0) buttons |= MouseButtons.X2;

        return buttons;
    }

    public static MouseButtons GetChangedButton(uint msg, nint wParam)
    {
        switch (msg)
        {
            case PInvoke.WM_LBUTTONDOWN or PInvoke.WM_LBUTTONUP: return MouseButtons.Left;
            case PInvoke.WM_RBUTTONDOWN or PInvoke.WM_RBUTTONUP: return MouseButtons.Right;
            case PInvoke.WM_MBUTTONDOWN or PInvoke.WM_MBUTTONUP: return MouseButtons.Middle;
            case PInvoke.WM_XBUTTONDOWN or PInvoke.WM_XBUTTONUP:
                var button = (int)((wParam.ToInt64() >> 16) & 0xFFFF);
                return button == 1 ? MouseButtons.X1 : button == 2 ? MouseButtons.X2 : MouseButtons.None;
        }

        return MouseButtons.None;
    }

    public static bool IsButtonDown(uint msg) => msg is PInvoke.WM_LBUTTONDOWN or PInvoke.WM_RBUTTONDOWN or PInvoke.WM_MBUTTONDOWN or PInvoke.WM_XBUTTONDOWN;

    public static bool IsRepeat(nint lParam) => ((lParam.ToInt64() >> 30) & 1) != 0;

    public static bool KeyboardCuesAlwaysVisible() => PInvoke.SystemParametersInfo(PInvoke.SPI_GETKEYBOARDCUES, 0, out var value, 0) && value != 0;

    public static bool AnimationsEnabled() => !PInvoke.SystemParametersInfo(PInvoke.SPI_GETCLIENTAREAANIMATION, 0, out var value, 0) || value != 0;

    private static bool IsDown(int virtualKey) => PInvoke.GetKeyState(virtualKey) < 0;
}