namespace DotTray.Direct.Typography;

/// <summary>
/// Thrown when a font family isn't installed
/// </summary>
public sealed class FontNotFoundException : Exception
{
    /// <summary>
    /// The missing family
    /// </summary>
    public string Family { get; }

    /// <inheritdoc/>
    public override string Message => $"The font family '{Family}' was not found";

    /// <summary>
    /// Creates the exception for <paramref name="family"/>
    /// </summary>
    /// <param name="family">The missing family</param>
    public FontNotFoundException(string family) => Family = family;
}