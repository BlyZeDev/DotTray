namespace DotTray.Direct.Interaction;

using System.Text;

/// <summary>
/// The pointer entered an item
/// </summary>
/// <remarks>
/// The default action opens the submenu of the item after the system delay
/// </remarks>
public sealed class MouseEntered : MouseInteraction
{
    /// <summary>
    /// Set to <see langword="true"/> to keep the submenu closed
    /// </summary>
    public bool Handled { get; set; }

    private protected override void AppendMembers(StringBuilder builder)
    {
        builder.Append("Handled = ").Append(Handled).Append(", ");
        base.AppendMembers(builder);
    }
}
