namespace DotTray.Direct.Interaction;

using System.Text;

/// <summary>
/// The mouse wheel was turned while the pointer is on an item
/// </summary>
/// <remarks>
/// The default action of the vertical wheel scrolls a menu that is too tall for the screen
/// </remarks>
public sealed class MouseWheel : MouseInteraction
{
    /// <summary>
    /// The distance, 120 per notch, positive when turned away from the user or to the right
    /// </summary>
    public required int Delta { get; init; }

    /// <summary>
    /// Whether the wheel is horizontal
    /// </summary>
    public required bool IsHorizontal { get; init; }

    /// <summary>
    /// Set to <see langword="true"/> to keep the menu from scrolling
    /// </summary>
    public bool Handled { get; set; }

    private protected override void AppendMembers(StringBuilder builder)
    {
        builder.Append("Delta = ").Append(Delta).Append(", IsHorizontal = ").Append(IsHorizontal).Append(", Handled = ").Append(Handled).Append(", ");
        base.AppendMembers(builder);
    }
}
