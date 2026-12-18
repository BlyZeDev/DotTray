namespace DotTray.Direct.Internal.Rendering;

using DotTray.Direct.Styling;

internal static class ShadowRenderer
{
    private const float ExtentFactor = 1.5f;

    public static PixelMargins GetMargins(PopupShadow shadow, float scale)
    {
        if (!shadow.IsVisible) return PixelMargins.None;

        var extent = shadow.BlurRadius * ExtentFactor + 1f / scale;

        return new PixelMargins(
            Pixels(extent - shadow.Offset.X),
            Pixels(extent - shadow.Offset.Y),
            Pixels(extent + shadow.Offset.X),
            Pixels(extent + shadow.Offset.Y));

        int Pixels(float dips) => dips <= 0f ? 0 : (int)MathF.Ceiling(dips * scale);
    }

    public static byte[] Render(int width, int height, float contentX, float contentY, float contentWidth, float contentHeight, float radius, PopupShadow shadow, float scale)
    {
        var pixels = new byte[width * height * 4];

        var sigma = shadow.BlurRadius * scale / 2f;
        var offsetX = shadow.Offset.X * scale;
        var offsetY = shadow.Offset.Y * scale;

        var halfWidth = contentWidth / 2f;
        var halfHeight = contentHeight / 2f;
        var centerX = contentX + halfWidth;
        var centerY = contentY + halfHeight;
        var cornerRadius = Math.Clamp(radius, 0f, MathF.Min(halfWidth, halfHeight));

        var alpha = shadow.Color.A / 255f;
        var inverseSigma = sigma > 0f ? 1f / (sigma * MathF.Sqrt(2f)) : 0f;

        for (var y = 0; y < height; y++)
        {
            var py = y + 0.5f;

            for (var x = 0; x < width; x++)
            {
                var px = x + 0.5f;

                var cover = Math.Clamp(Distance(px - centerX, py - centerY, halfWidth, halfHeight, cornerRadius) + 0.5f, 0f, 1f);
                if (cover <= 0f) continue;

                var distance = Distance(px - centerX - offsetX, py - centerY - offsetY, halfWidth, halfHeight, cornerRadius);
                var strength = sigma > 0f ? 0.5f * Erfc(distance * inverseSigma) : Math.Clamp(0.5f - distance, 0f, 1f);

                var a = alpha * strength * cover;
                if (a <= 0f) continue;

                var index = (y * width + x) * 4;
                pixels[index] = ToByte(shadow.Color.B / 255f * a);
                pixels[index + 1] = ToByte(shadow.Color.G / 255f * a);
                pixels[index + 2] = ToByte(shadow.Color.R / 255f * a);
                pixels[index + 3] = ToByte(a);
            }
        }

        return pixels;
    }

    internal static float Distance(float x, float y, float halfWidth, float halfHeight, float radius)
    {
        var qx = MathF.Abs(x) - (halfWidth - radius);
        var qy = MathF.Abs(y) - (halfHeight - radius);

        var outside = MathF.Sqrt(MathF.Max(qx, 0f) * MathF.Max(qx, 0f) + MathF.Max(qy, 0f) * MathF.Max(qy, 0f));
        var inside = MathF.Min(MathF.Max(qx, qy), 0f);

        return outside + inside - radius;
    }

    internal static float Erfc(float x)
    {
        var z = MathF.Abs(x);
        var t = 1f / (1f + 0.3275911f * z);
        var polynomial = t * (0.254829592f + t * (-0.284496736f + t * (1.421413741f + t * (-1.453152027f + t * 1.061405429f))));
        var value = polynomial * MathF.Exp(-z * z);

        return x >= 0f ? value : 2f - value;
    }

    private static byte ToByte(float value) => (byte)Math.Clamp((int)(value * 255f + 0.5f), 0, 255);
}