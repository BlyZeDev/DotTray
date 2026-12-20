namespace DotTray.Direct.Typography;

using DotTray.Direct.Internal;
using System.Globalization;

/// <summary>
/// How text is rendered
/// </summary>
public sealed record TextInfo
{
    /// <summary>
    /// The smallest size, in DIPs
    /// </summary>
    public const float MinSize = 1f;
    /// <summary>
    /// The largest allowed size, in DIPs
    /// </summary>
    public const float MaxSize = 1000f;

    /// <summary>
    /// The menu font of Windows at startup, or <see cref="SystemFont.Default"/> at 12 DIPs
    /// </summary>
    public static readonly TextInfo Default = CreateDefault();

    /// <summary>
    /// The font
    /// </summary>
    public required Font Font { get; init; }

    /// <summary>
    /// The size in DIPs, clamped to <see cref="MinSize"/> and <see cref="MaxSize"/>
    /// </summary>
    /// <remarks>
    /// NaN becomes <see cref="MinSize"/>
    /// </remarks>
    public required float Size
    {
        get;
        init => field = float.IsNaN(value) ? MinSize : Math.Clamp(value, MinSize, MaxSize);
    }

    /// <summary>
    /// The weight
    /// </summary>
    public FontWeight Weight { get; init; } = FontWeight.Normal;

    /// <summary>
    /// The slant
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public FontStyle Style
    {
        get;
        init => field = Ensure.EnumIsValid(value);
    } = FontStyle.Normal;

    /// <summary>
    /// The width
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public FontStretch Stretch
    {
        get;
        init => field = Ensure.EnumIsValid(value);
    } = FontStretch.Normal;

    /// <summary>
    /// The alignment
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public TextAlign Align
    {
        get;
        init => field = Ensure.EnumIsValid(value);
    } = TextAlign.Start;

    /// <summary>
    /// The language for formatting and glyph selection
    /// </summary>
    public LanguageTag Language { get; init; } = new LanguageTag(CultureInfo.CurrentUICulture);

    private static TextInfo CreateDefault()
    {
        var appearance = SystemAppearance.Read();

        return new TextInfo
        {
            Font = SystemFont.TryCreate(appearance.MenuFontFamily, out var font) ? font : SystemFont.Default,
            Size = appearance.MenuFontSize,
            Weight = new FontWeight(appearance.MenuFontWeight)
        };
    }
}
