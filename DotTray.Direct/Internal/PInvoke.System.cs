namespace DotTray.Direct.Internal;

using System.Runtime.InteropServices;

internal static partial class PInvoke
{
    public const uint SPI_GETNONCLIENTMETRICS = 0x0029;
    public const uint SPI_GETHIGHCONTRAST = 0x0042;
    public const uint SPI_GETWHEELSCROLLLINES = 0x0068;
    public const uint HCF_HIGHCONTRASTON = 0x00000001;
    public const uint LAYOUT_RTL = 0x00000001;

    public const int WM_THEMECHANGED = 0x031A;
    public const int WM_SYSCOLORCHANGE = 0x0015;

    public const int COLOR_MENUTEXT = 7;
    public const int COLOR_HIGHLIGHT = 13;
    public const int COLOR_HIGHLIGHTTEXT = 14;
    public const int COLOR_GRAYTEXT = 17;
    public const int COLOR_MENU = 4;

    [LibraryImport(User32, EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static unsafe partial bool SystemParametersInfo(uint uiAction, uint uiParam, void* pvParam, uint fWinIni);

    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static unsafe partial bool SystemParametersInfoForDpi(uint uiAction, uint uiParam, void* pvParam, uint fWinIni, uint dpi);

    [LibraryImport(User32, SetLastError = true)]
    public static partial uint GetSysColor(int nIndex);

    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetProcessDefaultLayout(out uint pdwDefaultLayout);

    [LibraryImport(User32, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DestroyIcon(nint hIcon);
}
