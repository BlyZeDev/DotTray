namespace DotTray.Direct.Internal.Rendering;

internal readonly record struct CubicSegment(double Begin, float Constant, float Linear, float Quadratic, float Cubic);