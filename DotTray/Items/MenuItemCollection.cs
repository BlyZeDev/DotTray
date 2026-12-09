namespace DotTray.Items;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

/// <summary>
/// Represents a thread-safe collection of menu items
/// </summary>
/// <remarks>
/// The collection can be changed from any thread, also while the menu is open. An open menu is rebuilt with the new items.<br/>
/// Enumerating returns a snapshot, so changing the collection while enumerating it is allowed
/// </remarks>
public sealed class MenuItemCollection : IList<ItemBase>, IReadOnlyList<ItemBase>
{
    private readonly Lock _syncRoot;
    private readonly List<ItemBase> _items;

    internal event Action? Changed;

    /// <inheritdoc cref="ICollection{T}.Count"/>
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

    bool ICollection<ItemBase>.IsReadOnly => false;

    /// <summary>
    /// Initializes an empty <see cref="MenuItemCollection"/>
    /// </summary>
    public MenuItemCollection()
    {
        _syncRoot = new Lock();
        _items = [];
    }

    /// <inheritdoc cref="IList{T}.this[int]"/>
    public ItemBase this[int index]
    {
        get
        {
            lock (_syncRoot)
            {
                return _items[index];
            }
        }
        set
        {
            ItemBase previous;

            lock (_syncRoot)
            {
                previous = _items[index];
                _items[index] = value;
            }

            Detach(previous);
            Attach(value);
            OnChanged();
        }
    }

    /// <inheritdoc cref="ICollection{T}.Add(T)"/>
    public void Add(ItemBase item)
    {
        lock (_syncRoot)
        {
            _items.Add(item);
        }

        Attach(item);
        OnChanged();
    }

    /// <summary>
    /// Adds all <paramref name="items"/> to the end of the collection, the menu is rebuilt only once
    /// </summary>
    /// <param name="items">The items to add</param>
    public void AddRange(IEnumerable<ItemBase> items)
    {
        var added = items.ToArray();
        if (added.Length == 0) return;

        lock (_syncRoot)
        {
            _items.AddRange(added);
        }

        foreach (var item in added)
        {
            Attach(item);
        }
        OnChanged();
    }

    /// <inheritdoc cref="IList{T}.Insert(int, T)"/>
    public void Insert(int index, ItemBase item)
    {
        lock (_syncRoot)
        {
            _items.Insert(index, item);
        }

        Attach(item);
        OnChanged();
    }

    /// <summary>
    /// Moves the item at <paramref name="oldIndex"/> to <paramref name="newIndex"/>
    /// </summary>
    /// <param name="oldIndex">The index of the item to move</param>
    /// <param name="newIndex">The index the item is moved to</param>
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

        OnChanged();
    }

    /// <inheritdoc cref="ICollection{T}.Remove(T)"/>
    public bool Remove(ItemBase item)
    {
        bool removed;

        lock (_syncRoot)
        {
            removed = _items.Remove(item);
        }

        if (!removed) return false;

        Detach(item);
        OnChanged();

        return true;
    }

    /// <inheritdoc cref="IList{T}.RemoveAt(int)"/>
    public void RemoveAt(int index)
    {
        ItemBase item;

        lock (_syncRoot)
        {
            item = _items[index];
            _items.RemoveAt(index);
        }

        Detach(item);
        OnChanged();
    }

    /// <inheritdoc cref="ICollection{T}.Clear"/>
    public void Clear()
    {
        ItemBase[] removed;

        lock (_syncRoot)
        {
            if (_items.Count == 0) return;

            removed = [.. _items];
            _items.Clear();
        }

        foreach (var item in removed)
        {
            Detach(item);
        }
        OnChanged();
    }

    /// <inheritdoc cref="ICollection{T}.Contains(T)"/>
    public bool Contains(ItemBase item)
    {
        lock (_syncRoot)
        {
            return _items.Contains(item);
        }
    }

    /// <inheritdoc cref="IList{T}.IndexOf(T)"/>
    public int IndexOf(ItemBase item)
    {
        lock (_syncRoot)
        {
            return _items.IndexOf(item);
        }
    }

    /// <inheritdoc cref="ICollection{T}.CopyTo(T[], int)"/>
    public void CopyTo(ItemBase[] array, int arrayIndex)
    {
        lock (_syncRoot)
        {
            _items.CopyTo(array, arrayIndex);
        }
    }

    /// <summary>
    /// Returns an enumerator over a snapshot of the items
    /// </summary>
    /// <returns><see cref="IEnumerator{T}"/></returns>
    public IEnumerator<ItemBase> GetEnumerator() => ((IEnumerable<ItemBase>)GetSnapshot()).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    internal ItemBase[] GetSnapshot()
    {
        lock (_syncRoot)
        {
            return [.. _items];
        }
    }

    private void Attach(ItemBase item)
    {
        if (item is MenuItemBase menuItem) menuItem.Updated += OnChanged;
    }

    private void Detach(ItemBase item)
    {
        if (item is MenuItemBase menuItem) menuItem.Updated -= OnChanged;
    }

    private void OnChanged() => Changed?.Invoke();
}