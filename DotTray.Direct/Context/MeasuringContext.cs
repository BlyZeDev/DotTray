namespace DotTray.Direct.Context;

using DotTray.Direct.Internal.Popup;
using DotTray.Direct.Internal.Rendering;
using DotTray.Direct.Styling;

/// <summary>
/// The context items are measured with
/// </summary>
public sealed class MeasuringContext : ContextBase
{
    internal MeasuringContext(DirectSurface surface, PopupStyle style, SharedValues shared) : base(surface, style, shared) { }
}
