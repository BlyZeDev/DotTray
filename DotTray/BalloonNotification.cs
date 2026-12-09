namespace DotTray;

using DotTray.Internal;
using DotTray.Internal.Models;
using System;

/// <summary>
/// Represents a balloon message that can be shown using <see cref="NotifyIcon{THandler}.ShowBalloon(BalloonNotification)"/>
/// </summary>
public sealed record BalloonNotification
{
    /// <summary>
    /// The maximum length of <see cref="Title"/>, longer texts are truncated
    /// </summary>
    public const int MaxTitleLength = NOTIFYICONDATA.SZINFOTITLE_LENGTH - 1;

    /// <summary>
    /// The maximum length of <see cref="Message"/>, longer texts are truncated
    /// </summary>
    public const int MaxMessageLength = NOTIFYICONDATA.SZINFO_LENGTH - 1;

    /// <summary>
    /// The title of the notification
    /// </summary>
    /// <remarks>
    /// This is truncated to <see cref="MaxTitleLength"/> characters
    /// </remarks>
    public required string Title
    {
        get;
        init => field = NativeString.Truncate(value, MaxTitleLength);
    }

    /// <summary>
    /// The message of the notification
    /// </summary>
    /// <remarks>
    /// This is truncated to <see cref="MaxMessageLength"/> characters. It must not be empty, because Windows treats an empty message as "remove the balloon"
    /// </remarks>
    /// <exception cref="ArgumentException"></exception>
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
    /// The icon of the notification
    /// </summary>
    /// <remarks>
    /// The default is <see cref="BalloonNotificationIcon.None"/>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public BalloonNotificationIcon Icon
    {
        get;
        init => field = Enum.IsDefined(value) ? value : throw new ArgumentOutOfRangeException(nameof(value), value, $"The value is not a defined {nameof(BalloonNotificationIcon)}");
    } = BalloonNotificationIcon.None;

    /// <summary>
    /// <see langword="true"/> if no sound should be played, otherwise <see langword="false"/>
    /// </summary>
    /// <remarks>
    /// The default is <see langword="false"/>
    /// </remarks>
    public bool NoSound { get; init; } = false;

    /// <summary>
    /// <see langword="true"/> if the notification should not be shown while the user is in quiet time, otherwise <see langword="false"/>
    /// </summary>
    /// <remarks>
    /// The default is <see langword="false"/>
    /// </remarks>
    public bool RespectQuietTime { get; init; } = false;

    /// <summary>
    /// <see langword="true"/> if the notification should be discarded when it can't be shown immediately, otherwise <see langword="false"/>
    /// </summary>
    /// <remarks>
    /// The default is <see langword="false"/>
    /// </remarks>
    public bool Realtime { get; init; } = false;
}