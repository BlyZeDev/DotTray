namespace DotTray.Direct.Interaction;

/// <summary>
/// The mouse wheel was turned while the pointer is on an item
/// </summary>
public sealed record MouseWheel : MouseInteraction
{
    /// <summary>
    /// The distance the wheel was turned, a multiple of 120 for one notch, positive when turned away from the user or to the right
    /// </summary>
    public required int Delta { get; init; }

    /// <summary>
    /// <see langword="true"/> if the wheel is a horizontal one, otherwise <see langword="false"/>
    /// </summary>
    public required bool IsHorizontal { get; init; }
}