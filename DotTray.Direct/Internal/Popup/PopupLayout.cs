namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Context;
using DotTray.Direct.Items;
using DotTray.Direct.Primitives;

internal sealed class PopupLayout
{
    public static PopupLayout Empty { get; } = new PopupLayout(Dim.Empty, [], ItemColumns.None);

    private readonly ItemLayout[] _items;

    public Dim Size { get; }

    public ReadOnlySpan<ItemLayout> Items => _items;

    public ItemColumns Columns { get; }

    private PopupLayout(Dim size, ItemLayout[] items, ItemColumns columns)
    {
        Size = size;
        _items = items;
        Columns = columns;
    }

    public static PopupLayout Measure(ReadOnlySpan<MenuItemBase> items, MeasuringContext measuring, int padding)
    {
        var columns = ItemColumns.None;

        for (var i = 0; i < items.Length; i++)
        {
            columns = ItemColumns.Max(columns, items[i].MeasureColumns(measuring));
        }

        measuring.LeadingColumnWidth = Math.Max(0, columns.Leading);
        measuring.TrailingColumnWidth = Math.Max(0, columns.Trailing);

        var maxWidth = 0;
        Span<int> heights = items.Length > 16 ? new int[items.Length] : stackalloc int[items.Length];

        for (var i = 0; i < items.Length; i++)
        {
            var size = items[i].Measure(measuring);

            heights[i] = Math.Max(0, size.Height);
            maxWidth = Math.Max(maxWidth, size.Width);
        }

        var layout = new ItemLayout[items.Length];
        var itemTop = padding;

        for (var i = 0; i < items.Length; i++)
        {
            layout[i] = new ItemLayout
            {
                Item = items[i],
                Bounds = new Rect(padding, itemTop, maxWidth, heights[i]),
                Interactive = items[i] as IInteractive,
                Mnemonic = items[i] as IMnemonicHost
            };

            itemTop += heights[i];
        }

        return new PopupLayout(new Dim(maxWidth + padding * 2, itemTop + padding), layout, new ItemColumns(measuring.LeadingColumnWidth, measuring.TrailingColumnWidth));
    }

    public int IndexOf(MenuItemBase? item)
    {
        if (item is null) return -1;

        for (var i = 0; i < _items.Length; i++)
        {
            if (ReferenceEquals(_items[i].Item, item)) return i;
        }

        return -1;
    }
}
