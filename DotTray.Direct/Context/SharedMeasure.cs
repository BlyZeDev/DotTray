namespace DotTray.Direct.Context;

using DotTray.Direct.Items;

/// <summary>
/// Creates common <see cref="SharedMeasure{T}"/> values
/// </summary>
/// <remarks>
/// Only items of type <c>TItem</c> take part, the result for a menu without them is given per method
/// </remarks>
public static class SharedMeasure
{
    /// <summary>
    /// The largest value, 0 without items
    /// </summary>
    /// <typeparam name="TItem">The type of the items that take part</typeparam>
    /// <param name="measure">Measures the value of one item</param>
    /// <returns>The shared measure</returns>
    public static SharedMeasure<int> Max<TItem>(Func<TItem, MeasuringContext, int> measure) where TItem : MenuItemBase
        => Create(measure, Math.Max, 0);

    /// <inheritdoc cref="Max{TItem}(Func{TItem, MeasuringContext, int})"/>
    public static SharedMeasure<float> Max<TItem>(Func<TItem, MeasuringContext, float> measure) where TItem : MenuItemBase
        => Create(measure, MathF.Max, 0f);

    /// <summary>
    /// The smallest value, 0 without items
    /// </summary>
    /// <typeparam name="TItem">The type of the items that take part</typeparam>
    /// <param name="measure">Measures the value of one item</param>
    /// <returns>The shared measure</returns>
    public static SharedMeasure<int> Min<TItem>(Func<TItem, MeasuringContext, int> measure) where TItem : MenuItemBase
        => Create(measure, Math.Min, 0);

    /// <inheritdoc cref="Min{TItem}(Func{TItem, MeasuringContext, int})"/>
    public static SharedMeasure<float> Min<TItem>(Func<TItem, MeasuringContext, float> measure) where TItem : MenuItemBase
        => Create(measure, MathF.Min, 0f);

    /// <summary>
    /// The sum of the values, 0 without items
    /// </summary>
    /// <typeparam name="TItem">The type of the items that take part</typeparam>
    /// <param name="measure">Measures the value of one item</param>
    /// <returns>The shared measure</returns>
    public static SharedMeasure<int> Sum<TItem>(Func<TItem, MeasuringContext, int> measure) where TItem : MenuItemBase
        => Create(measure, static (a, b) => a + b, 0);

    /// <inheritdoc cref="Sum{TItem}(Func{TItem, MeasuringContext, int})"/>
    public static SharedMeasure<float> Sum<TItem>(Func<TItem, MeasuringContext, float> measure) where TItem : MenuItemBase
        => Create(measure, static (a, b) => a + b, 0f);

    /// <summary>
    /// The number of items, or of items that match <paramref name="predicate"/>
    /// </summary>
    /// <typeparam name="TItem">The type of the items that are counted</typeparam>
    /// <param name="predicate">Whether an item counts, or <see langword="null"/> to count every item</param>
    /// <returns>The shared measure</returns>
    public static SharedMeasure<int> Count<TItem>(Func<TItem, MeasuringContext, bool>? predicate = null) where TItem : MenuItemBase
        => predicate is null
            ? Create<TItem, int>(static (_, _) => 1, static (a, b) => a + b, 0)
            : Create<TItem, int>((item, context) => predicate(item, context) ? 1 : 0, static (a, b) => a + b, 0);

    /// <summary>
    /// Whether any item matches <paramref name="predicate"/>, <see langword="false"/> without items
    /// </summary>
    /// <typeparam name="TItem">The type of the items that take part</typeparam>
    /// <param name="predicate">The condition</param>
    /// <returns>The shared measure</returns>
    public static SharedMeasure<bool> Any<TItem>(Func<TItem, MeasuringContext, bool> predicate) where TItem : MenuItemBase
        => Create(predicate, static (a, b) => a || b, false);

    /// <summary>
    /// Whether every item matches <paramref name="predicate"/>, <see langword="true"/> without items
    /// </summary>
    /// <typeparam name="TItem">The type of the items that take part</typeparam>
    /// <param name="predicate">The condition</param>
    /// <returns>The shared measure</returns>
    public static SharedMeasure<bool> All<TItem>(Func<TItem, MeasuringContext, bool> predicate) where TItem : MenuItemBase
        => Create(predicate, static (a, b) => a && b, true);

    /// <summary>
    /// A value combined with <paramref name="combine"/>
    /// </summary>
    /// <typeparam name="TItem">The type of the items that take part</typeparam>
    /// <typeparam name="T">The type of the value</typeparam>
    /// <param name="measure">Measures the value of one item</param>
    /// <param name="combine">Combines two values</param>
    /// <param name="empty">The value without items</param>
    /// <returns>The shared measure</returns>
    public static SharedMeasure<T> Create<TItem, T>(Func<TItem, MeasuringContext, T> measure, Func<T, T, T> combine, T empty) where TItem : MenuItemBase
        => new SharedMeasure<T>(static item => item is TItem, (item, context) => measure((TItem)item, context), combine, empty);
}