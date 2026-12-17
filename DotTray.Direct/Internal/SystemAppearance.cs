namespace DotTray.Direct.Internal;

using DotTray.Direct.Coloring;
using DotTray.Direct.Internal.Models;
using DotTray.Direct.Styling;
using Microsoft.Win32;
using System.Runtime.CompilerServices;

internal sealed record SystemAppearance(
    SystemTheme Theme,
    string MenuFontFamily,
    float MenuFontSize,
    int MenuFontWeight,
    Rgba MenuColor,
    Rgba MenuTextColor,
    Rgba HighlightColor,
    Rgba HighlightTextColor,
    Rgba GrayTextColor)
{
    private const string FallbackFontFamily = "Segoe UI";
    private const float FallbackFontSize = 12f;
    private const int FallbackFontWeight = 400;
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public static SystemAppearance Read()
    {
        var (family, size, weight) = ReadMenuFont();

        return new SystemAppearance(
            ReadTheme(),
            family,
            size,
            weight,
            ReadColor(PInvoke.COLOR_MENU),
            ReadColor(PInvoke.COLOR_MENUTEXT),
            ReadColor(PInvoke.COLOR_HIGHLIGHT),
            ReadColor(PInvoke.COLOR_HIGHLIGHTTEXT),
            ReadColor(PInvoke.COLOR_GRAYTEXT));
    }

    public static FlowDirection ReadFlowDirection()
        => PInvoke.GetProcessDefaultLayout(out var layout) && (layout & PInvoke.LAYOUT_RTL) != 0 ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    private static unsafe SystemTheme ReadTheme()
    {
        var contrast = new HIGHCONTRASTW
        {
            cbSize = (uint)Unsafe.SizeOf<HIGHCONTRASTW>()
        };

        if (PInvoke.SystemParametersInfo(PInvoke.SPI_GETHIGHCONTRAST, contrast.cbSize, &contrast, 0) && (contrast.dwFlags & PInvoke.HCF_HIGHCONTRASTON) != 0) return SystemTheme.HighContrast;

        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey))
            {
                return key?.GetValue("SystemUsesLightTheme") is int light && light == 0 ? SystemTheme.Dark : SystemTheme.Light;
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or IOException or UnauthorizedAccessException)
        {
            return SystemTheme.Light;
        }
    }

    private static unsafe (string Family, float Size, int Weight) ReadMenuFont()
    {
        var metrics = new NONCLIENTMETRICSW
        {
            cbSize = (uint)Unsafe.SizeOf<NONCLIENTMETRICSW>()
        };

        bool read;
        try
        {
            read = PInvoke.SystemParametersInfoForDpi(PInvoke.SPI_GETNONCLIENTMETRICS, metrics.cbSize, &metrics, 0, 96);
        }
        catch (EntryPointNotFoundException)
        {
            read = false;
        }

        if (!read) return (FallbackFontFamily, FallbackFontSize, FallbackFontWeight);

        var font = metrics.lfMenuFont;
        var family = new string(font.lfFaceName);
        var end = family.IndexOf('\0');
        if (end >= 0) family = family[..end];

        var size = Math.Abs(font.lfHeight);
        if (string.IsNullOrWhiteSpace(family) || size == 0) return (FallbackFontFamily, FallbackFontSize, FallbackFontWeight);

        return (family, size, font.lfWeight > 0 ? font.lfWeight : FallbackFontWeight);
    }

    private static Rgba ReadColor(int index)
    {
        var color = PInvoke.GetSysColor(index);
        return new Rgba((byte)(color & 0xFF), (byte)((color >> 8) & 0xFF), (byte)((color >> 16) & 0xFF));
    }
}
