namespace DotTray.Direct.Styling;

using DotTray.Direct.Animation;
using DotTray.Direct.Coloring;
using DotTray.Direct.Internal;
using DotTray.Direct.Items;
using DotTray.Direct.Primitives;
using DotTray.Direct.Typography;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// How a <see cref="PopupMenu"/> and its items look
/// </summary>
/// <remarks>
/// A new style looks like a Windows 11 menu in the current theme, use <see cref="AdaptToSystemTheme(Action{PopupStyle, SystemTheme}?)"/> to follow theme changes.<br/>
/// A style can be shared by several menus and changed from any thread, open menus update when it changes. Sizes are in DIPs
/// </remarks>
public sealed class PopupStyle
{
    private static readonly Lazy<PopupStyle> SystemDefault = new Lazy<PopupStyle>(static () =>
    {
        var style = new PopupStyle();
        style.AdaptToSystemTheme();
        return style;
    });

    internal static PopupStyle Default => SystemDefault.Value;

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

    [ThreadStatic]
    private static PopupStyle? themeWriter;

    [ThreadStatic]
    private static bool writingThemeDefaults;

    private readonly Lock _syncRoot = new Lock();

    private Action<PopupStyle, SystemTheme>? adaptation;
    private volatile bool adapting;
    private int batchDepth;
    private bool changedInBatch;
    private ThemedProperties overrides;

    internal event Action? Changed;

    /// <summary>
    /// Whether the style follows the theme of Windows, see <see cref="AdaptToSystemTheme(Action{PopupStyle, SystemTheme}?)"/>
    /// </summary>
    public bool IsAdaptingToSystemTheme => adapting;

    /// <summary>
    /// The background of the window
    /// </summary>
    public IDirectBrush Background
    {
        get;
        set => Set(ref field, value, ThemedProperties.Background);
    }

    /// <summary>
    /// The brush of the border
    /// </summary>
    public IDirectBrush BorderBrush
    {
        get;
        set => Set(ref field, value, ThemedProperties.BorderBrush);
    }

    /// <summary>
    /// The thickness of the border, 0 for none
    /// </summary>
    public float BorderThickness
    {
        get;
        set => Set(ref field, float.IsFinite(value) ? MathF.Max(0f, value) : 0f);
    } = 1f;

    /// <summary>
    /// The corners of the window
    /// </summary>
    public PopupCornerStyle CornerStyle
    {
        get;
        set => Set(ref field, Ensure.EnumIsValid(value));
    } = PopupCornerStyle.System;

    /// <summary>
    /// The space between the edge of the window and the items
    /// </summary>
    public int Padding
    {
        get;
        set => Set(ref field, Math.Max(0, value));
    } = 4;

    /// <summary>
    /// The shadow outside of the window, <see cref="PopupShadow.None"/> for none
    /// </summary>
    public PopupShadow Shadow
    {
        get;
        set => Set(ref field, value, ThemedProperties.Shadow);
    }

    /// <summary>
    /// The animation when a window opens, <see cref="NoAnimation.Instance"/> for none
    /// </summary>
    /// <remarks>
    /// A change applies from the next opening
    /// </remarks>
    public IAnimation ShowAnimation
    {
        get;
        set => Set(ref field, value);
    } = SystemMenuAnimation.Instance;

    /// <summary>
    /// The animation when the popup closes, <see cref="NoAnimation.Instance"/> for none like native menus
    /// </summary>
    /// <remarks>
    /// Only played when the whole popup closes, a submenu closes at once like a native submenu
    /// </remarks>
    public IAnimation HideAnimation
    {
        get;
        set => Set(ref field, value);
    } = NoAnimation.Instance;

    /// <summary>
    /// The direction the content flows in, the default layout of the process by default
    /// </summary>
    public FlowDirection FlowDirection
    {
        get;
        set => Set(ref field, Ensure.EnumIsValid(value));
    } = SystemAppearance.ReadFlowDirection();

    /// <summary>
    /// The text style of the items, the menu font of Windows by default
    /// </summary>
    public TextInfo TextInfo
    {
        get;
        set => Set(ref field, value, ThemedProperties.TextInfo);
    }

    /// <summary>
    /// The background of items
    /// </summary>
    public IDirectBrush ItemBackground
    {
        get;
        set => Set(ref field, value, ThemedProperties.ItemBackground);
    }

    /// <summary>
    /// The foreground of items, for the text and the indicators
    /// </summary>
    public IDirectBrush ItemForeground
    {
        get;
        set => Set(ref field, value, ThemedProperties.ItemForeground);
    }

    /// <summary>
    /// The background of the focused item
    /// </summary>
    public IDirectBrush ItemBackgroundHover
    {
        get;
        set => Set(ref field, value, ThemedProperties.ItemBackgroundHover);
    }

    /// <summary>
    /// The foreground of the focused item
    /// </summary>
    public IDirectBrush ItemForegroundHover
    {
        get;
        set => Set(ref field, value, ThemedProperties.ItemForegroundHover);
    }

    /// <summary>
    /// The background of disabled items
    /// </summary>
    public IDirectBrush ItemBackgroundDisabled
    {
        get;
        set => Set(ref field, value, ThemedProperties.ItemBackgroundDisabled);
    }

    /// <summary>
    /// The foreground of disabled items
    /// </summary>
    public IDirectBrush ItemForegroundDisabled
    {
        get;
        set => Set(ref field, value, ThemedProperties.ItemForegroundDisabled);
    }

    /// <summary>
    /// The foreground of secondary text, like <see cref="MenuItem.ShortcutText"/>
    /// </summary>
    public IDirectBrush ItemSecondaryForeground
    {
        get;
        set => Set(ref field, value, ThemedProperties.ItemSecondaryForeground);
    }

    /// <summary>
    /// The corner radius of the item background, 0 for square corners
    /// </summary>
    public float ItemCornerRadius
    {
        get;
        set => Set(ref field, float.IsFinite(value) ? MathF.Max(0f, value) : 0f);
    } = 4f;

    /// <summary>
    /// The space between the left and right edge of an item and its content
    /// </summary>
    public int ItemHorizontalPadding
    {
        get;
        set => Set(ref field, Math.Max(0, value));
    } = 12;

    /// <summary>
    /// The space between the top and bottom edge of an item and its content
    /// </summary>
    public int ItemVerticalPadding
    {
        get;
        set => Set(ref field, Math.Max(0, value));
    } = 7;

    /// <summary>
    /// The size of icons and the width of the column for icons and check marks
    /// </summary>
    public int IconSize
    {
        get;
        set => Set(ref field, Math.Max(1, value));
    } = 16;

    /// <summary>
    /// The space between the icon column and the text, twice as wide before <see cref="MenuItem.ShortcutText"/>
    /// </summary>
    public int ColumnSpacing
    {
        get;
        set => Set(ref field, Math.Max(0, value));
    } = 12;

    /// <summary>
    /// The brush of separator lines
    /// </summary>
    public IDirectBrush SeparatorBrush
    {
        get;
        set => Set(ref field, value, ThemedProperties.SeparatorBrush);
    }

    /// <summary>
    /// The thickness of separator lines
    /// </summary>
    public int SeparatorThickness
    {
        get;
        set => Set(ref field, Math.Max(1, value));
    } = 1;

    /// <summary>
    /// The space above and below separator lines
    /// </summary>
    public int SeparatorSpacing
    {
        get;
        set => Set(ref field, Math.Max(0, value));
    } = 4;

    private PopupStyle(PopupStyle source)
    {
        lock (source._syncRoot)
        {
            Background = source.Background;
            BorderBrush = source.BorderBrush;
            BorderThickness = source.BorderThickness;
            CornerStyle = source.CornerStyle;
            Padding = source.Padding;
            Shadow = source.Shadow;
            ShowAnimation = source.ShowAnimation;
            HideAnimation = source.HideAnimation;
            FlowDirection = source.FlowDirection;
            TextInfo = source.TextInfo;
            ItemBackground = source.ItemBackground;
            ItemForeground = source.ItemForeground;
            ItemBackgroundHover = source.ItemBackgroundHover;
            ItemForegroundHover = source.ItemForegroundHover;
            ItemBackgroundDisabled = source.ItemBackgroundDisabled;
            ItemForegroundDisabled = source.ItemForegroundDisabled;
            ItemSecondaryForeground = source.ItemSecondaryForeground;
            ItemCornerRadius = source.ItemCornerRadius;
            ItemHorizontalPadding = source.ItemHorizontalPadding;
            ItemVerticalPadding = source.ItemVerticalPadding;
            IconSize = source.IconSize;
            ColumnSpacing = source.ColumnSpacing;
            SeparatorBrush = source.SeparatorBrush;
            SeparatorThickness = source.SeparatorThickness;
            SeparatorSpacing = source.SeparatorSpacing;

            overrides = source.overrides;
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

    /// <summary>
    /// Applies the colors, shadow and text style of Windows 11 menus in <paramref name="theme"/>
    /// </summary>
    /// <remarks>
    /// Replaces every value that depends on the theme, also the ones set before. Sizes, corners and animations are kept. <see cref="SystemTheme.HighContrast"/> uses the colors of the active high contrast scheme
    /// </remarks>
    /// <param name="theme">The theme</param>
    /// <exception cref="ArgumentOutOfRangeException"></exception>
    public void ApplyTheme(SystemTheme theme)
    {
        Ensure.EnumIsValid(theme);

        lock (_syncRoot)
        {
            overrides = ThemedProperties.None;
        }

        ApplyTheme(theme, SystemThemeWatcher.Current);
    }

    /// <summary>
    /// Makes the style follow the theme of Windows
    /// </summary>
    /// <remarks>
    /// Applies the current theme right away and again whenever Windows switches between light, dark and high contrast or changes the menu font. <paramref name="configure"/> runs after each of these, on any thread.<br/>
    /// Values set outside of <paramref name="configure"/> are kept when the theme changes, values set inside it follow the theme
    /// </remarks>
    /// <param name="configure">Changes the style after a theme was applied, eg. to use own colors per theme</param>
    public void AdaptToSystemTheme(Action<PopupStyle, SystemTheme>? configure = null)
    {
        adaptation = configure;
        adapting = true;

        SystemThemeWatcher.Refresh();
        SystemThemeWatcher.Register(this);

        Adapt(SystemThemeWatcher.Current);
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
        BeginBatch();

        try
        {
            ApplyTheme(appearance.Theme, appearance);

            using (new ThemeWriteScope(this, false))
            {
                adaptation?.Invoke(this, appearance.Theme);
            }
        }
        finally
        {
            EndBatch();
        }
    }

    [MemberNotNull(
        nameof(Background),
        nameof(BorderBrush),
        nameof(Shadow),
        nameof(TextInfo),
        nameof(ItemBackground),
        nameof(ItemForeground),
        nameof(ItemBackgroundHover),
        nameof(ItemForegroundHover),
        nameof(ItemBackgroundDisabled),
        nameof(ItemForegroundDisabled),
        nameof(ItemSecondaryForeground),
        nameof(SeparatorBrush))]
    private void ApplyTheme(SystemTheme theme, SystemAppearance appearance)
    {
        BeginBatch();

        try
        {
            using (new ThemeWriteScope(this, true))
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
            }
        }
        finally
        {
            EndBatch();
        }
    }

    private void BeginBatch()
    {
        lock (_syncRoot)
        {
            batchDepth++;
        }
    }

    private void EndBatch()
    {
        bool raise;
        lock (_syncRoot)
        {
            batchDepth--;
            raise = batchDepth == 0 && changedInBatch;
            if (raise) changedInBatch = false;
        }

        if (raise) Changed?.Invoke();
    }

    private void Set<T>(ref T storage, T value, ThemedProperties property = ThemedProperties.None)
    {
        lock (_syncRoot)
        {
            if (property != ThemedProperties.None)
            {
                if (!ReferenceEquals(themeWriter, this)) overrides |= property;
                else if (!writingThemeDefaults) overrides &= ~property;
                else if ((overrides & property) != 0) return;
            }

            if (EqualityComparer<T>.Default.Equals(storage, value)) return;
            storage = value;

            if (batchDepth > 0)
            {
                changedInBatch = true;
                return;
            }
        }

        Changed?.Invoke();
    }

    private static TextInfo CreateTextInfo(SystemAppearance appearance) => TextInfo.Default with
    {
        Font = SystemFont.TryCreate(appearance.MenuFontFamily, out var font) ? font : SystemFont.Default,
        Size = appearance.MenuFontSize,
        Weight = new FontWeight(appearance.MenuFontWeight)
    };

    private readonly ref struct ThemeWriteScope
    {
        private readonly PopupStyle? _previousWriter;
        private readonly bool _previousDefaults;

        public ThemeWriteScope(PopupStyle style, bool defaults)
        {
            _previousWriter = themeWriter;
            _previousDefaults = writingThemeDefaults;

            themeWriter = style;
            writingThemeDefaults = defaults;
        }

        public void Dispose()
        {
            themeWriter = _previousWriter;
            writingThemeDefaults = _previousDefaults;
        }
    }

    [Flags]
    private enum ThemedProperties
    {
        None = 0,
        Background = 1 << 0,
        BorderBrush = 1 << 1,
        Shadow = 1 << 2,
        TextInfo = 1 << 3,
        ItemBackground = 1 << 4,
        ItemForeground = 1 << 5,
        ItemBackgroundHover = 1 << 6,
        ItemForegroundHover = 1 << 7,
        ItemBackgroundDisabled = 1 << 8,
        ItemForegroundDisabled = 1 << 9,
        ItemSecondaryForeground = 1 << 10,
        SeparatorBrush = 1 << 11
    }
}