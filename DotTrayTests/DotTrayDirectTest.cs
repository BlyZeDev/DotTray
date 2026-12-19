namespace DotTrayTests;

using DotTray;
using DotTray.Direct;
using DotTray.Direct.Animation;
using DotTray.Direct.Coloring;
using DotTray.Direct.Context;
using DotTray.Direct.Imaging;
using DotTray.Direct.Interaction;
using DotTray.Direct.Items;
using DotTray.Direct.Primitives;
using DotTray.Direct.Styling;
using DotTray.Direct.Typography;

public static class DotTrayDirectTest // These tests are mostly AI generated based on the library so I can focus on implementing
{
    public static async Task TestAsync()
    {
        Checks.RunAll();

        TrayTest[] tests =
        [
            new TrayTest("Items", System.Drawing.StockIconId.Application, ItemsScenario.Configure),
            new TrayTest("Collection and scrolling", System.Drawing.StockIconId.Info, CollectionScenario.Configure),
            new TrayTest("Styles, themes and animations", System.Drawing.StockIconId.Find, StylingScenario.Configure),
            new TrayTest("Interaction and drawing", System.Drawing.StockIconId.Warning, InteractionScenario.Configure)
        ];

        using (var cts = new CancellationTokenSource())
        {
            Console.CancelKeyPress += (_, args) =>
            {
                args.Cancel = true;
                cts.Cancel();
            };

            var icons = new List<NotifyIcon>();
            var handlers = new List<DirectPopupMenuHandler>();

            try
            {
                foreach (var test in tests)
                {
                    var handler = new DirectPopupMenuHandler();
                    handlers.Add(handler);

                    // Bytes instead of a handle, the icon is created again from the source when Explorer restarts
                    var icon = await NotifyIcon.CreateAsync(IconSource.FromBytes(Icons.Ico(test.Icon)), handler, cts.Token);
                    icons.Add(icon);

                    icon.SetToolTip(test.Name);

                    // Exceptions of the popup's callbacks arrive here on the popup thread, the popup closes and the handler keeps working
                    icon.UnhandledException += args =>
                    {
                        Console.WriteLine($"Handled on {Thread.CurrentThread.Name}: {args.Exception.GetType().Name}: {args.Exception.Message}");
                        args.Handled = true;
                    };

                    test.Configure(handler);
                }

                Console.WriteLine($"{tests.Length} icons running, press Ctrl+C to exit");

                try
                {
                    await Task.Delay(Timeout.Infinite, cts.Token);
                }
                catch (OperationCanceledException) { }
            }
            finally
            {
                foreach (var icon in icons) icon.Dispose();
                foreach (var handler in handlers) handler.Dispose();
            }

            // Every icon has to stop
            foreach (var icon in icons)
            {
                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
                {
                    try
                    {
                        await icon.WaitForCompletionAsync(timeout.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        Console.WriteLine("FAIL: an icon did not stop within 2 seconds");
                    }
                }
            }
        }
    }

    private sealed record TrayTest(string Name, System.Drawing.StockIconId Icon, Action<DirectPopupMenuHandler> Configure);
}

file static class Checks
{
    private static int passed;
    private static int failed;

    public static void RunAll()
    {
        passed = 0;
        failed = 0;

        CheckValues();
        CheckTypography();
        CheckCollection();
        CheckRadioGroup();
        CheckItems();
        CheckInteractions();
        CheckStyles();
        CheckAnimations();
        CheckImages();
        CheckHandler();

        Console.WriteLine($"Self checks finished: {passed} passed, {failed} failed");
    }

    private static void CheckValues()
    {
        var rect = new Rect(1, 2, 3, 4);
        Check("Rect", rect.Right == 4 && rect.Bottom == 6 && rect.Position == new Pos(1, 2) && rect.Dimensions == new Dim(3, 4));

        RectF converted = rect;
        Check("Implicit conversion to RectF", converted == new RectF(1f, 2f, 3f, 4f) && converted.Right == 4f);

        Check("Rgba.FromHex", Rgba.FromHex("#FF000080") == new Rgba(255, 0, 0, 128) && Rgba.FromHex("00FF00") == Rgba.Green);
        Check("Rgba presets", Rgba.Transparent.A == 0 && Rgba.Black.A == 255);
        Throws<ArgumentException>("DirectBrush.FromNative with a zero pointer", () => DirectBrush.FromNative(nint.Zero));

        Pos fromMouse = new MousePosition(3, 4);
        Check("Implicit conversion from MousePosition", fromMouse == new Pos(3, 4));
        ThrowsAny("Rgba.FromHex with invalid text", () => Rgba.FromHex("not a color"));

        GradientStop[] stops = [new GradientStop(Rgba.Red, 0f), new GradientStop(Rgba.Blue, 1f)];
        Check("Brush equality", SolidColorBrush.Red.Equals(new SolidColorBrush(Rgba.Red)) && new LinearGradientBrush(stops).Equals(new LinearGradientBrush(stops)) && !SolidColorBrush.Red.Equals(new LinearGradientBrush(stops)));
        Check("RadialGradientBrush extend mode", !new RadialGradientBrush(stops, extendMode: GradientExtendMode.Mirror).Equals(new RadialGradientBrush(stops, extendMode: GradientExtendMode.Wrap)));

        foreach (var easing in new[] { Easing.Linear, Easing.EaseIn, Easing.EaseOut, Easing.EaseInOut, Easing.CubicBezier(0.25f, 0.1f, 0.25f, 1f), Easing.Custom(x => x * x) })
        {
            Check("Easing goes from 0 to 1", Near(easing.Evaluate(0f), 0f) && Near(easing.Evaluate(1f), 1f) && Near(easing.Evaluate(2f), 1f));
        }

        Check("Easing curves", Easing.EaseIn.Evaluate(0.5f) < 0.5f && Easing.EaseOut.Evaluate(0.5f) > 0.5f && Near(Easing.EaseInOut.Evaluate(0.5f), 0.5f));
    }

    private static void CheckTypography()
    {
        Check("FontWeight", FontWeight.Bold.Value == 700 && new FontWeight(5000) == FontWeight.MaxValue);
        Check("TextInfo size is clamped", (TextInfo.Default with { Size = 5000f }).Size == TextInfo.MaxSize && (TextInfo.Default with { Size = float.NaN }).Size == TextInfo.MinSize);
        Throws<ArgumentOutOfRangeException>("TextInfo with an invalid alignment", () => _ = TextInfo.Default with { Align = (TextAlign)42 });
        Check("TextInfo.Default uses the menu font", TextInfo.Default.Size is > 0f and < 40f && TextInfo.Default.Font.Family.Length > 0);
        Check("LanguageTag", new LanguageTag("fr-FR").Value.Equals("fr-FR", StringComparison.OrdinalIgnoreCase));
        Check("default(LanguageTag) is empty, new() is the UI language", default(LanguageTag).Value == "" && new LanguageTag().Value.Equals(System.Globalization.CultureInfo.CurrentUICulture.Name, StringComparison.OrdinalIgnoreCase));

        const string missing = "Definitely Not An Installed Font";
        Check("SystemFont", SystemFont.IsInstalled(SystemFont.Default.Family) && !SystemFont.IsInstalled(missing) && new SystemFont(SystemFont.Default.Family.ToUpperInvariant()).Equals(SystemFont.Default));
        Throws<FontNotFoundException>("Missing SystemFont", () => new SystemFont(missing));
        Check("UserFont.IsValid with a missing file", !UserFont.IsValid(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ttf")));
        Throws<FileNotFoundException>("Missing UserFont", () => new UserFont(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ttf")));

        if (Fonts.TryLoadUserFont() is { } userFont) Check("UserFont from a file", userFont.Paths.Count == 1 && userFont.Family.Length > 0);
    }

    private static void CheckCollection()
    {
        var items = new PopupMenu().Items;

        var first = items.Add<MenuItem>(x => x.Text = "First");
        var third = items.Add<CheckItem>();
        var second = items.Insert<SeparatorItem>(1);
        Check("Add and Insert keep the order", items.Count == 3 && items[1] == second && items.IndexOf(third) == 2 && items.GetAs<MenuItem>(0).Text == "First");
        Throws<InvalidCastException>("GetAs with the wrong type", () => items.GetAs<CheckItem>(0));

        items.Move(0, 2);
        Check("Move", items[0] == second && items[2] == first);
        Throws<ArgumentOutOfRangeException>("Move out of range", () => items.Move(0, 10));

        Check("Remove", items.Remove(second) && !items.Remove(second));
        items.Add<SeparatorItem>();
        Check("RemoveAll", items.RemoveAll(item => item is SeparatorItem) == 1 && items.Count == 2);

        items.Clear();
        Check("Clear", items.IsEmpty);
    }

    private static void CheckRadioGroup()
    {
        var selections = new List<RadioItem?>();
        var group = new RadioItemGroup();
        group.SelectionChanged += selections.Add;

        var a = new RadioItem { Group = group };
        var b = new RadioItem();
        var c = new RadioItem { Group = group };
        group.Add(b);
        Check("RadioItemGroup.Items keeps the order items joined in", group.Items.SequenceEqual([a, c, b]));

        a.IsChecked = true;
        b.IsChecked = true;
        Check("Only one item of a group is checked", group.SelectedItem == b && !a.IsChecked && selections.SequenceEqual([a, b]));

        group.ClearSelection();
        Check("ClearSelection", group.SelectedItem is null && !b.IsChecked && selections[^1] is null);

        b.Group = new RadioItemGroup();
        Check("Moving to another group", group.Remove(a) && !group.Items.Contains(b) && group.Items.SequenceEqual([c]));
    }

    private static void CheckItems()
    {
        var item = new MenuItem { Text = "Item", AccessKey = 'i', ShortcutText = "Ctrl+I" };
        Check("MenuItem defaults", !item.IsDisabled && item.TextInfo is null && item.Submenu.Items.IsEmpty);
        Check("An empty shortcut text is null", new MenuItem { ShortcutText = "" }.ShortcutText is null);

        var styled = item.SetSubmenu<StyledMenu>(menu => menu.ShowAccent = true);
        Check("SetSubmenu", ReferenceEquals(item.Submenu, styled) && styled.ShowAccent);

        var icon = new IconItem { IconSize = -3 };
        Check("IconItem ignores an invalid size", icon.IconSize is null);

        var separator = new SeparatorItem { Thickness = 0, Spacing = -1 };
        Check("SeparatorItem clamps its values", separator.Thickness == 1 && separator.Spacing == 0);
    }

    private static void CheckInteractions()
    {
        var interacted = new List<ItemInteraction>();
        var toggle = new CheckItem { Interacted = interacted.Add };
        var interactive = (IInteractive)toggle;

        interactive.OnInteraction(MouseUpOf(MouseButtons.Left));
        interactive.OnInteraction(ActivatingOf(ActivationSource.Mouse));
        Check("CheckItem doesn't toggle before it is activated", !toggle.IsChecked && interacted.Count == 2);

        interactive.OnInteraction(ActivatedOf(ActivationSource.Space));
        Check("CheckItem toggles on Activated", toggle.IsChecked);

        var activating = ActivatingOf(ActivationSource.Enter);
        ((IInteractive)new MenuItem { Interacted = Menus.StayOpen }).OnInteraction(activating);
        Check("Handling Activating keeps the menu open", activating.Handled);

        var raised = 0;
        var gained = new FocusGained { Modifiers = KeyModifiers.None, Source = FocusSource.Keyboard };
        var disabled = (IInteractive)new MenuItem { IsDisabled = true, Interacted = _ => raised++ };
        disabled.OnInteraction(gained);
        disabled.OnInteraction(ActivatedOf(ActivationSource.Mouse));
        Check("A disabled item refuses the focus and is not interacted with", raised == 0 && gained.Handled);

        Throws<ArgumentOutOfRangeException>("Invalid modifier flags", () => new FocusLost { Modifiers = (KeyModifiers)0xFF00 });
        Throws<ArgumentOutOfRangeException>("Invalid mouse buttons", () => MouseUpOf((MouseButtons)0x7000));
        Check("Key codes without a name are accepted", new KeyDown { Modifiers = KeyModifiers.None, Key = (Key)0xF3, IsRepeat = false }.Key == (Key)0xF3);

        var up = MouseUpOf(MouseButtons.Left).ToString();
        Check("ToString shows Handled only where it exists", up.Contains("Button = Left", StringComparison.Ordinal) && !up.Contains("Handled", StringComparison.Ordinal)
            && ActivatingOf(ActivationSource.Mouse).ToString().Contains("Handled = False", StringComparison.Ordinal));
    }

    private static void CheckStyles()
    {
        var menu = new PopupMenu();
        var style = new PopupStyle();
        Check("A menu has no own style by default", menu.Style is null && !style.IsAdaptingToSystemTheme);

        menu.Style = style;
        style.Padding = -4;
        style.BorderThickness = -1f;
        style.IconSize = 0;
        Check("Sizes are clamped", menu.Style == style && style.Padding == 0 && style.BorderThickness == 0f && style.IconSize == 1);
        Throws<ArgumentOutOfRangeException>("Invalid corner style", () => style.CornerStyle = (PopupCornerStyle)99);

        style.ApplyTheme(SystemTheme.Light);
        var light = style.Background;
        style.ApplyTheme(SystemTheme.Dark);
        Check("ApplyTheme changes colors, not sizes", !light.Equals(style.Background) && style.Padding == 0);
        Throws<ArgumentOutOfRangeException>("ApplyTheme with an invalid theme", () => style.ApplyTheme((SystemTheme)42));

        var clone = style.Clone();
        clone.ItemForeground = SolidColorBrush.Red;
        Check("Clone is an independent copy", clone.Background.Equals(style.Background) && !style.ItemForeground.Equals(SolidColorBrush.Red));

        var themes = new List<SystemTheme>();
        style.AdaptToSystemTheme((target, theme) =>
        {
            themes.Add(theme);
            target.ItemBackgroundHover = SolidColorBrush.Blue;
        });
        Check("AdaptToSystemTheme applies right away", style.IsAdaptingToSystemTheme && themes.Count == 1 && themes[0] == PopupStyle.CurrentSystemTheme && style.ItemBackgroundHover.Equals(SolidColorBrush.Blue));

        style.StopAdaptingToSystemTheme();
        Check("StopAdaptingToSystemTheme", !style.IsAdaptingToSystemTheme);
    }

    private static void CheckAnimations()
    {
        Check("Fade fades linearly and Slide eases out by default", ReferenceEquals(new Fade { Duration = TimeSpan.FromMilliseconds(100) }.Easing, Easing.Linear) && ReferenceEquals(new Slide { Duration = TimeSpan.FromMilliseconds(100) }.Easing, Easing.Linear));

        var slide = new Slide { Duration = TimeSpan.FromSeconds(-1), Distance = -5f };
        Check("Slide clamps its values", slide.Duration == TimeSpan.Zero && slide.Distance == 0f && new Slide { Duration = TimeSpan.Zero, Distance = float.NaN }.Distance is null);
        Check("Fade clamps its duration", new Fade { Duration = TimeSpan.FromSeconds(-1) }.Duration == TimeSpan.Zero);
    }

    private static void CheckImages()
    {
        // A 1x1 red PNG
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8DwHwAFBQIAX8jx0gAAAABJRU5ErkJggg==");

        using (var stream = new MemoryStream(png))
        {
            Check("DirectImage.FromBytes and FromStream", DirectImage.FromBytes(png).Dimensions == new Dim(1, 1) && DirectImage.FromStream(stream).Dimensions == new Dim(1, 1));
        }

        Throws<InvalidDataException>("DirectImage.FromBytes with invalid data", () => DirectImage.FromBytes([1, 2, 3]));
        Throws<FileNotFoundException>("DirectImage.FromFile with a missing file", () => DirectImage.FromFile("does-not-exist.png"));
        Check("DirectImage.FromIconSource", Icons.Stock(System.Drawing.StockIconId.Folder).Dimensions == new Dim(16, 16));
    }

    private static void CheckHandler()
    {
        var handler = new DirectPopupMenuHandler();
        var menu = handler.UseMenu<StyledMenu>();
        Check("UseMenu", ReferenceEquals(handler.Menu, menu) && !handler.IsOpen);

        handler.Dispose();
        handler.Dispose();
        Throws<ObjectDisposedException>("Open after Dispose", () => handler.Open(Pos.Empty));
    }

    private static MouseUp MouseUpOf(MouseButtons button) => new MouseUp
    {
        Modifiers = KeyModifiers.None,
        Position = Pos.Empty,
        ScreenPosition = Pos.Empty,
        Buttons = MouseButtons.None,
        Button = button
    };

    private static Activating ActivatingOf(ActivationSource source) => new Activating { Modifiers = KeyModifiers.None, Source = source };

    private static Activated ActivatedOf(ActivationSource source) => new Activated { Modifiers = KeyModifiers.None, Source = source };

    private static bool Near(float actual, float expected) => MathF.Abs(actual - expected) <= 0.01f;

    public static void Report(string name, bool condition)
    {
        Console.WriteLine($"{(condition ? "PASS" : "FAIL")}: {name}");
    }

    private static void Check(string name, bool condition)
    {
        if (condition)
        {
            passed++;
            return;
        }

        failed++;
        Console.WriteLine("FAIL: " + name);
    }

    private static void Throws<TException>(string name, Action action) where TException : Exception
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Check($"{name} (threw {ex.GetType().Name})", ex is TException);
            return;
        }

        Check($"{name} (nothing was thrown)", false);
    }

    private static void ThrowsAny(string name, Action action) => Throws<Exception>(name, action);
}

file static class Menus
{
    public static readonly Action<ItemInteraction> StayOpen = interaction =>
    {
        if (interaction is Activating activating) activating.Handled = true;
    };

    public static Action<ItemInteraction> OnActivated(Action action, bool stayOpen = false) => interaction =>
    {
        if (interaction is Activating activating) activating.Handled = stayOpen;
        else if (interaction is Activated) action();
    };

    public static Action<ItemInteraction> Log(string name) => interaction =>
    {
        if (interaction is not MouseMoved) Console.WriteLine($"{name}: {interaction}");
    };

    public static MenuItem AddHeader(this MenuItemCollection items, string text) => items.Add<MenuItem>(x =>
    {
        x.Text = text;
        x.IsDisabled = true;
        x.TextInfo = TextInfo.Default with { Weight = FontWeight.Bold };
    });

    public static MenuItemCollection AddGroup(this MenuItemCollection items, string text) => items.Add<MenuItem>(x => x.Text = text).Submenu.Items;

    public static MenuItem AddAction(this MenuItemCollection items, string text, Action action) => items.Add<MenuItem>(x =>
    {
        x.Text = text;
        x.Interacted = OnActivated(action, stayOpen: true);
    });

    public static MenuItem AddCycle<T>(this MenuItemCollection items, string name, (string Label, T Value)[] options, Action<T> apply, int initial = 0) => items.Add<MenuItem>(x =>
    {
        var index = initial;

        x.Text = $"{name}: {options[index].Label}";
        x.Interacted = OnActivated(() =>
        {
            index = (index + 1) % options.Length;
            apply(options[index].Value);
            x.Text = $"{name}: {options[index].Label}";
        }, stayOpen: true);
    });

    public static MenuItem AddEnumCycle<TEnum>(this MenuItemCollection items, string name, Action<TEnum> apply) where TEnum : struct, Enum
        => items.AddCycle(name, Enum.GetValues<TEnum>().Select(value => (value.ToString(), value)).ToArray(), apply);
}

file static class Icons
{
    public static byte[] Ico(System.Drawing.StockIconId id)
    {
        using (var icon = System.Drawing.SystemIcons.GetStockIcon(id, System.Drawing.StockIconOptions.ShellIconSize))
        using (var stream = new MemoryStream())
        {
            icon.Save(stream);
            return stream.ToArray();
        }
    }

    public static DirectImage Stock(System.Drawing.StockIconId id)
    {
        using (var icon = System.Drawing.SystemIcons.GetStockIcon(id, System.Drawing.StockIconOptions.SmallIcon))
        {
            return DirectImage.FromIconSource(IconSource.FromHandle(icon.Handle), 16);
        }
    }
}

file static class Fonts
{
    public static Font Pick(string family) => SystemFont.TryCreate(family, out var font) ? font : SystemFont.Default;

    public static UserFont? TryLoadUserFont()
    {
        var directory = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

        foreach (var file in new[] { "segoeui.ttf", "arial.ttf" })
        {
            if (UserFont.TryCreate(Path.Combine(directory, file), out var font)) return font;
        }

        return null;
    }
}

file static class ItemsScenario
{
    public static void Configure(DirectPopupMenuHandler handler)
    {
        var items = handler.Menu.Items;
        var folder = Icons.Stock(System.Drawing.StockIconId.Folder);
        var help = Icons.Stock(System.Drawing.StockIconId.Help);

        items.Add<IconItem>(x =>
        {
            x.Text = "Open, closes the menu";
            x.Icon = folder;
            x.ShortcutText = "Ctrl+O";
            x.AccessKey = 'O';
            x.Interacted = Menus.Log("Open");
        });
        items.Add<MenuItem>(x =>
        {
            x.Text = "Save, aligned without an icon";
            x.ShortcutText = "Ctrl+S";
            x.Interacted = Menus.Log("Save");
        });
        var disabled = items.Add<IconItem>(x =>
        {
            x.Text = "Disabled with an icon";
            x.Icon = help;
            x.IsDisabled = true;
        });
        items.AddAction("Toggle IsDisabled of the item above", () => disabled.IsDisabled = !disabled.IsDisabled);
        items.Add<MenuItem>(x =>
        {
            x.Text = "Disabled with a submenu, never opens or closes the menu";
            x.IsDisabled = true;
            x.Submenu.Items.Add<MenuItem>(child => child.Text = "FAIL: this must never be visible");
        });
        items.Add<IconItem>(x =>
        {
            x.Text = "Tinted icon, a blue overlay";
            x.Icon = folder;
            x.IconOptions = ImageOptions.Default with { Tint = new SolidColorBrush(new Rgba(0, 120, 212, 160)) };
        });
        items.Add<AlignedItem>();
        items.Add<MenuItem>(x =>
        {
            x.Text = "Own brushes";
            x.Background = new SolidColorBrush(new Rgba(40, 40, 60));
            x.Foreground = SolidColorBrush.White;
            x.BackgroundHover = LinearGradientBrush.Horizontal(new Rgba(0, 120, 212), new Rgba(0, 200, 150));
        });

        items.Add<SeparatorItem>();
        items.Add<CheckItem>(x => x.Text = "Check, closes the menu");
        items.Add<CheckItem>(x =>
        {
            x.Text = "Check, stays open";
            x.IsChecked = true;
            x.Interacted = Menus.StayOpen;
        });

        var group = new RadioItemGroup();
        group.SelectionChanged += item => Console.WriteLine($"Radio selection: {item?.Text ?? "none"}");

        for (var i = 1; i <= 3; i++)
        {
            var number = i;

            items.Add<RadioItem>(x =>
            {
                x.Text = $"Radio {number}";
                x.Group = group;
                x.IsChecked = number == 1;
                x.Interacted = Menus.StayOpen;
            });
        }

        items.AddAction("Clear the radio selection", group.ClearSelection);

        items.Add<SeparatorItem>();
        AddSubmenus(items);
        AddSeparators(items.AddGroup("Separators"));
        AddTypography(items.AddGroup("Typography"));
    }

    private static void AddSubmenus(MenuItemCollection items)
    {
        var nested = items.AddGroup("Nested submenus");
        nested.Add<MenuItem>(x =>
        {
            x.Text = "Level 2";
            x.Submenu.Items.Add<MenuItem>(level3 =>
            {
                level3.Text = "Level 3";
                level3.Submenu.Items.Add<MenuItem>(level4 => level4.Text = "Level 4");
            });
        });
        nested.Add<MenuItem>(x => x.Text = "Empty submenu, no arrow");

        items.Add<MenuItem>(x =>
        {
            x.Text = "Own submenu type";
            x.SetSubmenu<StyledMenu>(menu => menu.ShowAccent = true).Items.Add<MenuItem>(child => child.Text = "Inside a StyledMenu");
        });
    }

    private static void AddSeparators(MenuItemCollection items)
    {
        items.Add<MenuItem>(x => x.Text = "Default");
        items.Add<SeparatorItem>();
        items.Add<MenuItem>(x => x.Text = "Thick, red, more spacing");
        items.Add<SeparatorItem>(x =>
        {
            x.Thickness = 4;
            x.Spacing = 8;
            x.Brush = SolidColorBrush.Red;
        });
        items.Add<MenuItem>(x => x.Text = "Square gradient");
        items.Add<SeparatorItem>(x =>
        {
            x.Thickness = 2;
            x.IsRounded = false;
            x.Brush = LinearGradientBrush.Horizontal(Rgba.Red, Rgba.Blue);
        });
    }

    private static void AddTypography(MenuItemCollection items)
    {
        AddSample(items, "Bold", info => info with { Weight = FontWeight.Bold });
        AddSample(items, "Light italic", info => info with { Weight = FontWeight.Light, Style = FontStyle.Italic });
        AddSample(items, "Condensed", info => info with { Stretch = FontStretch.Condensed });
        AddSample(items, "Size 24", info => info with { Size = 24f });
        AddSample(items, "Consolas", info => info with { Font = Fonts.Pick("Consolas") });
        AddSample(items, "Centered", info => info with { Align = TextAlign.Center });
        AddSample(items, "Right aligned", info => info with { Align = TextAlign.Right });
        AddSample(items, "Straße (de-DE)", info => info with { Language = new LanguageTag("de-DE") });
        AddSample(items, "🪼🔥 Emoji", info => info);

        if (Fonts.TryLoadUserFont() is { } userFont) AddSample(items, $"UserFont ({userFont.Family})", info => info with { Font = userFont });
    }

    private static void AddSample(MenuItemCollection items, string text, Func<TextInfo, TextInfo> style) => items.Add<MenuItem>(x =>
    {
        x.Text = text;
        x.TextInfo = style(TextInfo.Default);
    });
}

file static class CollectionScenario
{
    public static void Configure(DirectPopupMenuHandler handler)
    {
        var menu = handler.Menu;
        var items = menu.Items;
        var opened = 0;
        var counter = 0;
        var status = default(MenuItem)!;
        var lazy = default(MenuItem)!;

        void Refresh() => status.Text = $"{items.OfType<DynamicItem>().Count()} dynamic items, opened {opened} time(s)";

        void AddDynamic(int count, int? index = null)
        {
            for (var i = 0; i < count; i++)
            {
                var number = ++counter;
                void Configure(DynamicItem item)
                {
                    item.Number = number;
                    item.Text = $"Dynamic #{number}, click to remove";
                    item.Interacted = Menus.OnActivated(() =>
                    {
                        items.Remove(item);
                        Refresh();
                    }, stayOpen: true);
                }

                if (index is { } at) items.Insert<DynamicItem>(at, Configure);
                else items.Add<DynamicItem>(Configure);
            }

            Refresh();
        }

        void Build()
        {
            status = items.Add<MenuItem>(x => x.IsDisabled = true);
            items.Add<SeparatorItem>();

            items.AddAction("Add one", () => AddDynamic(1));
            items.AddAction("Insert one before the first dynamic item", () =>
            {
                var first = items.OfType<DynamicItem>().FirstOrDefault();
                AddDynamic(1, first is null ? items.Count : items.IndexOf(first));
            });
            items.AddAction("Add 60, taller than the screen so it scrolls", () => AddDynamic(60));
            items.AddAction("Move the first dynamic item to the end", () =>
            {
                var dynamics = items.OfType<DynamicItem>().ToArray();
                if (dynamics.Length > 1) items.Move(items.IndexOf(dynamics[0]), items.IndexOf(dynamics[^1]));
            });
            items.AddAction("Remove the even ones", () =>
            {
                items.RemoveAll(item => item is DynamicItem { Number: var number } && number % 2 == 0);
                Refresh();
            });
            items.AddAction("Remove all dynamic items", () =>
            {
                items.RemoveAll(item => item is DynamicItem);
                Refresh();
            });
            items.AddAction("Clear everything, the menu closes and is rebuilt on the next opening", items.Clear);

            items.Add<SeparatorItem>();
            lazy = items.Add<MenuItem>(x =>
            {
                x.Text = "Rebuilt on every opening";
                x.Submenu.Opening += () => Console.WriteLine("Lazy submenu: Opening");
                x.Submenu.Closed += () => Console.WriteLine("Lazy submenu: Closed");
            });
            items.Add<MenuItem>(x =>
            {
                x.Text = "Submenu that empties itself";

                var submenuItems = x.Submenu.Items;
                submenuItems.AddAction("Clear this submenu, only it closes", submenuItems.Clear);
            });
            items.Add<SeparatorItem>();

            Refresh();
        }

        Build();

        menu.Opening += () =>
        {
            opened++;

            if (items.IsEmpty) Build();

            lazy.Submenu.Items.Clear();
            for (var i = 1; i <= 3; i++)
            {
                var number = i;
                lazy.Submenu.Items.Add<MenuItem>(x => x.Text = $"Built at {DateTime.Now:T} #{number}");
            }

            Refresh();
        };
        menu.Closed += () => Console.WriteLine("Collection menu: Closed");
    }
}

file enum AnimationKind
{
    System,
    None,
    Fade,
    Slide,
    Zoom,
    Wipe
}

file static class StylingScenario
{
    private static readonly GradientStop[] Dusk =
    [
        new GradientStop(new Rgba(30, 30, 60), 0f),
        new GradientStop(new Rgba(90, 40, 120), 1f)
    ];

    private static readonly IDirectBrush Rainbow = LinearGradientBrush.FromAngle(
    [
        new GradientStop(Rgba.Red, 0f),
        new GradientStop(Rgba.Green, 0.5f),
        new GradientStop(Rgba.Blue, 1f)
    ], 45f);

    public static void Configure(DirectPopupMenuHandler handler)
    {
        var style = new PopupStyle().AdaptToSystemTheme();
        var menu = handler.UseMenu<StyledMenu>(m => m.Style = style);
        var items = menu.Items;

        items.AddHeader("PopupStyle of this menu");
        items.AddEnumCycle<PopupCornerStyle>("CornerStyle", value => style.CornerStyle = value);
        items.AddCycle("Padding", [("4", 4), ("0", 0), ("12", 12)], value => style.Padding = value);
        items.AddCycle("ItemVerticalPadding", [("7", 7), ("2", 2), ("12", 12)], value => style.ItemVerticalPadding = value);
        items.AddCycle("ItemCornerRadius", [("4", 4f), ("0", 0f), ("10", 10f)], value => style.ItemCornerRadius = value);
        items.AddCycle("BorderThickness", [("1", 1f), ("0", 0f), ("4", 4f)], value => style.BorderThickness = value);
        items.AddCycle<IDirectBrush?>("Background", [("theme", null), ("Gradient", new LinearGradientBrush(Dusk)), ("Radial", new RadialGradientBrush(Dusk))], value => style.Background = value ?? Theme().Background);
        items.AddCycle<IDirectBrush?>("ItemBackgroundHover", [("theme", null), ("Rainbow", Rainbow), ("Orange", new SolidColorBrush(new Rgba(255, 140, 0)))], value => style.ItemBackgroundHover = value ?? Theme().ItemBackgroundHover);
        items.AddCycle<PopupShadow?>("Shadow", [("theme", null), ("None", PopupShadow.None), ("Red glow", new PopupShadow(Rgba.Red with { A = 160 }, 24f, new PosF(0f, 0f)))], value => style.Shadow = value ?? Theme().Shadow);
        items.AddEnumCycle<FlowDirection>("FlowDirection", value => style.FlowDirection = value);
        items.AddCycle("Own DrawBackground and DrawBorder", [("off", false), ("on", true)], value => menu.ShowAccent = value);

        items.Add<SeparatorItem>();
        AddThemes(items.AddGroup("Themes"), style);
        AddAnimations(items.AddGroup("Animations"), style, handler);

        items.Add<SeparatorItem>();
        items.Add<MenuItem>(x =>
        {
            x.Text = "Submenu inherits the style";
            x.Submenu.Items.Add<MenuItem>(child => child.Text = "Same look as the menu");
        });
        items.Add<MenuItem>(x =>
        {
            x.Text = "Submenu with its own style";
            x.Submenu.Style = new PopupStyle
            {
                CornerStyle = PopupCornerStyle.Square,
                Background = new LinearGradientBrush(Dusk),
                BorderBrush = SolidColorBrush.Green,
                BorderThickness = 3f,
                Shadow = PopupShadow.None,
                ItemForeground = SolidColorBrush.White,
                ItemForegroundHover = SolidColorBrush.White
            };
            x.Submenu.Items.Add<MenuItem>(child => child.Text = "Light text on a dark background");
        });
    }

    private static void AddThemes(MenuItemCollection items, PopupStyle style)
    {
        foreach (var theme in Enum.GetValues<SystemTheme>())
        {
            items.AddAction($"ApplyTheme({theme}), stops adapting", () =>
            {
                style.StopAdaptingToSystemTheme();
                style.ApplyTheme(theme);
            });
        }

        items.AddAction("AdaptToSystemTheme, switch the Windows mode to see it", () => style.AdaptToSystemTheme());
        items.AddAction("AdaptToSystemTheme with an own hover color per theme", () => style.AdaptToSystemTheme((target, theme) =>
        {
            if (theme != SystemTheme.HighContrast) target.ItemBackgroundHover = new SolidColorBrush(theme == SystemTheme.Dark ? new Rgba(0, 90, 160) : new Rgba(200, 225, 255));
        }));
        items.AddAction("Log the theme", () => Console.WriteLine($"System theme: {PopupStyle.CurrentSystemTheme}, adapting: {style.IsAdaptingToSystemTheme}"));
    }

    private static void AddAnimations(MenuItemCollection items, PopupStyle style, DirectPopupMenuHandler handler)
    {
        var show = AnimationKind.System;
        var hide = AnimationKind.None;
        var easing = Easing.EaseOut;
        var duration = TimeSpan.FromMilliseconds(200);

        IAnimation Create(AnimationKind kind) => kind switch
        {
            AnimationKind.None => NoAnimation.Instance,
            AnimationKind.Fade => new Fade { Duration = duration, Easing = easing },
            AnimationKind.Slide => new Slide { Duration = duration, Easing = easing, Reveal = true },
            AnimationKind.Zoom => new ZoomAnimation { Duration = duration, Easing = easing },
            AnimationKind.Wipe => new WipeAnimation { Duration = duration, Easing = easing },
            _ => SystemMenuAnimation.Instance
        };

        void Apply()
        {
            style.ShowAnimation = Create(show);
            style.HideAnimation = Create(hide);
        }

        items.AddHeader("Applies to the next opening");
        items.AddEnumCycle<AnimationKind>("Show", value =>
        {
            show = value;
            Apply();
        });
        items.AddCycle("Hide", Enum.GetValues<AnimationKind>().Select(value => (value.ToString(), value)).ToArray(), value =>
        {
            hide = value;
            Apply();
        }, 1);
        items.AddCycle("Easing", [("EaseOut", Easing.EaseOut), ("Linear", Easing.Linear), ("Overshoot", Easing.CubicBezier(0.68f, -0.55f, 0.27f, 1.55f)), ("Custom steps", Easing.Custom(t => MathF.Floor(t * 4f) / 4f))], value =>
        {
            easing = value;
            Apply();
        });
        items.AddCycle("Duration", [("200 ms", TimeSpan.FromMilliseconds(200)), ("600 ms", TimeSpan.FromMilliseconds(600)), ("1500 ms", TimeSpan.FromMilliseconds(1500))], value =>
        {
            duration = value;
            Apply();
        });
        items.AddAction("Close and reopen at (300, 300) after a second", () => _ = Task.Run(async () =>
        {
            handler.Close();
            await Task.Delay(1000);
            handler.Open(new Pos(300, 300));
        }));
    }

    private static PopupStyle Theme()
    {
        var theme = new PopupStyle();
        theme.ApplyTheme(PopupStyle.CurrentSystemTheme);
        return theme;
    }
}

file static class InteractionScenario
{
    public static void Configure(DirectPopupMenuHandler handler)
    {
        var menu = handler.Menu;
        var items = menu.Items;
        var logMoves = false;
        var stayOpen = true;

        var closed = false;

        menu.Opening += () =>
        {
            closed = false;
            Console.WriteLine("Interaction menu: Opening");
        };
        menu.Closed += () =>
        {
            closed = true;
            Console.WriteLine($"Interaction menu: Closed, IsOpen: {handler.IsOpen}");
        };

        items.Add<GuardItem>(x =>
        {
            x.Text = "Run the context checks, closes the menu";
            x.Interacted = interaction =>
            {
                if (interaction is Activated) Checks.Report("Activated arrives after Closed", closed);
            };
        });

        items.Add<MenuItem>(x =>
        {
            x.Text = "Log every interaction of this item";
            x.Interacted = interaction =>
            {
                if (interaction is Activating activating) activating.Handled = stayOpen;
                if (interaction is not MouseMoved || logMoves) Console.WriteLine($"{interaction}, IsOpen: {handler.IsOpen}");
            };
        });
        items.AddCycle("Activating it", [("keeps the menu open", true), ("closes first, then delivers Activated", false)], value => stayOpen = value);
        items.AddCycle("Log MouseMoved", [("off", false), ("on", true)], value => logMoves = value);

        var keys = items.AddGroup("Access keys, press them while open");
        keys.Add<MenuItem>(x =>
        {
            x.Text = "Every (E), pressing E cycles";
            x.AccessKey = 'e';
            x.Interacted = Menus.Log("Every");
        });
        keys.Add<MenuItem>(x =>
        {
            x.Text = "Edit (E)";
            x.AccessKey = 'E';
            x.Interacted = Menus.Log("Edit");
        });
        keys.Add<MenuItem>(x =>
        {
            x.Text = "Z is not in the text";
            x.AccessKey = 'z';
            x.Interacted = Menus.Log("Hidden key");
        });
        keys.Add<MenuItem>(x =>
        {
            x.Text = "Disabled (D), never focused";
            x.AccessKey = 'd';
            x.IsDisabled = true;
        });

        items.Add<SeparatorItem>();
        items.Add<ToggleItem>(x =>
        {
            x.Text = "Toggles on a right click as well";
            x.Interacted = Menus.StayOpen;
        });
        items.Add<BadgeItem>(x =>
        {
            x.Text = "Badge, click to count";
            x.Count = 3;
            x.Interacted = Menus.OnActivated(() => x.Count *= 10, stayOpen: true);
        });
        items.Add<BadgeItem>(x =>
        {
            x.Text = "Its badge lines up with the one above";
            x.Count = 1;
        });
        items.Add<SliderItem>();

        var drawing = items.AddGroup("Drawing");
        drawing.Add<DrawingGalleryItem>();
        drawing.Add<ClipLeakItem>();
        drawing.Add<TextItem>();
        drawing.Add<MetricsItem>();

        items.Add<SeparatorItem>();
        items.AddAction("Close after 2 seconds", () => _ = Task.Delay(2000).ContinueWith(_ => handler.Close()));
        items.AddAction("Log IsOpen", () => Console.WriteLine("IsOpen: " + handler.IsOpen));
        items.AddAction("Replace this menu with UseMenu from the next opening", () => handler.UseMenu<StyledMenu>(replacement =>
        {
            replacement.ShowAccent = true;
            replacement.Items.AddHeader("Replaced root menu");
            replacement.Items.AddAction("Restore the original menu", () =>
            {
                handler.UseMenu<PopupMenu>();
                Configure(handler);
            });
        }));
    }
}

file sealed class DynamicItem : MenuItem
{
    public int Number { get; set; }
}

file sealed class StyledMenu : PopupMenu
{
    private static readonly SolidColorBrush Accent = new SolidColorBrush(new Rgba(0, 120, 212));

    public bool ShowAccent
    {
        get;
        set
        {
            if (field == value) return;

            field = value;
            Invalidate();
        }
    }

    protected override void DrawBackground(DrawingContext context, Rect bounds)
    {
        base.DrawBackground(context, bounds);

        if (ShowAccent) context.FillRect(context.IsRightToLeft ? new RectF(bounds.Right - 4, bounds.Y, 4, bounds.Height) : new RectF(bounds.X, bounds.Y, 4, bounds.Height), Accent);
    }

    protected override void DrawBorder(DrawingContext context, Rect bounds)
    {
        if (ShowAccent) context.DrawRect(new RectF(bounds.X + 1, bounds.Y + 1, bounds.Width - 2, bounds.Height - 2), Accent, 2f);
        else base.DrawBorder(context, bounds);
    }
}

file sealed class ZoomAnimation : IAnimation
{
    public required TimeSpan Duration { get; init; }

    public required Easing Easing { get; init; }

    public void Apply(PopupAnimationContext context)
    {
        var opening = context.Phase is PopupAnimationPhase.Open;

        context.ScaleOrigin = context.AnchorPoint;
        context.ScaleX.Animate(opening ? 0.85f : 1f, opening ? 1f : 0.85f, Duration, Easing);
        context.ScaleY.Animate(opening ? 0.85f : 1f, opening ? 1f : 0.85f, Duration, Easing);
        context.Opacity.Animate(opening ? 0f : 1f, opening ? 1f : 0f, Duration, Easing);
    }
}

file sealed class WipeAnimation : IAnimation
{
    public required TimeSpan Duration { get; init; }

    public required Easing Easing { get; init; }

    public void Apply(PopupAnimationContext context)
    {
        var opening = context.Phase is PopupAnimationPhase.Open;
        float width = context.Size.Width;
        float height = context.Size.Height;

        context.ClipRight.Animate(opening ? 0f : width, opening ? width : 0f, Duration, Easing);
        context.ClipBottom.Animate(opening ? 0f : height, opening ? height : 0f, Duration, Easing, TimeSpan.FromMilliseconds(40));
        context.Opacity.Set(1f);
        context.OffsetY.Clear();
    }
}

file sealed class ToggleItem : CheckItem
{
    protected override bool ShouldToggle(ItemInteraction interaction) => base.ShouldToggle(interaction) || interaction is MouseUp { Button: MouseButtons.Right };

    protected override void DrawCheckedIndicator(DrawingContext context, RectF box) => context.FillEllipse(box, GetCurrentForeground(context.Style));

    protected override void DrawUncheckedIndicator(DrawingContext context, RectF box) => context.DrawEllipse(box, GetCurrentForeground(context.Style), 1.5f);
}

file sealed class BadgeItem : MenuItem
{
    private const int BadgePadding = 6;

    private static readonly SharedMeasure<int> BadgeColumn = SharedMeasure.Max<BadgeItem>(static (item, context) => item.MeasureBadge(context));

    public int Count
    {
        get;
        set
        {
            if (field == value) return;

            field = value;
            Update();
        }
    }

    protected override Dim MeasureContent(MeasuringContext context)
    {
        var content = base.MeasureContent(context);
        return new Dim(content.Width + context.Style.ColumnSpacing + context.GetShared(BadgeColumn), content.Height);
    }

    protected override void DrawContent(DrawingContext context, Rect bounds)
    {
        var badgeWidth = context.GetShared(BadgeColumn);
        var ltr = context.Mirror(bounds);

        base.DrawContent(context, context.Mirror(new Rect(ltr.X, bounds.Y, Math.Max(0, bounds.Width - badgeWidth - context.Style.ColumnSpacing), bounds.Height)));

        var textInfo = BadgeInfo(context);
        var height = context.GetFontMetrics(textInfo).LineHeight + 2f;
        var badge = context.Mirror(new RectF(ltr.Right - badgeWidth, bounds.Y + (bounds.Height - height) / 2f, badgeWidth, height));

        context.FillRoundedRect(badge, badge.Height / 2f, SolidColorBrush.Red);
        context.DrawText(badge, Count.ToString(), textInfo with { Align = TextAlign.Center }, SolidColorBrush.White);
    }

    private int MeasureBadge(MeasuringContext context) => (int)MathF.Ceiling(context.MeasureText(Count.ToString(), BadgeInfo(context)).Width) + BadgePadding * 2;

    private TextInfo BadgeInfo(ContextBase context)
    {
        var info = GetTextInfo(context.Style);
        return info with { Size = info.Size * 0.8f };
    }
}

file sealed class SliderItem : MenuItemBase, IInteractive
{
    private const int Width = 200;
    private const int Height = 30;
    private const int Margin = 12;

    private bool focused;
    private int width = Width;

    public int Value
    {
        get;
        private set
        {
            value = Math.Clamp(value, 0, 100);
            if (field == value) return;

            field = value;
            Console.WriteLine("Slider: " + value);
            Invalidate();
        }
    } = 50;

    void IInteractive.OnInteraction(ItemInteraction interaction)
    {
        switch (interaction)
        {
            case FocusGained: focused = true; Invalidate(); break;
            case FocusLost: focused = false; Invalidate(); break;

            case MouseWheel wheel: Value += wheel.Delta > 0 ? 5 : -5; wheel.Handled = true; break;
            case KeyDown { Key: Key.Left } left: Value -= 5; left.Handled = true; break;
            case KeyDown { Key: Key.Right } right: Value += 5; right.Handled = true; break;
            case Activating activating: activating.Handled = true; break;

            case MouseDown { Button: MouseButtons.Left } down: SetFromPosition(down.Position.X); break;
            case MouseMoved moved when moved.Buttons.HasFlag(MouseButtons.Left): SetFromPosition(moved.Position.X); break;
        }
    }

    protected override Dim Measure(MeasuringContext context) => new Dim(Width, Height);

    protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;
        var style = context.Style;

        width = bounds.Width;

        if (focused) context.FillRoundedRect(bounds, style.ItemCornerRadius, style.ItemBackgroundHover);

        var track = new RectF(bounds.X + Margin, bounds.Y + (bounds.Height - 4) / 2f, bounds.Width - Margin * 2, 4);
        context.FillRoundedRect(track, 2f, style.SeparatorBrush);
        context.FillRoundedRect(new RectF(track.X, track.Y, track.Width * Value / 100f, track.Height), 2f, style.ItemForeground);
    }

    private void SetFromPosition(int x) => Value = (int)MathF.Round((x - Margin) * 100f / Math.Max(1, width - Margin * 2));
}

file sealed class DrawingGalleryItem : MenuItemBase
{
    private const int Cell = 40;
    private const int Gap = 6;
    private const int Columns = 8;
    private const int Rows = 3;

    private static readonly SolidColorBrush Panel = new SolidColorBrush(new Rgba(40, 40, 48));
    private static readonly LinearGradientBrush Sunset = LinearGradientBrush.Vertical(new Rgba(255, 200, 60), new Rgba(220, 40, 90));

    private static readonly GradientStop[] Stops = [new GradientStop(Rgba.Red, 0f), new GradientStop(Rgba.Green, 0.5f), new GradientStop(Rgba.Blue, 1f)];

    private static readonly IDirectBrush[] Brushes =
    [
        LinearGradientBrush.Vertical(Rgba.Red, Rgba.Blue),
        LinearGradientBrush.Horizontal(Rgba.Green, Rgba.White),
        LinearGradientBrush.FromAngle(Stops, 45f),
        new LinearGradientBrush(Stops, new PosF(0f, 0f), new PosF(0.3f, 0.3f), GradientExtendMode.Wrap),
        new RadialGradientBrush(Stops),
        new RadialGradientBrush(Stops, new PosF(0.5f, 0.5f), new PosF(0.5f, 0.5f), new PosF(0.25f, -0.25f)),
        new RadialGradientBrush(Stops, new PosF(0.5f, 0.5f), new PosF(0.2f, 0.2f), extendMode: GradientExtendMode.Mirror),
        new RadialGradientBrush(Stops, new PosF(0.5f, 0.5f), new PosF(0.2f, 0.2f), extendMode: GradientExtendMode.Wrap)
    ];

    protected override Dim Measure(MeasuringContext context) => new Dim(Columns * (Cell + Gap) + Gap, Rows * (Cell + Gap) + Gap);

    protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;

        RectF Cell(int column, int row) => new RectF(bounds.X + Gap + column * (DrawingGalleryItem.Cell + Gap), bounds.Y + Gap + row * (DrawingGalleryItem.Cell + Gap), DrawingGalleryItem.Cell, DrawingGalleryItem.Cell);

        context.FillRect(bounds, Panel);

        context.FillRect(Cell(0, 0), SolidColorBrush.Red);
        context.DrawRect(Cell(1, 0), SolidColorBrush.White, 3f);
        context.FillRoundedRect(Cell(2, 0), 10f, Sunset);
        context.DrawRoundedRect(Cell(3, 0), 10f, SolidColorBrush.Green, 3f);
        context.FillEllipse(Cell(4, 0), Brushes[4]);
        context.DrawEllipse(Cell(5, 0), SolidColorBrush.White, 3f);

        var line = Cell(6, 0);
        context.DrawLine(new PosF(line.Left, line.Bottom), new PosF(line.Right, line.Top), SolidColorBrush.White, 3f);

        var zigzag = Cell(7, 0);
        context.DrawPolyline([new PosF(zigzag.Left, zigzag.Bottom), new PosF(zigzag.X + zigzag.Width / 3f, zigzag.Top), new PosF(zigzag.X + zigzag.Width * 2f / 3f, zigzag.Bottom), new PosF(zigzag.Right, zigzag.Top)], Sunset, 2f);

        context.DrawCheckmark(Inset(Cell(0, 1), 8f), SolidColorBrush.White);
        context.DrawCheckmark(Inset(Cell(1, 1), 8f), SolidColorBrush.Green, 5f);

        Direction[] directions = [Direction.Left, Direction.Up, Direction.Right, Direction.Down];
        for (var i = 0; i < directions.Length; i++)
        {
            context.DrawChevron(Inset(Cell(2 + i, 1), 12f), SolidColorBrush.White, directions[i]);
        }

        var clipped = Cell(6, 1);
        using (context.Clip(new Rect((int)clipped.X, (int)clipped.Y, DrawingGalleryItem.Cell / 2, DrawingGalleryItem.Cell)))
        {
            context.FillEllipse(clipped, Sunset);
        }

        context.FillRect(context.SnapToPixels(Inset(Cell(7, 1), 0.4f)), new SolidColorBrush(new Rgba(0, 120, 212, 140)));

        for (var i = 0; i < Brushes.Length; i++)
        {
            context.FillRect(Cell(i, 2), Brushes[i]);
        }
    }

    private static RectF Inset(RectF rect, float by) => new RectF(rect.X + by, rect.Y + by, rect.Width - by * 2f, rect.Height - by * 2f);
}

file sealed class TextItem : MenuItemBase
{
    private static readonly TextInfo Info = TextInfo.Default with { Size = 14f, Weight = FontWeight.SemiBold };
    private static readonly LinearGradientBrush Brush = LinearGradientBrush.Horizontal(new Rgba(255, 140, 0), new Rgba(220, 40, 90));

    protected override Dim Measure(MeasuringContext context) => new Dim(360, 36);

    protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;
        var width = bounds.Width / 3f;

        RectF Column(int index) => new RectF(bounds.X + index * width, bounds.Y, width, bounds.Height);

        context.DrawText(Column(0), "Gradient", Info with { Align = TextAlign.Center }, Brush);
        context.DrawText(Column(1), "Underline 2", Info, context.Style.ItemForeground, 2);
        context.DrawText(Column(2), "Right", Info with { Align = TextAlign.Right }, context.Style.ItemForeground);
    }
}

file sealed class MetricsItem : MenuItemBase
{
    private static readonly TextInfo Sample = TextInfo.Default with { Size = 32f };
    private static readonly TextInfo Small = TextInfo.Default with { Size = 11f };

    protected override Dim Measure(MeasuringContext context) => new Dim(360, 64);

    protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;
        var metrics = context.GetFontMetrics(Sample);
        var area = new RectF(bounds.X + 8, bounds.Y + 4, 90, bounds.Height - 8);
        var baseline = area.Y + metrics.BaselineIn(area.Height);

        context.DrawText(area, "Hxg", Sample, context.Style.ItemForeground);
        context.DrawLine(new PosF(area.Left, baseline), new PosF(area.Right, baseline), SolidColorBrush.Red);
        context.DrawLine(new PosF(area.Left, baseline - metrics.CapHeightOrEstimate), new PosF(area.Right, baseline - metrics.CapHeightOrEstimate), SolidColorBrush.Green);
        context.DrawLine(new PosF(area.Left, baseline - metrics.XHeightOrEstimate), new PosF(area.Right, baseline - metrics.XHeightOrEstimate), SolidColorBrush.Blue);

        var text = new RectF(area.Right + 12, bounds.Y + 6, bounds.Right - area.Right - 20, (bounds.Height - 12) / 2f);
        context.DrawText(text, $"Scale {context.Scale:0.##}, px(10) {context.ToPixels(10f)}, snap(10.3) {context.SnapToPixel(10.3f):0.##}", Small, context.Style.ItemSecondaryForeground);
        context.DrawText(text with { Y = text.Y + text.Height }, $"Line {metrics.LineHeight:0.#}, baseline {metrics.Baseline:0.#}, cap height {(metrics.CapHeight is null ? "estimated" : "from the font")}", Small, context.Style.ItemSecondaryForeground);
    }
}

file sealed class AlignedItem : MenuItemBase
{
    private const string Text = "Own MenuItemBase, lines up with the texts above";

    protected override Dim Measure(MeasuringContext context)
    {
        var style = context.Style;
        var text = context.MeasureText(Text, style.TextInfo);

        return new Dim(style.ItemHorizontalPadding * 2 + LeadingSpan(context) + (int)MathF.Ceiling(text.Width), (int)MathF.Ceiling(text.Height) + style.ItemVerticalPadding * 2);
    }

    protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;
        var left = bounds.X + context.Style.ItemHorizontalPadding + LeadingSpan(context);

        context.DrawText(context.Mirror(new RectF(left, bounds.Y, bounds.Right - left, bounds.Height)), Text, context.Style.TextInfo, context.Style.ItemSecondaryForeground);
    }

    private static int LeadingSpan(ContextBase context)
    {
        var width = context.GetShared(MenuItem.LeadingColumn);
        return width > 0 ? width + context.Style.ColumnSpacing : 0;
    }
}

file sealed class GuardItem : MenuItem
{
    private static readonly SharedMeasure<int> SelfDependent = SharedMeasure.Max<GuardItem>(static (_, context) => context.GetShared(SelfDependent!));

    private static bool? selfDependencyThrows;

    private MeasuringContext? measured;
    private DrawingContext? drawn;

    protected override Dim MeasureContent(MeasuringContext context)
    {
        measured = context;
        selfDependencyThrows ??= Throws(() => context.GetShared(SelfDependent));

        return base.MeasureContent(context);
    }

    protected override void DrawContent(DrawingContext context, Rect bounds)
    {
        drawn = context;
        base.DrawContent(context, bounds);
    }

    protected override void OnInteraction(ItemInteraction interaction)
    {
        if (interaction is not Activated || measured is null || drawn is null) return;

        var measuring = measured;
        var drawing = drawn;

        Checks.Report("A shared measure that depends on itself throws", selfDependencyThrows is true);
        Checks.Report("A MeasuringContext throws after its call", Throws(() => _ = measuring.Scale) is true);
        Checks.Report("A DrawingContext throws after its call", Throws(() => drawing.FillRect(RectF.Empty, SolidColorBrush.Red)) is true);
        Checks.Report("A context throws on another thread", Task.Run(() => Throws(() => _ = drawing.Style)).Result is true);
    }

    private static bool? Throws(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
        catch (Exception)
        {
            return null;
        }
    }
}

file sealed class ClipLeakItem : MenuItemBase
{
    private static readonly SolidColorBrush Green = new SolidColorBrush(new Rgba(0, 150, 80));

    protected override Dim Measure(MeasuringContext context) => new Dim(360, 30);

    protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;

        var half = context.Clip(new Rect(bounds.X, bounds.Y, bounds.Width / 2, bounds.Height));
        var inner = context.Clip(new Rect(bounds.X, bounds.Y, 20, bounds.Height));
        half.Dispose();
        half.Dispose();
        inner.Dispose();

        using (context.Clip(new Rect(bounds.X, bounds.Y, bounds.Width / 2, bounds.Height)))
        {
            context.FillRect(bounds, Green);
        }

        context.Clip(bounds);
        context.DrawText(bounds, "Left half green, a clip is left open, the item below must be complete", context.Style.TextInfo with { Align = TextAlign.Center }, context.Style.ItemForeground);
    }
}