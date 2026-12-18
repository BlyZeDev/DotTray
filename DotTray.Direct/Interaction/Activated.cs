namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;
using System.Text;

/// <summary>
/// An item was activated, the place for its command
/// </summary>
/// <remarks>
/// Delivered after the menu closed, or right after <see cref="Activating"/> if that was handled to keep the menu open. Not delivered if the activation opened the submenu of the item
/// </remarks>
public sealed class Activated : ItemInteraction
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
