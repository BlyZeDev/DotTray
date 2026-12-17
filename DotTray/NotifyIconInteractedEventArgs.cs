namespace DotTray;

/// <summary>
/// The arguments of <see cref="NotifyIcon.Interacted"/>
/// </summary>
public sealed record NotifyIconInteractedEventArgs
{
    /// <summary>
    /// The type of interaction
    /// </summary>
    public required IconInteractionType Type { get; init; }
    /// <summary>
    /// The screen position of the cursor when the interaction happened
    /// </summary>
    public required MousePosition MousePosition { get; init; }
}