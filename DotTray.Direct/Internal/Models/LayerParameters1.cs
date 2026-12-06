namespace DotTray.Direct.Internal.Models;

using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
internal struct LayerParameters1
{
    public RECTF ContentBounds;
    public nint GeometricMask;
    public uint MaskAntialiasMode;
    public Matrix3x2 MaskTransform;
    public float Opacity;
    public nint OpacityBrush;
    public uint LayerOptions;
}