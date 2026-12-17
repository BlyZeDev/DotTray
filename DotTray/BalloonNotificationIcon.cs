namespace DotTray;

using DotTray.Internal;

/// <summary>
/// The icon of a <see cref="BalloonNotification"/>
/// </summary>
public enum BalloonNotificationIcon : uint
{
    /// <summary>No icon</summary>
    None = PInvoke.NIIF_NONE,
    /// <summary>An information icon</summary>
    Info = PInvoke.NIIF_INFO,
    /// <summary>A warning icon</summary>
    Warning = PInvoke.NIIF_WARNING,
    /// <summary>An error icon</summary>
    Error = PInvoke.NIIF_ERROR,
    /// <summary>The icon of the <see cref="NotifyIcon"/></summary>
    User = PInvoke.NIIF_USER
}