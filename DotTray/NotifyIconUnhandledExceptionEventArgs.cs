namespace DotTray;

using System;

/// <summary>
/// The arguments of <see cref="NotifyIcon.UnhandledException"/>
/// </summary>
public sealed class NotifyIconUnhandledExceptionEventArgs : EventArgs
{
    /// <summary>
    /// The exception that wasn't handled
    /// </summary>
    public required Exception Exception { get; init; }

    /// <summary>
    /// Whether the exception is handled, set it to <see langword="true"/> to keep the icon running
    /// </summary>
    /// <remarks>
    /// If no handler sets it, the exception is thrown again on the thread it came from, which ends the process
    /// </remarks>
    public bool Handled { get; set; }
}