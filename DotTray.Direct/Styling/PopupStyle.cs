namespace DotTray.Direct.Styling;

using DotTray.Direct.Animation;
using DotTray.Direct.Coloring;
using DotTray.Direct.Internal;
using DotTray.Direct.Items;
using DotTray.Direct.Primitives;
using DotTray.Direct.Typography;

/// <summary>
/// How a <see cref="PopupMenu"/> and its items look
/// </summary>
/// <remarks>
/// A new style looks like a Windows 11 menu in the current theme, use <see cref="AdaptToSystemTheme(Action{PopupStyle, SystemTheme}?)"/> to follow theme changes.<br/>
/// A style can be shared by several menus and changed from any thread, open menus update when it changes. Sizes are in DIPs
/// </remarks>
public sealed class PopupStyle
{
    private static readonly Lazy<PopupStyle> SystemDefault = new Lazy<PopupStyle>(static () => new PopupStyle().AdaptToSystemTheme());

    private IDirectBrush background = null!;
    private IDirectBrush borderBrush = null!;
    private float borderThickness = 1f;
    private PopupCornerStyle cornerStyle = PopupCornerStyle.System;
    private int padding = 4;
    private PopupShadow shadow = null!;
    private IAnimation showAnimation = SystemMenuAnimation.Instance;
    private IAnimation hideAnimation = NoAnimation.Instance;
    private FlowDirection flowDirection = SystemAppearance.ReadFlowDirection();
    private TextInfo textInfo = null!;
    private IDirectBrush itemBackground = null!;
    private IDirectBrush itemForeground = null!;
    private IDirectBrush itemBackgroundHover = null!;
    private IDirectBrush itemForegroundHover = null!;
    private IDirectBrush itemBackgroundDisabled = null!;
    private IDirectBrush itemForegroundDisabled = null!;
    private IDirectBrush itemSecondaryForeground = null!;
    private float itemCornerRadius = 4f;
    private int itemHorizontalPadding = 12;
    private int itemVerticalPadding = 7;
    private int iconSize = 16;
    private int columnSpacing = 12;
    private IDirectBrush separatorBrush = null!;
    private int separatorThickness = 1;
    private int separatorSpacing = 4;

    private Action<PopupStyle, SystemTheme>? adaptation;
    private volatile bool adapting;
    private int batchDepth;
    private bool changedInBatch;

    internal static PopupStyle Default => SystemDefault.Value;

    internal event Action? Changed;

    /// <summary>
    /// The current theme of Windows
    /// </summary>
    public static SystemTheme CurrentSystemTheme
    {
        get
        {
            SystemThemeWatcher.Refresh();
            return SystemThemeWatcher.Current.Theme;
        }
    }

    /// <summary>
    /// Whether the style follows the theme of Windows, see <see cref="AdaptToSystemTheme(Action{PopupStyle, SystemTheme}?)"/>
    /// </summary>
    public bool IsAdaptingToSystemTheme => adapting;

    /// <summary>
    /// The background of the window
    /// </summary>
    public IDirectBrush Background
    {
        get => background;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref background, value);
        }
    }

    /// <summary>
    /// The brush of the border
    /// </summary>
    public IDirectBrush BorderBrush
    {
        get => borderBrush;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref borderBrush, value);
        }
    }

    /// <summary>
    /// The thickness of the border, 0 for none
    /// </summary>
    public float BorderThickness
    {
        get => borderThickness;
        set
        {
            Set(ref borderThickness, float.IsFinite(value) ? MathF.Max(0f, value) : 0f);
        }
    }

    /// <summary>
    /// The corners of the window
    /// </summary>
    public PopupCornerStyle CornerStyle
    {
        get => cornerStyle;
        set
        {
            Set(ref cornerStyle, Ensure.EnumIsValid(value));
        }
    }

    /// <summary>
    /// The space between the edge of the window and the items
    /// </summary>
    public int Padding
    {
        get => padding;
        set
        {
            Set(ref padding, Math.Max(0, value));
        }
    }

    /// <summary>
    /// The shadow outside of the window, <see cref="PopupShadow.None"/> for none
    /// </summary>
    public PopupShadow Shadow
    {
        get => shadow;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref shadow, value);
        }
    }

    /// <summary>
    /// The animation when a window opens, <see cref="NoAnimation.Instance"/> for none
    /// </summary>
    /// <remarks>
    /// A change applies from the next opening
    /// </remarks>
    public IAnimation ShowAnimation
    {
        get => showAnimation;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref showAnimation, value);
        }
    }

    /// <summary>
    /// The animation when the popup closes, <see cref="NoAnimation.Instance"/> for none like native menus
    /// </summary>
    /// <remarks>
    /// Only played when the whole popup closes, a submenu closes at once like a native submenu
    /// </remarks>
    public IAnimation HideAnimation
    {
        get => hideAnimation;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref hideAnimation, value);
        }
    }

    /// <summary>
    /// The direction the content flows in, the default layout of the process by default
    /// </summary>
    public FlowDirection FlowDirection
    {
        get => flowDirection;
        set
        {
            Set(ref flowDirection, Ensure.EnumIsValid(value));
        }
    }

    /// <summary>
    /// The text style of the items, the menu font of Windows by default
    /// </summary>
    public TextInfo TextInfo
    {
        get => textInfo;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref textInfo, value);
        }
    }

    /// <summary>
    /// The background of items
    /// </summary>
    public IDirectBrush ItemBackground
    {
        get => itemBackground;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref itemBackground, value);
        }
    }

    /// <summary>
    /// The foreground of items, for the text and the indicators
    /// </summary>
    public IDirectBrush ItemForeground
    {
        get => itemForeground;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref itemForeground, value);
        }
    }

    /// <summary>
    /// The background of the focused item
    /// </summary>
    public IDirectBrush ItemBackgroundHover
    {
        get => itemBackgroundHover;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref itemBackgroundHover, value);
        }
    }

    /// <summary>
    /// The foreground of the focused item
    /// </summary>
    public IDirectBrush ItemForegroundHover
    {
        get => itemForegroundHover;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref itemForegroundHover, value);
        }
    }

    /// <summary>
    /// The background of disabled items
    /// </summary>
    public IDirectBrush ItemBackgroundDisabled
    {
        get => itemBackgroundDisabled;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref itemBackgroundDisabled, value);
        }
    }

    /// <summary>
    /// The foreground of disabled items
    /// </summary>
    public IDirectBrush ItemForegroundDisabled
    {
        get => itemForegroundDisabled;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref itemForegroundDisabled, value);
        }
    }

    /// <summary>
    /// The foreground of secondary text, like <see cref="MenuItem.ShortcutText"/>
    /// </summary>
    public IDirectBrush ItemSecondaryForeground
    {
        get => itemSecondaryForeground;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref itemSecondaryForeground, value);
        }
    }

    /// <summary>
    /// The corner radius of the item background, 0 for square corners
    /// </summary>
    public float ItemCornerRadius
    {
        get => itemCornerRadius;
        set
        {
            Set(ref itemCornerRadius, float.IsFinite(value) ? MathF.Max(0f, value) : 0f);
        }
    }

    /// <summary>
    /// The space between the left and right edge of an item and its content
    /// </summary>
    public int ItemHorizontalPadding
    {
        get => itemHorizontalPadding;
        set
        {
            Set(ref itemHorizontalPadding, Math.Max(0, value));
        }
    }

    /// <summary>
    /// The space between the top and bottom edge of an item and its content
    /// </summary>
    public int ItemVerticalPadding
    {
        get => itemVerticalPadding;
        set
        {
            Set(ref itemVerticalPadding, Math.Max(0, value));
        }
    }

    /// <summary>
    /// The size of icons and the width of the column for icons and check marks
    /// </summary>
    public int IconSize
    {
        get => iconSize;
        set
        {
            Set(ref iconSize, Math.Max(1, value));
        }
    }

    /// <summary>
    /// The space between the icon column and the text, twice as wide before <see cref="MenuItem.ShortcutText"/>
    /// </summary>
    public int ColumnSpacing
    {
        get => columnSpacing;
        set
        {
            Set(ref columnSpacing, Math.Max(0, value));
        }
    }

    /// <summary>
    /// The brush of separator lines
    /// </summary>
    public IDirectBrush SeparatorBrush
    {
        get => separatorBrush;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Set(ref separatorBrush, value);
        }
    }

    /// <summary>
    /// The thickness of separator lines
    /// </summary>
    public int SeparatorThickness
    {
        get => separatorThickness;
        set
        {
            Set(ref separatorThickness, Math.Max(1, value));
        }
    }

    /// <summary>
    /// The space above and below separator lines
    /// </summary>
    public int SeparatorSpacing
    {
        get => separatorSpacing;
        set
        {
            Set(ref separatorSpacing, Math.Max(0, value));
        }
    }

    /// <summary>
    /// Creates a style that looks like a Windows 11 menu in the current theme
    /// </summary>
    /// <remarks>
    /// Later theme changes are only followed after <see cref="AdaptToSystemTheme(Action{PopupStyle, SystemTheme}?)"/>
    /// </remarks>
    public PopupStyle()
    {
        SystemThemeWatcher.Refresh();

        var appearance = SystemThemeWatcher.Current;
        ApplyTheme(appearance.Theme, appearance);
    }

    private PopupStyle(PopupStyle source)
    {
        lock (source.SyncRoot)
        {
            background = source.background;
            borderBrush = source.borderBrush;
            borderThickness = source.borderThickness;
            cornerStyle = source.cornerStyle;
            padding = source.padding;
            shadow = source.shadow;
            showAnimation = source.showAnimation;
            hideAnimation = source.hideAnimation;
            flowDirection = source.flowDirection;
            textInfo = source.textInfo;
            itemBackground = source.itemBackground;
            itemForeground = source.itemForeground;
            itemBackgroundHover = source.itemBackgroundHover;
            itemForegroundHover = source.itemForegroundHover;
            itemBackgroundDisabled = source.itemBackgroundDisabled;
            itemForegroundDisabled = source.itemForegroundDisabled;
            itemSecondaryForeground = source.itemSecondaryForeground;
            itemCornerRadius = source.itemCornerRadius;
            itemHorizontalPadding = source.itemHorizontalPadding;
            itemVerticalPadding = source.itemVerticalPadding;
            iconSize = source.iconSize;
            columnSpacing = source.columnSpacing;
            separatorBrush = source.separatorBrush;
            separatorThickness = source.separatorThickness;
            separatorSpacing = source.separatorSpacing;
        }
    }

    private Lock SyncRoot { get; } = new Lock();

    /// <summary>
    /// Applies the colors, shadow and text style of Windows 11 menus in <paramref name="theme"/>
    /// </summary>
    /// <remarks>
    /// Sizes, corners and animations are kept. <see cref="SystemTheme.HighContrast"/> uses the colors of the active high contrast scheme
    /// </remarks>
    /// <param name="theme">The theme</param>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public void ApplyTheme(SystemTheme theme) => ApplyTheme(Ensure.EnumIsValid(theme), SystemThemeWatcher.Current);

    /// <summary>
    /// Makes the style follow the theme of Windows
    /// </summary>
    /// <remarks>
    /// Applies the current theme with <see cref="ApplyTheme(SystemTheme)"/> right away and again whenever Windows switches between light, dark and high contrast or changes the menu font. <paramref name="configure"/> runs after each of these, on any thread
    /// </remarks>
    /// <param name="configure">Changes the style after a theme was applied, eg. to use own colors per theme</param>
    /// <returns>This style</returns>
    public PopupStyle AdaptToSystemTheme(Action<PopupStyle, SystemTheme>? configure = null)
    {
        adaptation = configure;
        adapting = true;

        SystemThemeWatcher.Refresh();
        SystemThemeWatcher.Register(this);

        Adapt(SystemThemeWatcher.Current);
        return this;
    }

    /// <summary>
    /// Stops following the theme of Windows and keeps the current values
    /// </summary>
    public void StopAdaptingToSystemTheme()
    {
        adapting = false;
        adaptation = null;

        SystemThemeWatcher.Unregister(this);
    }

    /// <summary>
    /// Creates a copy that doesn't follow the theme of Windows
    /// </summary>
    /// <returns>The copy</returns>
    public PopupStyle Clone() => new PopupStyle(this);

    internal void OnSystemAppearanceChanged(SystemAppearance appearance)
    {
        if (adapting) Adapt(appearance);
    }

    private void Adapt(SystemAppearance appearance)
    {
        Batch(() =>
        {
            ApplyTheme(appearance.Theme, appearance);
            adaptation?.Invoke(this, appearance.Theme);
        });
    }

    private void ApplyTheme(SystemTheme theme, SystemAppearance appearance)
    {
        Batch(() =>
        {
            TextInfo = CreateTextInfo(appearance);

            switch (theme)
            {
                case SystemTheme.Dark:
                    Background = new SolidColorBrush(new Rgba(44, 44, 44));
                    BorderBrush = new SolidColorBrush(new Rgba(255, 255, 255, 26));
                    ItemBackground = SolidColorBrush.Transparent;
                    ItemForeground = new SolidColorBrush(new Rgba(255, 255, 255));
                    ItemBackgroundHover = new SolidColorBrush(new Rgba(255, 255, 255, 15));
                    ItemForegroundHover = new SolidColorBrush(new Rgba(255, 255, 255));
                    ItemBackgroundDisabled = SolidColorBrush.Transparent;
                    ItemForegroundDisabled = new SolidColorBrush(new Rgba(255, 255, 255, 93));
                    ItemSecondaryForeground = new SolidColorBrush(new Rgba(255, 255, 255, 197));
                    SeparatorBrush = new SolidColorBrush(new Rgba(255, 255, 255, 21));
                    Shadow = new PopupShadow(new Rgba(0, 0, 0, 120), 16f, new PosF(0f, 4f));
                    break;

                case SystemTheme.HighContrast:
                    Background = new SolidColorBrush(appearance.MenuColor);
                    BorderBrush = new SolidColorBrush(appearance.MenuTextColor);
                    ItemBackground = SolidColorBrush.Transparent;
                    ItemForeground = new SolidColorBrush(appearance.MenuTextColor);
                    ItemBackgroundHover = new SolidColorBrush(appearance.HighlightColor);
                    ItemForegroundHover = new SolidColorBrush(appearance.HighlightTextColor);
                    ItemBackgroundDisabled = SolidColorBrush.Transparent;
                    ItemForegroundDisabled = new SolidColorBrush(appearance.GrayTextColor);
                    ItemSecondaryForeground = new SolidColorBrush(appearance.MenuTextColor);
                    SeparatorBrush = new SolidColorBrush(appearance.MenuTextColor);
                    Shadow = PopupShadow.None;
                    break;

                default:
                    Background = new SolidColorBrush(new Rgba(249, 249, 249));
                    BorderBrush = new SolidColorBrush(new Rgba(0, 0, 0, 26));
                    ItemBackground = SolidColorBrush.Transparent;
                    ItemForeground = new SolidColorBrush(new Rgba(0, 0, 0, 228));
                    ItemBackgroundHover = new SolidColorBrush(new Rgba(0, 0, 0, 13));
                    ItemForegroundHover = new SolidColorBrush(new Rgba(0, 0, 0, 228));
                    ItemBackgroundDisabled = SolidColorBrush.Transparent;
                    ItemForegroundDisabled = new SolidColorBrush(new Rgba(0, 0, 0, 92));
                    ItemSecondaryForeground = new SolidColorBrush(new Rgba(0, 0, 0, 158));
                    SeparatorBrush = new SolidColorBrush(new Rgba(0, 0, 0, 15));
                    Shadow = new PopupShadow(new Rgba(0, 0, 0, 60), 16f, new PosF(0f, 4f));
                    break;
            }
        });
    }

    private static TextInfo CreateTextInfo(SystemAppearance appearance) => TextInfo.Default with
    {
        Font = SystemFont.TryCreate(appearance.MenuFontFamily, out var font) ? font : SystemFont.Default,
        Size = appearance.MenuFontSize,
        Weight = new FontWeight(appearance.MenuFontWeight)
    };

    private void Batch(Action action)
    {
        lock (SyncRoot)
        {
            batchDepth++;
        }

        try
        {
            action();
        }
        finally
        {
            bool raise;
            lock (SyncRoot)
            {
                batchDepth--;
                raise = batchDepth == 0 && changedInBatch;
                if (raise) changedInBatch = false;
            }

            if (raise) Changed?.Invoke();
        }
    }

    private void Set<T>(ref T field, T value)
    {
        lock (SyncRoot)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return;
            field = value;

            if (batchDepth > 0)
            {
                changedInBatch = true;
                return;
            }
        }

        Changed?.Invoke();
    }
}
