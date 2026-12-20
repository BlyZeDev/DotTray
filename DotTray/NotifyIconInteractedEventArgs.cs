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
    /// <summary>
    /// Whether the interaction came from the keyboard, which is the case for <see cref="IconInteractionType.KeySelect"/> and for a <see cref="IconInteractionType.ContextMenu"/> opened with Shift+F10 or the menu key
    /// </summary>
    /// <remarks>
    /// <see cref="MousePosition"/> is the position of the icon then
    /// </remarks>
    public bool FromKeyboard { get; init; }
}