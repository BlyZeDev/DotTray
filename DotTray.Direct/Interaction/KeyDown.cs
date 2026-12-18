namespace DotTray.Direct.Interaction;

using System.Text;

/// <summary>
/// A key was pressed while an item has the focus
/// </summary>
/// <remarks>
/// The default action navigates the menu: up, down, home and end move the focus, right opens the submenu, left closes the current submenu, escape closes the menu and enter and space raise <see cref="Activating"/>. Left and right are swapped in a right-to-left menu
/// </remarks>
public sealed class KeyDown : ItemInteraction
{
    /// <summary>
    /// The pressed key, which can be a code that is not named in <see cref="Interaction.Key"/>
    /// </summary>
    public required Key Key { get; init; }

    /// <summary>
    /// Whether the key is held down and repeats
    /// </summary>
    public required bool IsRepeat { get; init; }

    /// <summary>
    /// Set to <see langword="true"/> to prevent the default action for the key
    /// </summary>
    public bool Handled { get; set; }

    private protected override void AppendMembers(StringBuilder builder) => builder.Append("Key = ").Append(Key).Append(", IsRepeat = ").Append(IsRepeat).Append(", Handled = ").Append(Handled).Append(", ");
}
