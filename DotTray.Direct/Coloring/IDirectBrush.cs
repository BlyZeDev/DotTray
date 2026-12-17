namespace DotTray.Direct.Coloring;

using DotTray.Direct.Context;
using DotTray.Direct.Primitives;

/// <summary>
/// Describes a brush that is created for the area it paints
/// </summary>
public interface IDirectBrush : IEquatable<IDirectBrush>
{
    /// <summary>
    /// Creates the brush to paint <paramref name="bounds"/>
    /// </summary>
    /// <param name="context">The context of the window the brush is created for</param>
    /// <param name="bounds">The painted area, in DIPs</param>
    /// <returns>The brush, disposed by the caller after drawing</returns>
    DirectBrush Create(DirectBrushContext context, RectF bounds);
}