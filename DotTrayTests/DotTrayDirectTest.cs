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
using DotTray.Direct.Typography;

public static class DotTrayDirectTest // These tests are mostly AI generated based on the library so I can focus on implementing
{
    public static async Task TestAsync()
    {
        Checks.RunAll();

        TrayTest[] tests =
        [
            new TrayTest("Items and typography", System.Drawing.StockIconId.Application, ItemsScenario.Configure),
            new TrayTest("Collection", System.Drawing.StockIconId.Info, CollectionScenario.Configure),
            new TrayTest("Styling", System.Drawing.StockIconId.Find, StylingScenario.Configure),
            new TrayTest("Animations", System.Drawing.StockIconId.Help, AnimationScenario.Configure),
            new TrayTest("Imaging and drawing", System.Drawing.StockIconId.Folder, ImagingScenario.Configure),
            new TrayTest("Interaction", System.Drawing.StockIconId.Warning, InteractionScenario.Configure)
        ];

        using (var cts = new CancellationTokenSource())
        {
            Console.CancelKeyPress += (_, args) =>
            {
                args.Cancel = true;
                cts.Cancel();
            };

            var disposables = new List<IDisposable>();

            try
            {
                foreach (var test in tests)
                {
                    var tempIcon = CreateTestIcon(test.Icon);
                    disposables.Add(tempIcon);

                    var handler = new DirectPopupMenuHandler();
                    disposables.Add(handler);

                    var icon = await NotifyIcon.RunAsync(IconSource.FromFile(tempIcon.FilePath), handler, cts.Token);
                    disposables.Add(icon);

                    icon.SetToolTip(test.Name);
                    test.Configure(handler);
                }

                Console.WriteLine($"{tests.Length} icon(s) running, press Ctrl+C to exit");

                try
                {
                    await Task.Delay(Timeout.Infinite, cts.Token);
                }
                catch (OperationCanceledException) { }
            }
            finally
            {
                for (var i = disposables.Count - 1; i >= 0; i--)
                {
                    disposables[i].Dispose();
                }
            }
        }
    }

    private static TestIcon CreateTestIcon(System.Drawing.StockIconId id)
    {
        var path = Path.Combine(Path.GetTempPath(), $"dottray_direct_{id}_{Guid.NewGuid():N}.ico");

        using (var icon = System.Drawing.SystemIcons.GetStockIcon(id, System.Drawing.StockIconOptions.ShellIconSize))
        {
            if (icon is null) throw new FileNotFoundException("Icon not found");

            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                icon.Save(stream);
            }
        }

        return new TestIcon(path);
    }

    private sealed class TestIcon : IDisposable
    {
        public string FilePath { get; }

        public TestIcon(string filePath) => FilePath = filePath;

        public void Dispose()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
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

        CheckPrimitives();
        CheckColors();
        CheckBrushes();
        CheckEasing();
        CheckTypography();
        CheckCanvas();
        CheckCanvasFiles();
        CheckImages();
        CheckCollection();
        CheckRadioGroup();
        CheckMenuProperties();
        CheckInteractions();
        CheckDefaultStyles();

        Console.WriteLine($"Self checks finished: {passed} passed, {failed} failed");
    }

    private static void CheckPrimitives()
    {
        var rect = new Rect(1, 2, 3, 4);
        Check("Rect edges", rect.Left == 1 && rect.Top == 2 && rect.Right == 4 && rect.Bottom == 6);
        Check("Rect position and dimensions", rect.Position == new Pos(1, 2) && rect.Dimensions == new Dim(3, 4));
        Check("Rect from position and dimensions", new Rect(new Pos(1, 2), new Dim(3, 4)) == rect);

        var rectF = new RectF(1f, 2f, 3f, 4f);
        Check("RectF edges", rectF.Right == 4f && rectF.Bottom == 6f && rectF.Position == new PosF(1f, 2f) && rectF.Dimensions == new DimF(3f, 4f));

        RectF convertedRect = rect;
        PosF convertedPos = new Pos(5, 6);
        DimF convertedDim = new Dim(7, 8);
        Check("Implicit conversions to float", convertedRect == rectF && convertedPos == new PosF(5f, 6f) && convertedDim == new DimF(7f, 8f));

        Check("Empty values", Rect.Empty == default && Pos.Empty == default && Dim.Empty == default && RectF.Empty == default);
    }

    private static void CheckColors()
    {
        Check("Rgba hex with alpha", Rgba.FromHex("#FF000080") == new Rgba(255, 0, 0, 128));
        Check("Rgba hex without hash and alpha", Rgba.FromHex("00FF00") == Rgba.Green);
        Check("Rgba presets", Rgba.Black == new Rgba(0, 0, 0) && Rgba.White == new Rgba(255, 255, 255) && Rgba.Blue == new Rgba(0, 0, 255));
        Check("Rgba alpha of presets", Rgba.Transparent.A == 0 && Rgba.Red.A == 255);
        Check("Rgba random is opaque by default", Rgba.Random().A == 255);
        Check("Rgba with expression", (Rgba.Red with { A = 10 }) == new Rgba(255, 0, 0, 10));
        ThrowsAny("Rgba hex with invalid text", () => Rgba.FromHex("not a color"));
    }

    private static void CheckBrushes()
    {
        Check("SolidColorBrush equality", new SolidColorBrush(Rgba.Red).Equals(SolidColorBrush.Red));
        Check("SolidColorBrush inequality", !SolidColorBrush.Red.Equals(SolidColorBrush.Blue));
        Check("SolidColorBrush color", SolidColorBrush.Green.Color == Rgba.Green);

        var vertical = LinearGradientBrush.Vertical(Rgba.Red, Rgba.Blue);
        var horizontal = LinearGradientBrush.Horizontal(Rgba.Red, Rgba.Blue);
        Check("LinearGradientBrush.Vertical", vertical.Stops.Count == 2 && vertical.Start.X == vertical.End.X && vertical.Start.Y != vertical.End.Y);
        Check("LinearGradientBrush.Horizontal", horizontal.Stops.Count == 2 && horizontal.Start.Y == horizontal.End.Y && horizontal.Start.X != horizontal.End.X);

        GradientStop[] stops = [new GradientStop(Rgba.Red, 0f), new GradientStop(Rgba.Green, 0.5f), new GradientStop(Rgba.Blue, 1f)];
        Check("LinearGradientBrush.FromAngle", LinearGradientBrush.FromAngle(stops, 45f).Stops.Count == 3);
        Check("LinearGradientBrush equality", new LinearGradientBrush(stops).Equals(new LinearGradientBrush(stops)));
        Check("Different brush types are not equal", !SolidColorBrush.Red.Equals(vertical) && !vertical.Equals(SolidColorBrush.Red));

        var radial = new RadialGradientBrush(stops, extendMode: GradientExtendMode.Mirror);
        Check("RadialGradientBrush", radial.Stops.Count == 3 && radial.ExtendMode == GradientExtendMode.Mirror);
        Check("RadialGradientBrush equality", radial.Equals(new RadialGradientBrush(stops, extendMode: GradientExtendMode.Mirror)));
        Check("GradientExtendMode changes equality", !radial.Equals(new RadialGradientBrush(stops, extendMode: GradientExtendMode.Wrap)));
    }

    private static void CheckEasing()
    {
        Easing[] easings =
        [
            Easing.Linear,
            Easing.EaseIn,
            Easing.EaseOut,
            Easing.EaseInOut,
            Easing.CubicBezier(0.25f, 0.1f, 0.25f, 1f),
            Easing.Custom(x => x * x)
        ];

        for (var i = 0; i < easings.Length; i++)
        {
            Check($"Easing {i} starts at 0 and ends at 1", Near(easings[i].Evaluate(0f), 0f) && Near(easings[i].Evaluate(1f), 1f));
        }

        Check("Linear easing", Near(Easing.Linear.Evaluate(0.5f), 0.5f));
        Check("EaseIn is slower at the start", Easing.EaseIn.Evaluate(0.5f) < 0.5f);
        Check("EaseOut is faster at the start", Easing.EaseOut.Evaluate(0.5f) > 0.5f);
        Check("EaseInOut is symmetric", Near(Easing.EaseInOut.Evaluate(0.5f), 0.5f));
        Check("Custom easing", Near(Easing.Custom(x => x * x).Evaluate(0.5f), 0.25f));
        Check("Progress is clamped", Near(Easing.Linear.Evaluate(-1f), 0f) && Near(Easing.Linear.Evaluate(2f), 1f));
    }

    private static void CheckTypography()
    {
        Check("FontWeight presets", FontWeight.Bold.Value == 700 && FontWeight.Regular == FontWeight.Normal && (int)FontWeight.Light == 300);
        Check("FontWeight is clamped", new FontWeight(5000) == FontWeight.MaxValue && new FontWeight(-5) == FontWeight.MinValue);

        Check("TextInfo size is clamped to the maximum", (TextInfo.Default with { Size = 5000f }).Size == TextInfo.MaxSize);
        Check("TextInfo size is clamped to the minimum", (TextInfo.Default with { Size = -5f }).Size == TextInfo.MinSize);
        Check("TextInfo size of NaN", (TextInfo.Default with { Size = float.NaN }).Size == TextInfo.MinSize);
        Throws<ArgumentOutOfRangeException>("TextInfo with an invalid style", () => _ = TextInfo.Default with { Style = (FontStyle)42 });
        Throws<ArgumentOutOfRangeException>("TextInfo with an invalid alignment", () => _ = TextInfo.Default with { Align = (TextAlign)42 });
        Throws<ArgumentOutOfRangeException>("TextInfo with an invalid stretch", () => _ = TextInfo.Default with { Stretch = (FontStretch)42 });

        Check("LanguageTag from text", new LanguageTag("fr-FR").Value.Equals("fr-FR", StringComparison.OrdinalIgnoreCase));
        Check("LanguageTag from culture", new LanguageTag(new System.Globalization.CultureInfo("de-DE")).Value.Equals("de-DE", StringComparison.OrdinalIgnoreCase));

        const string missingFamily = "Definitely Not An Installed Font";
        Check("SystemFont.Default", SystemFont.Default.Family.Length > 0);
        Check("SystemFont.Exists", SystemFont.Exists(SystemFont.Default.Family) && !SystemFont.Exists(missingFamily) && !SystemFont.Exists(""));
        Check("SystemFont.TryCreate", SystemFont.TryCreate(SystemFont.Default.Family, out var found) && found.Equals(SystemFont.Default) && !SystemFont.TryCreate(missingFamily, out _));
        Check("Font equality ignores case", new SystemFont(SystemFont.Default.Family.ToUpperInvariant()).Equals(SystemFont.Default));
        Throws<FontNotFoundException>("Missing system font", () => new SystemFont(missingFamily));
        Throws<ArgumentException>("Empty system font", () => new SystemFont(" "));

        var missingFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ttf");
        Check("UserFont.Exists of a missing file", !UserFont.Exists(missingFile) && !UserFont.TryCreate(missingFile, out _));
        Throws<FileNotFoundException>("UserFont of a missing file", () => new UserFont(missingFile));
        Throws<ArgumentException>("UserFont without files", () => new UserFont());

        var userFont = Fonts.TryLoadUserFont();
        if (userFont is null) Console.WriteLine("Skipped the UserFont check, no known font file found");
        else Check("UserFont from a file", userFont.Paths.Count == 1 && userFont.Family.Length > 0);
    }

    private static void CheckCanvas()
    {
        var canvas = DirectCanvas.CreateBlank(4, 3, Rgba.Red);
        Check("Canvas dimensions", canvas.Dimensions == new Dim(4, 3));
        Check("Canvas fill color", canvas.GetPixel(new Pos(3, 2)) == Rgba.Red);

        canvas.SetPixel(new Pos(1, 1), Rgba.Blue);
        Check("SetPixel and GetPixel", canvas.GetPixel(new Pos(1, 1)) == Rgba.Blue);

        canvas[new Pos(2, 1)] = Rgba.Green;
        Check("Indexer", canvas[new Pos(2, 1)] == Rgba.Green);

        var clone = canvas.Clone();
        clone.SetPixel(new Pos(1, 1), Rgba.White);
        Check("Clone is independent", canvas.GetPixel(new Pos(1, 1)) == Rgba.Blue && clone.GetPixel(new Pos(1, 1)) == Rgba.White);

        var marked = DirectCanvas.CreateBlank(4, 3, Rgba.Red).SetPixel(new Pos(0, 0), Rgba.Blue);
        Check("Rotate90 swaps the dimensions", marked.Clone().Rotate90().Dimensions == new Dim(3, 4));
        Check("Rotate90 moves the top left to the top right", marked.Clone().Rotate90().GetPixel(new Pos(2, 0)) == Rgba.Blue);
        Check("Rotate180", marked.Clone().Rotate180().GetPixel(new Pos(3, 2)) == Rgba.Blue);
        Check("Rotate270 moves the top left to the bottom left", marked.Clone().Rotate270().GetPixel(new Pos(0, 3)) == Rgba.Blue);
        Check("FlipHorizontal", marked.Clone().FlipHorizontal().GetPixel(new Pos(3, 0)) == Rgba.Blue);
        Check("FlipVertical", marked.Clone().FlipVertical().GetPixel(new Pos(0, 2)) == Rgba.Blue);

        Check("Crop", marked.Clone().Crop(new Rect(1, 1, 2, 2)).Dimensions == new Dim(2, 2));
        Check("Pad on every side", marked.Clone().Pad(2).Dimensions == new Dim(8, 7) && marked.Clone().Pad(2).GetPixel(new Pos(0, 0)).A == 0);
        Check("Pad with a fill color", marked.Clone().Pad(1, 2, 3, 4, Rgba.Black).Dimensions == new Dim(8, 9) && marked.Clone().Pad(1, 2, 3, 4, Rgba.Black).GetPixel(new Pos(0, 0)) == Rgba.Black);

        var filled = DirectCanvas.CreateBlank(4, 4, Rgba.Black).Fill(Rgba.White, new Rect(1, 1, 2, 2));
        Check("Fill a region", filled.GetPixel(new Pos(1, 1)) == Rgba.White && filled.GetPixel(new Pos(0, 0)) == Rgba.Black && filled.GetPixel(new Pos(3, 3)) == Rgba.Black);
        Check("Clear", DirectCanvas.CreateBlank(2, 2, Rgba.Red).Clear().GetPixel(new Pos(1, 1)).A == 0);
        Check("Average color", IsColor(DirectCanvas.CreateBlank(4, 4, Rgba.Blue).GetAverageColor(), Rgba.Blue));

        Check("Invert", IsColor(Pixel(Rgba.Red, c => c.Invert()), new Rgba(0, 255, 255)));
        Check("Grayscale", IsGray(Pixel(new Rgba(200, 100, 50), c => c.Grayscale())));
        Check("Saturation 0 is gray", IsGray(Pixel(Rgba.Red, c => c.Saturation(0f))));
        Check("Brightness", Near(Pixel(new Rgba(100, 100, 100), c => c.Brightness(2f)).R, 200, 4));
        Check("Opacity", Near(Pixel(Rgba.White, c => c.Opacity(0.5f)).A, 128, 3));
        Check("Tint with a solid color", IsColor(Pixel(Rgba.White, c => c.Tint(Rgba.Red)), Rgba.Red, 3));
        Check("Recolor keeps the transparency", Near(Pixel(new Rgba(255, 0, 0, 128), c => c.Recolor(Rgba.Green)).A, 128, 3) && Pixel(new Rgba(255, 0, 0, 128), c => c.Recolor(Rgba.Green)).G > 250);
        Check("ReplaceColor", Pixel(Rgba.Red, c => c.ReplaceColor(Rgba.Red, Rgba.Blue)) == Rgba.Blue);
        Check("Map", IsColor(Pixel(Rgba.White, c => c.Map(color => color with { R = 0 })), new Rgba(0, 255, 255)));
        Check("Contrast, Blur and Sharpen keep the dimensions", DirectCanvas.CreateBlank(9, 9, Rgba.Red).Contrast(1.5f).Blur(2).Sharpen(1, 1f).Dimensions == new Dim(9, 9));

        var half = DirectCanvas.CreateBlank(2, 1, Rgba.Red).Invert(new Rect(0, 0, 1, 1));
        Check("Operation on a region", IsColor(half.GetPixel(new Pos(0, 0)), new Rgba(0, 255, 255)) && half.GetPixel(new Pos(1, 0)) == Rgba.Red);

        var rounded = DirectCanvas.CreateBlank(16, 16, Rgba.Red).RoundCorners(8f);
        Check("RoundCorners", rounded.GetPixel(new Pos(0, 0)).A == 0 && rounded.GetPixel(new Pos(8, 8)).A == 255);
        var oneCorner = DirectCanvas.CreateBlank(16, 16, Rgba.Red).RoundCorners(8f, 0f, 0f, 0f);
        Check("RoundCorners per corner", oneCorner.GetPixel(new Pos(0, 0)).A == 0 && oneCorner.GetPixel(new Pos(15, 0)).A == 255);

        var target = DirectCanvas.CreateBlank(4, 4, Rgba.Black);
        target.Draw(DirectCanvas.CreateBlank(2, 2, Rgba.White), new Pos(1, 1));
        Check("Draw a canvas", target.GetPixel(new Pos(1, 1)) == Rgba.White && target.GetPixel(new Pos(0, 0)) == Rgba.Black && target.GetPixel(new Pos(3, 3)) == Rgba.Black);
        target.Draw(DirectCanvas.CreateBlank(2, 2, Rgba.Red).ToImage(), new Pos(0, 0), 1f, new Rect(0, 0, 1, 1));
        Check("Draw an image part", target.GetPixel(new Pos(0, 0)) == Rgba.Red && target.GetPixel(new Pos(1, 0)) == Rgba.Black);

        Throws<ArgumentOutOfRangeException>("CreateBlank without size", () => DirectCanvas.CreateBlank(0, 4));
        Throws<ArgumentOutOfRangeException>("Negative blur", () => DirectCanvas.CreateBlank(2, 2).Blur(-1));
        Throws<ArgumentOutOfRangeException>("Negative padding", () => DirectCanvas.CreateBlank(2, 2).Pad(-1));
        Throws<ArgumentException>("Crop outside of the canvas", () => DirectCanvas.CreateBlank(2, 2).Crop(new Rect(50, 50, 2, 2)));
    }

    private static void CheckCanvasFiles()
    {
        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "dottray_direct_test_" + Guid.NewGuid().ToString("N")));

        try
        {
            var canvas = DirectCanvas.CreateBlank(4, 3, Rgba.Red).SetPixel(new Pos(0, 0), Rgba.Blue);
            var png = Path.Combine(directory.FullName, "test.png");
            var missing = Path.Combine(directory.FullName, "missing.png");

            canvas.SaveToFile(png);
            WaitUntilReleased(png);
            var loaded = DirectCanvas.FromFile(png);
            Check("PNG round trip dimensions", loaded.Dimensions == canvas.Dimensions);
            Check("PNG round trip pixels", loaded.GetPixel(new Pos(0, 0)) == Rgba.Blue && loaded.GetPixel(new Pos(3, 2)) == Rgba.Red);

            foreach (var extension in new[] { ".jpg", ".jpeg", ".bmp" })
            {
                var path = Path.Combine(directory.FullName, "test" + extension);
                canvas.SaveToFile(path, Rgba.White);
                WaitUntilReleased(path);
                Check($"{extension} can be written and read", File.Exists(path) && DirectCanvas.TryFromFile(path, out _));
            }

            Check("DirectImage.TryFromFile", DirectImage.TryFromFile(png, out var image) && image.Dimensions == canvas.Dimensions);
            Check("TryFromFile of a missing file", !DirectCanvas.TryFromFile(missing, out _) && !DirectImage.TryFromFile(missing, out _));
            ThrowsAny("DirectCanvas.FromFile of a missing file", () => DirectCanvas.FromFile(missing));
            ThrowsAny("DirectImage.FromFile of a missing file", () => DirectImage.FromFile(missing));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    private static void WaitUntilReleased(string path)
    {
        for (var attempt = 0; attempt < 40; attempt++)
        {
            try
            {
                using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None)) { }

                if (attempt > 0) Console.WriteLine($"NOTE: '{Path.GetFileName(path)}' stayed locked after SaveToFile for {attempt} attempt(s)");
                return;
            }
            catch (IOException)
            {
                if (attempt == 10) GC.Collect();

                GC.WaitForPendingFinalizers();
                Thread.Sleep(50);
            }
        }

        Check($"'{Path.GetFileName(path)}' is released after SaveToFile", false);
    }

    private static void DeleteDirectory(DirectoryInfo directory)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                directory.Delete(true);
                return;
            }
            catch (IOException)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Thread.Sleep(100);
            }
        }

        Console.WriteLine("Could not delete " + directory.FullName);
    }

    private static void CheckImages()
    {
        var image = DirectCanvas.CreateBlank(3, 2, Rgba.Red).ToImage();
        Check("ToImage dimensions", image.Dimensions == new Dim(3, 2));

        var edited = image.QuickEdit(c => c.Invert());
        Check("QuickEdit returns a new image", IsColor(edited.ToCanvas().GetPixel(Pos.Empty), new Rgba(0, 255, 255)));
        Check("QuickEdit keeps the original", image.ToCanvas().GetPixel(Pos.Empty) == Rgba.Red);

        var canvas = image.ToCanvas().SetPixel(Pos.Empty, Rgba.Blue);
        Check("ToCanvas is a copy", image.ToCanvas().GetPixel(Pos.Empty) == Rgba.Red && canvas.GetPixel(Pos.Empty) == Rgba.Blue);
        Check("FromImage", DirectCanvas.FromImage(image).Dimensions == image.Dimensions);

        Check("ImageOptions defaults", ImageOptions.Default.Opacity == 1f && ImageOptions.Default.Tint is null && ImageOptions.Default.SourceBounds is null);
        Check("ImageOptions opacity is clamped", (ImageOptions.Default with { Opacity = 5f }).Opacity == 1f && (ImageOptions.Default with { Opacity = -1f }).Opacity == 0f);
        Throws<ArgumentOutOfRangeException>("ImageOptions with an invalid interpolation mode", () => _ = ImageOptions.Default with { InterpolationMode = (InterpolationMode)99 });
    }

    private static void CheckCollection()
    {
        var items = new PopupMenu().Items;
        Check("A new collection is empty", items.IsEmpty && items.Count == 0);

        var first = items.Add<MenuItem>(x => x.Text = "First");
        var third = items.Add<CheckItem>(x => x.Text = "Third");
        var second = items.Insert<SeparatorItem>(1);
        Check("Add and Insert keep the order", items.Count == 3 && items[0] == first && items[1] == second && items[2] == third);
        Check("IndexOf", items.IndexOf(third) == 2 && items.IndexOf(new SeparatorItem()) == -1);
        Check("GetAs", items.GetAs<MenuItem>(0).Text == "First");
        Throws<InvalidCastException>("GetAs with the wrong type", () => items.GetAs<CheckItem>(0));
        Check("Enumeration", items.Count() == 3 && items.OfType<MenuItem>().Count() == 2);

        items.Move(0, 2);
        Check("Move", items[0] == second && items[1] == third && items[2] == first);
        Throws<ArgumentOutOfRangeException>("Move out of range", () => items.Move(0, 10));

        Check("Remove", items.Remove(second) && !items.Remove(second));
        items.RemoveAt(0);
        Check("RemoveAt", items.Count == 1 && items[0] == first);

        items.Add<SeparatorItem>();
        items.Add<SeparatorItem>();
        Check("RemoveAll", items.RemoveAll(item => item is SeparatorItem) == 2 && items.Count == 1);

        items.Clear();
        Check("Clear", items.IsEmpty);
    }

    private static void CheckRadioGroup()
    {
        var selections = new List<RadioItem?>();
        var group = new RadioItemGroup();
        group.SelectionChanged += selections.Add;

        var a = new RadioItem { Text = "A" };
        var b = new RadioItem { Text = "B" };
        a.Group = group;
        group.Add(b);
        Check("Items join a group", group.Items.Count == 2 && b.Group == group && group.SelectedItem is null);

        a.IsChecked = true;
        Check("Checking selects the item", group.SelectedItem == a && a.IsChecked && !b.IsChecked);

        b.IsChecked = true;
        Check("Selecting another item unchecks the first", group.SelectedItem == b && !a.IsChecked && b.IsChecked);
        Check("SelectionChanged is raised", selections.Count == 2 && selections[0] == a && selections[1] == b);

        group.ClearSelection();
        Check("ClearSelection", group.SelectedItem is null && !b.IsChecked && selections[^1] is null);

        Check("Remove", group.Remove(a) && !group.Remove(a) && group.Items.Count == 1);

        var other = new RadioItemGroup();
        b.Group = other;
        Check("Moving to another group", !group.Items.Contains(b) && other.Items.Contains(b));
    }

    private static void CheckMenuProperties()
    {
        var menu = new PopupMenu();
        menu.Padding = -4;
        Check("Negative padding is clamped", menu.Padding == 0);
        menu.Padding = null;
        Check("Padding can inherit again", menu.Padding is null);

        menu.BorderThickness = -1f;
        Check("Negative border thickness is clamped", menu.BorderThickness == 0f);

        menu.Shadow = PopupShadow.None;
        Check("Shadow", menu.Shadow == PopupShadow.None);
        Check("PopupShadow values", new PopupShadow(Rgba.Red, 8f, new PosF(1f, 2f)) == new PopupShadow(Rgba.Red, 8f, new PosF(1f, 2f)));

        Throws<ArgumentOutOfRangeException>("Invalid corner style", () => menu.CornerStyle = (PopupCornerStyle)99);

        var item = new MenuItem { Text = "Item", AccessKey = 'i' };
        Check("MenuItem properties", item.Text == "Item" && item.AccessKey == 'i' && !item.IsDisabled);
        Check("A new submenu is empty", item.Submenu.Items.IsEmpty);

        var styled = item.SetSubmenu<StyledMenu>(m => m.ShowAccent = true);
        Check("SetSubmenu", ReferenceEquals(item.Submenu, styled) && styled.ShowAccent);
    }

    private static void CheckInteractions()
    {
        var interacted = new List<ItemInteraction>();
        var toggle = new CheckItem { Interacted = interacted.Add };
        var interactive = (IInteractive)toggle;

        interactive.OnInteraction(MouseUpOf(MouseButtons.Left));
        Check("CheckItem toggles on a left click", toggle.IsChecked && interacted.Count == 1);

        interactive.OnInteraction(MouseUpOf(MouseButtons.Right));
        Check("CheckItem ignores the right button", toggle.IsChecked && interacted.Count == 2);

        interactive.OnInteraction(new KeyboardActivated { Modifiers = KeyModifiers.None, Source = ActivationSource.Space });
        Check("CheckItem toggles on keyboard activation", !toggle.IsChecked && interacted.Count == 3);

        var handled = false;
        var item = new MenuItem { Interacted = interaction => interaction.Handled = handled = true };
        var up = MouseUpOf(MouseButtons.Left);
        ((IInteractive)item).OnInteraction(up);
        Check("Interacted can handle an interaction", handled && up.Handled);

        var raised = 0;
        var disabled = new MenuItem { IsDisabled = true, Interacted = _ => raised++ };
        ((IInteractive)disabled).OnInteraction(MouseUpOf(MouseButtons.Left));
        Check("A disabled item is not interacted with", raised == 0);

        var combined = KeyModifiers.Shift | KeyModifiers.Control;
        Check("Valid modifier flags", new FocusGained { Modifiers = combined, Source = FocusSource.Mouse }.Modifiers == combined);
        Throws<ArgumentOutOfRangeException>("Invalid modifier flags", () => new KeyDown { Modifiers = (KeyModifiers)0xFF00, Key = Key.Escape, IsRepeat = false });
        Throws<ArgumentOutOfRangeException>("Invalid focus source", () => new FocusGained { Modifiers = KeyModifiers.None, Source = (FocusSource)99 });
        Throws<ArgumentOutOfRangeException>("Invalid mouse buttons", () => MouseUpOf((MouseButtons)0x7000));
    }

    private static void CheckDefaultStyles()
    {
        var background = DirectDefaultStyles.PopupWindowBackground;
        var border = DirectDefaultStyles.PopupWindowBorder;
        var itemBackground = DirectDefaultStyles.ItemBackground;
        var itemForeground = DirectDefaultStyles.ItemForeground;
        var itemBackgroundHover = DirectDefaultStyles.ItemBackgroundHover;
        var itemForegroundHover = DirectDefaultStyles.ItemForegroundHover;
        var itemBackgroundDisabled = DirectDefaultStyles.ItemBackgroundDisabled;
        var itemForegroundDisabled = DirectDefaultStyles.ItemForegroundDisabled;
        var shadow = DirectDefaultStyles.Shadow;
        var showAnimation = DirectDefaultStyles.ShowAnimation;
        var hideAnimation = DirectDefaultStyles.HideAnimation;

        try
        {
            DirectDefaultStyles.UseLight();
            var light = DirectDefaultStyles.PopupWindowBackground;
            DirectDefaultStyles.UseDark();
            Check("UseLight and UseDark change the style", !light.Equals(DirectDefaultStyles.PopupWindowBackground));

            DirectDefaultStyles.ItemForeground = SolidColorBrush.Red;
            DirectDefaultStyles.Shadow = PopupShadow.None;
            DirectDefaultStyles.ShowAnimation = NoAnimation.Instance;
            DirectDefaultStyles.HideAnimation = SystemMenuAnimation.Instance;
            Check("Defaults can be set", DirectDefaultStyles.ItemForeground.Equals(SolidColorBrush.Red) && DirectDefaultStyles.Shadow == PopupShadow.None);
            Check("Default animations can be set", ReferenceEquals(DirectDefaultStyles.ShowAnimation, NoAnimation.Instance) && ReferenceEquals(DirectDefaultStyles.HideAnimation, SystemMenuAnimation.Instance));
        }
        finally
        {
            DirectDefaultStyles.PopupWindowBackground = background;
            DirectDefaultStyles.PopupWindowBorder = border;
            DirectDefaultStyles.ItemBackground = itemBackground;
            DirectDefaultStyles.ItemForeground = itemForeground;
            DirectDefaultStyles.ItemBackgroundHover = itemBackgroundHover;
            DirectDefaultStyles.ItemForegroundHover = itemForegroundHover;
            DirectDefaultStyles.ItemBackgroundDisabled = itemBackgroundDisabled;
            DirectDefaultStyles.ItemForegroundDisabled = itemForegroundDisabled;
            DirectDefaultStyles.Shadow = shadow;
            DirectDefaultStyles.ShowAnimation = showAnimation;
            DirectDefaultStyles.HideAnimation = hideAnimation;
        }
    }

    private static MouseUp MouseUpOf(MouseButtons button) => new MouseUp
    {
        Modifiers = KeyModifiers.None,
        Position = Pos.Empty,
        ScreenPosition = Pos.Empty,
        Buttons = MouseButtons.None,
        Button = button
    };

    private static Rgba Pixel(Rgba color, Func<DirectCanvas, DirectCanvas> edit) => edit(DirectCanvas.CreateBlank(1, 1, color)).GetPixel(Pos.Empty);

    private static bool IsColor(Rgba actual, Rgba expected, int tolerance = 2) => Near(actual.R, expected.R, tolerance) && Near(actual.G, expected.G, tolerance) && Near(actual.B, expected.B, tolerance) && Near(actual.A, expected.A, tolerance);

    private static bool IsGray(Rgba color) => Near(color.R, color.G, 3) && Near(color.G, color.B, 3);

    private static bool Near(float actual, float expected, float tolerance = 0.01f) => MathF.Abs(actual - expected) <= tolerance;

    private static bool Near(byte actual, int expected, int tolerance) => Math.Abs(actual - expected) <= tolerance;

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
    public static bool IsActivation(ItemInteraction interaction) => interaction is MouseUp { Button: MouseButtons.Left } or KeyboardActivated;

    public static void KeepOpen(ItemInteraction interaction)
    {
        if (IsActivation(interaction)) interaction.Handled = true;
    }

    public static Action<ItemInteraction> OnActivated(Action action) => interaction =>
    {
        if (!IsActivation(interaction)) return;

        action();
        interaction.Handled = true;
    };

    public static Action<ItemInteraction> Log(string name) => interaction =>
    {
        if (interaction is not MouseMoved) Console.WriteLine($"{name}: {interaction}");
    };

    public static MenuItem AddHeader(this MenuItemCollection items, string text) => items.Add<MenuItem>(x =>
    {
        x.Text = text;
        x.IsDisabled = true;
        x.TextInfo = x.TextInfo with { Weight = FontWeight.Bold };
    });

    public static MenuItem AddAction(this MenuItemCollection items, string text, Action action) => items.Add<MenuItem>(x =>
    {
        x.Text = text;
        x.Interacted = OnActivated(action);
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
        });
    });

    public static MenuItem AddEnumCycle<TEnum>(this MenuItemCollection items, string name, Action<TEnum> apply) where TEnum : struct, Enum
        => items.AddCycle(name, Enum.GetValues<TEnum>().Select(value => (value.ToString(), value)).ToArray(), apply);

    public static MenuItem AddReopen(this MenuItemCollection items, DirectPopupMenuHandler handler) => items.AddAction("Close and reopen at (300, 300) after a second", () =>
    {
        _ = Task.Run(async () =>
        {
            handler.Close();
            await Task.Delay(1000);
            handler.Open(new Pos(300, 300));
        });
    });
}

file static class Samples
{
    public static DirectCanvas Gradient(int size = 64)
    {
        var canvas = DirectCanvas.CreateBlank(size, size);
        var step = 255f / (size - 1);

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                canvas.SetPixel(new Pos(x, y), new Rgba((byte)(x * step), (byte)(y * step), (byte)(255 - x * step)));
            }
        }

        return canvas;
    }

    public static DirectCanvas Checker(int size, Rgba first, Rgba second)
    {
        var canvas = DirectCanvas.CreateBlank(size, size, first);

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                if ((x + y) % 2 == 1) canvas.SetPixel(new Pos(x, y), second);
            }
        }

        return canvas;
    }

    public static DirectImage Icon(Rgba color) => DirectCanvas.CreateBlank(64, 64, color).RoundCorners(32f).ToImage();
}

file static class Fonts
{
    public static Font Pick(params string[] families)
    {
        foreach (var family in families)
        {
            if (SystemFont.TryCreate(family, out var font)) return font;
        }

        return SystemFont.Default;
    }

    public static UserFont? TryLoadUserFont()
    {
        var directory = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

        foreach (var file in new[] { "segoeui.ttf", "arial.ttf", "consola.ttf" })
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

        AddMenuItems(items);
        items.Add<SeparatorItem>();
        AddCheckAndRadioItems(items);
        items.Add<SeparatorItem>();
        AddIconItems(items);
        items.Add<SeparatorItem>();
        AddSeparators(items);
        items.Add<SeparatorItem>();
        AddTypography(items);
    }

    private static void AddMenuItems(MenuItemCollection items)
    {
        items.AddHeader("MenuItem");

        items.Add<MenuItem>(x =>
        {
            x.Text = "Plain item, closes the menu";
            x.AccessKey = 'P';
            x.Interacted = Menus.Log("Plain item");
        });

        var disabled = items.Add<MenuItem>(x =>
        {
            x.Text = "Disabled item";
            x.IsDisabled = true;
        });
        items.AddAction("Toggle IsDisabled of the item above", () => disabled.IsDisabled = !disabled.IsDisabled);

        items.Add<MenuItem>(x =>
        {
            x.Text = "Custom brushes";
            x.Background = new SolidColorBrush(new Rgba(40, 40, 60));
            x.Foreground = SolidColorBrush.White;
            x.BackgroundHover = LinearGradientBrush.Horizontal(new Rgba(0, 120, 212), new Rgba(0, 200, 150));
            x.ForegroundHover = SolidColorBrush.Black;
        });

        items.Add<MenuItem>(x =>
        {
            x.Text = "Disabled with custom brushes";
            x.IsDisabled = true;
            x.BackgroundDisabled = new SolidColorBrush(new Rgba(90, 30, 30));
            x.ForegroundDisabled = new SolidColorBrush(new Rgba(255, 160, 160));
        });

        items.Add<MenuItem>(x =>
        {
            x.Text = "Nested submenus";
            x.Submenu.Items.Add<MenuItem>(level2 =>
            {
                level2.Text = "Level 2";
                level2.Submenu.Items.Add<MenuItem>(level3 =>
                {
                    level3.Text = "Level 3";
                    level3.Submenu.Items.Add<CheckItem>(level4 => level4.Text = "Level 4");
                });
            });
            x.Submenu.Items.Add<MenuItem>(sibling => sibling.Text = "Sibling of level 2");
        });

        items.Add<MenuItem>(x =>
        {
            x.Text = "Custom submenu type";
            var styled = x.SetSubmenu<StyledMenu>(menu => menu.ShowAccent = true);
            styled.Items.Add<MenuItem>(child => child.Text = "Inside a StyledMenu");
        });

        items.Add<MenuItem>(x => x.Text = "Empty submenu, so no arrow");
    }

    private static void AddCheckAndRadioItems(MenuItemCollection items)
    {
        items.AddHeader("CheckItem and RadioItem");

        items.Add<CheckItem>(x => x.Text = "Unchecked, activation closes the menu");
        items.Add<CheckItem>(x =>
        {
            x.Text = "Checked, stays open";
            x.IsChecked = true;
            x.Interacted = Menus.KeepOpen;
        });

        var group = new RadioItemGroup();
        var detached = new List<RadioItem>();
        group.SelectionChanged += item => Console.WriteLine($"Radio selection: {item?.Text ?? "none"}");

        for (var i = 1; i <= 3; i++)
        {
            var number = i;

            items.Add<RadioItem>(x =>
            {
                x.Text = $"Radio {number}";
                x.Group = group;
                x.IsChecked = number == 2;
                x.Interacted = Menus.KeepOpen;
            });
        }

        items.Add<MenuItem>(x =>
        {
            x.Text = "Same group, from a submenu";

            for (var i = 4; i <= 5; i++)
            {
                var number = i;

                x.Submenu.Items.Add<RadioItem>(radio =>
                {
                    radio.Text = $"Radio {number}";
                    radio.Group = group;
                    radio.Interacted = Menus.KeepOpen;
                });
            }
        });

        items.AddAction("RadioItemGroup.ClearSelection", group.ClearSelection);
        items.AddAction("RadioItemGroup.Remove the selected item", () =>
        {
            if (group.SelectedItem is not { } selected) return;

            group.Remove(selected);
            detached.Add(selected);
        });
        items.AddAction("RadioItemGroup.Add the removed items again", () =>
        {
            foreach (var radio in detached)
            {
                group.Add(radio);
            }

            detached.Clear();
        });
        items.AddAction("Log the group", () => Console.WriteLine($"Group: {group.Items.Count} items, selected: {group.SelectedItem?.Text ?? "none"}"));
    }

    private static void AddIconItems(MenuItemCollection items)
    {
        items.AddHeader("IconItem");

        items.Add<IconItem>(x =>
        {
            x.Text = "Default icon size";
            x.Icon = Samples.Icon(Rgba.Red);
        });
        items.Add<IconItem>(x =>
        {
            x.Text = "IconSize 32";
            x.Icon = Samples.Icon(Rgba.Green);
            x.IconSize = 32;
        });
        items.Add<IconItem>(x =>
        {
            x.Text = "Half opacity, nearest neighbour";
            x.Icon = Samples.Icon(Rgba.Blue);
            x.IconOptions = ImageOptions.Default with { Opacity = 0.5f, InterpolationMode = InterpolationMode.NearestNeighbor };
        });
        items.Add<IconItem>(x =>
        {
            x.Text = "Tinted with a gradient";
            x.Icon = Samples.Icon(Rgba.White);
            x.IconOptions = ImageOptions.Default with { Tint = LinearGradientBrush.Vertical(Rgba.Red, Rgba.Blue) };
        });
        items.Add<IconItem>(x =>
        {
            x.Text = "Only the top left quarter";
            x.Icon = Samples.Gradient().ToImage();
            x.IconOptions = ImageOptions.Default with { SourceBounds = new Rect(0, 0, 32, 32) };
        });
        items.Add<IconItem>(x =>
        {
            x.Text = "Disabled with icon";
            x.Icon = Samples.Icon(Rgba.Red);
            x.IsDisabled = true;
        });
        items.Add<IconItem>(x => x.Text = "No icon, the space is reserved");
    }

    private static void AddSeparators(MenuItemCollection items)
    {
        items.AddHeader("SeparatorItem");

        items.Add<SeparatorItem>();
        items.Add<SeparatorItem>(x =>
        {
            x.Thickness = 4;
            x.IsRounded = true;
            x.Foreground = SolidColorBrush.Red;
            x.HorizontalPadding = 12;
            x.VerticalPadding = 6;
        });
        items.Add<SeparatorItem>(x =>
        {
            x.Thickness = 2;
            x.IsRounded = false;
            x.Background = new SolidColorBrush(new Rgba(128, 128, 128, 60));
            x.Foreground = LinearGradientBrush.Horizontal(Rgba.Red, Rgba.Blue);
        });
    }

    private static void AddTypography(MenuItemCollection items)
    {
        items.Add<MenuItem>(root =>
        {
            root.Text = "Typography";
            var typography = root.Submenu.Items;

            var weights = AddGroup(typography, "FontWeight");
            foreach (var (name, weight) in new[]
            {
                ("Thin", FontWeight.Thin), ("Light", FontWeight.Light), ("Normal", FontWeight.Normal), ("Medium", FontWeight.Medium),
                ("SemiBold", FontWeight.SemiBold), ("Bold", FontWeight.Bold), ("Black", FontWeight.Black)
            })
            {
                AddSample(weights, name, info => info with { Weight = weight });
            }

            var styles = AddGroup(typography, "FontStyle");
            foreach (var style in Enum.GetValues<FontStyle>())
            {
                AddSample(styles, style.ToString(), info => info with { Style = style });
            }

            var stretches = AddGroup(typography, "FontStretch");
            foreach (var stretch in Enum.GetValues<FontStretch>().Where(value => value != FontStretch.Undefined))
            {
                AddSample(stretches, stretch.ToString(), info => info with { Stretch = stretch });
            }

            var alignments = AddGroup(typography, "TextAlign");
            alignments.AddHeader("A wide header that gives the other items room");
            foreach (var align in Enum.GetValues<TextAlign>())
            {
                AddSample(alignments, align.ToString(), info => info with { Align = align });
            }

            var sizes = AddGroup(typography, "Size");
            foreach (var size in new[] { 8f, 12f, 24f, 48f })
            {
                AddSample(sizes, $"Size {size}", info => info with { Size = size });
            }

            var fonts = AddGroup(typography, "Font");
            AddSample(fonts, $"SystemFont.Default ({SystemFont.Default.Family})", info => info);
            AddSample(fonts, "Consolas, or the default", info => info with { Font = Fonts.Pick("Consolas") });
            AddSample(fonts, "Georgia, or the default", info => info with { Font = Fonts.Pick("Georgia") });

            if (Fonts.TryLoadUserFont() is { } userFont) AddSample(fonts, $"UserFont ({userFont.Family}) from {Path.GetFileName(userFont.Paths[0])}", info => info with { Font = userFont });

            fonts.AddAction("Create a missing SystemFont", () =>
            {
                try
                {
                    _ = new SystemFont("Definitely Not An Installed Font");
                }
                catch (FontNotFoundException ex)
                {
                    Console.WriteLine($"FontNotFoundException for '{ex.Family}': {ex.Message}");
                }
            });

            var languages = AddGroup(typography, "Language and emoji");
            AddSample(languages, "Élite (fr-FR)", info => info with { Language = new LanguageTag("fr-FR") });
            AddSample(languages, "Straße (de-DE)", info => info with { Language = new LanguageTag("de-DE") });
            AddSample(languages, "🪼🔥 Emoji", info => info);

            AddSample(typography, "Everything at once", info => info with
            {
                Font = Fonts.Pick("Bahnschrift"),
                Size = 28f,
                Weight = FontWeight.Bold,
                Style = FontStyle.Italic,
                Stretch = FontStretch.Expanded,
                Align = TextAlign.Center
            });
        });
    }

    private static MenuItemCollection AddGroup(MenuItemCollection parent, string name) => parent.Add<MenuItem>(x => x.Text = name).Submenu.Items;

    private static void AddSample(MenuItemCollection target, string text, Func<TextInfo, TextInfo> style) => target.Add<MenuItem>(x =>
    {
        x.Text = text;
        x.TextInfo = style(x.TextInfo);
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

        void Refresh() => status.Text = $"{items.Count} items, {items.OfType<DynamicItem>().Count()} dynamic, opened {opened} time(s)";

        void Build()
        {
            status = items.Add<MenuItem>(x => x.IsDisabled = true);
            items.Add<SeparatorItem>();

            items.AddAction("Add", () =>
            {
                var number = ++counter;
                items.Add<DynamicItem>(x => ConfigureDynamic(x, number));
                Refresh();
            });
            items.AddAction("Insert before the first dynamic item", () =>
            {
                var number = ++counter;
                var first = items.OfType<DynamicItem>().FirstOrDefault();
                items.Insert<DynamicItem>(first is null ? items.Count : items.IndexOf(first), x => ConfigureDynamic(x, number));
                Refresh();
            });
            items.AddAction("Move the first dynamic item to the end", () =>
            {
                var dynamics = items.OfType<DynamicItem>().ToArray();
                if (dynamics.Length > 1) items.Move(items.IndexOf(dynamics[0]), items.IndexOf(dynamics[^1]));
            });
            items.AddAction("RemoveAt the first dynamic item", () =>
            {
                var first = items.OfType<DynamicItem>().FirstOrDefault();
                if (first is not null) items.RemoveAt(items.IndexOf(first));

                Refresh();
            });
            items.AddAction("RemoveAll even numbered dynamic items", () =>
            {
                Console.WriteLine("Removed: " + items.RemoveAll(item => item is DynamicItem candidate && candidate.Number % 2 == 0));
                Refresh();
            });
            items.AddAction("RemoveAll dynamic items", () =>
            {
                items.RemoveAll(item => item is DynamicItem);
                Refresh();
            });
            items.AddAction("Clear everything, rebuilt when the menu opens again", items.Clear);
            items.AddAction("Log the items", () =>
            {
                for (var i = 0; i < items.Count; i++)
                {
                    Console.WriteLine($"[{i}] {items[i].GetType().Name}, IndexOf: {items.IndexOf(items[i])}");
                }

                var firstDynamic = items.OfType<DynamicItem>().FirstOrDefault();
                if (firstDynamic is not null) Console.WriteLine("First dynamic item via GetAs: " + items.GetAs<DynamicItem>(items.IndexOf(firstDynamic)).Text);
            });

            items.Add<SeparatorItem>();

            lazy = items.Add<MenuItem>(x =>
            {
                x.Text = "Lazy submenu, rebuilt on every opening";
                x.SetSubmenu<StyledMenu>(submenu =>
                {
                    submenu.Opening += () => Console.WriteLine("Lazy submenu: Opening");
                    submenu.Closed += () => Console.WriteLine("Lazy submenu: Closed");
                });
            });

            items.Add<SeparatorItem>();
            Refresh();
        }

        void ConfigureDynamic(DynamicItem item, int number)
        {
            item.Number = number;
            item.Text = $"Dynamic #{number}, click to remove";
            item.Interacted = Menus.OnActivated(() =>
            {
                items.Remove(item);
                Refresh();
            });
        }

        Build();

        menu.Opening += () =>
        {
            opened++;

            if (items.IsEmpty) Build();

            lazy.Submenu.Items.Clear();

            var now = DateTime.Now;
            for (var i = 1; i <= 3; i++)
            {
                var number = i;
                lazy.Submenu.Items.Add<MenuItem>(x => x.Text = $"Built at {now:T} #{number}");
            }

            Refresh();
        };
        menu.Closed += () => Console.WriteLine("Root: Closed");
    }
}

file static class StylingScenario
{
    private static readonly IDirectBrush Rainbow = LinearGradientBrush.FromAngle(
        [
            new GradientStop(Rgba.Red, 0f),
            new GradientStop(Rgba.Green, 0.5f),
            new GradientStop(Rgba.Blue, 1f)
        ], 45f);

    private static readonly GradientStop[] Dusk =
    [
        new GradientStop(new Rgba(30, 30, 60), 0f),
        new GradientStop(new Rgba(90, 40, 120), 1f)
    ];

    public static void Configure(DirectPopupMenuHandler handler)
    {
        var menu = handler.UseMenu<StyledMenu>(m => m.Padding = 2);
        var items = menu.Items;

        items.AddHeader("PopupMenu properties");
        items.AddEnumCycle<PopupCornerStyle>("CornerStyle", value => menu.CornerStyle = value);
        items.AddCycle<int?>("Padding", [("2 (set)", 2), ("inherit (null)", null), ("0", 0), ("12", 12)], value => menu.Padding = value);
        items.AddCycle<float?>("BorderThickness", [("inherit (null)", null), ("0, none", 0f), ("1", 1f), ("4", 4f)], value => menu.BorderThickness = value);
        items.AddCycle<IDirectBrush?>("BorderBrush", [("inherit (null)", null), ("Red", SolidColorBrush.Red), ("Rainbow", Rainbow)], value => menu.BorderBrush = value);
        items.AddCycle<IDirectBrush?>("Background", BackgroundOptions(), value => menu.Background = value);
        items.AddCycle<PopupShadow?>("Shadow",
        [
            ("inherit (null)", null),
            ("None", PopupShadow.None),
            ("Red glow", new PopupShadow(Rgba.Red with { A = 160 }, 24f, new PosF(0f, 0f))),
            ("Offset", new PopupShadow(new Rgba(0, 0, 0, 150), 8f, new PosF(8f, 8f)))
        ], value => menu.Shadow = value);
        items.AddCycle<bool>("Custom DrawBackground and DrawBorder", [("off", false), ("on", true)], value => menu.ShowAccent = value);

        items.Add<SeparatorItem>();
        items.AddHeader("DirectDefaultStyles");
        items.AddAction("UseLight", () =>
        {
            DirectDefaultStyles.UseLight();
            menu.ForceUpdate();
        });
        items.AddAction("UseDark", () =>
        {
            DirectDefaultStyles.UseDark();
            menu.ForceUpdate();
        });
        items.AddCycle<IDirectBrush>("ItemBackgroundHover", HoverOptions(), value =>
        {
            DirectDefaultStyles.ItemBackgroundHover = value;
            menu.ForceUpdate();
        });
        items.AddCycle<IDirectBrush>("PopupWindowBorder", [("Light gray", new SolidColorBrush(new Rgba(200, 200, 200))), ("Rainbow", Rainbow), ("Transparent", SolidColorBrush.Transparent)], value =>
        {
            DirectDefaultStyles.PopupWindowBorder = value;
            menu.ForceUpdate();
        });

        items.Add<SeparatorItem>();
        items.AddHeader("Inheritance");
        items.Add<MenuItem>(x =>
        {
            x.Text = "Submenu inherits the style";
            x.Submenu.Items.Add<MenuItem>(child => child.Text = "Same background, border and shadow");
        });
        items.Add<MenuItem>(x =>
        {
            x.Text = "Submenu with its own style";
            x.Submenu.CornerStyle = PopupCornerStyle.Square;
            x.Submenu.Padding = 8;
            x.Submenu.Background = new LinearGradientBrush(Dusk);
            x.Submenu.BorderBrush = SolidColorBrush.Green;
            x.Submenu.BorderThickness = 3f;
            x.Submenu.Shadow = PopupShadow.None;
            x.Submenu.Items.Add<MenuItem>(child =>
            {
                child.Text = "Light text on a dark background";
                child.Foreground = SolidColorBrush.White;
            });
        });
    }

    private static (string Label, IDirectBrush? Value)[] BackgroundOptions() =>
    [
        ("inherit (null)", null),
        ("Solid", new SolidColorBrush(new Rgba(20, 60, 40))),
        ("Linear", new LinearGradientBrush(Dusk, new PosF(0f, 0f), new PosF(1f, 1f))),
        ("Linear, Wrap", new LinearGradientBrush(Dusk, new PosF(0f, 0f), new PosF(0.15f, 0.15f), GradientExtendMode.Wrap)),
        ("Radial", new RadialGradientBrush(Dusk)),
        ("Radial, Mirror", new RadialGradientBrush(Dusk, new PosF(0.5f, 0.5f), new PosF(0.2f, 0.2f), extendMode: GradientExtendMode.Mirror)),
        ("Radial, Wrap, offset origin", new RadialGradientBrush(Dusk, new PosF(0.5f, 0.5f), new PosF(0.3f, 0.3f), new PosF(0.2f, -0.2f), GradientExtendMode.Wrap))
    ];

    private static (string Label, IDirectBrush Value)[] HoverOptions() =>
    [
        ("Rainbow", Rainbow),
        ("Solid orange", new SolidColorBrush(new Rgba(255, 140, 0))),
        ("Random color", new SolidColorBrush(Rgba.Random()))
    ];
}

file enum AnimationKind
{
    Inherit,
    None,
    System,
    Fade,
    SlideReveal,
    SlideDistance,
    Zoom,
    Wipe
}

file static class AnimationScenario
{
    public static void Configure(DirectPopupMenuHandler handler)
    {
        var menu = handler.Menu;
        var items = menu.Items;
        var originalShow = DirectDefaultStyles.ShowAnimation;
        var originalHide = DirectDefaultStyles.HideAnimation;

        var show = AnimationKind.Inherit;
        var hide = AnimationKind.Inherit;
        var easing = Easing.EaseOut;
        var duration = TimeSpan.FromMilliseconds(200);
        var useDefaults = false;

        IAnimation? Create(AnimationKind kind) => kind switch
        {
            AnimationKind.None => NoAnimation.Instance,
            AnimationKind.System => SystemMenuAnimation.Instance,
            AnimationKind.Fade => new Fade { Duration = duration, Easing = easing },
            AnimationKind.SlideReveal => new Slide { Duration = duration, Easing = easing, Reveal = true },
            AnimationKind.SlideDistance => new Slide { Duration = duration, Easing = easing, Distance = 40f },
            AnimationKind.Zoom => new ZoomAnimation { Duration = duration, Easing = easing },
            AnimationKind.Wipe => new WipeAnimation { Duration = duration, Easing = easing },
            _ => null
        };

        void Apply()
        {
            var showAnimation = Create(show);
            var hideAnimation = Create(hide);

            if (useDefaults)
            {
                menu.ShowAnimation = null;
                menu.HideAnimation = null;
                DirectDefaultStyles.ShowAnimation = showAnimation ?? originalShow;
                DirectDefaultStyles.HideAnimation = hideAnimation ?? originalHide;
                return;
            }

            DirectDefaultStyles.ShowAnimation = originalShow;
            DirectDefaultStyles.HideAnimation = originalHide;
            menu.ShowAnimation = showAnimation;
            menu.HideAnimation = hideAnimation;
        }

        items.AddHeader("Applies to the next opening");
        items.AddEnumCycle<AnimationKind>("ShowAnimation", value =>
        {
            show = value;
            Apply();
        });
        items.AddEnumCycle<AnimationKind>("HideAnimation", value =>
        {
            hide = value;
            Apply();
        });
        items.AddCycle<Easing>("Easing",
        [
            ("Linear", Easing.Linear),
            ("EaseIn", Easing.EaseIn),
            ("EaseOut", Easing.EaseOut),
            ("EaseInOut", Easing.EaseInOut),
            ("CubicBezier with overshoot", Easing.CubicBezier(0.68f, -0.55f, 0.27f, 1.55f)),
            ("Custom bounce", Easing.Custom(Bounce))
        ], value =>
        {
            easing = value;
            Apply();
        }, 2);
        items.AddCycle<TimeSpan>("Duration",
        [
            ("80 ms", TimeSpan.FromMilliseconds(80)),
            ("200 ms", TimeSpan.FromMilliseconds(200)),
            ("500 ms", TimeSpan.FromMilliseconds(500)),
            ("1200 ms", TimeSpan.FromMilliseconds(1200))
        ], value =>
        {
            duration = value;
            Apply();
        }, 1);
        items.AddCycle<bool>("Set through", [("PopupMenu properties", false), ("DirectDefaultStyles", true)], value =>
        {
            useDefaults = value;
            Apply();
        });

        items.Add<SeparatorItem>();
        items.AddHeader("Submenus and reopening");
        items.Add<MenuItem>(x =>
        {
            x.Text = "Submenu uses the animation of the menu";
            x.Submenu.Items.Add<MenuItem>(child =>
            {
                child.Text = "Level 2";
                child.Submenu.Items.Add<MenuItem>(grandChild => grandChild.Text = "Level 3");
            });
        });
        items.Add<MenuItem>(x =>
        {
            x.Text = "Submenu with its own Slide";
            x.Submenu.ShowAnimation = new Slide { Duration = TimeSpan.FromMilliseconds(300), Easing = Easing.EaseOut, Reveal = true };
            x.Submenu.HideAnimation = NoAnimation.Instance;
            x.Submenu.Items.Add<MenuItem>(child => child.Text = "Slides in, hides without animation");
        });
        items.AddReopen(handler);
    }

    private static float Bounce(float t)
    {
        const float n = 7.5625f;
        const float d = 2.75f;

        if (t < 1f / d) return n * t * t;
        if (t < 2f / d) return n * (t -= 1.5f / d) * t + 0.75f;
        if (t < 2.5f / d) return n * (t -= 2.25f / d) * t + 0.9375f;

        return n * (t -= 2.625f / d) * t + 0.984375f;
    }
}

file static class ImagingScenario
{
    public static void Configure(DirectPopupMenuHandler handler)
    {
        var items = handler.Menu.Items;
        var sample = Samples.Gradient();

        items.Add<MenuItem>(x =>
        {
            x.Text = "DirectCanvas operations";
            AddOperations(x.Submenu.Items, sample);
        });
        items.Add<MenuItem>(x =>
        {
            x.Text = "Files";
            AddFileItems(x.Submenu.Items, sample);
        });

        items.Add<SeparatorItem>();
        items.Add<DrawingGalleryItem>();
        items.Add<SeparatorItem>();
        items.Add<TextItem>();
        items.Add<RectTextItem>();
        items.Add<MetricsItem>();
    }

    private static void AddOperations(MenuItemCollection items, DirectCanvas sample)
    {
        void Operation(string name, Func<DirectCanvas, DirectCanvas> edit) => items.Add<IconItem>(x =>
        {
            x.Text = name;
            x.IconSize = 40;
            x.Icon = edit(sample.Clone()).ToImage();
        });

        items.Add<MenuItem>(x =>
        {
            x.Text = $"GetAverageColor: {sample.GetAverageColor()}";
            x.IsDisabled = true;
        });

        Operation("Original", c => c);
        Operation("Fill a region", c => c.Fill(Rgba.Red, new Rect(8, 8, 24, 24)));
        Operation("Clear a region", c => c.Clear(new Rect(8, 8, 24, 24)));
        Operation("SetPixel diagonal", c =>
        {
            for (var i = 0; i < 64; i++)
            {
                c.SetPixel(new Pos(i, i), Rgba.White);
            }

            return c;
        });
        Operation("Map, swap red and blue", c => c.Map(color => new Rgba(color.B, color.G, color.R, color.A)));
        Operation("ReplaceColor with tolerance", c => c.ReplaceColor(new Rgba(128, 128, 128), Rgba.White, new Rgba(100, 100, 100, 255)));
        Operation("Recolor", c => c.Recolor(Rgba.Blue));
        Operation("Tint", c => c.Tint(new Rgba(255, 0, 0, 100)));
        Operation("Grayscale", c => c.Grayscale());
        Operation("Grayscale of the left half", c => c.Grayscale(new Rect(0, 0, 32, 64)));
        Operation("Invert", c => c.Invert());
        Operation("Opacity 0.4", c => c.Opacity(0.4f));
        Operation("Brightness 1.6", c => c.Brightness(1.6f));
        Operation("Brightness 0.4", c => c.Brightness(0.4f));
        Operation("Contrast 1.8", c => c.Contrast(1.8f));
        Operation("Contrast 0.4", c => c.Contrast(0.4f));
        Operation("Saturation 0", c => c.Saturation(0f));
        Operation("Saturation 2", c => c.Saturation(2f));
        Operation("Blur 3", c => c.Blur(3));
        Operation("Sharpen 2, 2", c => c.Sharpen(2, 2f));
        Operation("FlipHorizontal", c => c.FlipHorizontal());
        Operation("FlipVertical", c => c.FlipVertical());
        Operation("Rotate90", c => c.Rotate90());
        Operation("Rotate180", c => c.Rotate180());
        Operation("Rotate270", c => c.Rotate270());
        Operation("Crop", c => c.Crop(new Rect(16, 16, 32, 32)));
        Operation("Pad on every side", c => c.Pad(8, Rgba.White));
        Operation("Pad per side", c => c.Pad(16, 0, 0, 16, new Rgba(255, 200, 0)));
        Operation("RoundCorners 12", c => c.RoundCorners(12f));
        Operation("RoundCorners per corner", c => c.RoundCorners(0f, 24f, 0f, 24f));
        Operation("Draw an image with opacity", c => c.Draw(Samples.Icon(Rgba.Red), new Pos(16, 16), 0.8f));
        Operation("Draw a part of a canvas", c => c.Draw(sample.Clone().Invert(), new Pos(0, 0), 1f, new Rect(0, 0, 32, 64)));
        Operation("QuickEdit of an image", _ => sample.ToImage().QuickEdit(c => c.Invert().RoundCorners(16f)).ToCanvas());
    }

    private static void AddFileItems(MenuItemCollection items, DirectCanvas sample)
    {
        var loaded = items.Add<IconItem>(x =>
        {
            x.Text = "Loaded from a file";
            x.IconSize = 48;
        });

        items.AddAction("Save a PNG and load it", () => RoundTrip(sample, loaded, ".png"));
        items.AddAction("Save a half transparent JPG on white and load it", () => RoundTrip(sample.Clone().Opacity(0.5f), loaded, ".jpg"));
        items.AddAction("Save a BMP and load it", () => RoundTrip(sample, loaded, ".bmp"));
        items.AddAction("TryFromFile with a missing path", () => Console.WriteLine("TryFromFile: " + DirectImage.TryFromFile(Path.Combine(Path.GetTempPath(), "missing.png"), out _)));
    }

    private static void RoundTrip(DirectCanvas canvas, IconItem target, string extension)
    {
        var path = Path.Combine(Path.GetTempPath(), $"dottray_direct_{Guid.NewGuid():N}{extension}");

        try
        {
            canvas.SaveToFile(path, Rgba.White);

            var image = DirectImage.FromFile(path);
            target.Icon = image;
            target.Text = $"Loaded from {extension}, {image.Dimensions.Width}x{image.Dimensions.Height}";
        }
        finally
        {
            File.Delete(path);
        }
    }
}

file static class InteractionScenario
{
    public static void Configure(DirectPopupMenuHandler handler)
    {
        var menu = handler.UseMenu<StyledMenu>(m =>
        {
            m.Padding = 2;
            m.CornerStyle = PopupCornerStyle.Round;
        });
        var items = menu.Items;
        var logMoves = false;
        var keepOpen = true;

        menu.Opening += () => Console.WriteLine($"Root: Opening, IsOpen: {handler.IsOpen}");
        menu.Closed += () => Console.WriteLine($"Root: Closed, IsOpen: {handler.IsOpen}");

        items.AddHeader("Interaction log, see the console");
        items.Add<MenuItem>(x =>
        {
            x.Text = "Log every interaction";
            x.Interacted = interaction =>
            {
                if (interaction is MouseMoved && !logMoves) return;

                Console.WriteLine(interaction);

                if (keepOpen && Menus.IsActivation(interaction)) interaction.Handled = true;
            };
        });
        items.AddCycle<bool>("Log MouseMoved", [("off", false), ("on", true)], value => logMoves = value);
        items.AddCycle<bool>("Activation keeps the menu open", [("on", true), ("off", false)], value => keepOpen = value);

        items.Add<SeparatorItem>();
        items.AddHeader("Access keys, press them while open");
        items.Add<MenuItem>(x =>
        {
            x.Text = "Every key (E)";
            x.AccessKey = 'e';
            x.Interacted = Menus.Log("Every key");
        });
        items.Add<MenuItem>(x =>
        {
            x.Text = "Edit (E)";
            x.AccessKey = 'E';
            x.Interacted = Menus.Log("Edit");
        });
        items.Add<MenuItem>(x =>
        {
            x.Text = "Disabled, never focused (D)";
            x.AccessKey = 'd';
            x.IsDisabled = true;
        });
        items.Add<MenuItem>(x =>
        {
            x.Text = "The key is not in the text, use Z";
            x.AccessKey = 'z';
            x.Interacted = Menus.Log("Hidden key");
        });

        items.Add<SeparatorItem>();
        items.AddHeader("Custom items");
        items.Add<ToggleItem>(x =>
        {
            x.Text = "Toggles on a right click as well";
            x.Interacted = Menus.KeepOpen;
        });
        items.Add<BadgeItem>(x =>
        {
            x.Text = "Badge, click to count";
            x.Count = 3;
            x.Interacted = Menus.OnActivated(() => x.Count++);
        });
        items.Add<SliderItem>();
        items.Add<MenuItem>(x =>
        {
            x.Text = "Buttons and wheel, stays open";
            x.Interacted = interaction =>
            {
                switch (interaction)
                {
                    case MouseDown down:
                        Console.WriteLine($"{down.Button} down at {down.Position}, screen {down.ScreenPosition}, modifiers {down.Modifiers}");
                        break;
                    case MouseUp up:
                        Console.WriteLine($"{up.Button} up");
                        up.Handled = true;
                        break;
                    case MouseWheel wheel:
                        Console.WriteLine($"Wheel {wheel.Delta}, horizontal: {wheel.IsHorizontal}");
                        break;
                    case KeyDown { Key: Key.Escape }:
                        Console.WriteLine("Escape is handled by the menu itself");
                        break;
                    case KeyboardActivated:
                        interaction.Handled = true;
                        break;
                }
            };
        });

        items.Add<SeparatorItem>();
        items.AddHeader("DirectPopupMenuHandler");
        items.AddAction("Close after 2 seconds", () =>
        {
            _ = Task.Run(async () =>
            {
                await Task.Delay(2000);
                handler.Close();
            });
        });
        items.AddReopen(handler);
        items.AddAction("Log IsOpen", () => Console.WriteLine("IsOpen: " + handler.IsOpen));
        items.AddAction("UseMenu, replace this menu from the next opening", () => handler.UseMenu<StyledMenu>(replacement =>
        {
            replacement.ShowAccent = true;
            replacement.Items.AddHeader("Replaced root menu");
            replacement.Items.AddAction("Restore the original menu", () => Configure(handler));
        }));
    }
}

file sealed class DynamicItem : MenuItem
{
    public int Number { get; set; }
}

file sealed class StyledMenu : PopupMenu
{
    public bool ShowAccent
    {
        get;
        set
        {
            if (field == value) return;

            field = value;
            Update();
        }
    }

    protected override void DrawBackground(DrawingContext context, Rect bounds)
    {
        base.DrawBackground(context, bounds);

        if (ShowAccent) context.FillRect(new RectF(bounds.X, bounds.Y, 4, bounds.Height), new SolidColorBrush(new Rgba(0, 120, 212)));
    }

    protected override void DrawBorder(DrawingContext context, Rect bounds)
    {
        base.DrawBorder(context, bounds);

        if (ShowAccent) context.DrawRoundedRect(new RectF(bounds.X + 1, bounds.Y + 1, bounds.Width - 2, bounds.Height - 2), 4f, new SolidColorBrush(new Rgba(0, 120, 212, 160)), 2f);
    }
}

file sealed class ZoomAnimation : IAnimation
{
    public required TimeSpan Duration { get; init; }

    public required Easing Easing { get; init; }

    public void Apply(PopupAnimationContext context)
    {
        var opening = context.Phase is PopupAnimationPhase.Open;
        var start = opening ? 0.85f : 1f;
        var end = opening ? 1f : 0.85f;

        context.ScaleOrigin = context.AnchorPoint;
        context.ScaleX.Animate(start, end, Duration, Easing);
        context.ScaleY.Animate(start, end, Duration, Easing);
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
        context.OffsetX.Set(0f);
        context.OffsetY.Clear();
    }
}

file sealed class ToggleItem : CheckItem
{
    protected override bool ShouldToggle(ItemInteraction interaction) => base.ShouldToggle(interaction) || interaction is MouseUp { Button: MouseButtons.Right };

    protected override void DrawCheckedIndicator(DrawingContext context, RectF box) => context.FillEllipse(box, CurrentForeground);

    protected override void DrawUncheckedIndicator(DrawingContext context, RectF box) => context.DrawEllipse(box, CurrentForeground, 1.5f);
}

file sealed class BadgeItem : MenuItem
{
    private const int BadgeWidth = 28;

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

        return new Dim(content.Width + BadgeWidth, content.Height);
    }

    protected override void DrawContent(DrawingContext context, Rect bounds)
    {
        base.DrawContent(context, new Rect(bounds.X, bounds.Y, bounds.Width - BadgeWidth, bounds.Height));

        var metrics = context.GetFontMetrics(TextInfo);
        var badge = new RectF(bounds.Right - BadgeWidth + 4, bounds.Y + (bounds.Height - metrics.LineHeight) / 2f, BadgeWidth - 4, metrics.LineHeight);

        context.FillRoundedRect(badge, badge.Height / 2f, SolidColorBrush.Red);
        context.WriteRect(badge, Count.ToString(), TextInfo with { Align = TextAlign.Center, Size = TextInfo.Size * 0.8f }, SolidColorBrush.White);
    }
}

file sealed class SliderItem : MenuItemBase, IInteractive
{
    private const int Width = 200;
    private const int Height = 30;
    private const int Margin = 12;

    private bool focused;

    public int Value
    {
        get;
        private set
        {
            value = Math.Clamp(value, 0, 100);
            if (field == value) return;

            field = value;
            Console.WriteLine("Slider: " + value);
            Update();
        }
    } = 50;

    void IInteractive.OnInteraction(ItemInteraction interaction)
    {
        switch (interaction)
        {
            case FocusGained: focused = true; Update(); break;
            case FocusLost: focused = false; Update(); break;

            case MouseWheel wheel: Value += wheel.Delta > 0 ? 5 : -5; break;

            case KeyDown { Key: Key.Left }: Value -= 5; interaction.Handled = true; break;
            case KeyDown { Key: Key.Right }: Value += 5; interaction.Handled = true; break;

            case MouseDown { Button: MouseButtons.Left } down: SetFromPosition(down.Position.X); break;
            case MouseMoved moved when moved.Buttons.HasFlag(MouseButtons.Left): SetFromPosition(moved.Position.X); break;
            case MouseUp { Button: MouseButtons.Left }: interaction.Handled = true; break;
            case KeyboardActivated: interaction.Handled = true; break;
        }
    }

    protected override Dim Measure(MeasuringContext context) => new Dim(Width, Height);

    protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;

        if (focused) context.FillRect(new RectF(bounds.X, bounds.Y, bounds.Width, bounds.Height), DirectDefaultStyles.ItemBackgroundHover);

        var track = new RectF(bounds.X + Margin, bounds.Y + (bounds.Height - 4) / 2f, bounds.Width - Margin * 2, 4);
        context.FillRoundedRect(track, 2f, DirectDefaultStyles.ItemBackgroundDisabled);
        context.FillRoundedRect(new RectF(track.X, track.Y, track.Width * Value / 100f, track.Height), 2f, DirectDefaultStyles.ItemForeground);
    }

    private void SetFromPosition(int x) => Value = (int)MathF.Round((x - Margin) * 100f / (Width - Margin * 2));
}

file sealed class DrawingGalleryItem : MenuItemBase
{
    private const int Cell = 44;
    private const int Gap = 6;
    private const int Columns = 8;
    private const int Rows = 5;

    private static readonly SolidColorBrush Panel = new SolidColorBrush(new Rgba(40, 40, 48));
    private static readonly SolidColorBrush Glass = new SolidColorBrush(new Rgba(0, 120, 212, 140));
    private static readonly LinearGradientBrush Sunset = LinearGradientBrush.Vertical(new Rgba(255, 200, 60), new Rgba(220, 40, 90));

    private static readonly GradientStop[] Stops =
    [
        new GradientStop(Rgba.Red, 0f),
        new GradientStop(Rgba.Green, 0.5f),
        new GradientStop(Rgba.Blue, 1f)
    ];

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

    private readonly DirectImage _photo = Samples.Gradient().ToImage();
    private readonly DirectImage _pixels = Samples.Checker(4, Rgba.White, new Rgba(30, 30, 30)).ToImage();

    protected override Dim Measure(MeasuringContext context) => new Dim(Columns * (Cell + Gap) + Gap, Rows * (Cell + Gap) + Gap);

    protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;

        RectF CellAt(int column, int row) => new RectF(bounds.X + Gap + column * (Cell + Gap), bounds.Y + Gap + row * (Cell + Gap), Cell, Cell);

        context.FillRect(new RectF(bounds.X, bounds.Y, bounds.Width, bounds.Height), Panel);

        DrawShapes(context, CellAt);
        DrawSymbols(context, CellAt);
        DrawBrushes(context, CellAt);
        DrawImages(context, CellAt);
        DrawImageOptions(context, CellAt);
    }

    private static void DrawShapes(DrawingContext context, Func<int, int, RectF> cell)
    {
        context.FillRect(cell(0, 0), SolidColorBrush.Red);
        context.DrawRect(cell(1, 0), SolidColorBrush.White, 3f);
        context.FillRoundedRect(cell(2, 0), 10f, Sunset);
        context.DrawRoundedRect(cell(3, 0), 10f, SolidColorBrush.Green, 3f);
        context.FillEllipse(cell(4, 0), Brushes[4]);
        context.DrawEllipse(cell(5, 0), SolidColorBrush.White, 3f);

        var line = cell(6, 0);
        context.DrawLine(new PosF(line.Left, line.Bottom), new PosF(line.Right, line.Top), SolidColorBrush.White, 3f);

        var zigzag = cell(7, 0);
        PosF[] points =
        [
            new PosF(zigzag.Left, zigzag.Bottom),
            new PosF(zigzag.Left + Cell * 0.25f, zigzag.Top),
            new PosF(zigzag.Left + Cell * 0.5f, zigzag.Bottom),
            new PosF(zigzag.Left + Cell * 0.75f, zigzag.Top),
            new PosF(zigzag.Right, zigzag.Bottom)
        ];
        context.DrawPolyline(points, Sunset, 2f);
    }

    private static void DrawSymbols(DrawingContext context, Func<int, int, RectF> cell)
    {
        var check = cell(0, 1);
        context.DrawCheckmark(new RectF(check.X + 4, check.Y + 9, 36, 27), SolidColorBrush.White);

        var thick = cell(1, 1);
        context.DrawCheckmark(new RectF(thick.X + 4, thick.Y + 9, 36, 27), SolidColorBrush.Green, 5f);

        Direction[] directions = [Direction.Left, Direction.Up, Direction.Right, Direction.Down];
        for (var i = 0; i < directions.Length; i++)
        {
            var chevron = cell(2 + i, 1);
            context.DrawChevron(new RectF(chevron.X + 12, chevron.Y + 12, 20, 20), SolidColorBrush.White, directions[i], i % 2 == 0 ? 0f : 4f);
        }

        var clipped = cell(6, 1);
        using (context.Clip(new Rect((int)clipped.X, (int)clipped.Y, Cell / 2, Cell)))
        {
            context.FillEllipse(clipped, Sunset);
        }

        var snapped = cell(7, 1);
        context.FillRect(context.SnapToPixels(new RectF(snapped.X + 0.4f, snapped.Y + 0.4f, Cell - 0.8f, Cell - 0.8f)), Glass);
    }

    private static void DrawBrushes(DrawingContext context, Func<int, int, RectF> cell)
    {
        for (var i = 0; i < Brushes.Length; i++)
        {
            context.FillRect(cell(i, 2), Brushes[i]);
        }
    }

    private void DrawImages(DrawingContext context, Func<int, int, RectF> cell)
    {
        context.DrawImage(_photo, cell(0, 3));
        context.DrawImage(_photo, cell(1, 3), new ImageOptions { Opacity = 0.4f });

        var modes = Enum.GetValues<InterpolationMode>();
        for (var i = 0; i < modes.Length; i++)
        {
            context.DrawImage(_pixels, cell(2 + i, 3), new ImageOptions { InterpolationMode = modes[i] });
        }
    }

    private void DrawImageOptions(DrawingContext context, Func<int, int, RectF> cell)
    {
        context.DrawImage(_photo, cell(0, 4), new ImageOptions { Tint = Sunset });
        context.DrawImage(_photo, cell(1, 4), new ImageOptions { Tint = SolidColorBrush.Red });
        context.DrawImage(_photo, cell(2, 4), new ImageOptions { SourceBounds = new Rect(0, 0, 32, 32) });
        context.DrawImage(_photo, cell(3, 4), new ImageOptions { SourceBounds = new Rect(16, 16, 32, 32), Opacity = 0.7f });

        context.FillRect(cell(4, 4), Sunset);
        context.DrawImage(_photo, cell(4, 4), new ImageOptions { Opacity = 0.5f });
    }
}

file sealed class TextItem : MenuItemBase
{
    private const string Text = "Write fills the whole item";

    private static readonly TextInfo Info = TextInfo.Default with { Size = 14f, Weight = FontWeight.SemiBold, Align = TextAlign.Center };
    private static readonly LinearGradientBrush Brush = LinearGradientBrush.Horizontal(new Rgba(255, 140, 0), new Rgba(220, 40, 90));

    protected override Dim Measure(MeasuringContext context)
    {
        var size = context.MeasureText(Text, Info);

        return new Dim((int)MathF.Ceiling(size.Width) + 24, (int)MathF.Ceiling(size.Height) + 12);
    }

    protected override void Draw(DrawingContext context) => context.Write(Text, Info, Brush);
}

file sealed class RectTextItem : MenuItemBase
{
    private static readonly TextInfo Info = TextInfo.Default with { Size = 14f };

    protected override Dim Measure(MeasuringContext context) => new Dim(360, 36);

    protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;
        var width = bounds.Width / 3f;

        RectF Column(int index) => new RectF(bounds.X + index * width, bounds.Y, width, bounds.Height);

        context.WriteRect(Column(0), "WriteRect", Info, DirectDefaultStyles.ItemForeground);
        context.WriteRect(Column(1), "Underline 2", Info, DirectDefaultStyles.ItemForeground, 2);
        context.WriteRect(Column(2), "Right aligned", Info with { Align = TextAlign.Right }, LinearGradientBrush.Horizontal(Rgba.Red, Rgba.Blue));
    }
}

file sealed class MetricsItem : MenuItemBase
{
    private static readonly TextInfo Sample = TextInfo.Default with { Size = 32f };
    private static readonly TextInfo Small = TextInfo.Default with { Size = 11f };

    protected override Dim Measure(MeasuringContext context) => new Dim(340, 64);

    protected override void Draw(DrawingContext context)
    {
        var bounds = context.ItemBounds;
        var metrics = context.GetFontMetrics(Sample);
        var area = new RectF(bounds.X + 8, bounds.Y + 4, 90, bounds.Height - 8);
        var baseline = area.Y + metrics.BaselineIn(area.Height);

        context.WriteRect(area, "Hxg", Sample, DirectDefaultStyles.ItemForeground);
        context.DrawLine(new PosF(area.Left, baseline), new PosF(area.Right, baseline), SolidColorBrush.Red);
        context.DrawLine(new PosF(area.Left, baseline - metrics.CapHeightOrEstimate), new PosF(area.Right, baseline - metrics.CapHeightOrEstimate), SolidColorBrush.Green);
        context.DrawLine(new PosF(area.Left, baseline - metrics.XHeightOrEstimate), new PosF(area.Right, baseline - metrics.XHeightOrEstimate), SolidColorBrush.Blue);

        var info = new RectF(area.Right + 12, bounds.Y + 6, bounds.Right - area.Right - 20, bounds.Height - 12);
        var lineHeight = info.Height / 3f;

        context.WriteRect(new RectF(info.X, info.Y, info.Width, lineHeight), $"Scale {context.Scale:0.##}, snap(10.3) {context.SnapToPixel(10.3f):0.##}, px(10) {context.ToPixels(10f)}", Small, DirectDefaultStyles.ItemForeground);
        context.WriteRect(new RectF(info.X, info.Y + lineHeight, info.Width, lineHeight), $"Size {metrics.Size:0.#}, line {metrics.LineHeight:0.#}, baseline {metrics.Baseline:0.#}", Small, DirectDefaultStyles.ItemForeground);
        context.WriteRect(new RectF(info.X, info.Y + lineHeight * 2f, info.Width, lineHeight), $"Complete {metrics.IsComplete}, missing {metrics.Unavailable}", Small, DirectDefaultStyles.ItemForeground);
    }
}