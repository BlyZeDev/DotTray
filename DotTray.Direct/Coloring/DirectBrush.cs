namespace DotTray.Direct.Coloring;

using DotTray.Direct.Internal.COM;
using DotTray.Direct.Internal.Rendering;
using System.ComponentModel;
using System.Runtime.InteropServices.Marshalling;

/// <summary>
/// A brush ready to draw with, created by <see cref="IDirectBrush.Create(Context.DirectBrushContext, Primitives.RectF)"/>
/// </summary>
public sealed class DirectBrush : IDisposable
{
    private readonly ID2D1Brush _brush;
    private readonly bool _owned;

    private bool disposed;

    internal ID2D1Brush Native
    {
        get
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return _brush;
        }
    }

    /// <summary>
    /// The native <c>ID2D1Brush*</c>
    /// </summary>
    /// <remarks>
    /// Borrowed: don't release it and don't use it after this brush is disposed
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public unsafe nint NativePointer
    {
        get
        {
            ObjectDisposedException.ThrowIf(disposed, this);

            var pointer = ComInterfaceMarshaller<ID2D1Brush>.ConvertToUnmanaged(_brush);
            ComInterfaceMarshaller<ID2D1Brush>.Free(pointer);

            return (nint)pointer;
        }
    }

    internal DirectBrush(ID2D1Brush brush, bool owned = true)
    {
        _brush = brush;
        _owned = owned;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;

        if (_owned) Com.Release(_brush);
    }
}