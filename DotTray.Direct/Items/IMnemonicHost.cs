namespace DotTray.Direct.Items;

/// <summary>
/// Implemented by items that can be activated with a key while their menu is open
/// </summary>
/// <remarks>
/// The menu compares the pressed character with the <see cref="AccessKey"/> of its items, ignoring the case. A single match is activated, several matches get the focus in turn.<br/>
/// Items underline their access key while <see cref="Context.DrawingContext.MnemonicsVisible"/> is <see langword="true"/>
/// </remarks>
public interface IMnemonicHost : IInteractive
{
    /// <summary>
    /// The key that activates the item, or <see langword="null"/> for none
    /// </summary>
    char? AccessKey { get; }
}