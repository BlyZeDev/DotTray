namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Internal.Models;
using DotTray.Direct.Primitives;
using System.Runtime.CompilerServices;

internal static class PopupPlacement
{
    public static Rect GetWorkArea(Rect anchor)
    {
        var hMonitor = PInvoke.MonitorFromPoint(new POINT
        {
            X = anchor.X,
            Y = anchor.Y
        }, PInvoke.MONITOR_DEFAULTTONEAREST);

        var monitorInfo = new MONITORINFO
        {
            cbSize = (uint)Unsafe.SizeOf<MONITORINFO>()
        };
        PInvoke.GetMonitorInfo(hMonitor, ref monitorInfo);

        return new Rect(monitorInfo.rcWork.Left, monitorInfo.rcWork.Top, monitorInfo.rcWork.Right - monitorInfo.rcWork.Left, monitorInfo.rcWork.Bottom - monitorInfo.rcWork.Top);
    }

    public static Pos ResolveRoot(Rect anchor, Rect? exclude, int width, int height, Rect workArea, bool rightToLeft)
    {
        int x, y;

        if (exclude.HasValue && (exclude.Value.Right <= workArea.Left || exclude.Value.Left >= workArea.Right))
        {
            x = exclude.Value.Left >= workArea.Right ? exclude.Value.Left - width : exclude.Value.Right;
            y = anchor.Y - height;
            if (y < workArea.Top) y = anchor.Y;

            return ClampToWorkArea(x, y, width, height, workArea);
        }

        x = rightToLeft ? anchor.X - width : anchor.X;
        if (!rightToLeft && x + width > workArea.Right) x = anchor.X - width;
        else if (rightToLeft && x < workArea.Left) x = anchor.X;

        var top = exclude?.Top ?? anchor.Y;
        var bottom = exclude?.Bottom ?? anchor.Y;

        y = top - height;
        if (y < workArea.Top) y = bottom;

        return ClampToWorkArea(x, y, width, height, workArea);
    }

    public static Pos ResolveSubmenu(Rect anchor, int width, int height, Rect workArea, IReadOnlyCollection<Rect> obstacles, bool rightToLeft)
    {
        var y = anchor.Top;
        if (y + height > workArea.Bottom) y = anchor.Bottom - height;
        if (y < workArea.Top) y = workArea.Top;

        var rightX = anchor.Right;
        var leftX = anchor.Left - width;

        var (firstX, secondX) = rightToLeft ? (leftX, rightX) : (rightX, leftX);

        var firstFits = firstX >= workArea.Left && firstX + width <= workArea.Right;
        var secondFits = secondX >= workArea.Left && secondX + width <= workArea.Right;

        var firstOverlaps = firstFits ? CountOverlaps(new Rect(firstX, y, width, height), obstacles) : -1;
        var secondOverlaps = secondFits ? CountOverlaps(new Rect(secondX, y, width, height), obstacles) : -1;

        int x;
        if (firstFits && firstOverlaps == 0) x = firstX;
        else if (secondFits && secondOverlaps == 0) x = secondX;
        else if (firstFits && secondFits) x = firstOverlaps <= secondOverlaps ? firstX : secondX;
        else if (firstFits) x = firstX;
        else if (secondFits) x = secondX;
        else x = firstX;

        return ClampToWorkArea(x, y, width, height, workArea);
    }

    private static int CountOverlaps(Rect rect, IReadOnlyCollection<Rect> obstacles)
    {
        var count = 0;
        foreach (var obstacle in obstacles)
        {
            if (rect.Left < obstacle.Right && rect.Right > obstacle.Left && rect.Top < obstacle.Bottom && rect.Bottom > obstacle.Top) count++;
        }

        return count;
    }

    private static Pos ClampToWorkArea(int x, int y, int width, int height, Rect workArea)
    {
        x = Math.Clamp(x, workArea.Left, Math.Max(workArea.Left, workArea.Right - width));
        y = Math.Clamp(y, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - height));

        return new Pos(x, y);
    }
}