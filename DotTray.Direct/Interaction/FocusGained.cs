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
    /// Set to <see langword="true"/> to refuse the focus, so keyboard navigation skips the item and the pointer doesn't focus it
    /// </summary>
    public bool Handled { get; set; }

    private protected override void AppendMembers(StringBuilder builder) => builder.Append("Source = ").Append(Source).Append(", Handled = ").Append(Handled).Append(", ");
}
