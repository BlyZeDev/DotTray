namespace DotTray.Direct.Coloring;

using DotTray.Direct.Internal.COM;
using DotTray.Direct.Internal.Rendering;
using System.ComponentModel;
using System.Runtime.InteropServices;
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
    [EditorBrowsable(EditorBrowsableState.Advanced)]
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

    /// <summary>
    /// Creates a brush from a native <c>ID2D1Brush*</c>, eg. one created with own interop on <see cref="Context.DirectBrushContext.NativeContext"/>
    /// </summary>
    /// <remarks>
    /// Takes over one reference of <paramref name="nativeBrush"/>, which is released when the brush is disposed. The native brush has to be created on the device context of the <see cref="Context.DirectBrushContext"/> it is drawn with
    /// </remarks>
    /// <param name="nativeBrush">The native brush</param>
    /// <returns>The brush</returns>
    /// <exception cref="ArgumentException"><paramref name="nativeBrush"/> is zero or not an <c>ID2D1Brush</c></exception>
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public static unsafe DirectBrush FromNative(nint nativeBrush)
    {
        if (nativeBrush == nint.Zero) throw new ArgumentException("The pointer must not be zero", nameof(nativeBrush));

        ID2D1Brush brush;
        try
        {
            brush = UniqueComInterfaceMarshaller<ID2D1Brush>.ConvertToManaged((void*)nativeBrush)!;
        }
        catch (InvalidCastException ex)
        {
            throw new ArgumentException("The pointer is not an ID2D1Brush", nameof(nativeBrush), ex);
        }

        Marshal.Release(nativeBrush);
        return new DirectBrush(brush);
    }
}