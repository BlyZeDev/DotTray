namespace DotTray.Direct.Coloring;

/// <summary>
/// Color helpers for <see cref="Rgba"/>
/// </summary>
/// <remarks>
/// Amounts and opacities are clamped to 0 to 1. Colors are mixed in sRGB, like CSS and most design tools do
/// </remarks>
public static class RgbaExtensions
{
    private const float DarkThreshold = 0.179f;

    extension(Rgba)
    {
        /// <summary>
        /// Creates a random color using <see cref="Random.Shared"/>
        /// </summary>
        /// <param name="includeAlpha">Whether the alpha is random too, otherwise the color is opaque</param>
        /// <returns>The color</returns>
        public static Rgba Random(bool includeAlpha = false)
        {
            Span<byte> buffer = stackalloc byte[4];
            System.Random.Shared.NextBytes(buffer);

            return new Rgba(buffer[0], buffer[1], buffer[2], includeAlpha ? buffer[3] : byte.MaxValue);
        }
    }

    extension(Rgba color)
    {
        /// <summary>
        /// The relative luminance, from 0 for black to 1 for white
        /// </summary>
        /// <remarks>
        /// As defined by WCAG, the alpha is ignored
        /// </remarks>
        public float Luminance => 0.2126f * ToLinear(color.R) + 0.7152f * ToLinear(color.G) + 0.0722f * ToLinear(color.B);

        /// <summary>
        /// Whether white text has more contrast on the color than black text
        /// </summary>
        public bool IsDark => color.Luminance < DarkThreshold;

        /// <summary>
        /// Inverts the color, keeping the alpha
        /// </summary>
        /// <returns>The inverted color</returns>
        public Rgba Invert() => new Rgba((byte)(byte.MaxValue - color.R), (byte)(byte.MaxValue - color.G), (byte)(byte.MaxValue - color.B), color.A);

        /// <summary>
        /// The gray with the same luminance, keeping the alpha
        /// </summary>
        /// <returns>The gray color</returns>
        public Rgba Grayscale()
        {
            var value = ToSrgb(color.Luminance);
            return new Rgba(value, value, value, color.A);
        }

        /// <summary>
        /// Multiplies the alpha by <paramref name="opacity"/>
        /// </summary>
        /// <param name="opacity">The opacity, from 0 to 1</param>
        /// <returns>The color</returns>
        public Rgba WithOpacity(float opacity) => color with { A = Mix(0, color.A, opacity) };

        /// <summary>
        /// Mixes the color with <paramref name="target"/>, including the alpha
        /// </summary>
        /// <param name="target">The color to mix with</param>
        /// <param name="amount">How much of <paramref name="target"/>, from 0 for this color to 1 for <paramref name="target"/></param>
        /// <returns>The mixed color</returns>
        public Rgba Lerp(Rgba target, float amount) => new Rgba(Mix(color.R, target.R, amount), Mix(color.G, target.G, amount), Mix(color.B, target.B, amount), Mix(color.A, target.A, amount));

        /// <summary>
        /// Mixes the color with white, keeping the alpha
        /// </summary>
        /// <param name="amount">How much white, from 0 to 1</param>
        /// <returns>The lighter color</returns>
        public Rgba Lighten(float amount) => color.Lerp(Rgba.White with { A = color.A }, amount);

        /// <summary>
        /// Mixes the color with black, keeping the alpha
        /// </summary>
        /// <param name="amount">How much black, from 0 to 1</param>
        /// <returns>The darker color</returns>
        public Rgba Darken(float amount) => color.Lerp(Rgba.Black with { A = color.A }, amount);

        /// <summary>
        /// White or black, whichever has more contrast on the color, eg. for text on it
        /// </summary>
        /// <returns><see cref="Rgba.White"/> if the color <see cref="extension(Rgba).IsDark"/>, otherwise <see cref="Rgba.Black"/></returns>
        public Rgba ContrastColor() => color.IsDark ? Rgba.White : Rgba.Black;

        /// <summary>
        /// Formats the color as <c>#RRGGBB</c>, or <c>#RRGGBBAA</c> if it isn't opaque
        /// </summary>
        /// <remarks>
        /// The counterpart of <see cref="Rgba.FromHex(string)"/>
        /// </remarks>
        /// <returns>The hex color</returns>
        public string ToHex() => color.A == byte.MaxValue ? $"#{color.R:X2}{color.G:X2}{color.B:X2}" : $"#{color.R:X2}{color.G:X2}{color.B:X2}{color.A:X2}";
    }

    private static byte Mix(byte from, byte to, float amount)
    {
        amount = float.IsNaN(amount) ? 0f : Math.Clamp(amount, 0f, 1f);
        return (byte)MathF.Round(from + (to - from) * amount);
    }

    private static float ToLinear(byte value)
    {
        var channel = value / 255f;
        return channel <= 0.04045f ? channel / 12.92f : MathF.Pow((channel + 0.055f) / 1.055f, 2.4f);
    }

    private static byte ToSrgb(float linear)
    {
        var channel = linear <= 0.0031308f ? linear * 12.92f : 1.055f * MathF.Pow(linear, 1f / 2.4f) - 0.055f;
        return (byte)Math.Clamp(MathF.Round(channel * 255f), 0f, 255f);
    }
}