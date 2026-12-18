namespace DotTray.Direct;

using DotTray.Direct.Context;
using DotTray.Direct.Internal.Popup;
using DotTray.Direct.Items;
using DotTray.Direct.Primitives;
using DotTray.Direct.Styling;

/// <summary>
/// A popup menu
/// </summary>
/// <remarks>
/// Menus are created by what shows them: the root menu by <see cref="DirectPopupMenuHandler.UseMenu{TMenu}(Action{TMenu}?)"/>, a submenu by <see cref="MenuItem.SetSubmenu{TMenu}(Action{TMenu}?)"/>
/// </remarks>
public class PopupMenu
{
    private DirectPopupMenuHandler? handler;
    private PopupMenu? parentMenu;
    private MenuItemBase? parentItem;

    internal event Action? Updated;

    internal event Action? Invalidated;

    /// <summary>
    /// The items of the menu
    /// </summary>
    /// <remarks>
    /// Changes while the menu is open lay it out again. An empty menu shows no window
    /// </remarks>
    public MenuItemCollection Items { get; }

    /// <summary>
    /// The style of the menu and its items, or <see langword="null"/> to use the style of the parent menu
    /// </summary>
    /// <remarks>
    /// A root menu without a style looks like a Windows 11 menu and follows the theme of Windows. A style can be shared by several menus, open menus update when it changes
    /// </remarks>
    public PopupStyle? Style
    {
        get;
        set
        {
            if (ReferenceEquals(field, value)) return;

            field = value;
            ForceUpdate();
        }
    }

    /// <summary>
    /// Raised whenever the menu is about to open
    /// </summary>
    /// <remarks>
    /// The place to create or refresh <see cref="Items"/>, also those of submenus: submenus are measured with this menu, so an item must know whether its submenu is empty. If <see cref="Items"/> is empty afterwards, no window is shown but <see cref="Closed"/> is still raised
    /// </remarks>
    public event Action? Opening;

    /// <summary>
    /// Raised whenever the menu has closed, exactly once after each <see cref="Opening"/>
    /// </summary>
    public event Action? Closed;

    /// <summary>
    /// Creates an empty menu
    /// </summary>
    /// <remarks>
    /// A menu created by hand is never shown, use <see cref="DirectPopupMenuHandler.UseMenu{TMenu}(Action{TMenu}?)"/> or <see cref="MenuItem.SetSubmenu{TMenu}(Action{TMenu}?)"/>
    /// </remarks>
    public PopupMenu()
    {
        Items = new MenuItemCollection(this);
        Items.Updated += RaiseUpdated;
        Items.Invalidated += RaiseInvalidated;
    }

    /// <summary>
    /// Lays out and redraws every open window of the popup
    /// </summary>
    /// <remarks>
    /// For changes this menu can't see
    /// </remarks>
    public void ForceUpdate()
    {
        var root = this;
        while (root.parentMenu is not null)
        {
            root = root.parentMenu;
        }

        root.handler?.ForceUpdate();
        RaiseUpdated();
    }

    /// <summary>
    /// Lays out and redraws the window of this menu, from any thread
    /// </summary>
    protected void Update() => RaiseUpdated();

    /// <summary>
    /// Redraws the window of this menu without a new layout, from any thread
    /// </summary>
    protected void Invalidate() => RaiseInvalidated();

    /// <summary>
    /// Draws the background, <see cref="PopupStyle.Background"/> by default
    /// </summary>
    /// <param name="context">The drawing context</param>
    /// <param name="bounds">The bounds of the window</param>
    protected virtual void DrawBackground(DrawingContext context, Rect bounds)
        => context.FillRect(new RectF(bounds.X, bounds.Y, bounds.Width, bounds.Height), context.Style.Background);

    /// <summary>
    /// Draws the border on top of the items
    /// </summary>
    /// <remarks>
    /// By default a line of <see cref="PopupStyle.BorderBrush"/> and <see cref="PopupStyle.BorderThickness"/> along the edge, following <see cref="PopupStyle.CornerStyle"/>
    /// </remarks>
    /// <param name="context">The drawing context</param>
    /// <param name="bounds">The bounds of the window</param>
    protected virtual void DrawBorder(DrawingContext context, Rect bounds)
    {
        var style = context.Style;
        var thickness = style.BorderThickness;
        if (thickness <= 0f) return;

        var scale = context.Scale;
        var stroke = MathF.Max(1f, MathF.Round(thickness * scale)) / scale;
        var inset = stroke / 2f;

        var rect = new RectF(bounds.X + inset, bounds.Y + inset, bounds.Width - stroke, bounds.Height - stroke);
        var radius = PopupCornerStyles.RadiusOf(style.CornerStyle) - inset;

        if (radius > 0f) context.DrawRoundedRect(rect, radius, style.BorderBrush, stroke);
        else context.DrawRect(rect, style.BorderBrush, stroke);
    }

    /// <summary>
    /// Called when the window is created, after <see cref="Opening"/> and before the items are prepared
    /// </summary>
    internal protected virtual void Prepare() { }

    /// <summary>
    /// Called when the window is destroyed, after the items were cleaned up and before <see cref="Closed"/>
    /// </summary>
    internal protected virtual void Cleanup() { }

    internal void RenderBackground(DrawingContext context, Rect bounds) => DrawBackground(context, bounds);

    internal void RenderBorder(DrawingContext context, Rect bounds) => DrawBorder(context, bounds);

    internal void RaiseOpening() => Opening?.Invoke();

    internal void RaiseClosed() => Closed?.Invoke();

    internal void RaiseUpdated()
    {
        Updated?.Invoke();
        parentItem?.Update();
    }

    internal void RaiseInvalidated() => Invalidated?.Invoke();

    internal PopupStyle ResolveStyle() => Style ?? parentMenu?.ResolveStyle() ?? PopupStyle.Default;

    internal void AttachToItem(PopupMenu parentMenu, MenuItemBase item)
    {
        if (parentItem is not null || handler is not null) throw new InvalidOperationException("This menu already belongs to something else, a menu can only belong to one item or handler");

        this.parentMenu = parentMenu;
        parentItem = item;
    }

    internal void DetachFromItem()
    {
        parentMenu = null;
        parentItem = null;
    }

    internal void AttachToHandler(DirectPopupMenuHandler handler)
    {
        if (parentItem is not null || this.handler is not null) throw new InvalidOperationException("This menu already belongs to something else, a menu can only belong to one item or handler");

        this.handler = handler;
    }

    internal void DetachFromHandler() => handler = null;
}