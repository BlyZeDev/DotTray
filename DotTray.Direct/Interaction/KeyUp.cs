namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;

/// <summary>
/// A key was released while an item has the focus
/// </summary>
public sealed record KeyUp : ItemInteraction
{
    /// <summary>
    /// The key that was released
    /// </summary>
    public required Key Key
    {
        get;
        init => field = Ensure.EnumIsValid(value);
    }
}