namespace DotTray.Direct.Items;

using DotTray.Direct.Coloring;
using DotTray.Direct.Context;
using DotTray.Direct.Interaction;
using DotTray.Direct.Primitives;
using DotTray.Direct.Styling;
using DotTray.Direct.Typography;

/// <summary>
/// A menu item with a text, laid out like a Windows 11 menu item
/// </summary>
/// <remarks>
/// An item has a column for icons and check marks, the <see cref="Text"/> and a column for the <see cref="ShortcutText"/> or the submenu arrow. Everything not set on the item comes from the <see cref="PopupStyle"/> of its menu
/// </remarks>
public class MenuItem : MenuItemBase, ISubmenuHost, IMnemonicHost
{
    private const float ArrowWidthRatio = 0.6f;
    private const float StrokeScale = 1.5f;

    private bool isFocused;

    /// <summary>
    /// Whether the item has the focus
    /// </summary>
    protected bool IsFocused => isFocused;

    /// <summary>
    /// Called on the popup thread for every interaction with the item, after <see cref="OnInteraction(ItemInteraction)"/>
    /// </summary>
    /// <remarks>
    /// React to <see cref="Activated"/> for clicks, it arrives after the menu closed. To keep the menu open, set <see cref="Activating.Handled"/>. Not called while the item is disabled
    /// </remarks>
    public Action<ItemInteraction>? Interacted { get; set; }

    /// <summary>
    /// The background, or <see langword="null"/> to use <see cref="PopupStyle.ItemBackground"/>
    /// </summary>
    public IDirectBrush? Background
    {
        get;
        set => SetVisual(ref field, value);
    }

    /// <summary>
    /// The foreground, or <see langword="null"/> to use <see cref="PopupStyle.ItemForeground"/>
    /// </summary>
    public IDirectBrush? Foreground
    {
        get;
        set => SetVisual(ref field, value);
    }

    /// <summary>
    /// The background while focused, or <see langword="null"/> to use <see cref="PopupStyle.ItemBackgroundHover"/>
    /// </summary>
    public IDirectBrush? BackgroundHover
    {
        get;
        set => SetVisual(ref field, value);
    }

    /// <summary>
    /// The foreground while focused, or <see langword="null"/> to use <see cref="PopupStyle.ItemForegroundHover"/>
    /// </summary>
    public IDirectBrush? ForegroundHover
    {
        get;
        set => SetVisual(ref field, value);
    }

    /// <summary>
    /// The background while disabled, or <see langword="null"/> to use <see cref="PopupStyle.ItemBackgroundDisabled"/>
    /// </summary>
    public IDirectBrush? BackgroundDisabled
    {
        get;
        set => SetVisual(ref field, value);
    }

    /// <summary>
    /// The foreground while disabled, or <see langword="null"/> to use <see cref="PopupStyle.ItemForegroundDisabled"/>
    /// </summary>
    public IDirectBrush? ForegroundDisabled
    {
        get;
        set => SetVisual(ref field, value);
    }

    /// <summary>
    /// The text to display
    /// </summary>
    public string Text
    {
        get;
        set
        {
            if (string.Equals(field, value, StringComparison.Ordinal)) return;

            field = value;
            Update();
        }
    } = "";

    /// <summary>
    /// The text style, or <see langword="null"/> to use <see cref="PopupStyle.TextInfo"/>
    /// </summary>
    public TextInfo? TextInfo
    {
        get;
        set
        {
            if (Equals(field, value)) return;

            field = value;
            Update();
        }
    }

    /// <summary>
    /// A hint like <c>Ctrl+S</c> at the end of the item, or <see langword="null"/> for none
    /// </summary>
    /// <remarks>
    /// Only shown, the shortcut itself has to be handled by the application. Hidden while the item has a submenu
    /// </remarks>
    public string? ShortcutText
    {
        get;
        set
        {
            if (string.IsNullOrEmpty(value)) value = null;
            if (string.Equals(field, value, StringComparison.Ordinal)) return;

            field = value;
            Update();
        }
    }

    /// <summary>
    /// Whether the item is disabled
    /// </summary>
    public bool IsDisabled
    {
        get;
        set
        {
            if (field == value) return;

            field = value;
            if (field) isFocused = false;
            Invalidate();
        }
    }

    /// <summary>
    /// The key that activates the item while the menu is open, or <see langword="null"/> for none
    /// </summary>
    /// <remarks>
    /// Its first occurrence in <see cref="Text"/> is underlined while access keys are shown. The key also works if the text doesn't contain it
    /// </remarks>
    public char? AccessKey
    {
        get;
        set
        {
            if (field == value) return;

            field = value;
            Invalidate();
        }
    }

    /// <summary>
    /// The submenu
    /// </summary>
    /// <remarks>
    /// An empty submenu doesn't open and shows no arrow. Use <see cref="SetSubmenu{TMenu}(Action{TMenu}?)"/> for a custom menu type
    /// </remarks>
    public PopupMenu Submenu { get; private set; } = new PopupMenu();

    /// <summary>
    /// Creates an empty item
    /// </summary>
    public MenuItem() { }

    /// <summary>
    /// Replaces <see cref="Submenu"/> with a new menu of type <typeparamref name="TMenu"/>
    /// </summary>
    /// <remarks>
    /// The previous submenu and its items are discarded
    /// </remarks>
    /// <typeparam name="TMenu">The type of the menu</typeparam>
    /// <param name="configure">Configures the menu</param>
    /// <returns>The new menu</returns>
    public TMenu SetSubmenu<TMenu>(Action<TMenu>? configure = null) where TMenu : PopupMenu, new()
    {
        var menu = new TMenu();
        configure?.Invoke(menu);

        var previous = Submenu;
        Submenu = menu;

        Owner?.ReplaceSubmenu(this, previous, menu);
        Update();

        return menu;
    }

    /// <summary>
    /// The text style for <paramref name="style"/>
    /// </summary>
    /// <param name="style">The style of the menu</param>
    /// <returns><see cref="TextInfo"/> if it is set, otherwise <see cref="PopupStyle.TextInfo"/></returns>
    protected TextInfo GetTextInfo(PopupStyle style) => TextInfo ?? style.TextInfo;

    /// <summary>
    /// The background for the current state
    /// </summary>
    /// <param name="style">The style of the menu</param>
    /// <returns>The brush</returns>
    protected virtual IDirectBrush GetCurrentBackground(PopupStyle style) => IsDisabled
        ? (BackgroundDisabled ?? style.ItemBackgroundDisabled)
        : (isFocused ? (BackgroundHover ?? style.ItemBackgroundHover) : (Background ?? style.ItemBackground));

    /// <summary>
    /// The foreground for the current state
    /// </summary>
    /// <param name="style">The style of the menu</param>
    /// <returns>The brush</returns>
    protected virtual IDirectBrush GetCurrentForeground(PopupStyle style) => IsDisabled
        ? (ForegroundDisabled ?? style.ItemForegroundDisabled)
        : (isFocused ? (ForegroundHover ?? style.ItemForegroundHover) : (Foreground ?? style.ItemForeground));

    /// <inheritdoc/>
    internal protected override void Prepare() => isFocused = false;

    /// <summary>
    /// Measures the content, <see cref="Text"/> by default
    /// </summary>
    /// <param name="context">The measuring context</param>
    /// <returns>The size, in DIPs</returns>
    protected virtual Dim MeasureContent(MeasuringContext context)
    {
        var textInfo = GetTextInfo(context.Style);
        var text = context.MeasureText(Text, textInfo);
        var lineHeight = context.GetFontMetrics(textInfo).LineHeight;

        return new Dim((int)MathF.Ceiling(text.Width), (int)MathF.Ceiling(MathF.Max(text.Height, lineHeight)));
    }

    /// <summary>
    /// Measures the width the item needs at its start for an indicator like an icon or a check mark, 0 by default
    /// </summary>
    /// <remarks>
    /// All <see cref="MenuItem"/>s of a menu get the largest of these widths, so their texts line up
    /// </remarks>
    /// <param name="context">The measuring context</param>
    /// <returns>The width, in DIPs</returns>
    internal protected virtual int MeasureLeadingColumn(MeasuringContext context) => 0;

    /// <inheritdoc/>
    /// <remarks>
    /// The content plus the padding, the leading column and the submenu arrow or <see cref="ShortcutText"/>
    /// </remarks>
    internal protected override Dim Measure(MeasuringContext context)
    {
        var style = context.Style;
        var content = MeasureContent(context);

        var width = style.ItemHorizontalPadding * 2 + LeadingSpan(context) + content.Width + TrailingSpan(context);
        var height = Math.Max(content.Height, context.LeadingWidth) + style.ItemVerticalPadding * 2;

        return new Dim(width, height);
    }

    /// <summary>
    /// Draws the background, a rounded rectangle with <see cref="PopupStyle.ItemCornerRadius"/> by default
    /// </summary>
    /// <param name="context">The drawing context</param>
    /// <param name="bounds">The bounds of the item</param>
    protected virtual void DrawBackground(DrawingContext context, Rect bounds)
    {
        var brush = GetCurrentBackground(context.Style);
        var radius = context.Style.ItemCornerRadius;

        if (radius > 0f) context.FillRoundedRect(bounds, radius, brush);
        else context.FillRect(bounds, brush);
    }

    /// <summary>
    /// Draws the column at the start of the item, nothing by default
    /// </summary>
    /// <remarks>
    /// The bounds are mirrored in a right-to-left menu and empty if no item of the menu needs the column, see <see cref="MeasureLeadingColumn(MeasuringContext)"/>
    /// </remarks>
    /// <param name="context">The drawing context</param>
    /// <param name="bounds">The bounds of the column</param>
    protected virtual void DrawLeadingColumn(DrawingContext context, Rect bounds) { }

    /// <summary>
    /// Draws the content, <see cref="Text"/> by default
    /// </summary>
    /// <param name="context">The drawing context</param>
    /// <param name="bounds">The bounds of the content</param>
    protected virtual void DrawContent(DrawingContext context, Rect bounds) => DrawText(context, bounds, GetCurrentForeground(context.Style));

    /// <summary>
    /// Draws the end of the item, the submenu arrow or the <see cref="ShortcutText"/> by default
    /// </summary>
    /// <remarks>
    /// The bounds are mirrored in a right-to-left menu and empty if the item has neither
    /// </remarks>
    /// <param name="context">The drawing context</param>
    /// <param name="bounds">The bounds of the column</param>
    protected virtual void DrawTrailingColumn(DrawingContext context, Rect bounds)
    {
        if (bounds.Width <= 0) return;

        var style = context.Style;
        var textInfo = GetTextInfo(style);

        if (!Submenu.Items.IsEmpty)
        {
            var metrics = context.GetFontMetrics(textInfo);
            var arrow = GetArrowSize(metrics);

            var x = context.IsRightToLeft ? bounds.Left : bounds.Right - arrow.Width;
            var box = new RectF(x, bounds.Top + metrics.CapCenterIn(bounds.Height) - arrow.Height / 2f, arrow.Width, arrow.Height);

            context.DrawChevron(box, GetCurrentForeground(style), context.IsRightToLeft ? Direction.Left : Direction.Right, metrics.StrokeThicknessOrEstimate * StrokeScale);
            return;
        }

        if (ShortcutText is null) return;

        var brush = IsDisabled ? (ForegroundDisabled ?? style.ItemForegroundDisabled) : style.ItemSecondaryForeground;
        context.WriteRect(bounds, ShortcutText, textInfo with { Align = TextAlign.Right }, brush);
    }

    /// <summary>
    /// Draws <see cref="Text"/> and underlines the <see cref="AccessKey"/> while access keys are shown
    /// </summary>
    /// <param name="context">The drawing context</param>
    /// <param name="bounds">The bounds of the text</param>
    /// <param name="brush">The brush of the text</param>
    protected virtual void DrawText(DrawingContext context, Rect bounds, IDirectBrush brush)
    {
        int? underline = null;

        if (context.MnemonicsVisible && AccessKey.HasValue)
        {
            var index = Text.IndexOf(AccessKey.Value, StringComparison.OrdinalIgnoreCase);
            if (index >= 0) underline = index;
        }

        context.WriteRect(bounds, Text, GetTextInfo(context.Style), brush, underline);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Draws the background, the leading column, the content and the trailing column
    /// </remarks>
    internal protected override void Draw(DrawingContext context)
    {
        var style = context.Style;
        var bounds = context.ItemBounds;

        DrawBackground(context, bounds);

        var padding = style.ItemHorizontalPadding;
        var leading = LeadingSpan(context);
        var trailingWidth = MeasureTrailing(context);
        var trailing = TrailingSpan(context, trailingWidth);

        var leadingBounds = new Rect(bounds.X + padding, bounds.Y, context.LeadingWidth, bounds.Height);
        var contentBounds = new Rect(bounds.X + padding + leading, bounds.Y, Math.Max(0, bounds.Width - padding * 2 - leading - trailing), bounds.Height);
        var trailingBounds = new Rect(bounds.Right - padding - trailingWidth, bounds.Y, trailingWidth, bounds.Height);

        DrawLeadingColumn(context, context.Mirror(leadingBounds));
        DrawContent(context, context.Mirror(contentBounds));
        DrawTrailingColumn(context, context.Mirror(trailingBounds));
    }

    /// <summary>
    /// Called for every interaction with the item, before <see cref="Interacted"/>
    /// </summary>
    /// <remarks>
    /// Override to give an item its own behavior. Not called while the item is disabled
    /// </remarks>
    /// <param name="interaction">The interaction</param>
    protected virtual void OnInteraction(ItemInteraction interaction) { }

    void IInteractive.OnInteraction(ItemInteraction interaction)
    {
        if (IsDisabled)
        {
            switch (interaction)
            {
                case FocusGained gained: gained.Handled = true; break;
                case MouseEntered entered: entered.Handled = true; break;
            }

            return;
        }

        switch (interaction)
        {
            case FocusGained:
                isFocused = true;
                Invalidate();
                break;

            case FocusLost:
                isFocused = false;
                Invalidate();
                break;
        }

        OnInteraction(interaction);
        Interacted?.Invoke(interaction);
    }

    private int MeasureTrailing(ContextBase context)
    {
        var textInfo = GetTextInfo(context.Style);

        if (!Submenu.Items.IsEmpty) return (int)MathF.Ceiling(GetArrowSize(context.GetFontMetrics(textInfo)).Width);
        if (ShortcutText is not null) return (int)MathF.Ceiling(context.MeasureText(ShortcutText, textInfo).Width);

        return 0;
    }

    private int TrailingSpan(ContextBase context) => TrailingSpan(context, MeasureTrailing(context));

    private void SetVisual(ref IDirectBrush? field, IDirectBrush? value)
    {
        if (EqualityComparer<IDirectBrush?>.Default.Equals(field, value)) return;

        field = value;
        Invalidate();
    }

    private static int LeadingSpan(ContextBase context) => context.LeadingWidth > 0 ? context.LeadingWidth + context.Style.ColumnSpacing : 0;

    private static int TrailingSpan(ContextBase context, int width) => width > 0 ? width + context.Style.ColumnSpacing * 2 : 0;

    private static DimF GetArrowSize(FontMetrics metrics)
    {
        var height = metrics.CapHeightOrEstimate;
        return new DimF(height * ArrowWidthRatio, height);
    }
}
