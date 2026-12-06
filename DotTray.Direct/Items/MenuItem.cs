namespace DotTray.Direct.Items;

using DotTray.Direct.Coloring;
using DotTray.Direct.Context;
using DotTray.Direct.Interaction;
using DotTray.Direct.Primitives;
using DotTray.Direct.Typography;

/// <summary>
/// Represents a popup menu item
/// </summary>
public class MenuItem : MenuItemBase, ISubmenuHost, IMnemonicHost
{
    private const float ArrowWidthRatio = 2f / 3f;
    private const float ArrowGapRatio = 1f;
    private const float ArrowRightPaddingRatio = 0.2f;
    private const float StrokeScale = 1.5f;

    private bool isFocused;

    /// <summary>
    /// The background brush matching the current state (disabled, focused or normal)
    /// </summary>
    protected virtual IDirectBrush CurrentBackground => IsDisabled
        ? (BackgroundDisabled ?? DirectDefaultStyles.ItemBackgroundDisabled)
        : (isFocused ? (BackgroundHover ?? DirectDefaultStyles.ItemBackgroundHover) : (Background ?? DirectDefaultStyles.ItemBackground));

    /// <summary>
    /// The foreground brush matching the current state (disabled, focused or normal)
    /// </summary>
    protected virtual IDirectBrush CurrentForeground => IsDisabled
        ? (ForegroundDisabled ?? DirectDefaultStyles.ItemForegroundDisabled)
        : (isFocused ? (ForegroundHover ?? DirectDefaultStyles.ItemForegroundHover) : (Foreground ?? DirectDefaultStyles.ItemForeground));

    /// <summary>
    /// Fires for every interaction aimed at this instance, after <see cref="OnInteraction(ItemInteraction)"/>
    /// </summary>
    /// <remarks>
    /// Set <see cref="ItemInteraction.Handled"/> to stop the default action of the menu for the interaction.<br/>
    /// A disabled item does not raise this
    /// </remarks>
    public Action<ItemInteraction>? Interacted { get; set; }

    /// <summary>
    /// The background color, or <see langword="null"/> to inherit from <see cref="DirectDefaultStyles.ItemBackground"/>
    /// </summary>
    public virtual IDirectBrush? Background
    {
        get;
        set
        {
            if (EqualityComparer<IDirectBrush?>.Default.Equals(field, value)) return;

            field = value;
            Update();
        }
    } = null;

    /// <summary>
    /// The foreground color, or <see langword="null"/> to inherit from <see cref="DirectDefaultStyles.ItemForeground"/>
    /// </summary>
    public virtual IDirectBrush? Foreground
    {
        get;
        set
        {
            if (EqualityComparer<IDirectBrush?>.Default.Equals(field, value)) return;

            field = value;
            Update();
        }
    } = null;

    /// <summary>
    /// The background hover color, or <see langword="null"/> to inherit from <see cref="DirectDefaultStyles.ItemBackgroundHover"/>
    /// </summary>
    public virtual IDirectBrush? BackgroundHover
    {
        get;
        set
        {
            if (EqualityComparer<IDirectBrush?>.Default.Equals(field, value)) return;

            field = value;
            Update();
        }
    } = null;

    /// <summary>
    /// The foreground hover color, or <see langword="null"/> to inherit from <see cref="DirectDefaultStyles.ItemForegroundHover"/>
    /// </summary>
    public virtual IDirectBrush? ForegroundHover
    {
        get;
        set
        {
            if (EqualityComparer<IDirectBrush?>.Default.Equals(field, value)) return;

            field = value;
            Update();
        }
    } = null;

    /// <summary>
    /// The background disabled color, or <see langword="null"/> to inherit from <see cref="DirectDefaultStyles.ItemBackgroundDisabled"/>
    /// </summary>
    public virtual IDirectBrush? BackgroundDisabled
    {
        get;
        set
        {
            if (EqualityComparer<IDirectBrush?>.Default.Equals(field, value)) return;

            field = value;
            Update();
        }
    } = null;

    /// <summary>
    /// The foreground disabled color, or <see langword="null"/> to inherit from <see cref="DirectDefaultStyles.ItemForegroundDisabled"/>
    /// </summary>
    public virtual IDirectBrush? ForegroundDisabled
    {
        get;
        set
        {
            if (EqualityComparer<IDirectBrush?>.Default.Equals(field, value)) return;

            field = value;
            Update();
        }
    } = null;

    /// <summary>
    /// The displayed text
    /// </summary>
    public virtual string Text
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
    /// The text info used to display the text
    /// </summary>
    public virtual TextInfo TextInfo
    {
        get;
        set
        {
            if (field.Equals(value)) return;

            field = value;
            Update();
        }
    } = TextInfo.Default;

    /// <summary>
    /// <see langword="true"/> to disable this instance, otherwise <see langword="false"/>
    /// </summary>
    public virtual bool IsDisabled
    {
        get;
        set
        {
            if (field.Equals(value)) return;

            field = value;
            if (field) isFocused = false;
            Update();
        }
    } = false;

    /// <summary>
    /// The key that activates this instance while the menu is open, or <see langword="null"/> for none
    /// </summary>
    /// <remarks>
    /// The first occurrence of the key in <see cref="Text"/> is underlined while the access keys are shown. The key works even if it is not part of the text
    /// </remarks>
    public virtual char? AccessKey
    {
        get;
        set
        {
            if (field == value) return;

            field = value;
            Update();
        }
    } = null;

    /// <summary>
    /// The submenu of this instance
    /// </summary>
    /// <remarks>
    /// If <see cref="PopupMenu.Items"/> is empty, no submenu popup will appear and no arrow is shown.<br/>
    /// Use <see cref="SetSubmenu{TMenu}(Action{TMenu}?)"/> to use your own type of menu
    /// </remarks>
    public PopupMenu Submenu { get; private set; } = new PopupMenu();

    /// <summary>
    /// Default configuration for <see cref="MenuItem"/>
    /// </summary>
    public MenuItem() { }

    /// <summary>
    /// Replaces <see cref="Submenu"/> with a new menu of type <typeparamref name="TMenu"/>
    /// </summary>
    /// <remarks>
    /// This works inside the configuration of the item and afterwards. The previous submenu and its items are discarded
    /// </remarks>
    /// <typeparam name="TMenu">The type of the menu</typeparam>
    /// <param name="configure">The configuration of the menu</param>
    /// <returns>The created menu</returns>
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

    /// <inheritdoc/>
    internal protected override void Prepare() => isFocused = false;

    /// <summary>
    /// Measures the content area, which is the <see cref="Text"/> by default
    /// </summary>
    /// <param name="context">Context for measuring this instance</param>
    /// <returns>The size the content needs, in DIPs</returns>
    protected virtual Dim MeasureContent(MeasuringContext context)
    {
        var text = context.MeasureText(Text, TextInfo);
        return new Dim((int)MathF.Ceiling(text.Width * 1.05f), (int)MathF.Ceiling(text.Height * 1.05f));
    }

    /// <summary>
    /// Draws the background of the whole item
    /// </summary>
    /// <param name="context">Context for drawing this instance</param>
    /// <param name="bounds">The bounds of the whole item</param>
    protected virtual void DrawBackground(DrawingContext context, Rect bounds) => context.FillRect(bounds, CurrentBackground);

    /// <summary>
    /// Draws the content area, which is <see cref="Text"/> by default
    /// </summary>
    /// <param name="context">Context for drawing this instance</param>
    /// <param name="bounds">The bounds of the content area, spanning the full item height</param>
    protected virtual void DrawContent(DrawingContext context, Rect bounds) => DrawText(context, bounds, CurrentForeground);

    /// <summary>
    /// Draws <see cref="Text"/> and underlines the <see cref="AccessKey"/> while <see cref="DrawingContext.MnemonicsVisible"/> is <see langword="true"/>
    /// </summary>
    /// <param name="context">Context for drawing this instance</param>
    /// <param name="bounds">The bounds the text is drawn into</param>
    /// <param name="brush">The brush of the text</param>
    protected virtual void DrawText(DrawingContext context, Rect bounds, IDirectBrush brush)
    {
        int? underline = null;

        if (context.MnemonicsVisible && AccessKey.HasValue)
        {
            var index = Text.IndexOf(AccessKey.Value, StringComparison.OrdinalIgnoreCase);
            if (index >= 0) underline = index;
        }

        context.WriteRect(bounds, Text, TextInfo, brush, underline);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The size is <see cref="MeasureContent(MeasuringContext)"/> plus the space of the submenu arrow, if there is one
    /// </remarks>
    internal protected override Dim Measure(MeasuringContext context)
    {
        var content = MeasureContent(context);
        return Submenu.Items.IsEmpty ? content : new Dim(content.Width + GetArrowReservedWidth(context.GetFontMetrics(TextInfo)), content.Height);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Draws the background, then the content into the bounds left over by the submenu arrow, then the arrow
    /// </remarks>
    internal protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;

        DrawBackground(context, bounds);

        if (Submenu.Items.IsEmpty)
        {
            DrawContent(context, bounds);
            return;
        }

        var metrics = context.GetFontMetrics(TextInfo);
        GetArrowMetrics(metrics, out var arrowWidth, out var arrowHeight, out _, out var padding);

        var contentWidth = bounds.Width - GetArrowReservedWidth(metrics);
        DrawContent(context, new Rect(bounds.X, bounds.Y, contentWidth, bounds.Height));

        context.DrawChevron(new RectF(
            bounds.Right - padding - arrowWidth,
            bounds.Top + metrics.CapCenterIn(bounds.Height) - arrowHeight / 2f,
            arrowWidth,
            arrowHeight), CurrentForeground, Direction.Right, metrics.StrokeThicknessOrEstimate * StrokeScale);
    }

    /// <summary>
    /// Called for every interaction aimed at this instance, before <see cref="Interacted"/>
    /// </summary>
    /// <remarks>
    /// Override this to give an item behavior of its own. A disabled item is not interacted with.<br/>
    /// Setting <see cref="ItemInteraction.Handled"/> here stops the default action of the menu, same as in <see cref="Interacted"/>
    /// </remarks>
    /// <param name="interaction">The interaction that occurred</param>
    protected virtual void OnInteraction(ItemInteraction interaction) { }

    void IInteractive.OnInteraction(ItemInteraction interaction)
    {
        if (IsDisabled)
        {
            if (interaction is not MouseWheel) interaction.Handled = true;
            return;
        }

        switch (interaction)
        {
            case FocusGained:
                isFocused = true;
                Update();
                break;

            case FocusLost:
                isFocused = false;
                Update();
                break;
        }

        OnInteraction(interaction);
        Interacted?.Invoke(interaction);
    }

    private static int GetArrowReservedWidth(FontMetrics metrics)
    {
        GetArrowMetrics(metrics, out var width, out _, out var gap, out var padding);
        return (int)MathF.Ceiling(gap + width + padding);
    }

    private static void GetArrowMetrics(FontMetrics metrics, out float width, out float height, out float gap, out float padding)
    {
        var cap = metrics.CapHeightOrEstimate;

        height = cap;
        width = height * ArrowWidthRatio;
        gap = cap * ArrowGapRatio;
        padding = cap * ArrowRightPaddingRatio;
    }
}