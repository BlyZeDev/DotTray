using DotTray.Direct.Coloring;

namespace DotTray.Direct.Context;

using DotTray.Direct.Internal.Rendering;
using System.ComponentModel;

/// <summary>
/// The context brushes are created with, see <see cref="IDirectBrush.Create(DirectBrushContext, Primitives.RectF)"/>
/// </summary>
public sealed class DirectBrushContext
{
    internal readonly DirectSurface _surface;

    /// <summary>
    /// The native <c>ID2D1DeviceContext*</c> brushes are created on
    /// </summary>
    /// <remarks>
    /// Borrowed: don't release it and don't use it after the call
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public nint NativeContext => _surface.GetContextPointer();

    internal DirectBrushContext(DirectSurface surface) => _surface = surface;
}