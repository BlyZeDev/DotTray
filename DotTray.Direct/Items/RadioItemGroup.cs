namespace DotTray.Direct.Items;
/// <summary>
/// A group of <see cref="RadioItem"/>, of which at most one is checked
/// </summary>
/// <remarks>
/// Items join by setting <see cref="RadioItem.Group"/> or with <see cref="Add(RadioItem)"/>. A group can span several menus, eg. a submenu
/// </remarks>
public sealed class RadioItemGroup
{
    private readonly Lock _syncRoot;
    private readonly HashSet<RadioItem> _items;

    private RadioItem? selected;

    /// <summary>
    /// The checked item, or <see langword="null"/> for none
    /// </summary>
    public RadioItem? SelectedItem
    {
        get
        {
            lock (_syncRoot)
            {
                return selected;
            }
        }
    }

    /// <summary>
    /// A snapshot of the items of the group
    /// </summary>
    public IReadOnlyList<RadioItem> Items
    {
        get
        {
            lock (_syncRoot)
            {
                return _items.ToArray();
            }
        }
    }

    /// <summary>
    /// Raised when the selection changed, with the checked item or <see langword="null"/>
    /// </summary>
    /// <remarks>
    /// Raised on the thread that changed the selection, the popup thread when the user selects an item
    /// </remarks>
    public event Action<RadioItem?>? SelectionChanged;

    /// <summary>
    /// Creates an empty group
    /// </summary>
    public RadioItemGroup()
    {
        _syncRoot = new Lock();
        _items = new HashSet<RadioItem>(ReferenceEqualityComparer.Instance);
    }

    /// <summary>
    /// Adds <paramref name="item"/> and removes it from its previous group
    /// </summary>
    /// <remarks>
    /// A checked item becomes the selected item
    /// </remarks>
    /// <param name="item">The item</param>
    public void Add(RadioItem item) => item.Group = this;

    /// <summary>
    /// Removes and unchecks <paramref name="item"/>
    /// </summary>
    /// <param name="item">The item</param>
    /// <returns>Whether the item was part of the group</returns>
    public bool Remove(RadioItem item)
    {
        if (!ReferenceEquals(item.Group, this)) return false;

        item.Group = null;
        return true;
    }

    /// <summary>
    /// Unchecks the selected item
    /// </summary>
    public void ClearSelection()
    {
        RadioItem? previous;

        lock (_syncRoot)
        {
            previous = selected;
            selected = null;
        }

        if (previous is null) return;

        previous.ApplyChecked(false);
        SelectionChanged?.Invoke(null);
    }

    internal void Attach(RadioItem item)
    {
        lock (_syncRoot)
        {
            _items.Add(item);
        }

        if (item.IsChecked) Select(item);
    }

    internal void Detach(RadioItem item)
    {
        bool wasSelected;

        lock (_syncRoot)
        {
            _items.Remove(item);

            wasSelected = ReferenceEquals(selected, item);
            if (wasSelected) selected = null;
        }

        if (!wasSelected) return;

        item.ApplyChecked(false);
        SelectionChanged?.Invoke(null);
    }

    internal void Select(RadioItem item)
    {
        RadioItem? previous;

        lock (_syncRoot)
        {
            if (!_items.Contains(item) || ReferenceEquals(selected, item)) return;

            previous = selected;
            selected = item;
        }

        previous?.ApplyChecked(false);
        item.ApplyChecked(true);

        SelectionChanged?.Invoke(item);
    }

    internal void Deselect(RadioItem item)
    {
        lock (_syncRoot)
        {
            if (!ReferenceEquals(selected, item)) return;

            selected = null;
        }

        item.ApplyChecked(false);
        SelectionChanged?.Invoke(null);
    }
}