namespace DotTray.Internal;

using DotTray.Internal.Models;
using Microsoft.Win32;
using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;

internal static class MenuTheme
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private static readonly Lock SyncRoot = new Lock();

    private static int openMenus;
    private static int previousMode;

    /// <summary>
    /// Applies the theme before a menu is shown
    /// </summary>
    /// <returns>Whether <see cref="Exit"/> has to be called after the menu closed</returns>
    public static bool Enter(nint ownerHWnd)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, PInvoke.Windows10Build1809)) return false;

        var dark = IsWindowsModeDark();

        try
        {
            lock (SyncRoot)
            {
                var entered = false;

                if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, PInvoke.Windows10Build1903))
                {
                    var previous = PInvoke.SetPreferredAppMode(dark ? PInvoke.PreferredAppModeForceDark : PInvoke.PreferredAppModeForceLight);
                    if (openMenus++ == 0) previousMode = previous;

                    entered = true;
                }
                else
                {
                    _ = PInvoke.AllowDarkModeForApp(dark);
                }

                PInvoke.RefreshImmersiveColorPolicyState();
                PInvoke.AllowDarkModeForWindow(ownerHWnd, true);
                PInvoke.FlushMenuThemes();

                return entered;
            }
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }

    /// <summary>
    /// Restores the preferred app mode after the last open menu closed
    /// </summary>
    public static void Exit()
    {
        lock (SyncRoot)
        {
            if (openMenus == 0 || --openMenus > 0) return;

            _ = PInvoke.SetPreferredAppMode(previousMode);
            PInvoke.FlushMenuThemes();
        }
    }

    private static unsafe bool IsWindowsModeDark()
    {
        var contrast = new HIGHCONTRASTW
        {
            cbSize = (uint)Unsafe.SizeOf<HIGHCONTRASTW>()
        };

        if (PInvoke.SystemParametersInfo(PInvoke.SPI_GETHIGHCONTRAST, contrast.cbSize, ref contrast, 0) && (contrast.dwFlags & PInvoke.HCF_HIGHCONTRASTON) != 0) return false;

        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey))
            {
                return key?.GetValue("SystemUsesLightTheme") is int light && light == 0;
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}