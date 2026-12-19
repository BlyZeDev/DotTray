namespace DotTray.Internal;

internal static class IconMetrics
{
    private const uint BaseDpi = 96;

    /// <summary>
    /// The size of the icon in the notification area, for the current scaling of the taskbar's monitor
    /// </summary>
    public static int SmallIconSize => GetSize(PInvoke.SM_CXSMICON, 16);

    /// <summary>
    /// The size of a large icon, eg. in a balloon, for the current scaling of the taskbar's monitor
    /// </summary>
    public static int LargeIconSize => GetSize(PInvoke.SM_CXICON, 32);

    private static int GetSize(int metric, int fallback)
    {
        var previous = PInvoke.SetThreadDpiAwarenessContext(PInvoke.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

        try
        {
            var size = PInvoke.GetSystemMetricsForDpi(metric, GetTaskbarDpi());
            return size > 0 ? size : fallback;
        }
        finally
        {
            if (previous != nint.Zero) _ = PInvoke.SetThreadDpiAwarenessContext(previous);
        }
    }

    private static uint GetTaskbarDpi()
    {
        var taskbar = PInvoke.FindWindow("Shell_TrayWnd", null);

        if (taskbar != nint.Zero)
        {
            var monitor = PInvoke.MonitorFromWindow(taskbar, PInvoke.MONITOR_DEFAULTTOPRIMARY);
            if (monitor != nint.Zero && PInvoke.GetDpiForMonitor(monitor, PInvoke.MDT_EFFECTIVE_DPI, out var dpi, out _) >= 0 && dpi > 0) return dpi;
        }

        var system = PInvoke.GetDpiForSystem();
        return system > 0 ? system : BaseDpi;
    }
}