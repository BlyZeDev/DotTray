namespace DotTray.Direct.Interaction;

using DotTray.Direct.Internal;
using System.Text;

/// <summary>
/// The focus is about to move to an item
/// </summary>
/// <remarks>
/// The focus is the highlighted item of a menu that receives the keyboard input
/// </remarks>
public sealed class FocusGained : ItemInteraction
{
    /// <summary>
    /// What moves the focus
    /// </summary>
    public required FocusSource Source
    {
        get;
        init => field = Ensure.EnumIsValid(value);
    }

    /// <summary>
    /// Set to <see langword="true"/> to refuse the focus, so keyboard navigation skips the item and it can't be activated
    /// </summary>
    /// <remarks>
    /// While the pointer rests on an item that refused the focus and no item of its menu has the focus, the menu asks again whenever an item of the menu invalidates itself, eg. a <see cref="Items.MenuItem"/> that is enabled again
    /// </remarks>
    public bool Handled { get; set; }


    private protected override void AppendMembers(StringBuilder builder) => builder.Append("Source = ").Append(Source).Append(", Handled = ").Append(Handled).Append(", ");
}
