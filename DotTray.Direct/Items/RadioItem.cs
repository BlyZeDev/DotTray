namespace DotTray.Direct.Items;

using DotTray.Direct.Context;
using DotTray.Direct.Interaction;
using DotTray.Direct.Primitives;

/// <summary>
/// A menu item of a <see cref="RadioItemGroup"/>, of which only one is checked
/// </summary>
/// <remarks>
/// Activating an unchecked item checks it and unchecks the others of the <see cref="Group"/>. Activating the checked item does nothing, use <see cref="RadioItemGroup.ClearSelection"/> to uncheck it
/// </remarks>
public class RadioItem : CheckItem
{
    private const float DotRatio = 0.6f;

    /// <summary>
    /// The group, or <see langword="null"/> for none
    /// </summary>
    /// <remarks>
    /// Setting it removes the item from its previous group. A checked item becomes the selected item of the new group
    /// </remarks>
    public RadioItemGroup? Group
    {
        get;
        set
        {
            if (ReferenceEquals(field, value)) return;

            var previous = field;
            field = value;

            previous?.Detach(this);
            value?.Attach(this);
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Checking the item unchecks the others of the <see cref="Group"/>
    /// </remarks>
    public override bool IsChecked
    {
        get => base.IsChecked;
        set
        {
            if (Group is null)
            {
                base.IsChecked = value;
                return;
            }

            if (value) Group.Select(this);
            else Group.Deselect(this);
        }
    }

    /// <summary>
    /// Creates an unchecked item without a group
    /// </summary>
    public RadioItem() { }

    /// <inheritdoc/>
    protected override bool ShouldToggle(ItemInteraction interaction) => !IsChecked && base.ShouldToggle(interaction);

    /// <summary>
    /// Draws the indicator of a checked item, a dot by default
    /// </summary>
    /// <param name="context">The drawing context</param>
    /// <param name="box">The bounds of the indicator</param>
    protected override void DrawCheckedIndicator(DrawingContext context, RectF box)
    {
        var diameter = MathF.Min(box.Width, box.Height) * DotRatio;

        context.FillEllipse(new RectF(
            box.X + (box.Width - diameter) / 2f,
            box.Y + (box.Height - diameter) / 2f,
            diameter,
            diameter), GetCurrentForeground(context.Style));
    }

    internal void ApplyChecked(bool value) => base.IsChecked = value;
}
