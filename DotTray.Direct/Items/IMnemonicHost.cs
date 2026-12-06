namespace DotTray.Direct.Items;

/// <summary>
/// Implemented by items that can be activated by pressing a key while their menu is open
/// </summary>
/// <remarks>
/// The menu compares the pressed character with <see cref="AccessKey"/> of the items, ignoring the case.<br/>
/// If only one item matches it is focused and activated, otherwise every key press moves the focus to the next matching item.<br/>
/// Items show their access key by underlining it while <see cref="Context.DrawingContext.MnemonicsVisible"/> is <see langword="true"/>
/// </remarks>
public interface IMnemonicHost : IInteractive
{
    /// <summary>
    /// The key that activates the item, or <see langword="null"/> if it has none
    /// </summary>
    char? AccessKey { get; }
}