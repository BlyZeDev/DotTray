namespace DotTray.Direct.Interaction;

/// <summary>
/// The pointer entered an item
/// </summary>
/// <remarks>
/// The default action is opening the submenu of the item after the delay of the system, if it has one
/// </remarks>
public sealed record MouseEntered : MouseInteraction;