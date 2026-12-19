namespace DotTray.Direct.Typography;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// A font installed on the system
/// </summary>
public sealed class SystemFont : Font
{
    private static readonly Lazy<SystemFont> DefaultFont = new Lazy<SystemFont>(static () =>
        TryCreate("Segoe UI", out var font) || TryCreate("Arial", out font) ? font : throw new FontNotFoundException("Segoe UI"));

    /// <summary>
    /// The default UI font, Segoe UI or Arial if it isn't installed
    /// </summary>
    /// <exception cref="FontNotFoundException">Neither Segoe UI nor Arial is installed</exception>
    public static SystemFont Default => DefaultFont.Value;

    /// <summary>
    /// Creates an installed font
    /// </summary>
    /// <param name="family">The family name</param>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="FontNotFoundException"></exception>
    public SystemFont(string family) : base("system:" + family.ToLowerInvariant(), Validate(family)) { }

    /// <summary>
    /// Whether a font family is installed
    /// </summary>
    /// <param name="family">The family name</param>
    /// <returns>Whether it is installed</returns>
    public static bool IsInstalled(string family) => !string.IsNullOrWhiteSpace(family) && SystemFamilyExists(family);

    /// <summary>
    /// Creates a font if <paramref name="family"/> is installed
    /// </summary>
    /// <param name="family">The family name</param>
    /// <param name="font">The font, or <see langword="null"/> if it isn't installed</param>
    /// <returns>Whether the font was created</returns>
    public static bool TryCreate(string family, [NotNullWhen(true)] out SystemFont? font)
    {
        font = IsInstalled(family) ? new SystemFont(family) : null;
        return font is not null;
    }

    private static string Validate(string family)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(family);
        return SystemFamilyExists(family) ? family : throw new FontNotFoundException(family);
    }
}