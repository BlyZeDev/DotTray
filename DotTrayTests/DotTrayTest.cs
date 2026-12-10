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
            await RunAutomaticChecksAsync(checker, icons);

            Console.WriteLine();
            Console.WriteLine("=== Interactive test ===");
            await RunInteractiveAsync(checker, icons);

            Console.WriteLine();
            checker.PrintSummary();
        }

        RunProcessEndingTests();
    }

    private static async Task RunAutomaticChecksAsync(Checker checker, TestIcons icons)
    {
        checker.Throws<InvalidDataException>("FromBytes rejects data that is not an .ico", () => IconSource.FromBytes([1, 2, 3, 4]));
        checker.Throws<FileNotFoundException>("FromFile rejects a missing file", () => IconSource.FromFile("does-not-exist.ico"));
        checker.Throws<ArgumentException>("FromHandle rejects a zero handle", () => IconSource.FromHandle(nint.Zero));

        checker.Throws<ArgumentException>("Balloon rejects an empty message", () => new BalloonNotification { Title = "Title", Message = "" });
        checker.Throws<ArgumentOutOfRangeException>("Balloon rejects an undefined icon", () => new BalloonNotification { Title = "Title", Message = "Message", Icon = (BalloonNotificationIcon)99 });
        checker.Check("Balloon truncates title and message", () =>
        {
            var balloon = new BalloonNotification { Title = new string('t', 500), Message = new string('m', 1000) };

            Assert(balloon.Title.Length == BalloonNotification.MaxTitleLength, $"title length {balloon.Title.Length}");
            Assert(balloon.Message.Length == BalloonNotification.MaxMessageLength, $"message length {balloon.Message.Length}");
        });
        checker.Check("Balloon options default to false", () =>
        {
            var balloon = new BalloonNotification { Title = "Title", Message = "Message" };

            Assert(!balloon.NoSound && !balloon.RespectQuietTime && !balloon.Realtime, "an option is not false by default");
        });

        checker.Check("EscapeMnemonics doubles every &", () =>
        {
            Assert(MenuItemBase.EscapeMnemonics("Tom & Jerry && Co") == "Tom && Jerry &&&& Co", "unexpected result");
            Assert(MenuItemBase.EscapeMnemonics("") == "", "empty text changed");
        });

        using (var handler = new DefaultPopupMenuHandler())
        {
            checker.Throws<ArgumentException>("Create rejects an empty id", () => NotifyIcon.Create(icons.FileSource, handler, Guid.Empty));
            checker.Throws<OperationCanceledException>("Create rejects an already cancelled token", () => NotifyIcon.Create(icons.FileSource, handler, new CancellationToken(true)));
            await checker.ThrowsAsync<OperationCanceledException>("CreateAsync rejects an already cancelled token", () => NotifyIcon.CreateAsync(icons.FileSource, handler, new CancellationToken(true)));

            checker.Check("Create, SetIcon with every source, tooltip, visibility, double Dispose", () =>
            {
                var icon = NotifyIcon.Create(icons.FileSource, handler);
                Assert(icon.NativeWindowHandle != nint.Zero, "no window handle after Create");
                Assert(icon.Id is null, "an icon without a fixed id has an Id");
                Assert(ReferenceEquals(icon.Handler, handler), "Handler is not the handler passed to Create");

                foreach (var (_, source) in icons.All) icon.SetIcon(source);

                icon.SetToolTip(new string('x', 500));
                Assert(icon.ToolTip?.Length == NotifyIcon.MaxToolTipLength, $"tooltip length {icon.ToolTip?.Length}");
                icon.SetToolTip(null);
                Assert(icon.ToolTip is null, "tooltip not removed");

                icon.Hide();
                Assert(!icon.IsVisible, "still visible after Hide");
                icon.Show();
                Assert(icon.IsVisible, "not visible after Show");

                icon.ShowBalloon(new BalloonNotification { Title = "DotTray test", Message = "Automatic checks are running", NoSound = true, Realtime = true, RespectQuietTime = true });

                icon.Dispose();
                icon.Dispose();

                ExpectThrows<ObjectDisposedException>(() => icon.SetToolTip("after dispose"));
                ExpectThrows<ObjectDisposedException>(() => icon.SetIcon(icons.FileSource));

                Assert(WaitStopped(icon), "icon thread still running 2s after Dispose");
                Assert(icon.NativeWindowHandle == nint.Zero, "window handle still set after the icon stopped");
            });

            checker.Check("Cancelling the token stops the icon", () =>
            {
                using (var cts = new CancellationTokenSource())
                {
                    var icon = NotifyIcon.Create(icons.FileSource, handler, cts.Token);
                    cts.Cancel();

                    Assert(WaitStopped(icon), "icon still running 2s after cancel");
                    ExpectThrows<ObjectDisposedException>(icon.Show);

                    icon.Dispose();
                }
            });

            await checker.CheckAsync("Cancelling while CreateAsync waits either throws or stops the icon", async () =>
            {
                using (var cts = new CancellationTokenSource())
                {
                    var creating = NotifyIcon.CreateAsync(icons.FileSource, handler, cts.Token);
                    cts.Cancel();

                    try
                    {
                        var icon = await creating;
                        Assert(await WaitStoppedAsync(icon), "icon created before the cancel still running 2s later");
                        Console.WriteLine("         the icon was shown before the cancel arrived and stopped afterwards");
                    }
                    catch (OperationCanceledException)
                    {
                        Console.WriteLine("         waiting was cancelled");
                    }
                }
            });

            await checker.CheckAsync("CreateAsync starts, Dispose stops, WaitForCompletionAsync completes", async () =>
            {
                var icon = await NotifyIcon.CreateAsync(icons.StreamSource, handler);
                Assert(icon.NativeWindowHandle != nint.Zero, "no window handle after CreateAsync");

                icon.Dispose();

                Assert(await WaitStoppedAsync(icon), "WaitForCompletionAsync did not complete 2s after Dispose");
                Assert(icon.NativeWindowHandle == nint.Zero, "window handle still set after the icon stopped");
            });

            checker.Check("WaitForCompletion returns at once when the icon already stopped", () =>
            {
                var icon = NotifyIcon.Create(icons.FileSource, handler);
                icon.Dispose();
                Assert(WaitStopped(icon), "icon still running 2s after Dispose");

                var watch = Stopwatch.StartNew();
                icon.WaitForCompletion();

                Assert(watch.Elapsed < TimeSpan.FromMilliseconds(100), $"took {watch.ElapsedMilliseconds} ms");
            });

            await checker.CheckAsync("Cancelling WaitForCompletionAsync only stops waiting, the icon keeps running", async () =>
            {
                using (var icon = await NotifyIcon.CreateAsync(icons.FileSource, handler))
                using (var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200)))
                {
                    await ExpectThrowsAsync<OperationCanceledException>(() => icon.WaitForCompletionAsync(cts.Token));

                    Assert(icon.NativeWindowHandle != nint.Zero, "icon stopped although only the wait was cancelled");
                    icon.SetToolTip("still running");
                }
            });

            checker.Check("Several WaitForCompletion calls complete together", () =>
            {
                var icon = NotifyIcon.Create(icons.FileSource, handler);
                var waiting = Enumerable.Range(0, 4).Select(_ => Task.Run(() => icon.WaitForCompletion())).ToArray();

                icon.Dispose();

                Assert(Task.WaitAll(waiting, StopTimeout), "not every waiter completed 2s after Dispose");
            });

            checker.Check("30 create/dispose cycles without waiting", () =>
            {
                var watch = Stopwatch.StartNew();

                for (var i = 0; i < 30; i++)
                {
                    using (NotifyIcon.Create(icons.BytesSource, handler)) { }
                }

                Console.WriteLine($"         {watch.ElapsedMilliseconds} ms total");
                Assert(watch.Elapsed < TimeSpan.FromSeconds(15), "took longer than 15s");
            });

            checker.Check("30 create/dispose cycles, each waiting until stopped", () =>
            {
                var watch = Stopwatch.StartNew();

                for (var i = 0; i < 30; i++)
                {
                    var icon = NotifyIcon.Create(icons.BytesSource, handler);
                    icon.Dispose();

                    Assert(WaitStopped(icon), $"cycle {i}: icon still running 2s after Dispose");
                }

                Console.WriteLine($"         {watch.ElapsedMilliseconds} ms total");
                Assert(watch.Elapsed < TimeSpan.FromSeconds(15), "took longer than 15s");
            });

            checker.Check("A fixed id is used, a second icon with the same id falls back", () =>
            {
                var id = Guid.NewGuid();

                using (var first = NotifyIcon.Create(icons.FileSource, handler, id))
                {
                    Assert(first.Id == id, $"first icon has Id {first.Id?.ToString() ?? "null"}");

                    using (var second = NotifyIcon.Create(icons.FileSource, handler, id))
                    {
                        Assert(second.Id is null, "second icon kept the id that is already in use");
                        Assert(second.NativeWindowHandle != nint.Zero, "second icon is not running");
                    }
                }
            });

            checker.Check("Several icons without an id run at the same time and all stop", () =>
            {
                var running = Enumerable.Range(0, 3).Select(_ => NotifyIcon.Create(icons.FileSource, handler)).ToArray();

                try
                {
                    Assert(running.All(icon => icon.NativeWindowHandle != nint.Zero), "not every icon is running");
                }
                finally
                {
                    foreach (var icon in running) icon.Dispose();
                }

                Assert(running.All(WaitStopped), "not every icon stopped 2s after Dispose");
            });
        }

        await checker.CheckAsync("Items can be changed from 8 threads at once", async () =>
        {
            using (var handler = new DefaultPopupMenuHandler())
            using (await NotifyIcon.CreateAsync(icons.FileSource, handler))
            {
                var submenu = new SubmenuItem { Text = "Stress" };
                handler.Items.Add(submenu);

                var workers = Enumerable.Range(0, 8).Select(worker => Task.Run(() =>
                {
                    for (var i = 0; i < 500; i++)
                    {
                        var item = new MenuItem { Text = $"Worker {worker} item {i}" };

                        submenu.Items.Add(item);
                        item.Text += " (changed)";

                        foreach (var existing in submenu.Items) _ = existing.ToString();

                        submenu.Items.Remove(item);
                    }
                }));

                await Task.WhenAll(workers);

                Assert(submenu.Items.Count == 0, $"{submenu.Items.Count} items left");
            }
        });
    }

    private static async Task RunInteractiveAsync(Checker checker, TestIcons icons)
    {
        Console.WriteLine("Left click the tray icon for the menu, right click shows a balloon.");
        Console.WriteLine("Keyboard: Win+B, arrow keys to the icon, Enter or Space = menu, Shift+F10 = balloon, Esc in the menu returns the focus to the tray.");
        Console.WriteLine("Switch Windows between light and dark mode while this runs, the menu has to follow.");
        Console.WriteLine("Finish through one of the exit items or Ctrl+C. The test waits with WaitForCompletionAsync, so every exit ends that wait.");

        var exitReason = "unknown";

        using (var cts = new CancellationTokenSource())
        using (var handler = new RightClickBalloonHandler())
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
            var addedCount = 0;

            icon.SetToolTip($"DotTray test ({icons.All[0].Name})");

            var status = new MenuItem { Text = "Uptime: 00:00:00", IsDisabled = true };
            var liveUpdates = new CheckItem { Text = "&Live updates (menu refreshes every second)" };
            var logInteractions = new CheckItem { Text = "Log icon &interactions to console", IsChecked = true };

            icon.Interacted += e =>
            {
                if (logInteractions.IsChecked && e.Type != IconInteractionType.MouseMove)
                {
                    Console.WriteLine($"  [{Environment.CurrentManagedThreadId}] {e.Type} at {e.MousePosition.X}, {e.MousePosition.Y}");
                }
            };

            var cycleIcon = new MenuItem
            {
                Text = $"&Cycle icon (now: {icons.All[0].Name})",
                Clicked = item =>
                {
                    iconIndex = (iconIndex + 1) % icons.All.Count;
                    var (name, source) = icons.All[iconIndex];

                    icon.SetIcon(source);
                    icon.SetToolTip($"DotTray test ({name})");
                    item.Text = $"&Cycle icon (now: {name})";
                }
            };

            var hide = new MenuItem
            {
                Text = "&Hide for 3 seconds (Show from a background thread)",
                Clicked = item =>
                {
                    icon.Hide();
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(3000);
                        try { icon.Show(); } catch (ObjectDisposedException) { }
                    });
                }
            };

            var balloons = new SubmenuItem { Text = "&Balloons" };
            foreach (var kind in Enum.GetValues<BalloonNotificationIcon>())
            {
                balloons.Items.Add(new MenuItem
                {
                    Text = kind.ToString(),
                    Clicked = _ => icon.ShowBalloon(new BalloonNotification { Title = $"{kind} balloon", Message = $"This balloon uses the {kind} icon", Icon = kind })
                });
            }
            balloons.Items.Add(SeparatorItem.Instance);
            balloons.Items.Add(new MenuItem
            {
                Text = "Silent",
                Clicked = _ => icon.ShowBalloon(new BalloonNotification { Title = "Silent balloon", Message = "No sound should have played", NoSound = true })
            });
            balloons.Items.Add(new MenuItem
            {
                Text = "Realtime (dropped if it can't show now)",
                Clicked = _ => icon.ShowBalloon(new BalloonNotification { Title = "Realtime balloon", Message = "Shown immediately or not at all", Realtime = true })
            });
            balloons.Items.Add(new MenuItem
            {
                Text = "Respect quiet time",
                Clicked = _ => icon.ShowBalloon(new BalloonNotification { Title = "Quiet time balloon", Message = "Not shown in the first hour after a first logon", RespectQuietTime = true })
            });
            balloons.Items.Add(new MenuItem
            {
                Text = "Very long text (truncated)",
                Clicked = _ => icon.ShowBalloon(new BalloonNotification { Title = string.Concat(Enumerable.Repeat("Long title ", 20)), Message = string.Concat(Enumerable.Repeat("Very long message. ", 40)) })
            });

            var mnemonics = new SubmenuItem { Text = "&Mnemonics" };
            mnemonics.Items.AddRange(
            [
                new MenuItem { Text = "&Underlined U (press U)", Clicked = _ => Console.WriteLine("  Mnemonic item clicked") },
                new MenuItem { Text = "Plain ampersand: Save && Exit" },
                new MenuItem { Text = MenuItemBase.EscapeMnemonics("Escaped: Tom & Jerry & Co") }
            ]);

            var dynamicItems = new SubmenuItem { Text = "&Dynamic items (shown disabled while empty)" };
            var addItem = new MenuItem
            {
                Text = "&Add item",
                Clicked = _ => dynamicItems.Items.Add(new MenuItem
                {
                    Text = $"Added item {++addedCount}",
                    Clicked = item => item.Text = $"{item.Text.Split(" (")[0]} (clicked {DateTime.Now:HH:mm:ss})"
                })
            };
            var addFromThreads = new MenuItem
            {
                Text = "Add 5 items from background &threads",
                Clicked = _ => Parallel.For(0, 5, i => dynamicItems.Items.Add(new MenuItem { Text = $"Thread item {i} ({Environment.CurrentManagedThreadId})" }))
            };
            var removeItem = new MenuItem
            {
                Text = "&Remove last item",
                Clicked = _ =>
                {
                    if (dynamicItems.Items.Count > 0) dynamicItems.Items.RemoveAt(dynamicItems.Items.Count - 1);
                }
            };
            var clearItems = new MenuItem { Text = "Cl&ear items", Clicked = _ => dynamicItems.Items.Clear() };

            var waitInHandler = new MenuItem
            {
                Text = "Call &WaitForCompletion inside the click handler (must be refused)",
                Clicked = _ => checker.Throws<InvalidOperationException>("WaitForCompletion is refused on the icon thread", () => icon.WaitForCompletion())
            };

            var exitDispose = new MenuItem
            {
                Text = "Exit via Dispose() inside the click handler",
                Clicked = _ =>
                {
                    exitReason = "Dispose inside click handler";
                    icon.Dispose();
                }
            };
            var exitToken = new MenuItem
            {
                Text = "Exit via cancellation token",
                Clicked = _ =>
                {
                    exitReason = "Cancellation token";
                    cts.Cancel();
                }
            };
            var throwInHandler = new MenuItem
            {
                Text = "Exit by throwing in the click handler (WaitForCompletionAsync must receive it)",
                Clicked = _ =>
                {
                    exitReason = "Exception in click handler";
                    throw new InvalidOperationException(ThrownOnPurpose);
                }
            };

            handler.Items.AddRange(
            [
                status,
                liveUpdates,
                logInteractions,
                SeparatorItem.Instance,
                cycleIcon,
                hide,
                balloons,
                mnemonics,
                dynamicItems,
                addItem,
                addFromThreads,
                removeItem,
                clearItems,
                new MenuItem { Text = "Disabled item", IsDisabled = true },
                waitInHandler,
                SeparatorItem.Instance,
                exitDispose,
                exitToken,
                throwInHandler
            ]);

            using (var timer = new Timer(_ =>
            {
                var uptime = DateTime.Now - startedAt;
                if (liveUpdates.IsChecked) status.Text = $"Uptime: {uptime:hh\\:mm\\:ss}";
            }, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1)))
            {
                try
                {
                    await icon.WaitForCompletionAsync();
                    Console.WriteLine($"Exited via: {exitReason}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Exited via: {exitReason}");

                    if (ex is InvalidOperationException { Message: ThrownOnPurpose }) checker.Pass("The exception from the click handler reached WaitForCompletionAsync");
                    else checker.Fail("Interactive test", ex);
                }
            }

            Console.CancelKeyPress -= onCtrlC;

            checker.Check("Icon is gone after the interactive exit", () =>
            {
                Assert(WaitStopped(icon), "icon still running 2s after exit");
                Assert(icon.NativeWindowHandle == nint.Zero, "window handle still set after the icon stopped");
                ExpectThrows<ObjectDisposedException>(() => icon.SetToolTip("after exit"));
            });
        }
    }

    private static void RunProcessEndingTests()
    {
        if (Console.IsInputRedirected) return;

        Console.WriteLine();
        Console.WriteLine("=== Optional, ends the process ===");
        Console.WriteLine("1 = throw in a click handler while nothing waits: the icon must disappear, then the process must crash");
        Console.WriteLine("2 = Environment.Exit in a click handler without Dispose: the icon must disappear");
        Console.WriteLine("Any other key = quit");

        var key = Console.ReadKey(intercept: true).KeyChar;
        if (key is not ('1' or '2')) return;

        var handler = new DefaultPopupMenuHandler();
        var icon = NotifyIcon.Create(IconSource.FromBytes(TestIcons.GetIcoBytes(StockIconId.Error)), handler); // deliberately never disposed

        handler.Items.Add(key == '1'
            ? new MenuItem { Text = "Throw (the process must crash)", Clicked = _ => throw new InvalidOperationException(ThrownOnPurpose) }
            : new MenuItem { Text = "Environment.Exit without Dispose", Clicked = _ => Environment.Exit(0) });

        icon.SetToolTip("DotTray test: open the menu and click the item");
        Console.WriteLine("Open the menu of the red icon, click its item, then check that no icon is left in the tray");

        Thread.Sleep(Timeout.Infinite); // no WaitForCompletion here: a waiter would receive the exception instead of the process crashing
    }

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
            catch (Exception)
            {
                // stopped because a callback threw, that still counts as stopped
            }

            return true;
        }
    }

    private static async Task<bool> WaitStoppedAsync(NotifyIcon icon)
    {
        using (var timeout = new CancellationTokenSource(StopTimeout))
        {
            try
            {
                await icon.WaitForCompletionAsync(timeout.Token);
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested)
            {
                return false;
            }
            catch (Exception)
            {
                // stopped because a callback threw, that still counts as stopped
            }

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

    private sealed class RightClickBalloonHandler : DefaultPopupMenuHandler
    {
        protected override void ShowContext(NotifyIcon owner, MousePosition mousePosition) => owner.ShowBalloon(new BalloonNotification
        {
            Title = "Right click",
            Message = $"Clicked at {mousePosition.X}, {mousePosition.Y}. Left click opens the menu",
            Icon = BalloonNotificationIcon.User,
            NoSound = true
        });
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

        public void Throws<TException>(string name, Action test) where TException : Exception
            => Check(name, () => ExpectThrows<TException>(test));

        public Task ThrowsAsync<TException>(string name, Func<Task> test) where TException : Exception
            => CheckAsync(name, () => ExpectThrowsAsync<TException>(test));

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
            var passedCount = Volatile.Read(ref passed);
            var failedCount = Volatile.Read(ref failed);

            WriteLine(failedCount == 0 ? ConsoleColor.Green : ConsoleColor.Red, "DONE", $"{passedCount} passed, {failedCount} failed");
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
        public IconSource HandleSource { get; }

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
            HandleSource = IconSource.FromHandle(_handleIcon.Handle);

            All =
            [
                ("file", FileSource),
                ("stream", StreamSource),
                ("bytes", BytesSource),
                ("handle", HandleSource)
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