namespace DotTray.Items;

/// <summary>
/// A native separator
/// </summary>
public sealed class SeparatorItem : ItemBase
{
    /// <summary>
    /// A shared separator
    /// </summary>
    public static readonly SeparatorItem Instance = new SeparatorItem();

    private SeparatorItem() { }
}