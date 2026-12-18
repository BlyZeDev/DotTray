namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;
using System.Text;

/// <summary>
/// An item is about to be activated, by a left click, Enter, Space or its access key
/// </summary>
/// <remarks>
/// The default action opens the submenu of the item, otherwise it closes the menu and delivers <see cref="Activated"/> afterwards, like a native menu sends its command after closing.<br/>
/// Set <see cref="Handled"/> to keep the menu open: <see cref="Activated"/> follows right away then
/// </remarks>
public sealed class Activating : ItemInteraction
{
    /// <summary>
    /// How the item is activated
    /// </summary>
    public required ActivationSource Source
    {
        get;
        init => field = Ensure.EnumIsValid(value);
    }

    /// <summary>
    /// Set to <see langword="true"/> to keep the menu open and the submenu of the item closed
    /// </summary>
    public bool Handled { get; set; }

    private protected override void AppendMembers(StringBuilder builder) => builder.Append("Source = ").Append(Source).Append(", Handled = ").Append(Handled).Append(", ");
}