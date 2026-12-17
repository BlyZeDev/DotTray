namespace DotTray;

/// <summary>
/// Handles the interactions with a <see cref="NotifyIcon"/>, eg. by showing a menu
/// </summary>
public interface INotifyIconHandler
{
    /// <summary>
    /// Called for every interaction, directly after <see cref="NotifyIcon.Interacted"/>
    /// </summary>
    /// <param name="owner">The icon that was interacted with</param>
    /// <param name="args">The interaction</param>
    void HandleInteraction(NotifyIcon owner, NotifyIconInteractedEventArgs args);
}