namespace DotTray.Direct.Interaction;

/// <summary>
/// The modifier keys that are held down
/// </summary>
/// <remarks>
/// This enum has flags
/// </remarks>
[Flags]
public enum KeyModifiers
{
    /// <summary>No modifier key is held down</summary>
    None = 0,
    /// <summary>A Shift key is held down</summary>
    Shift = 1 << 0,
    /// <summary>A Ctrl key is held down</summary>
    Control = 1 << 1,
    /// <summary>An Alt key is held down</summary>
    Alt = 1 << 2,
    /// <summary>A Windows logo key is held down</summary>
    Windows = 1 << 3
}