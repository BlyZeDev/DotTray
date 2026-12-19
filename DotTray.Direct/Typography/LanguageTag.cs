namespace DotTray.Direct.Typography;

using System.Globalization;

/// <summary>
/// A valid BCP 47 language tag
/// </summary>
public readonly record struct LanguageTag
{
    /// <summary>
    /// The tag, eg. <c>en-US</c> or empty for the invariant language
    /// </summary>
    public readonly string Value => field ?? "";

    /// <summary>
    /// Creates the tag of <see cref="CultureInfo.CurrentUICulture"/>
    /// </summary>
    public LanguageTag() : this(CultureInfo.CurrentUICulture) { }

    /// <summary>
    /// Creates a tag
    /// </summary>
    /// <param name="tag">A BCP 47 language tag</param>
    /// <exception cref="ArgumentException"><paramref name="tag"/> is empty or not supported</exception>
    public LanguageTag(string tag) : this(FromTag(tag)) { }

    /// <summary>
    /// Creates the tag of a culture
    /// </summary>
    /// <param name="info">The culture</param>
    public LanguageTag(CultureInfo info) => Value = info.Name;

    /// <inheritdoc/>
    public override string ToString() => Value;

    private static CultureInfo FromTag(string? tag)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);

        try
        {
            var culture = CultureInfo.GetCultureInfo(tag);
            return culture;
        }
        catch (Exception ex) when (ex is ArgumentException or CultureNotFoundException)
        {
            throw new ArgumentException($"'{tag}' is not a valid or supported language tag.", nameof(tag), ex);
        }
    }
}