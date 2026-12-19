namespace DotTray.Direct.Context;

using DotTray.Direct.Internal.Rendering;

/// <summary>
/// Restores the previous clip when disposed, see <see cref="DrawingContext.Clip(Primitives.Rect)"/>
/// </summary>
public readonly struct ClipScope : IDisposable
{
    private readonly DrawingContext? _context;
    private readonly DirectSurface? _surface;
    private readonly int _depth;

    internal ClipScope(DrawingContext context, DirectSurface surface, int depth)
    {
        _context = context;
        _surface = surface;
        _depth = depth;
    }

    /// <summary>
    /// Removes the clip and every clip added after it
    /// </summary>
    /// <remarks>
    /// Does nothing if the clip was already removed or the drawing call has ended
    /// </remarks>
    public void Dispose()
    {
        if (_context is null || _surface is null || !_context.IsAvailable) return;

        _surface.PopClipsTo(_depth - 1);
    }
}