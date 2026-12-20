namespace DotTray.Direct.Typography;

using DotTray.Direct.Internal;
using System.Numerics;

/// <summary>
/// The weight of a font, from 1 to 999
/// </summary>
/// <remarks>
/// The default value is <see cref="Normal"/>
/// </remarks>
public readonly record struct FontWeight : IMinMaxValue<FontWeight>
{
    /// <summary>Minimum font weight (1)</summary>
    public static FontWeight MinValue => new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_MIN);
    /// <summary>Maximum font weight (999)</summary>
    public static FontWeight MaxValue => new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_MAX);

    /// <summary>Thin</summary>
    public static readonly FontWeight Thin = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_THIN);

    /// <summary>Extra light</summary>
    public static readonly FontWeight ExtraLight = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_EXTRA_LIGHT);

    /// <summary>Ultra light</summary>
    public static readonly FontWeight UltraLight = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_ULTRA_LIGHT);

    /// <summary>Light</summary>
    public static readonly FontWeight Light = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_LIGHT);

    /// <summary>Semi light</summary>
    public static readonly FontWeight SemiLight = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_SEMI_LIGHT);

    /// <summary>Normal</summary>
    public static readonly FontWeight Normal = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_NORMAL);

    /// <summary>Regular</summary>
    public static readonly FontWeight Regular = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_REGULAR);

    /// <summary>Medium</summary>
    public static readonly FontWeight Medium = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_MEDIUM);

    /// <summary>Demi bold</summary>
    public static readonly FontWeight DemiBold = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_DEMI_BOLD);

    /// <summary>Semi bold</summary>
    public static readonly FontWeight SemiBold = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_SEMI_BOLD);

    /// <summary>Bold</summary>
    public static readonly FontWeight Bold = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_BOLD);

    /// <summary>Extra bold</summary>
    public static readonly FontWeight ExtraBold = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_EXTRA_BOLD);

    /// <summary>Ultra bold</summary>
    public static readonly FontWeight UltraBold = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_ULTRA_BOLD);

    /// <summary>Black</summary>
    public static readonly FontWeight Black = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_BLACK);

    /// <summary>Heavy</summary>
    public static readonly FontWeight Heavy = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_HEAVY);

    /// <summary>Extra black</summary>
    public static readonly FontWeight ExtraBlack = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_EXTRA_BLACK);

    /// <summary>Ultra black</summary>
    public static readonly FontWeight UltraBlack = new FontWeight(PInvoke.DWRITE_FONT_WEIGHT_ULTRA_BLACK);

    private readonly int offset;

    /// <summary>
    /// The weight
    /// </summary>
    public readonly int Value => offset + PInvoke.DWRITE_FONT_WEIGHT_NORMAL;

    /// <summary>
    /// Creates a weight
    /// </summary>
    /// <param name="value">The weight, clamped to <see cref="MinValue"/> and <see cref="MaxValue"/></param>
    public FontWeight(int value) => offset = Math.Clamp(value, PInvoke.DWRITE_FONT_WEIGHT_MIN, PInvoke.DWRITE_FONT_WEIGHT_MAX) - PInvoke.DWRITE_FONT_WEIGHT_NORMAL;

    /// <summary>
    /// Converts the weight to its value
    /// </summary>
    /// <param name="weight">The weight</param>
    public static implicit operator int(FontWeight weight) => weight.Value;
}