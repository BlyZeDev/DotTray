namespace DotTray;

using DotTray.Internal;
using DotTray.Internal.Models;
using System;

/// <summary>
/// A balloon notification, shown with <see cref="NotifyIcon.ShowBalloon(BalloonNotification)"/>
/// </summary>
public sealed record BalloonNotification
{
    /// <summary>
    /// The maximum length of <see cref="Title"/>
    /// </summary>
    public const int MaxTitleLength = NOTIFYICONDATA.SZINFOTITLE_LENGTH - 1;

    /// <summary>
    /// The maximum length of <see cref="Message"/>
    /// </summary>
    public const int MaxMessageLength = NOTIFYICONDATA.SZINFO_LENGTH - 1;

    /// <summary>
    /// The title, truncated to <see cref="MaxTitleLength"/> characters
    /// </summary>
    public required string Title
    {
        get;
        init => field = NativeString.Truncate(value, MaxTitleLength);
    }

    /// <summary>
    /// The message, truncated to <see cref="MaxMessageLength"/> characters
    /// </summary>
    /// <exception cref="ArgumentException">The message is empty</exception>
    public required string Message
    {
        get;
        init
        {
            ArgumentException.ThrowIfNullOrEmpty(value);
            field = NativeString.Truncate(value, MaxMessageLength);
        }
    }

    /// <summary>
    /// The icon next to the title, <see cref="BalloonNotificationIcon.None"/> by default
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public BalloonNotificationIcon Icon
    {
        get;
        init => field = Enum.IsDefined(value) ? value : throw new ArgumentOutOfRangeException(nameof(value), value, $"The value is not a defined {nameof(BalloonNotificationIcon)}");
    } = BalloonNotificationIcon.None;

    /// <summary>
    /// Whether no sound is played
    /// </summary>
    public bool NoSound { get; init; } = false;

    /// <summary>
    /// Whether the balloon is not shown while the user is in quiet time
    /// </summary>
    public bool RespectQuietTime { get; init; } = false;

    /// <summary>
    /// Whether the balloon is discarded if it can't be shown right away
    /// </summary>
    public bool Realtime { get; init; } = false;
}