namespace DotTray.Direct;

using DotTray.Direct.Animation;
using DotTray.Direct.Coloring;
using DotTray.Direct.Context;
using DotTray.Direct.Internal;
using DotTray.Direct.Internal.Popup;
using DotTray.Direct.Items;
using DotTray.Direct.Primitives;

/// <summary>
/// Represents a popup menu
/// </summary>
/// <remarks>
/// A menu is created and owned by what shows it. The root menu belongs to a <see cref="DirectPopupMenuHandler"/>, a submenu belongs to the item that opens it
/// </remarks>
public class PopupMenu
{
    private DirectPopupMenuHandler? handler;
    private PopupMenu? parentMenu;
    private MenuItemBase? parentItem;

    internal event Action? Updated;

    /// <summary>
    /// The items of this menu
    /// </summary>
    /// <remarks>
    /// Changing the items while the menu is open never closes it, the menu is laid out again.<br/>
    /// If it is empty, no popup window appears
    /// </remarks>
    public MenuItemCollection Items { get; }

    /// <summary>
    /// The background of the window, or <see langword="null"/> to inherit from the parent menu and then from <see cref="DirectDefaultStyles.PopupWindowBackground"/>
    /// </summary>
    public virtual IDirectBrush? Background
    {
        get;
        set
        {
            if (EqualityComparer<IDirectBrush?>.Default.Equals(field, value)) return;

            field = value;
            ForceUpdate();
        }
    } = null;

    /// <summary>
    /// The brush of the border of the window, or <see langword="null"/> to inherit from the parent menu and then from <see cref="DirectDefaultStyles.PopupWindowBorder"/>
    /// </summary>
    public virtual IDirectBrush? BorderBrush
    {
        get;
        set
        {
            if (EqualityComparer<IDirectBrush?>.Default.Equals(field, value)) return;

            field = value;
            ForceUpdate();
        }
    } = null;

    /// <summary>
    /// The thickness of the border of the window, or <see langword="null"/> to inherit from the parent menu and then use one DIP, <c>0</c> shows no border
    /// </summary>
    /// <remarks>
    /// The border is drawn at least one pixel thick
    /// </remarks>
    public virtual float? BorderThickness
    {
        get;
        set
        {
            if (value.HasValue) value = MathF.Max(0f, value.Value);
            if (field == value) return;

            field = value;
            ForceUpdate();
        }
    } = null;

    /// <summary>
    /// The corners of the window
    /// </summary>
    /// <remarks>
    /// This is not inherited from the parent menu, <see cref="PopupCornerStyle.System"/> means what Windows uses for menus
    /// </remarks>
    public virtual PopupCornerStyle CornerStyle
    {
        get;
        set
        {
            if (field == value) return;

            field = Ensure.EnumIsValid(value);
            ForceUpdate();
        }
    } = PopupCornerStyle.System;

    /// <summary>
    /// The space between the edge of the window and the items, or <see langword="null"/> to inherit from the parent menu and then use none
    /// </summary>
    /// <remarks>
    /// The size of the window is always decided by the items and this padding
    /// </remarks>
    public virtual int? Padding
    {
        get;
        set
        {
            if (value.HasValue) value = Math.Max(0, value.Value);
            if (field == value) return;

            field = value;
            ForceUpdate();
        }
    } = null;

    /// <summary>
    /// The shadow of the window, or <see langword="null"/> to inherit from the parent menu and then from <see cref="DirectDefaultStyles.Shadow"/>
    /// </summary>
    /// <remarks>
    /// Use <see cref="PopupShadow.None"/> to show no shadow. The shadow is outside of the menu and does not change its size
    /// </remarks>
    public virtual PopupShadow? Shadow
    {
        get;
        set
        {
            if (Equals(field, value)) return;

            field = value;
            ForceUpdate();
        }
    } = null;

    /// <summary>
    /// The animation played when the window of this menu opens, or <see langword="null"/> to inherit from the parent menu and then from <see cref="DirectDefaultStyles.ShowAnimation"/>
    /// </summary>
    /// <remarks>
    /// Use <see cref="NoAnimation.Instance"/> to open without an animation. A change applies the next time the window opens
    /// </remarks>
    public virtual IAnimation? ShowAnimation { get; set; } = null;

    /// <summary>
    /// The animation played when the popup closes, or <see langword="null"/> to inherit from the parent menu and then from <see cref="DirectDefaultStyles.HideAnimation"/>
    /// </summary>
    /// <remarks>
    /// Use <see cref="NoAnimation.Instance"/> to close without an animation.<br/>
    /// It only plays when the whole popup is dismissed, a submenu that closes while the popup stays open closes immediately like a native submenu.
    /// The popup stops taking input as soon as it is dismissed, the items are cleaned up and <see cref="Closed"/> is raised after the animation
    /// </remarks>
    public virtual IAnimation? HideAnimation { get; set; } = null;

    /// <summary>
    /// Fires every time the window of this menu is about to open, before anything else happens
    /// </summary>
    /// <remarks>
    /// This is the place to create or refresh <see cref="Items"/>, including the items of the submenus of this menu: the submenus are measured together with this menu,
    /// so an item has to know whether its submenu is empty before the menu is laid out.<br/>
    /// If <see cref="Items"/> is empty afterwards no window is shown. <see cref="Closed"/> is still raised then
    /// </remarks>
    public event Action? Opening;

    /// <summary>
    /// Fires every time the window of this menu is gone, after everything else is done
    /// </summary>
    /// <remarks>
    /// Every <see cref="Opening"/> is followed by exactly one <see cref="Closed"/>
    /// </remarks>
    public event Action? Closed;

    /// <summary>
    /// Initializes a new <see cref="PopupMenu"/> instance
    /// </summary>
    /// <remarks>
    /// An instance created by hand does nothing. Menus are created by <see cref="DirectPopupMenuHandler.UseMenu{TMenu}(Action{TMenu}?)"/> and <see cref="MenuItem.SetSubmenu{TMenu}(Action{TMenu}?)"/>
    /// </remarks>
    public PopupMenu()
    {
        Items = new MenuItemCollection(this);
        Items.Updated += RaiseUpdated;
    }

    /// <summary>
    /// Lays out and redraws every open window of the popup this menu is part of
    /// </summary>
    /// <remarks>
    /// Use this after changing something this class can not see, like <see cref="DirectDefaultStyles.UseSystem"/>
    /// </remarks>
    public void ForceUpdate()
    {
        var root = this;
        while (root.parentMenu is not null) root = root.parentMenu;

        root.handler?.ForceUpdate();
        RaiseUpdated();
    }

    /// <summary>
    /// Invokes laying out and redrawing the window of this menu when called
    /// </summary>
    protected void Update() => RaiseUpdated();

    /// <summary>
    /// Draws the background of the whole window, which is <see cref="Background"/> by default
    /// </summary>
    /// <param name="context">Context for drawing this instance</param>
    /// <param name="bounds">The bounds of the whole window</param>
    protected virtual void DrawBackground(DrawingContext context, Rect bounds)
        => context.FillRect(new RectF(bounds.X, bounds.Y, bounds.Width, bounds.Height), ResolveBackground());

    /// <summary>
    /// Draws the border on top of the items, which is a line along the edge of the window by default
    /// </summary>
    /// <remarks>
    /// The default follows the <see cref="CornerStyle"/> and is thinner than the window edge, so it never leaves the window
    /// </remarks>
    /// <param name="context">Context for drawing this instance</param>
    /// <param name="bounds">The bounds of the whole window</param>
    protected virtual void DrawBorder(DrawingContext context, Rect bounds)
    {
        var thickness = ResolveBorderThickness();
        if (thickness <= 0f) return;

        var scale = context.Scale;
        var stroke = MathF.Max(1f, MathF.Round(thickness * scale)) / scale;
        var inset = stroke / 2f;

        var rect = new RectF(bounds.X + inset, bounds.Y + inset, bounds.Width - stroke, bounds.Height - stroke);
        var radius = PopupCornerStyles.RadiusOf(CornerStyle) - inset;

        if (radius > 0f) context.DrawRoundedRect(rect, radius, ResolveBorderBrush(), stroke);
        else context.DrawRect(rect, ResolveBorderBrush(), stroke);
    }

    /// <summary>
    /// Called when the window of this menu is created, after <see cref="Opening"/> and before the items are prepared
    /// </summary>
    internal protected virtual void Prepare() { }

    /// <summary>
    /// Called when the window of this menu is torn down, after the items were cleaned up and before <see cref="Closed"/>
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

    internal IDirectBrush ResolveBackground() => Background ?? parentMenu?.ResolveBackground() ?? DirectDefaultStyles.PopupWindowBackground;

    internal IDirectBrush ResolveBorderBrush() => BorderBrush ?? parentMenu?.ResolveBorderBrush() ?? DirectDefaultStyles.PopupWindowBorder;

    internal float ResolveBorderThickness() => BorderThickness ?? parentMenu?.ResolveBorderThickness() ?? 1f;

    internal int ResolvePadding() => Padding ?? parentMenu?.ResolvePadding() ?? 0;

    internal PopupShadow ResolveShadow() => Shadow ?? parentMenu?.ResolveShadow() ?? DirectDefaultStyles.Shadow;

    internal IAnimation ResolveShowAnimation() => ShowAnimation ?? parentMenu?.ResolveShowAnimation() ?? DirectDefaultStyles.ShowAnimation;

    internal IAnimation ResolveHideAnimation() => HideAnimation ?? parentMenu?.ResolveHideAnimation() ?? DirectDefaultStyles.HideAnimation;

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