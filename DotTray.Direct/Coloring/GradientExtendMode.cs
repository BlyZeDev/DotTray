namespace DotTray.Direct.Coloring;

using DotTray.Direct.Internal;

/// <summary>
/// How a gradient continues outside of its stops
/// </summary>
public enum GradientExtendMode : uint
{
    /// <summary>Extends the first and last color</summary>
    Clamp = PInvoke.D2D1_EXTEND_MODE_CLAMP,
    /// <summary>Repeats the gradient</summary>
    Wrap = PInvoke.D2D1_EXTEND_MODE_WRAP,
    /// <summary>Repeats the gradient mirrored</summary>
    Mirror = PInvoke.D2D1_EXTEND_MODE_MIRROR
}