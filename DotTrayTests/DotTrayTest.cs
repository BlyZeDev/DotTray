namespace DotTrayTests;

using DotTray;
using DotTray.Items;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public static class DotTrayTest // These tests are mostly AI generated based on the library so I can focus on implementing
{
    private const string ThrownOnPurpose = "Thrown on purpose by the DotTray test";

    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(2);

    public static async Task TestAsync()
    {
        using (var icons = new TestIcons())
        {
            var checker = new Checker();

            Console.WriteLine("=== Automatic checks ===");
            RunValueChecks(checker, icons);
            await RunLifetimeChecksAsync(checker, icons);

            Console.WriteLine();
            Console.WriteLine("=== Interactive test ===");
            await RunInteractiveAsync(checker, icons);

            Console.WriteLine();
            checker.PrintSummary();
        }

        RunProcessEndingTests();
    }

    private static void RunValueChecks(Checker checker, TestIcons icons)
    {
        checker.Throws<InvalidDataException>("IconSource.FromBytes rejects data that is not an .ico", () => IconSource.FromBytes([1, 2, 3, 4]));
        checker.Throws<FileNotFoundException>("IconSource.FromFile rejects a missing file", () => IconSource.FromFile("does-not-exist.ico"));
        checker.Throws<ArgumentException>("IconSource.FromHandle rejects a zero handle", () => IconSource.FromHandle(nint.Zero));
        checker.Throws<ArgumentOutOfRangeException>("IconSource.CreateHandle rejects a size of 0", () => icons.BytesSource.CreateHandle(0));
        checker.Check("IconSource.CreateHandle works for every source", () =>
        {
            foreach (var (name, source) in icons.All)
            {
                var handle = source.CreateHandle(32);
                Assert(handle != nint.Zero, $"{name} returned no handle");
                DestroyIcon(handle);
            }
        });

        checker.Check("BalloonNotification validates, truncates and defaults", () =>
        {
            ExpectThrows<ArgumentException>(() => new BalloonNotification { Title = "Title", Message = "" });
            ExpectThrows<ArgumentOutOfRangeException>(() => new BalloonNotification { Title = "Title", Message = "Message", Icon = (BalloonNotificationIcon)99 });

            var balloon = new BalloonNotification { Title = new string('t', 500), Message = new string('m', 1000) };
            Assert(balloon.Title.Length == BalloonNotification.MaxTitleLength && balloon.Message.Length == BalloonNotification.MaxMessageLength, "not truncated");
            Assert(!balloon.NoSound && !balloon.RespectQuietTime && !balloon.Realtime, "an option is not false by default");
        });

        checker.Check("EscapeMnemonics doubles every &", () => Assert(MenuItemBase.EscapeMnemonics("Tom & Jerry && Co") == "Tom && Jerry &&&& Co" && MenuItemBase.EscapeMnemonics("") == "", "unexpected result"));

        checker.Check("MenuItemCollection keeps the order", () =>
        {
            var items = new MenuItemCollection();
            var a = new MenuItem { Text = "A" };
            var b = new CheckItem { Text = "B" };

            items.AddRange([a, SeparatorItem.Instance]);
            items.Insert(1, b);
            Assert(items.Count == 3 && items[1] == b && items.IndexOf(SeparatorItem.Instance) == 2, "Add or Insert");

            items.Move(0, 2);
            Assert(items[2] == a, "Move");

            Assert(items.Remove(b) && !items.Contains(b), "Remove");
            items.RemoveAt(0);
            items.Clear();
            Assert(items.Count == 0, "Clear");
        });

        checker.Check("A submenu can't contain itself or its parent", () =>
        {
            var outer = new SubmenuItem { Text = "Outer" };
            var inner = new SubmenuItem { Text = "Inner" };
            outer.Items.Add(inner);

            ExpectThrows<InvalidOperationException>(() => outer.Items.Add(outer));
            ExpectThrows<InvalidOperationException>(() => inner.Items.Add(outer));
            ExpectThrows<InvalidOperationException>(() => inner.Items.Insert(0, outer));

            // A submenu may be shared by several parents as long as there is no cycle
            new SubmenuItem().Items.Add(inner);
        });
    }

    private static async Task RunLifetimeChecksAsync(Checker checker, TestIcons icons)
    {
        using (var handler = new DefaultPopupMenuHandler())
        {
            checker.Throws<ArgumentException>("Create rejects an empty id", () => NotifyIcon.Create(icons.FileSource, handler, Guid.Empty));
            checker.Throws<OperationCanceledException>("Create rejects a cancelled token", () => NotifyIcon.Create(icons.FileSource, handler, new CancellationToken(true)));
            await checker.ThrowsAsync<OperationCanceledException>("CreateAsync rejects a cancelled token", () => NotifyIcon.CreateAsync(icons.FileSource, handler, new CancellationToken(true)));

            checker.Check("Close and Dispose of a handler without an open menu do nothing", () =>
            {
                var unused = new DefaultPopupMenuHandler();
                unused.Close();
                unused.Dispose();
                unused.Dispose();
                unused.Close();

                Assert(!unused.IsOpen, "IsOpen without a menu");
            });

            checker.Check("A running icon: every source, tooltip, visibility, bounds, focus, double Dispose", () =>
            {
                var icon = NotifyIcon.Create(icons.FileSource, handler);
                Assert(icon.NativeWindowHandle != nint.Zero && icon.Id is null && ReferenceEquals(icon.Handler, handler), "unexpected state after Create");

                foreach (var (_, source) in icons.All) icon.SetIcon(source);

                icon.SetToolTip(new string('x', 500));
                Assert(icon.ToolTip?.Length == NotifyIcon.MaxToolTipLength, $"tooltip length {icon.ToolTip?.Length}");
                icon.SetToolTip(null);
                Assert(icon.ToolTip is null, "tooltip not removed");

                icon.Hide();
                Assert(!icon.IsVisible && !icon.TryGetBounds(out _), "still visible after Hide");
                icon.Show();
                Assert(icon.IsVisible, "not visible after Show");

                // The bounds are not available while the icon sits in the closed overflow area
                if (icon.TryGetBounds(out var bounds)) Assert(!bounds.IsEmpty, "empty bounds");
                else Console.WriteLine("         no bounds, the icon is probably in the hidden icons");

                icon.ReturnFocus();
                icon.ShowBalloon(new BalloonNotification { Title = "DotTray test", Message = "Automatic checks are running", NoSound = true, Realtime = true });

                icon.Dispose();
                icon.Dispose();

                ExpectThrows<ObjectDisposedException>(() => icon.SetToolTip("after dispose"));
                Assert(!icon.TryGetBounds(out _), "bounds after Dispose");
                icon.ReturnFocus();

                Assert(WaitStopped(icon) && icon.NativeWindowHandle == nint.Zero, "icon still running 2s after Dispose");
            });

            checker.Check("Cancelling the token stops the icon", () =>
            {
                using (var cts = new CancellationTokenSource())
                {
                    var icon = NotifyIcon.Create(icons.FileSource, handler, cts.Token);
                    cts.Cancel();

                    Assert(WaitStopped(icon), "icon still running 2s after cancel");
                    ExpectThrows<ObjectDisposedException>(icon.Show);
                }
            });

            await checker.CheckAsync("WaitForCompletionAsync: cancelling only stops waiting, several waiters complete together", async () =>
            {
                var icon = await NotifyIcon.CreateAsync(icons.StreamSource, handler);

                using (var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200)))
                {
                    await ExpectThrowsAsync<OperationCanceledException>(() => icon.WaitForCompletionAsync(cts.Token));
                }

                Assert(icon.NativeWindowHandle != nint.Zero, "icon stopped although only the wait was cancelled");

                var waiting = Enumerable.Range(0, 3).Select(_ => icon.WaitForCompletionAsync()).Append(Task.Run(() => icon.WaitForCompletion())).ToArray();
                icon.Dispose();

                Assert(Task.WaitAll(waiting, StopTimeout), "not every waiter completed 2s after Dispose");

                var watch = Stopwatch.StartNew();
                icon.WaitForCompletion();
                Assert(watch.Elapsed < TimeSpan.FromMilliseconds(100), "waiting on a stopped icon did not return at once");
            });

            checker.Check("20 create/dispose cycles", () =>
            {
                var watch = Stopwatch.StartNew();

                for (var i = 0; i < 20; i++)
                {
                    var icon = NotifyIcon.Create(icons.BytesSource, handler);
                    icon.Dispose();

                    Assert(WaitStopped(icon), $"cycle {i}: icon still running 2s after Dispose");
                }

                Console.WriteLine($"         {watch.ElapsedMilliseconds} ms total");
            });

            checker.Check("A fixed id is used, a second icon with the same id falls back", () =>
            {
                var id = Guid.NewGuid();

                using (var first = NotifyIcon.Create(icons.FileSource, handler, id))
                using (var second = NotifyIcon.Create(icons.FileSource, handler, id))
                {
                    Assert(first.Id == id, $"first icon has Id {first.Id?.ToString() ?? "null"}");
                    Assert(second.Id is null && second.NativeWindowHandle != nint.Zero, "second icon kept the id or is not running");
                }
            });
        }

        await checker.CheckAsync("Items can be changed from 4 threads while the icon runs", async () =>
        {
            using (var handler = new DefaultPopupMenuHandler())
            using (await NotifyIcon.CreateAsync(icons.FileSource, handler))
            {
                var submenu = new SubmenuItem { Text = "Stress" };
                handler.Items.Add(submenu);

                await Task.WhenAll(Enumerable.Range(0, 4).Select(worker => Task.Run(() =>
                {
                    for (var i = 0; i < 300; i++)
                    {
                        var item = new MenuItem { Text = $"Worker {worker} item {i}" };

                        submenu.Items.Add(item);
                        item.Text += " (changed)";
                        submenu.Items.Remove(item);
                    }
                })));

                Assert(submenu.Items.Count == 0, $"{submenu.Items.Count} items left");
            }
        });
    }

    private static async Task RunInteractiveAsync(Checker checker, TestIcons icons)
    {
        Console.WriteLine("Left click: menu. Right click: balloon. Double click: logged by the handler.");
        Console.WriteLine("Keyboard: Win+B, arrow keys to the icon, Enter = menu, Shift+F10 = balloon, Esc in the menu returns the focus to the tray.");
        Console.WriteLine("Switch Windows between light and dark mode while this runs, the menu has to follow.");
        Console.WriteLine("Finish through one of the exit items or Ctrl+C.");

        var exitReason = "unknown";

        using (var cts = new CancellationTokenSource())
        using (var handler = new TestHandler())
        using (var icon = await NotifyIcon.CreateAsync(icons.FileSource, handler, cts.Token))
        {
            ConsoleCancelEventHandler onCtrlC = (_, e) =>
            {
                e.Cancel = true;
                exitReason = "Ctrl+C";
                cts.Cancel();
            };
            Console.CancelKeyPress += onCtrlC;

            var startedAt = DateTime.Now;
            var iconIndex = 0;
            var added = 0;

            icon.SetToolTip("DotTray test");
            icon.Interacted += e =>
            {
                if (e.Type is not IconInteractionType.MouseMove) Console.WriteLine($"  [{Environment.CurrentManagedThreadId}] {e.Type} at {e.MousePosition.X}, {e.MousePosition.Y}");
            };

            var status = new MenuItem { Text = "Uptime: 00:00:00", IsDisabled = true };
            var liveUpdates = new CheckItem { Text = "&Live updates (refreshes every second)" };

            var iconMenu = new SubmenuItem { Text = "&Icon" };
            iconMenu.Items.AddRange(
            [
                new MenuItem
                {
                    Text = "&Cycle the icon source",
                    Clicked = item =>
                    {
                        iconIndex = (iconIndex + 1) % icons.All.Count;
                        icon.SetIcon(icons.All[iconIndex].Source);
                        item.Text = $"&Cycle the icon source (now: {icons.All[iconIndex].Name})";
                    }
                },
                new CheckItem
                {
                    Text = "&Tooltip (off: hovering logs PopupOpen and PopupClose)",
                    IsChecked = true,
                    Clicked = item => icon.SetToolTip(item.IsChecked ? "DotTray test" : null)
                },
                new MenuItem
                {
                    Text = "&Hide for 3 seconds",
                    Clicked = item =>
                    {
                        icon.Hide();
                        _ = Task.Delay(3000).ContinueWith(task =>
                        {
                            try { icon.Show(); } catch (ObjectDisposedException) { }
                        });
                    }
                },
                new MenuItem
                {
                    Text = "Log the &bounds",
                    Clicked = _ => Console.WriteLine(icon.TryGetBounds(out var bounds) ? $"  Bounds: {bounds}" : "  No bounds, the icon is hidden or in the closed overflow area")
                }
            ]);

            var balloons = new SubmenuItem { Text = "&Balloons" };
            balloons.Items.AddRange(Enum.GetValues<BalloonNotificationIcon>().Select(kind => (ItemBase)new MenuItem
            {
                Text = kind.ToString(),
                Clicked = _ => icon.ShowBalloon(new BalloonNotification { Title = $"{kind} balloon", Message = "A very long message that gets truncated. " + new string('.', 300), Icon = kind })
            }));
            balloons.Items.Add(new MenuItem
            {
                Text = "Silent and realtime",
                Clicked = _ => icon.ShowBalloon(new BalloonNotification { Title = "Silent", Message = "No sound, dropped if it can't show now", NoSound = true, Realtime = true })
            });

            var dynamicItems = new SubmenuItem { Text = "&Dynamic items (disabled while empty)" };
            var itemsMenu = new SubmenuItem { Text = "I&tems" };
            itemsMenu.Items.AddRange(
            [
                dynamicItems,
                new MenuItem { Text = "&Add an item", Clicked = _ => dynamicItems.Items.Add(new MenuItem { Text = $"Item {++added}", Clicked = item => item.Text += " (clicked)" }) },
                new MenuItem { Text = "Add 5 items from background t&hreads", Clicked = _ => Parallel.For(0, 5, i => dynamicItems.Items.Add(new MenuItem { Text = $"Thread item {i}" })) },
                new MenuItem { Text = "&Remove the last item", Clicked = _ => { if (dynamicItems.Items.Count > 0) dynamicItems.Items.RemoveAt(dynamicItems.Items.Count - 1); } },
                new MenuItem { Text = "Cl&ear the items", Clicked = _ => dynamicItems.Items.Clear() },
                new MenuItem
                {
                    Text = "Close the menu from another thread, open it again within 3 seconds",
                    Clicked = item => _ = Task.Delay(3000).ContinueWith(task =>
                    {
                        Console.WriteLine($"  Close() while IsOpen: {handler.IsOpen}");
                        handler.Close();
                    })
                },
                SeparatorItem.Instance,
                new MenuItem { Text = "&Underlined U, press U" },
                new MenuItem { Text = MenuItemBase.EscapeMnemonics("Escaped: Tom & Jerry") },
                new MenuItem { Text = "Disabled item", IsDisabled = true }
            ]);

            var exits = new SubmenuItem { Text = "E&xit" };
            exits.Items.AddRange(
            [
                new MenuItem
                {
                    Text = "WaitForCompletion in the click handler (must be refused, keeps running)",
                    Clicked = _ => checker.Throws<InvalidOperationException>("WaitForCompletion is refused on the icon thread", () => icon.WaitForCompletion())
                },
                SeparatorItem.Instance,
                new MenuItem { Text = "Via &Dispose in the click handler", Clicked = _ => { exitReason = "Dispose"; icon.Dispose(); } },
                new MenuItem { Text = "Via the cancellation &token", Clicked = _ => { exitReason = "Cancellation token"; cts.Cancel(); } },
                new MenuItem { Text = "&Throw (UnhandledException handles it, the icon keeps running)", Clicked = _ => throw new InvalidOperationException(ThrownOnPurpose) }
            ]);

            icon.UnhandledException += args =>
            {
                if (args.Exception is not InvalidOperationException { Message: ThrownOnPurpose }) return;

                checker.Pass("The exception from the click handler reached UnhandledException on the icon thread");
                args.Handled = true;
            };

            handler.Items.AddRange([status, liveUpdates, SeparatorItem.Instance, iconMenu, balloons, itemsMenu, SeparatorItem.Instance, exits]);

            using (new Timer(_ =>
            {
                if (liveUpdates.IsChecked) status.Text = $"Uptime: {DateTime.Now - startedAt:hh\\:mm\\:ss}";
            }, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1)))
            {
                try
                {
                    await icon.WaitForCompletionAsync();
                    Console.WriteLine($"Exited via: {exitReason}");
                }
                catch (Exception ex)
                {
                    checker.Fail("Interactive test", ex);
                }
            }

            Console.CancelKeyPress -= onCtrlC;

            checker.Check("The icon is gone after the interactive exit", () =>
            {
                Assert(WaitStopped(icon) && icon.NativeWindowHandle == nint.Zero, "icon still running 2s after exit");
                ExpectThrows<ObjectDisposedException>(() => icon.SetToolTip("after exit"));
            });
        }
    }

    private static void RunProcessEndingTests()
    {
        if (Console.IsInputRedirected) return;

        Console.WriteLine();
        Console.WriteLine("=== Optional, ends the process ===");
        Console.WriteLine("1 = throw in a click handler that UnhandledException doesn't handle: the icon must disappear, then the process must crash");
        Console.WriteLine("2 = Environment.Exit in a click handler without Dispose: the icon must disappear");
        Console.WriteLine("Any other key = quit");

        var key = Console.ReadKey(intercept: true).KeyChar;
        if (key is not ('1' or '2')) return;

        var handler = new DefaultPopupMenuHandler();
        var icon = NotifyIcon.Create(IconSource.FromBytes(TestIcons.GetIcoBytes(StockIconId.Error)), handler);

        handler.Items.Add(key == '1'
            ? new MenuItem { Text = "Throw (the process must crash)", Clicked = _ => throw new InvalidOperationException(ThrownOnPurpose) }
            : new MenuItem { Text = "Environment.Exit without Dispose", Clicked = _ => Environment.Exit(0) });

        icon.SetToolTip("DotTray test: open the menu and click the item");
        Console.WriteLine("Open the menu of the red icon, click its item, then check that no icon is left in the tray");

        Thread.Sleep(Timeout.Infinite);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool DestroyIcon(nint hIcon);

    private static bool WaitStopped(NotifyIcon icon)
    {
        using (var timeout = new CancellationTokenSource(StopTimeout))
        {
            try
            {
                icon.WaitForCompletion(timeout.Token);
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested)
            {
                return false;
            }
            catch (Exception) { }

            return true;
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void ExpectThrows<TException>(Action action) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException($"expected {typeof(TException).Name}");
    }

    private static async Task ExpectThrowsAsync<TException>(Func<Task> action) where TException : Exception
    {
        try
        {
            await action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException($"expected {typeof(TException).Name}");
    }

    private sealed class TestHandler : DefaultPopupMenuHandler
    {
        protected override void HandleInteraction(NotifyIcon owner, NotifyIconInteractedEventArgs args)
        {
            if (args.Type == IconInteractionType.LeftButtonDoubleClick) Console.WriteLine("  Handler: double click");

            base.HandleInteraction(owner, args);
        }

        protected override void ShowContext(NotifyIcon owner, MousePosition mousePosition) => owner.ShowBalloon(new BalloonNotification
        {
            Title = "Right click",
            Message = $"Clicked at {mousePosition.X}, {mousePosition.Y}. Left click opens the menu",
            Icon = BalloonNotificationIcon.User,
            NoSound = true
        });

        protected override void ShowToolTip(NotifyIcon owner, MousePosition mousePosition) => Console.WriteLine($"  Handler: show a custom tooltip at {mousePosition.X}, {mousePosition.Y}");

        protected override void HideToolTip(NotifyIcon owner, MousePosition mousePosition) => Console.WriteLine("  Handler: hide the custom tooltip");
    }

    private sealed class Checker
    {
        private static readonly Lock ConsoleLock = new Lock();

        private int passed;
        private int failed;

        public void Check(string name, Action test)
        {
            try
            {
                test();
                Pass(name);
            }
            catch (Exception ex)
            {
                Fail(name, ex);
            }
        }

        public async Task CheckAsync(string name, Func<Task> test)
        {
            try
            {
                await test();
                Pass(name);
            }
            catch (Exception ex)
            {
                Fail(name, ex);
            }
        }

        public void Throws<TException>(string name, Action test) where TException : Exception => Check(name, () => ExpectThrows<TException>(test));

        public Task ThrowsAsync<TException>(string name, Func<Task> test) where TException : Exception => CheckAsync(name, () => ExpectThrowsAsync<TException>(test));

        public void Pass(string name)
        {
            Interlocked.Increment(ref passed);
            WriteLine(ConsoleColor.Green, "PASS", name);
        }

        public void Fail(string name, Exception ex)
        {
            Interlocked.Increment(ref failed);
            WriteLine(ConsoleColor.Red, "FAIL", $"{name}: {ex.GetType().Name}: {ex.Message}");
        }

        public void PrintSummary()
        {
            var failedCount = Volatile.Read(ref failed);
            WriteLine(failedCount == 0 ? ConsoleColor.Green : ConsoleColor.Red, "DONE", $"{Volatile.Read(ref passed)} passed, {failedCount} failed");
        }

        private static void WriteLine(ConsoleColor color, string label, string text)
        {
            lock (ConsoleLock)
            {
                var previous = Console.ForegroundColor;

                Console.ForegroundColor = color;
                Console.Write($"  {label} ");
                Console.ForegroundColor = previous;
                Console.WriteLine(text);
            }
        }
    }

    private sealed class TestIcons : IDisposable
    {
        private readonly Icon _handleIcon;

        public string FilePath { get; }

        public IconSource FileSource { get; }

        public IconSource StreamSource { get; }

        public IconSource BytesSource { get; }

        public IReadOnlyList<(string Name, IconSource Source)> All { get; }

        public TestIcons()
        {
            FilePath = Path.Combine(Path.GetTempPath(), $"DotTrayTest-{Guid.NewGuid():N}.ico");
            File.WriteAllBytes(FilePath, GetIcoBytes(StockIconId.Application));
            FileSource = IconSource.FromFile(FilePath);

            using (var stream = new MemoryStream(GetIcoBytes(StockIconId.Info)))
            {
                StreamSource = IconSource.FromStream(stream);
            }

            BytesSource = IconSource.FromBytes(GetIcoBytes(StockIconId.Warning));

            _handleIcon = SystemIcons.GetStockIcon(StockIconId.Shield, StockIconOptions.SmallIcon);

            All =
            [
                ("file", FileSource),
                ("stream", StreamSource),
                ("bytes", BytesSource),
                ("handle", IconSource.FromHandle(_handleIcon.Handle))
            ];
        }

        public void Dispose()
        {
            _handleIcon.Dispose();

            if (File.Exists(FilePath)) File.Delete(FilePath);
        }

        public static byte[] GetIcoBytes(StockIconId id)
        {
            using (var icon = SystemIcons.GetStockIcon(id, StockIconOptions.SmallIcon))
            using (var stream = new MemoryStream())
            {
                icon.Save(stream);
                return stream.ToArray();
            }
        }
    }
}