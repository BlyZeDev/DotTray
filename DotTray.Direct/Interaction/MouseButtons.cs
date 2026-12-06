namespace DotTray.Direct.Interaction;

/// <summary>
/// The mouse buttons
/// </summary>
/// <remarks>
/// This enum has flags
/// </remarks>
[Flags]
public enum MouseButtons
{
    /// <summary>No button</summary>
    None = 0,
    /// <summary>The left button</summary>
    Left = 1 << 0,
    /// <summary>The right button</summary>
    Right = 1 << 1,
    /// <summary>The middle button, usually the wheel</summary>
    Middle = 1 << 2,
    /// <summary>The first extended button, usually "back"</summary>
    X1 = 1 << 3,
    /// <summary>The second extended button, usually "forward"</summary>
    X2 = 1 << 4
}