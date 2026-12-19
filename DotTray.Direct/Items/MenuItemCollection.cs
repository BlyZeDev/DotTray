namespace DotTray.Direct.Items;

using System.Collections;

/// <summary>
/// The items of a menu
/// </summary>
public sealed class MenuItemCollection : IReadOnlyList<MenuItemBase>
{
    private readonly PopupMenu _owner;
    private readonly Lock _syncRoot;
    private readonly List<MenuItemBase> _items;

    /// <inheritdoc/>
    public int Count
    {
        get
        {
            lock (_syncRoot)
            {
                return _items.Count;
            }
        }
    }

    /// <summary>
    /// Whether the collection is empty
    /// </summary>
    public bool IsEmpty
    {
        get
        {
            lock (_syncRoot)
            {
                return _items.Count == 0;
            }
        }
    }

    internal event Action? Updated;

    internal event Action? Invalidated;

    internal MenuItemCollection(PopupMenu owner)
    {
        _owner = owner;
        _syncRoot = new Lock();
        _items = [];
    }

    /// <inheritdoc/>
    public MenuItemBase this[int index]
    {
        get
        {
            lock (_syncRoot)
            {
                return _items[index];
            }
        }
    }

    /// <summary>
    /// Gets the item at <paramref name="index"/> as <typeparamref name="TItem"/>
    /// </summary>
    /// <typeparam name="TItem">The type of the item</typeparam>
    /// <param name="index">The index</param>
    /// <returns>The item</returns>
    /// <exception cref="InvalidCastException"></exception>
    public TItem GetAs<TItem>(int index) where TItem : MenuItemBase => (TItem)this[index];

    /// <summary>
    /// The index of <paramref name="item"/>, or -1 if it is not in the collection
    /// </summary>
    /// <param name="item">The item</param>
    /// <returns>The index</returns>
    public int IndexOf(MenuItemBase item)
    {
        lock (_syncRoot)
        {
            return _items.IndexOf(item);
        }
    }

    /// <summary>
    /// Creates an item and adds it to the end
    /// </summary>
    /// <typeparam name="TItem">The type of the item</typeparam>
    /// <param name="configure">Configures the item</param>
    /// <returns>The new item</returns>
    public TItem Add<TItem>(Action<TItem>? configure = null) where TItem : MenuItemBase, new()
    {
        var item = new TItem();
        configure?.Invoke(item);

        return InsertCore(null, item);
    }

    /// <summary>
    /// Creates an item and inserts it at <paramref name="index"/>
    /// </summary>
    /// <typeparam name="TItem">The type of the item</typeparam>
    /// <param name="index">The index</param>
    /// <param name="configure">Configures the item</param>
    /// <returns>The new item</returns>
    public TItem Insert<TItem>(int index, Action<TItem>? configure = null) where TItem : MenuItemBase, new()
    {
        var item = new TItem();
        configure?.Invoke(item);

        return InsertCore(index, item);
    }

    /// <summary>
    /// Moves the item at <paramref name="oldIndex"/> to <paramref name="newIndex"/>
    /// </summary>
    /// <param name="oldIndex">The current index of the item</param>
    /// <param name="newIndex">The new index of the item</param>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public void Move(int oldIndex, int newIndex)
    {
        lock (_syncRoot)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)oldIndex, (uint)_items.Count, nameof(oldIndex));
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)newIndex, (uint)_items.Count, nameof(newIndex));

            if (oldIndex == newIndex) return;

            var item = _items[oldIndex];
            _items.RemoveAt(oldIndex);
            _items.Insert(newIndex, item);
        }

        OnUpdate();
    }

    /// <summary>
    /// Removes <paramref name="item"/>
    /// </summary>
    /// <param name="item">The item</param>
    /// <returns>Whether the item was removed</returns>
    public bool Remove(MenuItemBase item)
    {
        bool removed;

        lock (_syncRoot)
        {
            removed = _items.Remove(item);
        }

        if (!removed) return false;

        Detach(item);

        OnUpdate();
        return true;
    }

    /// <summary>
    /// Removes the item at <paramref name="index"/>
    /// </summary>
    /// <param name="index">The index</param>
    public void RemoveAt(int index)
    {
        MenuItemBase item;

        lock (_syncRoot)
        {
            item = _items[index];
            _items.RemoveAt(index);
        }

        Detach(item);

        OnUpdate();
    }

    /// <summary>
    /// Removes every item that matches <paramref name="predicate"/>
    /// </summary>
    /// <param name="predicate">The condition</param>
    /// <returns>The number of removed items</returns>
    public int RemoveAll(Predicate<MenuItemBase> predicate)
    {
        var removed = new List<MenuItemBase>();

        lock (_syncRoot)
        {
            _items.RemoveAll(item =>
            {
                if (!predicate(item)) return false;

                removed.Add(item);
                return true;
            });
        }

        foreach (var item in removed)
        {
            Detach(item);
        }

        if (removed.Count > 0) OnUpdate();

        return removed.Count;
    }

    /// <summary>
    /// Removes all items
    /// </summary>
    public void Clear()
    {
        List<MenuItemBase> removed;

        lock (_syncRoot)
        {
            removed = [.. _items];
            _items.Clear();
        }

        if (removed.Count == 0) return;

        foreach (var item in removed)
        {
            Detach(item);
        }

        OnUpdate();
    }

    /// <inheritdoc/>
    public IEnumerator<MenuItemBase> GetEnumerator()
    {
        List<MenuItemBase> snapshot;

        lock (_syncRoot)
        {
            snapshot = [.. _items];
        }

        return snapshot.GetEnumerator();
    }

    internal MenuItemBase[] GetSnapshot()
    {
        lock (_syncRoot)
        {
            return [.. _items];
        }
    }

    internal void ReplaceSubmenu(MenuItemBase item, PopupMenu previous, PopupMenu next)
    {
        previous.DetachFromItem();
        next.AttachToItem(_owner, item);

        OnUpdate();
    }

    private TItem InsertCore<TItem>(int? index, TItem item) where TItem : MenuItemBase
    {
        Attach(item);

        try
        {
            lock (_syncRoot)
            {
                if (index.HasValue) _items.Insert(index.Value, item);
                else _items.Add(item);
            }
        }
        catch
        {
            Detach(item);
            throw;
        }

        OnUpdate();

        return item;
    }

    private void Attach(MenuItemBase item)
    {
        item.Owner = this;
        item.Updated += OnUpdate;
        item.Invalidated += OnInvalidate;

        if (item is ISubmenuHost host) host.Submenu.AttachToItem(_owner, item);
    }

    private void Detach(MenuItemBase item)
    {
        item.Updated -= OnUpdate;
        item.Invalidated -= OnInvalidate;
        item.Owner = null;

        if (item is ISubmenuHost host) host.Submenu.DetachFromItem();
    }

    private void OnUpdate() => Updated?.Invoke();

    private void OnInvalidate() => Invalidated?.Invoke();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}