namespace DotTray.Direct.Coloring;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// A color with alpha
/// </summary>
public readonly record struct Rgba
{
    private const byte Min = byte.MinValue;
    private const byte Max = byte.MaxValue;

    /// <summary>
    /// Transparent, all components 0
    /// </summary>
    public static readonly Rgba Transparent = new Rgba(Min, Min, Min, Min);

    /// <summary>
    /// Black (0, 0, 0)
    /// </summary>
    public static readonly Rgba Black = new Rgba(Min, Min, Min);

    /// <summary>
    /// White (255, 255, 255)
    /// </summary>
    public static readonly Rgba White = new Rgba(Max, Max, Max);

    /// <summary>
    /// Red (255, 0, 0)
    /// </summary>
    public static readonly Rgba Red = new Rgba(Max, Min, Min);

    /// <summary>
    /// Green (0, 255, 0)
    /// </summary>
    public static readonly Rgba Green = new Rgba(Min, Max, Min);

    /// <summary>
    /// Blue (0, 0, 255)
    /// </summary>
    public static readonly Rgba Blue = new Rgba(Min, Min, Max);

    /// <summary>
    /// The red component
    /// </summary>
    public required readonly byte R { get; init; }
    /// <summary>
    /// The green component
    /// </summary>
    public required readonly byte G { get; init; }
    /// <summary>
    /// The blue component
    /// </summary>
    public required readonly byte B { get; init; }
    /// <summary>
    /// The alpha component, 255 is opaque
    /// </summary>
    public required readonly byte A { get; init; }

    /// <summary>
    /// Creates a color
    /// </summary>
    /// <param name="r">The red component</param>
    /// <param name="g">The green component</param>
    /// <param name="b">The blue component</param>
    /// <param name="a">The alpha component, opaque by default</param>
    [SetsRequiredMembers]
    public Rgba(byte r, byte g, byte b, byte a = Max)
    {
        R = r;
        G = g;
        B = b;
        A = a;
    }

    /// <summary>
    /// Creates a random color
    /// </summary>
    /// <param name="includeAlpha">Whether the alpha is random too, otherwise the color is opaque</param>
    /// <returns>The color</returns>
    public static Rgba Random(bool includeAlpha = false)
    {
        Span<byte> buffer = stackalloc byte[4];
        System.Random.Shared.NextBytes(buffer);

        return new Rgba(buffer[0], buffer[1], buffer[2], includeAlpha ? buffer[3] : Max);
    }

    /// <summary>
    /// Parses a hex color in the format <c>RRGGBB</c> or <c>RRGGBBAA</c>, with or without a leading <c>#</c>
    /// </summary>
    /// <param name="hex">The hex color</param>
    /// <returns>The color</returns>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="FormatException"></exception>
    public static Rgba FromHex(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);

        var span = hex.AsSpan();

        if (span.Length > 0 && span[0] == '#') span = span[1..];
        if (span.Length is not (6 or 8)) throw new FormatException("Hex string must be in #RRGGBB or #RRGGBBAA format");
        
        if (!byte.TryParse(span[0..2], System.Globalization.NumberStyles.HexNumber, null, out byte r)
            || !byte.TryParse(span[2..4], System.Globalization.NumberStyles.HexNumber, null, out byte g)
            || !byte.TryParse(span[4..6], System.Globalization.NumberStyles.HexNumber, null, out byte b))
        {
            throw new FormatException("Invalid hex color components");
        }

        var a = Max;
        if (span.Length == 8)
        {
            if (!byte.TryParse(span[6..8], System.Globalization.NumberStyles.HexNumber, null, out a))
                throw new FormatException("Invalid alpha component in hex string");
        }

        return new Rgba(r, g, b, a);
    }
}