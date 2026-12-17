namespace DotTray.Direct.Interaction;

using System.Text;

/// <summary>
/// A key was released while an item has the focus
/// </summary>
public sealed class KeyUp : ItemInteraction
{
    /// <summary>
    /// The released key, which can be a code that is not named in <see cref="Interaction.Key"/>
    /// </summary>
    public required Key Key { get; init; }

    private protected override void AppendMembers(StringBuilder builder) => builder.Append("Key = ").Append(Key).Append(", ");
}
