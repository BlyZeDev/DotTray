namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;
using System.Text;

/// <summary>
/// An item was activated with the keyboard
/// </summary>
/// <remarks>
/// The default action is the same as for a left click: opening the submenu of the item, otherwise closing the menu. If the menu closes, this is delivered afterwards, see <see cref="Items.IInteractive.StaysOpenOnActivation"/>
/// </remarks>
public sealed class KeyboardActivated : ItemInteraction
{
    /// <summary>
    /// How the item was activated
    /// </summary>
    public required ActivationSource Source
    {
        get;
        init => field = Ensure.EnumIsValid(value);
    }

    private protected override void AppendMembers(StringBuilder builder) => builder.Append("Source = ").Append(Source).Append(", ");
}
