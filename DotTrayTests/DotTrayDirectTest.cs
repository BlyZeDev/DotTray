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
using static DotTrayTests.Checker;
using StockIconId = System.Drawing.StockIconId;
using StockIconOptions = System.Drawing.StockIconOptions;

public static class DotTrayDirectTest
{
    public const string ThrownOnPurpose = "Thrown on purpose by the DotTray.Direct test";

    public static async Task TestAsync()
    {
        var checker = new Checker();

        Console.WriteLine("=== Automatic checks ===");
        DirectChecks.RunAll(checker);
        await PopupChecks.RunAsync(checker);

        Console.WriteLine();
        Console.WriteLine("=== Interactive test ===");
        Console.WriteLine("Every icon opens its own menu with a left or right click. Keyboard: Win+B, arrow keys to an icon, Enter: the first item is selected and the access keys are underlined.");
        Console.WriteLine("Switch Windows between light and dark mode while this runs: menus follow it, values set on a style yourself stay.");
        Console.WriteLine("Leave the menus closed for more than a minute: the rendering device is released, GPU memory in the Task Manager drops, the next menu opens normally.");
        Console.WriteLine("Press Ctrl+C to finish.");

        TrayTest[] tests =
        [
            new TrayTest("Items", StockIconId.Application, ItemsScenario.Configure),
            new TrayTest("Images and scaling", StockIconId.ImageFiles, ImagesScenario.Configure),
            new TrayTest("Collection and scrolling", StockIconId.Info, CollectionScenario.Configure),
            new TrayTest("Styles, themes and animations", StockIconId.Find, StylingScenario.Configure),
            new TrayTest("Interaction and drawing", StockIconId.Warning, InteractionScenario.Configure)
        ];

        var icons = new List<NotifyIcon>();
        var handlers = new List<DirectPopupMenuHandler>();

        using (var stop = new CancellationTokenSource())
        {
            ConsoleCancelEventHandler onCtrlC = (_, args) =>
            {
                args.Cancel = true;
                stop.Cancel();
            };
            Console.CancelKeyPress += onCtrlC;

            try
            {
                foreach (var test in tests)
                {
                    var handler = new DirectPopupMenuHandler();
                    handlers.Add(handler);

                    var icon = await NotifyIcon.CreateAsync(IconSource.FromBytes(TestAssets.StockIco(test.Icon, StockIconOptions.ShellIconSize)), handler);
                    icons.Add(icon);

                    icon.SetToolTip(test.Name);
                    icon.UnhandledException += args =>
                    {
                        Console.WriteLine($"  Handled on {Thread.CurrentThread.Name}: {args.Exception.GetType().Name}: {args.Exception.Message}");
                        args.Handled = true;
                    };

                    test.Configure(handler, icon, checker);
                }

                Console.WriteLine($"{tests.Length} icons running");

                try
                {
                    await Task.Delay(Timeout.Infinite, stop.Token);
                }
                catch (OperationCanceledException) { }
            }
            finally
            {
                Console.CancelKeyPress -= onCtrlC;

                foreach (var icon in icons) icon.Dispose();
                foreach (var handler in handlers) handler.Dispose();
            }
        }

        await checker.CheckAsync("Every icon stops within 2 seconds", async () =>
        {
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
            {
                await Task.WhenAll(icons.Select(icon => icon.WaitForCompletionAsync(timeout.Token)));
            }
        });

        Console.WriteLine();
        checker.PrintSummary();

        RunProcessEndingTests();
    }

    private static void RunProcessEndingTests()
    {
        if (Console.IsInputRedirected) return;

        Console.WriteLine();
        Console.WriteLine("=== Optional, ends the process ===");
        Console.WriteLine("1 = a popup callback throws and UnhandledException doesn't handle it: the icon must disappear, then the process crashes");
        Console.WriteLine("Any other key = quit");

        if (Console.ReadKey(intercept: true).KeyChar != '1') return;

        var handler = new DirectPopupMenuHandler();
        var icon = NotifyIcon.Create(IconSource.FromBytes(TestAssets.StockIco(StockIconId.Error)), handler);

        handler.Menu.Items.Add<MenuItem>(x =>
        {
            x.Text = "Throw (the process crashes)";
            x.Interacted = interaction => interaction.OnActivated(_ => throw new InvalidOperationException(ThrownOnPurpose));
        });

        icon.SetToolTip("DotTray.Direct test: open the menu and click the item");
        Console.WriteLine("Open the menu of the red icon, click its item, then check that no icon is left in the tray");

        Thread.Sleep(Timeout.Infinite);
    }

    private sealed record TrayTest(string Name, StockIconId Icon, Action<DirectPopupMenuHandler, NotifyIcon, Checker> Configure);
}

file static class DirectChecks
{
    private static readonly byte[] RedPixelPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8DwHwAFBQIAX8jx0gAAAABJRU5ErkJggg==");

    public static void RunAll(Checker checker)
    {
        CheckValues(checker);
        CheckTypography(checker);
        CheckCollection(checker);
        CheckRadioGroup(checker);
        CheckItems(checker);
        CheckInteractions(checker);
        CheckStyles(checker);
        CheckAnimations(checker);
        CheckImages(checker);
        CheckHandler(checker);
        CheckNativeResources(checker);
    }

    private static void CheckValues(Checker checker)
    {
        var rect = new Rect(1, 2, 3, 4);
        checker.Check("Rect", rect.Right == 4 && rect.Bottom == 6 && rect.Position == new Pos(1, 2) && rect.Dimensions == new Dim(3, 4));

        RectF converted = rect;
        checker.Check("Implicit conversion to RectF", converted == new RectF(1f, 2f, 3f, 4f) && converted.Right == 4f);

        Pos fromMouse = new MousePosition(3, 4);
        checker.Check("Implicit conversion from MousePosition", fromMouse == new Pos(3, 4));

        checker.Check("Rgba.FromHex", Rgba.FromHex("#FF000080") == new Rgba(255, 0, 0, 128) && Rgba.FromHex("00FF00") == Rgba.Green);
        checker.Throws<FormatException>("Rgba.FromHex with invalid text", () => Rgba.FromHex("not a color"));
        checker.Check("Rgba presets", Rgba.Transparent.A == 0 && Rgba.Black.A == 255);
        checker.Throws<ArgumentException>("DirectBrush.FromNative with a zero pointer", () => DirectBrush.FromNative(nint.Zero));

        GradientStop[] stops = [new GradientStop(Rgba.Red, 0f), new GradientStop(Rgba.Blue, 1f)];
        checker.Check("Brush equality", SolidColorBrush.Red.Equals(new SolidColorBrush(Rgba.Red)) && new LinearGradientBrush(stops).Equals(new LinearGradientBrush(stops)) && !SolidColorBrush.Red.Equals(new LinearGradientBrush(stops)));
        checker.Check("RadialGradientBrush extend mode", !new RadialGradientBrush(stops, extendMode: GradientExtendMode.Mirror).Equals(new RadialGradientBrush(stops, extendMode: GradientExtendMode.Wrap)));

        foreach (var (name, easing) in (ReadOnlySpan<(string, Easing)>)[("Linear", Easing.Linear), ("EaseIn", Easing.EaseIn), ("EaseOut", Easing.EaseOut), ("EaseInOut", Easing.EaseInOut), ("CubicBezier", Easing.CubicBezier(0.25f, 0.1f, 0.25f, 1f)), ("Custom", Easing.Custom(x => x * x))])
        {
            checker.Check($"Easing.{name} goes from 0 to 1", Near(easing.Evaluate(0f), 0f) && Near(easing.Evaluate(1f), 1f) && Near(easing.Evaluate(2f), 1f));
        }

        checker.Check("Easing curves", Easing.EaseIn.Evaluate(0.5f) < 0.5f && Easing.EaseOut.Evaluate(0.5f) > 0.5f && Near(Easing.EaseInOut.Evaluate(0.5f), 0.5f));
    }

    private static void CheckTypography(Checker checker)
    {
        checker.Check("FontWeight", FontWeight.Bold.Value == 700 && new FontWeight(5000) == FontWeight.MaxValue);
        checker.Check("TextInfo size is clamped", (TextInfo.Default with { Size = 5000f }).Size == TextInfo.MaxSize && (TextInfo.Default with { Size = float.NaN }).Size == TextInfo.MinSize);
        checker.Throws<ArgumentOutOfRangeException>("TextInfo with an invalid alignment", () => _ = TextInfo.Default with { Align = (TextAlign)42 });
        checker.Check("TextInfo.Default uses the menu font", TextInfo.Default.Size is > 0f and < 40f && TextInfo.Default.Font.Family.Length > 0);
        checker.Check("LanguageTag", new LanguageTag("fr-FR").Value.Equals("fr-FR", StringComparison.OrdinalIgnoreCase));
        checker.Check("default(LanguageTag) is empty, new() is the UI language", default(LanguageTag).Value == "" && new LanguageTag().Value.Equals(System.Globalization.CultureInfo.CurrentUICulture.Name, StringComparison.OrdinalIgnoreCase));
        checker.Throws<ArgumentException>("LanguageTag with an invalid tag", () => _ = new LanguageTag("not a language tag"));

        const string missing = "Definitely Not An Installed Font";
        checker.Check("SystemFont", SystemFont.IsInstalled(SystemFont.Default.Family) && !SystemFont.IsInstalled(missing) && new SystemFont(SystemFont.Default.Family.ToUpperInvariant()).Equals(SystemFont.Default));
        checker.Check("SystemFont.TryCreate", SystemFont.TryCreate(SystemFont.Default.Family, out _) && !SystemFont.TryCreate(missing, out var none) && none is null);
        checker.Throws<FontNotFoundException>("Missing SystemFont", () => new SystemFont(missing));

        var missingFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ttf");
        checker.Check("UserFont.IsValid with a missing file", !UserFont.IsValid(missingFile));
        checker.Throws<FileNotFoundException>("Missing UserFont", () => new UserFont(missingFile));

        if (Fonts.TryLoadUserFont() is { } userFont) checker.Check("UserFont from a file", userFont.Paths.Count == 1 && userFont.Family.Length > 0);
        else checker.Skip("UserFont from a file", "neither segoeui.ttf nor arial.ttf is installed");
    }

    private static void CheckCollection(Checker checker)
    {
        var items = new PopupMenu().Items;

        var first = items.Add<MenuItem>(x => x.Text = "First");
        var third = items.Add<CheckItem>();
        var second = items.Insert<SeparatorItem>(1);
        checker.Check("Add and Insert keep the order", items.Count == 3 && items[1] == second && items.IndexOf(third) == 2 && items.GetAs<MenuItem>(0).Text == "First");
        checker.Throws<InvalidCastException>("GetAs with the wrong type", () => items.GetAs<CheckItem>(0));

        items.Move(0, 2);
        checker.Check("Move", items[0] == second && items[2] == first);
        checker.Throws<ArgumentOutOfRangeException>("Move out of range", () => items.Move(0, 10));
        checker.Throws<ArgumentOutOfRangeException>("Insert out of range", () => items.Insert<MenuItem>(10));

        checker.Check("Remove", items.Remove(second) && !items.Remove(second));
        items.Add<SeparatorItem>();
        checker.Check("RemoveAll", items.RemoveAll(item => item is SeparatorItem) == 1 && items.Count == 2);

        items.RemoveAt(0);
        checker.Check("RemoveAt", items.Count == 1 && items[0] == first);

        items.Clear();
        checker.Check("Clear", items.IsEmpty);
    }

    private static void CheckRadioGroup(Checker checker)
    {
        var selections = new List<RadioItem?>();
        var group = new RadioItemGroup();
        group.SelectionChanged += selections.Add;

        var a = new RadioItem { Group = group };
        var b = new RadioItem();
        var c = new RadioItem { Group = group };
        group.Add(b);
        checker.Check("RadioItemGroup.Items keeps the order items joined in", group.Items.SequenceEqual([a, c, b]));

        a.IsChecked = true;
        b.IsChecked = true;
        checker.Check("Only one item of a group is checked", group.SelectedItem == b && !a.IsChecked && selections.SequenceEqual([a, b]));

        group.ClearSelection();
        checker.Check("ClearSelection", group.SelectedItem is null && !b.IsChecked && selections[^1] is null);

        b.Group = new RadioItemGroup();
        checker.Check("Moving to another group", group.Remove(a) && !group.Items.Contains(b) && group.Items.SequenceEqual([c]));
    }

    private static void CheckItems(Checker checker)
    {
        var item = new MenuItem { Text = "Item", AccessKey = 'i', ShortcutText = "Ctrl+I" };
        checker.Check("MenuItem defaults", !item.IsDisabled && item.TextInfo is null && item.Submenu.Items.IsEmpty && item.Interacted is null);
        checker.Check("An empty shortcut text is null", new MenuItem { ShortcutText = "" }.ShortcutText is null);

        var styled = item.SetSubmenu<StyledMenu>(menu => menu.ShowAccent = true);
        checker.Check("SetSubmenu", ReferenceEquals(item.Submenu, styled) && styled.ShowAccent);

        var icon = new IconItem { IconSize = -3 };
        checker.Check("IconItem ignores an invalid size and uses the default image options", icon.IconSize is null && ReferenceEquals(icon.IconOptions, ImageOptions.Default));

        var separator = new SeparatorItem { Thickness = 0, Spacing = -1 };
        checker.Check("SeparatorItem clamps its values", separator.Thickness == 1 && separator.Spacing == 0);
    }

    private static void CheckInteractions(Checker checker)
    {
        var interacted = new List<ItemInteraction>();
        var toggle = new CheckItem { Interacted = interacted.Add };
        var interactive = (IInteractive)toggle;

        interactive.OnInteraction(MouseUpOf(MouseButtons.Left));
        interactive.OnInteraction(ActivatingOf(ActivationSource.Mouse));
        checker.Check("CheckItem doesn't toggle before it is activated", !toggle.IsChecked && interacted.Count == 2);

        interactive.OnInteraction(ActivatedOf(ActivationSource.Space));
        checker.Check("CheckItem toggles on Activated", toggle.IsChecked);

        var activations = new List<Activated>();
        var closing = (IInteractive)new MenuItem { Interacted = interaction => interaction.OnActivated(activations.Add) };
        var closingActivating = ActivatingOf(ActivationSource.Enter);
        closing.OnInteraction(closingActivating);
        closing.OnInteraction(ActivatedOf(ActivationSource.Enter));
        checker.Check("OnActivated runs only on Activated and lets the menu close", !closingActivating.Handled && activations.Count == 1 && activations[0].Source == ActivationSource.Enter);

        var kept = 0;
        var keeping = (IInteractive)new MenuItem { Interacted = interaction => interaction.OnActivated(_ => kept++, keepOpen: true) };
        var keepingActivating = ActivatingOf(ActivationSource.Mouse);
        keeping.OnInteraction(keepingActivating);
        keeping.OnInteraction(ActivatedOf(ActivationSource.Mouse));
        checker.Check("OnActivated with keepOpen handles Activating", keepingActivating.Handled && kept == 1);

        var keepOpenOnly = ActivatingOf(ActivationSource.Mnemonic);
        ((IInteractive)new MenuItem { Interacted = static interaction => interaction.KeepOpen() }).OnInteraction(keepOpenOnly);
        checker.Check("KeepOpen handles Activating", keepOpenOnly.Handled);

        var wheels = new List<int>();
        var wheelItem = (IInteractive)new MenuItem { Interacted = interaction => interaction.On<MouseWheel>(wheel => wheels.Add(wheel.Delta)) };
        wheelItem.OnInteraction(WheelOf(120));
        wheelItem.OnInteraction(MouseUpOf(MouseButtons.Left));
        wheelItem.OnInteraction(WheelOf(-120));
        checker.Check("On<T> only sees interactions of its type", wheels.SequenceEqual([120, -120]));

        var checkedWhenActivated = false;
        var checkItem = new CheckItem();
        checkItem.Interacted = interaction => interaction.OnActivated(_ => checkedWhenActivated = checkItem.IsChecked);
        ((IInteractive)checkItem).OnInteraction(ActivatedOf(ActivationSource.Mouse));
        checker.Check("A CheckItem is already toggled when OnActivated runs", checkedWhenActivated);

        var raised = 0;
        var gained = new FocusGained { Modifiers = KeyModifiers.None, Source = FocusSource.Keyboard };
        var disabledActivating = ActivatingOf(ActivationSource.Enter);
        var disabled = (IInteractive)new MenuItem { IsDisabled = true, Interacted = _ => raised++ };
        disabled.OnInteraction(gained);
        disabled.OnInteraction(disabledActivating);
        disabled.OnInteraction(ActivatedOf(ActivationSource.Mouse));
        checker.Check("A disabled item refuses the focus, keeps the menu open on activation and is not interacted with", raised == 0 && gained.Handled && disabledActivating.Handled);

        checker.Throws<ArgumentOutOfRangeException>("Invalid modifier flags", () => _ = new FocusLost { Modifiers = (KeyModifiers)0xFF00 });
        checker.Throws<ArgumentOutOfRangeException>("Invalid mouse buttons", () => MouseUpOf((MouseButtons)0x7000));
        checker.Check("Key codes without a name are accepted", new KeyDown { Modifiers = KeyModifiers.None, Key = (Key)0xF3, IsRepeat = false }.Key == (Key)0xF3);

        var up = MouseUpOf(MouseButtons.Left).ToString();
        var lost = new FocusLost { Modifiers = KeyModifiers.None }.ToString();
        checker.Check("ToString shows Handled only where it exists", up.Contains("Button = Left", StringComparison.Ordinal) && up.Contains("Handled = False", StringComparison.Ordinal)
            && !lost.Contains("Handled", StringComparison.Ordinal) && ActivatingOf(ActivationSource.Mouse).ToString().Contains("Handled = False", StringComparison.Ordinal));
    }

    private static void CheckStyles(Checker checker)
    {
        var menu = new PopupMenu();
        var style = new PopupStyle();
        checker.Check("A menu has no own style by default, a new style doesn't adapt", menu.Style is null && !style.IsAdaptingToSystemTheme);

        menu.Style = style;
        style.Padding = -4;
        style.BorderThickness = -1f;
        style.IconSize = 0;
        checker.Check("Sizes are clamped", menu.Style == style && style.Padding == 0 && style.BorderThickness == 0f && style.IconSize == 1);
        checker.Throws<ArgumentOutOfRangeException>("Invalid corner style", () => style.CornerStyle = (PopupCornerStyle)99);

        style.ApplyTheme(SystemTheme.Light);
        var light = style.Background;
        style.ApplyTheme(SystemTheme.Dark);
        checker.Check("ApplyTheme changes colors, not sizes", !light.Equals(style.Background) && style.Padding == 0);
        checker.Throws<ArgumentOutOfRangeException>("ApplyTheme with an invalid theme", () => style.ApplyTheme((SystemTheme)42));

        var clone = style.Clone();
        clone.ItemForeground = SolidColorBrush.Red;
        checker.Check("Clone is an independent copy that doesn't adapt", clone.Background.Equals(style.Background) && !style.ItemForeground.Equals(SolidColorBrush.Red) && !clone.IsAdaptingToSystemTheme);

        var themes = new List<SystemTheme>();
        style.AdaptToSystemTheme((target, theme) =>
        {
            themes.Add(theme);
            target.ItemBackgroundHover = SolidColorBrush.Blue;
        });
        checker.Check("AdaptToSystemTheme applies right away", style.IsAdaptingToSystemTheme && themes.Count == 1 && themes[0] == PopupStyle.CurrentSystemTheme && style.ItemBackgroundHover.Equals(SolidColorBrush.Blue));

        style.StopAdaptingToSystemTheme();
        checker.Check("StopAdaptingToSystemTheme", !style.IsAdaptingToSystemTheme);

        var theme = new PopupStyle();
        var adapting = new PopupStyle();
        adapting.ItemBackgroundHover = SolidColorBrush.Green;
        adapting.AdaptToSystemTheme();
        checker.Check("Adapting to the theme keeps values set before", adapting.ItemBackgroundHover.Equals(SolidColorBrush.Green) && adapting.Background.Equals(theme.Background));

        adapting.AdaptToSystemTheme((target, _) => target.Background = SolidColorBrush.Red);
        checker.Check("Values set in configure are applied", adapting.Background.Equals(SolidColorBrush.Red) && adapting.ItemBackgroundHover.Equals(SolidColorBrush.Green));

        adapting.AdaptToSystemTheme();
        checker.Check("Values set in configure follow the theme when it is applied again", adapting.Background.Equals(theme.Background) && adapting.ItemBackgroundHover.Equals(SolidColorBrush.Green));

        var adaptingClone = adapting.Clone();
        adaptingClone.AdaptToSystemTheme();
        checker.Check("A clone keeps which values were set", adaptingClone.ItemBackgroundHover.Equals(SolidColorBrush.Green));
        adaptingClone.StopAdaptingToSystemTheme();

        adapting.ApplyTheme(PopupStyle.CurrentSystemTheme);
        checker.Check("ApplyTheme replaces the values set before", adapting.ItemBackgroundHover.Equals(theme.ItemBackgroundHover));
        adapting.StopAdaptingToSystemTheme();

        using (var handler = new DirectPopupMenuHandler())
        {
            handler.Style.ItemBackgroundHover = SolidColorBrush.Red;
            handler.Style.AdaptToSystemTheme();

            checker.Check("The handler style adapts and keeps values set on it", handler.Style.IsAdaptingToSystemTheme && handler.Style.ItemBackgroundHover.Equals(SolidColorBrush.Red));
        }
    }

    private static void CheckAnimations(Checker checker)
    {
        checker.Check("Fade and Slide ease linearly by default, Slide reveals", ReferenceEquals(new Fade { Duration = TimeSpan.FromMilliseconds(100) }.Easing, Easing.Linear) && ReferenceEquals(new Slide { Duration = TimeSpan.FromMilliseconds(100) }.Easing, Easing.Linear) && new Slide { Duration = TimeSpan.Zero }.Reveal);

        var slide = new Slide { Duration = TimeSpan.FromSeconds(-1), Distance = -5f };
        checker.Check("Slide clamps its values", slide.Duration == TimeSpan.Zero && slide.Distance == 0f && new Slide { Duration = TimeSpan.Zero, Distance = float.NaN }.Distance is null);
        checker.Check("Fade clamps its duration", new Fade { Duration = TimeSpan.FromSeconds(-1) }.Duration == TimeSpan.Zero);
    }

    private static void CheckImages(Checker checker)
    {
        using (var stream = new MemoryStream(RedPixelPng))
        {
            var image = DirectImage.FromStream(stream);
            checker.Check("DirectImage.FromStream reads the stream to the end", image.Dimensions == new Dim(1, 1) && stream.Position == stream.Length);
        }

        checker.Check("DirectImage.FromBytes", DirectImage.FromBytes(RedPixelPng).Dimensions == new Dim(1, 1));
        checker.Throws<InvalidDataException>("DirectImage.FromBytes with invalid data", () => DirectImage.FromBytes([1, 2, 3]));
        checker.Throws<InvalidDataException>("DirectImage.FromBytes with no data", () => DirectImage.FromBytes([]));
        checker.Throws<FileNotFoundException>("DirectImage.FromFile with a missing file", () => DirectImage.FromFile("does-not-exist.png"));
        checker.Check("DirectImage.TryFromFile with a missing file", !DirectImage.TryFromFile("does-not-exist.png", out var missing) && missing is null);

        var ico = TestAssets.MultiSizeIco();
        var largest = TestAssets.FrameSizes[^1];
        checker.Check("A multi-size .ico keeps every size, Dimensions is the largest", DirectImage.FromBytes(ico).Dimensions == new Dim(largest, largest));

        var path = TestAssets.WriteTempFile(ico, ".ico");
        try
        {
            checker.Check("A multi-size .ico from a file", DirectImage.FromFile(path).Dimensions == new Dim(largest, largest) && DirectImage.TryFromFile(path, out _));
        }
        finally
        {
            File.Delete(path);
        }

        var source = IconSource.FromBytes(ico);
        checker.Check("DirectImage.FromIconSource has the requested size", DirectImage.FromIconSource(source, 20).Dimensions == new Dim(20, 20) && Icons.Stock(StockIconId.Folder).Dimensions == new Dim(16, 16));
        checker.Throws<ArgumentOutOfRangeException>("DirectImage.FromIconSource with a size of 0", () => DirectImage.FromIconSource(source, 0));

        var defaults = ImageOptions.Default;
        checker.Check("ImageOptions defaults to high quality scaling, full opacity, no tint and the whole image", defaults.InterpolationMode == InterpolationMode.HighQualityCubic && defaults.Opacity == 1f && defaults.Tint is null && defaults.SourceBounds is null);
        checker.Check("ImageOptions clamps the opacity", (defaults with { Opacity = 2f }).Opacity == 1f && (defaults with { Opacity = -1f }).Opacity == 0f);
        checker.Throws<ArgumentOutOfRangeException>("ImageOptions with an invalid interpolation", () => _ = defaults with { InterpolationMode = (InterpolationMode)99 });
    }

    private static void CheckHandler(Checker checker)
    {
        var handler = new DirectPopupMenuHandler();
        var original = handler.Menu;
        var menu = handler.UseMenu<StyledMenu>(created => created.ShowAccent = true);
        checker.Check("UseMenu replaces the menu and configures it first", ReferenceEquals(handler.Menu, menu) && !ReferenceEquals(original, menu) && menu.ShowAccent && !handler.IsOpen);
        checker.Check("The handler style adapts to the theme by default", handler.Style.IsAdaptingToSystemTheme);

        handler.Close();
        handler.Dispose();
        handler.Dispose();
        handler.Close();
        checker.Check("Close and Dispose without a popup do nothing", !handler.IsOpen);
    }

    private static void CheckNativeResources(Checker checker)
    {
        checker.Check("Font and image lookups release their native objects", () =>
        {
            var userFont = Fonts.UserFontPath();
            var ico = TestAssets.MultiSizeIco();

            for (var i = 0; i < 300; i++)
            {
                Assert(SystemFont.IsInstalled(SystemFont.Default.Family), "the default font is not installed");
                Assert(!SystemFont.TryCreate("Definitely Not An Installed Font", out _), "a missing font was found");

                if (userFont is not null && i % 10 == 0) Assert(UserFont.IsValid(userFont), "the user font is invalid");
                if (i % 10 == 0) _ = DirectImage.FromBytes(ico);
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        });
    }

    private static MouseUp MouseUpOf(MouseButtons button) => new MouseUp
    {
        Modifiers = KeyModifiers.None,
        Position = Pos.Empty,
        ScreenPosition = Pos.Empty,
        Buttons = MouseButtons.None,
        Button = button
    };

    private static MouseWheel WheelOf(int delta) => new MouseWheel
    {
        Modifiers = KeyModifiers.None,
        Position = Pos.Empty,
        ScreenPosition = Pos.Empty,
        Buttons = MouseButtons.None,
        Delta = delta,
        IsHorizontal = false
    };

    private static Activating ActivatingOf(ActivationSource source) => new Activating { Modifiers = KeyModifiers.None, Source = source };

    private static Activated ActivatedOf(ActivationSource source) => new Activated { Modifiers = KeyModifiers.None, Source = source };
}

file static class PopupChecks
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    public static async Task RunAsync(Checker checker)
    {
        var source = IconSource.FromBytes(TestAssets.StockIco(StockIconId.Application));

        await checker.CheckAsync("Open(owner) raises Opening and Closed, also for an empty menu", async () =>
        {
            using (var handler = new DirectPopupMenuHandler())
            using (var icon = await NotifyIcon.CreateAsync(source, handler))
            {
                var counter = new MenuCounter(handler.Menu);

                handler.Open(icon);

                Assert(WaitUntil(() => counter.Opened == 1 && counter.Closed == 1, Timeout), $"Opening {counter.Opened}, Closed {counter.Closed}");
                Assert(!handler.IsOpen, "still open");
            }
        });

        await checker.CheckAsync("A throwing Opening raises Closed and UnhandledException on the popup thread, the next popup works", async () =>
        {
            using (var handler = new DirectPopupMenuHandler())
            using (var icon = await NotifyIcon.CreateAsync(source, handler))
            {
                var throwing = true;
                Exception? reported = null;
                string? thread = null;

                handler.Menu.Items.Add<MenuItem>(x => x.Text = "Opened by the automatic checks");
                handler.Menu.Opening += _ =>
                {
                    if (Volatile.Read(ref throwing)) throw new InvalidOperationException(DotTrayDirectTest.ThrownOnPurpose);
                };

                var counter = new MenuCounter(handler.Menu);

                icon.UnhandledException += args =>
                {
                    thread = Thread.CurrentThread.Name;
                    Volatile.Write(ref reported, args.Exception);
                    args.Handled = true;
                };

                handler.Open(icon);

                Assert(WaitUntil(() => Volatile.Read(ref reported) is not null && counter.Closed == 1, Timeout), $"UnhandledException {(reported is null ? "missing" : "raised")}, Closed {counter.Closed}");
                Assert(reported is InvalidOperationException { Message: DotTrayDirectTest.ThrownOnPurpose }, "wrong exception");
                Assert(thread == "DotTray.Direct Popup", $"raised on {thread}");

                Volatile.Write(ref throwing, false);
                OpenAndClose(handler, icon, counter);
            }
        });

        await checker.CheckAsync("20 popups with every kind of item open, render and release their resources", async () =>
        {
            using (var handler = new DirectPopupMenuHandler())
            using (var icon = await NotifyIcon.CreateAsync(source, handler))
            {
                Fill(handler.Menu);
                handler.Menu.Style = new PopupStyle { Background = LinearGradientBrush.Vertical(new Rgba(40, 40, 60), new Rgba(90, 40, 120)), ShowAnimation = new Fade { Duration = TimeSpan.FromMilliseconds(50) } };

                var counter = new MenuCounter(handler.Menu);

                for (var i = 0; i < 20; i++) OpenAndClose(handler, icon, counter);

                Assert(counter.Opened == 20 && counter.Closed == 20, $"Opening {counter.Opened}, Closed {counter.Closed}");
            }
        });

        await checker.CheckAsync("Selecting the icon with the keyboard focuses the first item and shows the access keys, a click doesn't", async () =>
        {
            using (var handler = new DirectPopupMenuHandler())
            using (var icon = await NotifyIcon.CreateAsync(source, handler))
            {
                var probe = handler.Menu.Items.Add<ProbeItem>(x =>
                {
                    x.Text = "Probe";
                    x.AccessKey = 'P';
                });
                handler.Menu.Items.Add<MenuItem>(x => x.Text = "Second");

                var counter = new MenuCounter(handler.Menu);

                TestAssets.SimulateInteraction(icon, IconInteractionType.Select);
                Assert(WaitUntil(() => counter.Opened == 1, Timeout), "a click did not open the popup");
                await Task.Delay(300);
                handler.Close();
                Assert(WaitUntil(() => counter.Closed == 1, Timeout), "the clicked popup did not close");
                Assert(probe.KeyboardFocus == 0, "a click focused the first item");

                TestAssets.SimulateInteraction(icon, IconInteractionType.KeySelect);
                Assert(WaitUntil(() => counter.Opened == 2, Timeout), "the keyboard did not open the popup");
                Assert(WaitUntil(() => probe.KeyboardFocus == 1, Timeout), "the first item did not get the focus");
                Assert(WaitUntil(() => probe.DrawnWithAccessKeys > 0, Timeout), "the access keys were not shown");
                handler.Close();
                Assert(WaitUntil(() => counter.Closed == 2, Timeout), "the keyboard popup did not close");
            }
        });

        await checker.CheckAsync("UseMenu replaces an open popup right away", async () =>
        {
            using (var handler = new DirectPopupMenuHandler())
            using (var icon = await NotifyIcon.CreateAsync(source, handler))
            {
                handler.Menu.Items.Add<MenuItem>(x => x.Text = "Replaced by the automatic checks");
                var original = new MenuCounter(handler.Menu);

                handler.Open(icon);
                Assert(WaitUntil(() => original.Opened == 1, Timeout), "the popup did not open");
                await Task.Delay(300);

                SkipIf(!handler.IsOpen, "Windows refused the focus, use the replace item in the interactive test instead");

                MenuCounter? counter = null;
                handler.UseMenu<PopupMenu>(menu =>
                {
                    menu.Items.Add<MenuItem>(x => x.Text = "Replacement");
                    counter = new MenuCounter(menu);
                });

                var replaced = counter!;

                Assert(WaitUntil(() => original.Closed == 1 && replaced.Opened == 1, Timeout), $"original closed {original.Closed}, replacement opened {replaced.Opened}");
                Assert(WaitUntil(() => handler.IsOpen, Timeout), "the replacement is not open");

                handler.Close();
                Assert(WaitUntil(() => replaced.Closed == 1 && !handler.IsOpen, Timeout), "the replacement did not close");
            }
        });

        await checker.CheckAsync("A disposed handler refuses Open and leaves nothing for the finalizers", async () =>
        {
            var handler = new DirectPopupMenuHandler();

            using (var icon = await NotifyIcon.CreateAsync(source, handler))
            {
                Fill(handler.Menu);

                var counter = new MenuCounter(handler.Menu);
                OpenAndClose(handler, icon, counter);

                handler.Dispose();
                ExpectThrows<ObjectDisposedException>(() => handler.Open(icon));
            }

            await Task.Delay(500);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        });
    }

    private static void OpenAndClose(DirectPopupMenuHandler handler, NotifyIcon icon, MenuCounter counter)
    {
        var opened = counter.Opened;
        var closed = counter.Closed;

        handler.Open(icon);
        Assert(WaitUntil(() => counter.Opened == opened + 1, Timeout), "the popup did not open");

        handler.Close();
        Assert(WaitUntil(() => counter.Closed == closed + 1, Timeout), "the popup did not close");
        Assert(WaitUntil(() => !handler.IsOpen, Timeout), "IsOpen stayed true");
    }

    private static void Fill(PopupMenu menu)
    {
        var items = menu.Items;
        var group = new RadioItemGroup();
        var image = DirectImage.FromBytes(TestAssets.MultiSizeIco());

        items.Add<MenuItem>(x =>
        {
            x.Text = "Text with a shortcut";
            x.ShortcutText = "Ctrl+T";
            x.AccessKey = 'T';
        });
        items.Add<IconItem>(x =>
        {
            x.Text = "Icon";
            x.Icon = image;
            x.IconSize = 24;
        });
        items.Add<IconItem>(x =>
        {
            x.Text = "Tinted icon";
            x.Icon = image;
            x.IconOptions = ImageOptions.Default with { Tint = LinearGradientBrush.Horizontal(Rgba.Red, Rgba.Blue) };
        });
        items.Add<SeparatorItem>(x => x.Brush = LinearGradientBrush.Horizontal(Rgba.Red, Rgba.Blue));
        items.Add<CheckItem>(x =>
        {
            x.Text = "Check";
            x.IsChecked = true;
        });
        items.Add<RadioItem>(x =>
        {
            x.Text = "Radio";
            x.Group = group;
            x.IsChecked = true;
        });
        items.Add<MenuItem>(x =>
        {
            x.Text = "Bold, own font";
            x.TextInfo = TextInfo.Default with { Weight = FontWeight.Bold, Font = Fonts.Pick("Consolas") };
            x.Background = new RadialGradientBrush([new GradientStop(Rgba.Green, 0f), new GradientStop(Rgba.Blue, 1f)]);
        });
        items.Add<MenuItem>(x =>
        {
            x.Text = "Submenu";
            x.Submenu.Items.Add<MenuItem>(child => child.Text = "Child");
        });
    }

    private sealed class MenuCounter
    {
        private int opened;
        private int closed;

        public int Opened => Volatile.Read(ref opened);

        public int Closed => Volatile.Read(ref closed);

        public MenuCounter(PopupMenu menu)
        {
            menu.Opening += _ => Interlocked.Increment(ref opened);
            menu.Closed += _ => Interlocked.Increment(ref closed);
        }
    }
}

file sealed class ProbeItem : MenuItem
{
    private int keyboardFocus;
    private int drawnWithAccessKeys;

    public int KeyboardFocus => Volatile.Read(ref keyboardFocus);

    public int DrawnWithAccessKeys => Volatile.Read(ref drawnWithAccessKeys);

    protected override void OnInteraction(ItemInteraction interaction)
    {
        if (interaction is FocusGained { Source: FocusSource.Keyboard }) Interlocked.Increment(ref keyboardFocus);

        base.OnInteraction(interaction);
    }

    protected override void Draw(DrawingContext context)
    {
        if (context.MnemonicsVisible) Interlocked.Increment(ref drawnWithAccessKeys);

        base.Draw(context);
    }
}

file static class Menus
{
    public static Action<ItemInteraction> Log(string name) => interaction =>
    {
        if (interaction is not MouseMoved) Console.WriteLine($"  {name}: {interaction}");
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
        x.Interacted = interaction => interaction.OnActivated(_ => action(), keepOpen: true);
    });

    public static MenuItem AddCycle<T>(this MenuItemCollection items, string name, (string Label, T Value)[] options, Action<T> apply, int initial = 0) => items.Add<MenuItem>(x =>
    {
        var index = initial;

        x.Text = $"{name}: {options[index].Label}";
        x.Interacted = interaction => interaction.OnActivated(_ =>
        {
            index = (index + 1) % options.Length;
            apply(options[index].Value);
            x.Text = $"{name}: {options[index].Label}";
        }, keepOpen: true);
    });

    public static MenuItem AddEnumCycle<TEnum>(this MenuItemCollection items, string name, Action<TEnum> apply) where TEnum : struct, Enum
        => items.AddCycle(name, Enum.GetValues<TEnum>().Select(value => (value.ToString(), value)).ToArray(), apply);
}

file static class Icons
{
    public static DirectImage Stock(StockIconId id) => DirectImage.FromIconSource(IconSource.FromBytes(TestAssets.StockIco(id, StockIconOptions.ShellIconSize)), 16);
}

file static class Fonts
{
    public static Font Pick(string family) => SystemFont.TryCreate(family, out var font) ? font : SystemFont.Default;

    public static string? UserFontPath()
    {
        var directory = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

        foreach (var file in (string[])["segoeui.ttf", "arial.ttf"])
        {
            var path = Path.Combine(directory, file);
            if (File.Exists(path)) return path;
        }

        return null;
    }

    public static UserFont? TryLoadUserFont() => UserFontPath() is { } path && UserFont.TryCreate(path, out var font) ? font : null;
}

file static class ImagesScenario
{
    public static void Configure(DirectPopupMenuHandler handler, NotifyIcon icon, Checker checker)
    {
        var items = handler.Menu.Items;
        var ico = TestAssets.MultiSizeIco();
        var allSizes = DirectImage.FromBytes(ico);
        var rasterized = DirectImage.FromIconSource(IconSource.FromBytes(ico));
        var largeOnly = DirectImage.FromBytes(TestAssets.MultiSizeIco([64]));

        items.AddHeader("The color shows which size is drawn");
        items.AddHeader(TestAssets.FrameColorLegend);
        items.AddHeader("Change the display scale: the color follows the pixel size, the stripes stay sharp");

        var sizes = items.AddGroup("ICO with every size, IconSize 16 to 48");
        foreach (var size in (int[])[16, 20, 24, 32, 40, 48])
        {
            sizes.Add<IconItem>(x =>
            {
                x.Text = $"IconSize {size}";
                x.Icon = allSizes;
                x.IconSize = size;
            });
        }

        var exact = items.AddGroup("FromIconSource, read again at the exact size");
        foreach (var size in (int[])[16, 20, 24, 32, 48])
        {
            exact.Add<IconItem>(x =>
            {
                x.Text = $"IconSize {size}";
                x.Icon = rasterized;
                x.IconSize = size;
            });
        }

        var scaled = items.AddGroup("Only 64 px, scaled down");
        foreach (var (name, mode) in (ReadOnlySpan<(string, InterpolationMode)>)[("HighQualityCubic, the default", InterpolationMode.HighQualityCubic), ("Linear", InterpolationMode.Linear), ("NearestNeighbor", InterpolationMode.NearestNeighbor)])
        {
            scaled.Add<IconItem>(x =>
            {
                x.Text = name;
                x.Icon = largeOnly;
                x.IconOptions = ImageOptions.Default with { InterpolationMode = mode };
            });
        }

        items.Add<SeparatorItem>();
        items.Add<IconItem>(x =>
        {
            x.Text = "Tinted with a gradient";
            x.Icon = allSizes;
            x.IconOptions = ImageOptions.Default with { Tint = LinearGradientBrush.Horizontal(Rgba.Red, Rgba.Blue) };
        });
        items.Add<IconItem>(x =>
        {
            x.Text = "Half transparent";
            x.Icon = allSizes;
            x.IconOptions = ImageOptions.Default with { Opacity = 0.5f };
        });
        items.Add<IconItem>(x =>
        {
            x.Text = "Top left quarter of the 64 px image";
            x.Icon = largeOnly;
            x.IconOptions = ImageOptions.Default with { SourceBounds = new Rect(0, 0, 32, 32) };
        });
        items.Add<IconItem>(x =>
        {
            x.Text = "Disabled, faded";
            x.Icon = allSizes;
            x.IsDisabled = true;
        });
        items.Add<IconItem>(x =>
        {
            x.Text = "The tray icon itself";
            x.Icon = Icons.Stock(StockIconId.ImageFiles);
            x.IconSize = 24;
        });
        items.AddAction("Show the multi-size icon in the tray as well", () => icon.SetIcon(IconSource.FromBytes(ico)));
    }
}

file static class ItemsScenario
{
    public static void Configure(DirectPopupMenuHandler handler, NotifyIcon icon, Checker checker)
    {
        var items = handler.Menu.Items;
        var folder = Icons.Stock(StockIconId.Folder);
        var help = Icons.Stock(StockIconId.Help);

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
        items.AddAction("Toggle IsDisabled of the item above and below", () => disabled.IsDisabled = !disabled.IsDisabled);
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
            x.Interacted = static interaction => interaction.KeepOpen();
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
                x.Interacted = static interaction => interaction.KeepOpen();
            });
        }

        items.AddAction("Clear the radio selection", group.ClearSelection);

        items.Add<SeparatorItem>();
        var selfDisabling = items.Add<MenuItem>(x =>
        {
            x.Text = "Disables itself when activated, Enter on it again does nothing and the menu stays open";
            x.Interacted = interaction => interaction.OnActivated(_ => x.IsDisabled = true, keepOpen: true);
        });
        items.AddAction("Enable the item above again", () => selfDisabling.IsDisabled = false);
        items.AddAction("Orange hover on handler.Style, switch the Windows theme: it stays orange", () => handler.Style.ItemBackgroundHover = new SolidColorBrush(new Rgba(255, 140, 0)));
        items.AddAction("Reset handler.Style with ApplyTheme", () => handler.Style.ApplyTheme(PopupStyle.CurrentSystemTheme));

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
        AddSample(items, "Right aligned", info => info with { Align = TextAlign.End });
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
    public static void Configure(DirectPopupMenuHandler handler, NotifyIcon icon, Checker checker)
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
                    item.Interacted = interaction => interaction.OnActivated(_ =>
                    {
                        items.Remove(item);
                        Refresh();
                    }, keepOpen: true);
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
                x.Submenu.Opening += _ => Console.WriteLine("Lazy submenu: Opening");
                x.Submenu.Closed += _ => Console.WriteLine("Lazy submenu: Closed");
            });
            items.Add<MenuItem>(x =>
            {
                x.Text = "Submenu whose Opening throws, the popup closes and the exception is logged";
                x.Submenu.Items.Add<MenuItem>(child => child.Text = "FAIL: this must never be visible");
                x.Submenu.Opening += _ => throw new InvalidOperationException(DotTrayDirectTest.ThrownOnPurpose);
                x.Submenu.Closed += _ => Console.WriteLine("  Throwing submenu: Closed");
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

        menu.Opening += _ =>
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
        menu.Closed += _ => Console.WriteLine("Collection menu: Closed");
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

    public static void Configure(DirectPopupMenuHandler handler, NotifyIcon icon, Checker checker)
    {
        var style = new PopupStyle();
        style.AdaptToSystemTheme();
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
        AddAnimations(items.AddGroup("Animations"), style, handler, icon);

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

    private static void AddAnimations(MenuItemCollection items, PopupStyle style, DirectPopupMenuHandler handler, NotifyIcon icon)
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
            handler.Open(icon, new MousePosition(300, 300));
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
    public static void Configure(DirectPopupMenuHandler handler, NotifyIcon icon, Checker checker)
    {
        var menu = handler.Menu;
        var items = menu.Items;
        var logMoves = false;
        var stayOpen = true;

        var closed = false;

        menu.Opening += _ =>
        {
            closed = false;
            Console.WriteLine("Interaction menu: Opening");
        };
        menu.Closed += _ =>
        {
            closed = true;
            Console.WriteLine($"Interaction menu: Closed, IsOpen: {handler.IsOpen}");
        };

        items.Add<GuardItem>(x =>
        {
            x.Text = "Run the context checks, closes the menu";
            x.Checker = checker;
            x.Interacted = interaction => interaction.OnActivated(_ => checker.Check("Activated arrives after Closed", closed));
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
            x.Text = "Toggles on a right click as well, like every item";
            x.Interacted = static interaction => interaction.KeepOpen();
        });
        items.Add<MenuItem>(x =>
        {
            var count = 0;
            x.Text = "Right click counts without closing: 0";
            x.Interacted = interaction =>
            {
                if (interaction is not MouseUp { Button: MouseButtons.Right } up) return;

                up.Handled = true;
                x.Text = $"Right click counts without closing: {++count}";
            };

            menu.Opening += _ =>
            {
                count = 0;
                x.Text = "Right click counts without closing: 0";
            };
        });
        items.Add<BadgeItem>(x =>
        {
            x.Text = "Badge, click to count";
            x.Count = 3;
            x.Interacted = interaction => interaction.OnActivated(_ => x.Count *= 10, keepOpen: true);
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
        items.AddAction("Open again via Open(owner) after 2 seconds", () => _ = Task.Delay(2000).ContinueWith(_ => handler.Open(icon)));
        items.AddAction("Replace this open menu right away with UseMenu", () => handler.UseMenu<StyledMenu>(replacement =>
        {
            replacement.ShowAccent = true;
            replacement.Items.AddHeader("Replaced root menu, opened at the same place");
            replacement.Items.AddAction("Restore the original menu right away", () =>
            {
                handler.UseMenu<PopupMenu>();
                Configure(handler, icon, checker);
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

    private void SetFromPosition(float x) => Value = (int)MathF.Round((x - Margin) * 100f / Math.Max(1, width - Margin * 2));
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
        context.DrawText(Column(2), "Right", Info with { Align = TextAlign.End }, context.Style.ItemForeground);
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
    public Checker? Checker { get; set; }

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

        Checker?.Check("A shared measure that depends on itself throws", selfDependencyThrows is true);
        Checker?.Check("A MeasuringContext throws after its call", Throws(() => _ = measuring.Scale) is true);
        Checker?.Check("A DrawingContext throws after its call", Throws(() => drawing.FillRect(RectF.Empty, SolidColorBrush.Red)) is true);
        Checker?.Check("A context throws on another thread", Task.Run(() => Throws(() => _ = drawing.Style)).Result is true);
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