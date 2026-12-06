namespace DotTray.Direct.Interaction;

/// <summary>
/// What activated an item with the keyboard
/// </summary>
public enum ActivationSource
{
    /// <summary>The Enter key</summary>
    Enter,
    /// <summary>The Space key</summary>
    Space,
    /// <summary>The access key of the item</summary>
    Mnemonic
}