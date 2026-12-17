namespace DotTray.Direct.Typography;

using System.Diagnostics.CodeAnalysis;
using FamilyPaths = (string Family, string[] Paths);

/// <summary>
/// A font loaded from font files
/// </summary>
public sealed class UserFont : Font
{
    /// <summary>
    /// The full paths of the files
    /// </summary>
    public IReadOnlyList<string> Paths { get; }

    private UserFont(FamilyPaths data) : base("user:" + string.Join('|', data.Paths).ToLowerInvariant(), data.Family) => Paths = data.Paths;

    /// <summary>
    /// Loads a font from files of one family
    /// </summary>
    /// <param name="paths">The paths of the files</param>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="FileNotFoundException"></exception>
    /// <exception cref="InvalidDataException"></exception>
    public UserFont(params string[] paths) : this(Load(paths)) { }

    /// <summary>
    /// Whether <paramref name="paths"/> are valid font files of one family
    /// </summary>
    /// <param name="paths">The paths of the files</param>
    /// <returns>Whether the files are valid</returns>
    public static bool Exists(params string[] paths) => paths.Length > 0 && TryProbeUser(paths, out _, out _, out _);

    /// <summary>
    /// Loads a font if <paramref name="path"/> is a valid font file
    /// </summary>
    /// <param name="path">The path of the file</param>
    /// <param name="font">The font, or <see langword="null"/> if the file is not valid</param>
    /// <returns>Whether the font was loaded</returns>
    public static bool TryCreate(string path, [NotNullWhen(true)] out UserFont? font) => TryCreate([path], out font);

    /// <summary>
    /// Loads a font if <paramref name="paths"/> are valid font files of one family
    /// </summary>
    /// <param name="paths">The paths of the files</param>
    /// <param name="font">The font, or <see langword="null"/> if the files are not valid</param>
    /// <returns>Whether the font was loaded</returns>
    public static bool TryCreate(string[] paths, [NotNullWhen(true)] out UserFont? font)
    {
        font = null;
        if (paths.Length < 1 || !TryProbeUser(paths, out var full, out var family, out _)) return false;

        font = new UserFont((family, full));
        return true;
    }

    private static FamilyPaths Load(string[] paths)
    {
        if (paths.Length == 0) throw new ArgumentException("At least one font file is required", nameof(paths));

        if (!TryProbeUser(paths, out var full, out var family, out var error)) throw error;

        return (family, full);
    }
}