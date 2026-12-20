namespace DotTray.Direct.Context;

using DotTray.Direct.Coloring;
using DotTray.Direct.Internal.Rendering;
using System.ComponentModel;

/// <summary>
/// The context brushes are created with, see <see cref="IDirectBrush.Create(DirectBrushContext, Primitives.RectF)"/>
/// </summary>
public sealed class DirectBrushContext
{
    private readonly ContextBase _owner;

    internal DirectSurface Surface
    {
        get
        {
            _owner.ThrowIfUnavailable();
            return field;
        }
    }

    /// <summary>
    /// The native <c>ID2D1DeviceContext*</c> brushes are created on
    /// </summary>
    /// <remarks>
    /// Borrowed: don't release it and don't use it after the call
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public nint NativeContext => Surface.GetContextPointer();

    internal DirectBrushContext(ContextBase owner, DirectSurface surface)
    {
        _owner = owner;
        Surface = surface;
    }
}