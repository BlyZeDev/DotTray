namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Context;
using DotTray.Direct.Internal.Rendering;
using DotTray.Direct.Items;
using DotTray.Direct.Styling;

internal sealed class SharedValues
{
    private readonly MenuItemBase[] _items;
    private readonly DirectSurface _surface;
    private readonly PopupStyle _style;
    private readonly List<Entry> _entries;

    public SharedValues(MenuItemBase[] items, DirectSurface surface, PopupStyle style)
    {
        _items = items;
        _surface = surface;
        _style = style;
        _entries = [];
    }

    public T Get<T>(SharedMeasure<T> measure, ContextBase requester)
    {
        foreach (var entry in _entries)
        {
            if (!ReferenceEquals(entry.Measure, measure)) continue;
            if (entry.Computing) throw new InvalidOperationException("A shared measure depends on itself");

            return (T)entry.Value!;
        }

        var added = new Entry(measure);
        _entries.Add(added);

        var measuring = requester as MeasuringContext ?? new MeasuringContext(_surface, _style, this);

        try
        {
            added.Value = measure.Compute(_items, measuring);
            added.Computing = false;

            return (T)added.Value!;
        }
        catch
        {
            _entries.Remove(added);
            throw;
        }
        finally
        {
            if (!ReferenceEquals(measuring, requester)) measuring.End();
        }
    }

    private sealed class Entry(object measure)
    {
        public object Measure { get; } = measure;

        public object? Value { get; set; }

        public bool Computing { get; set; } = true;
    }
}