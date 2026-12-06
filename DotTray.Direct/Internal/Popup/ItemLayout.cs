namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Items;
using DotTray.Direct.Primitives;

internal readonly record struct ItemLayout
{
    public required MenuItemBase Item { get; init; }

    public required Rect Bounds { get; init; }

    public IInteractive? Interactive { get; init; }

    public IMnemonicHost? Mnemonic { get; init; }
}