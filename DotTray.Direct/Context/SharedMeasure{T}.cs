namespace DotTray.Direct.Context;

using DotTray.Direct.Items;

/// <summary>
/// A value combined over the items of a menu, like the widest icon, computed once per layout
/// </summary>
/// <remarks>
/// Store it in a <see langword="static readonly"/> field and read it with <see cref="ContextBase.GetShared{T}(SharedMeasure{T})"/> while measuring and drawing. The helpers in <see cref="SharedMeasure"/> cover the common cases
/// </remarks>
/// <typeparam name="T">The type of the value</typeparam>
public sealed class SharedMeasure<T>
{
    private readonly Func<MenuItemBase, bool>? _includes;
    private readonly Func<MenuItemBase, MeasuringContext, T> _measure;
    private readonly Func<T, T, T> _combine;
    private readonly T _empty;

    internal SharedMeasure(Func<MenuItemBase, bool>? includes, Func<MenuItemBase, MeasuringContext, T> measure, Func<T, T, T> combine, T empty)
    {
        _includes = includes;
        _measure = measure;
        _combine = combine;
        _empty = empty;
    }

    /// <summary>
    /// Creates a value combined over every item of a menu
    /// </summary>
    /// <param name="measure">Measures the value of one item</param>
    /// <param name="combine">Combines two values</param>
    /// <param name="empty">The value of a menu without items</param>
    public SharedMeasure(Func<MenuItemBase, MeasuringContext, T> measure, Func<T, T, T> combine, T empty) : this(null, measure, combine, empty) { }

    internal T Compute(ReadOnlySpan<MenuItemBase> items, MeasuringContext context)
    {
        var result = _empty;
        var any = false;

        foreach (var item in items)
        {
            if (_includes is not null && !_includes(item)) continue;

            var value = _measure(item, context);
            result = any ? _combine(result, value) : value;
            any = true;
        }

        return result;
    }
}