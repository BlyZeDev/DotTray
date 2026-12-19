namespace DotTray.Direct.Internal.Rendering;

using DotTray.Direct.Animation;

internal readonly record struct Keyframe(float From, float To, TimeSpan Duration, TimeSpan Delay, Easing Easing);