namespace DotTray.Direct.Interaction;

/// <summary>
/// How an item was activated
/// </summary>
public enum ActivationSource
{
    /// <summary>A left click</summary>
    Mouse,
    /// <summary>The Enter key</summary>
    Enter,
    /// <summary>The Space key</summary>
    Space,
    /// <summary>The access key of the item</summary>
    Mnemonic
}