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

                foreach (var (_, source) in icons.All) icon.SetIcon(source);

                icon.SetToolTip(new string('x', 500));
                Assert(icon.ToolTip?.Length == NotifyIcon.MaxToolTipLength, $"tooltip length {icon.ToolTip?.Length}");

                icon.Hide();
                Assert(!icon.IsVisible, "still visible after Hide");
                icon.Show();
                Assert(icon.IsVisible, "not visible after Show");

                icon.ShowBalloon(new BalloonNotification { Title = "DotTray test", Message = "Automatic checks are running", NoSound = true, Realtime = true, RespectQuietTime = true });

                icon.Dispose();
                icon.Dispose();

                Assert(icon.NativeWindowHandle == nint.Zero, "window handle still set after Dispose");
                ExpectThrows<ObjectDisposedException>(() => icon.SetToolTip("after dispose"));
                ExpectThrows<ObjectDisposedException>(() => icon.SetIcon(icons.FileSource));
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
                        Assert(await Task.Run(() => WaitStopped(icon)), "icon created before the cancel still running 2s later");
                        Console.WriteLine("         the icon was shown before the cancel arrived and stopped afterwards");
                    }
                    catch (OperationCanceledException)
                    {
                        Console.WriteLine("         waiting was cancelled");
                    }
                }
            });

            await checker.CheckAsync("CreateAsync starts and Dispose stops", async () =>
            {
                var icon = await NotifyIcon.CreateAsync(icons.StreamSource, handler);
                Assert(icon.NativeWindowHandle != nint.Zero, "no window handle after CreateAsync");

                icon.Dispose();
                Assert(icon.NativeWindowHandle == nint.Zero, "window handle still set after Dispose");
            });

            checker.Check("30 start/stop cycles", () =>
            {
                var watch = Stopwatch.StartNew();

                for (var i = 0; i < 30; i++)
                {
                    using (NotifyIcon.Create(icons.BytesSource, handler)) { }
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

            checker.Check("Several icons without an id run at the same time", () =>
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
        Console.WriteLine("Right click the tray icon for the menu, left click shows a balloon.");
        Console.WriteLine("Keyboard: Win+B, arrow keys to the icon, Enter or Space = left click, Shift+F10 = menu, Esc in the menu returns the focus to the tray.");
        Console.WriteLine("Switch Windows between light and dark mode while this runs, the menu has to follow.");
        Console.WriteLine("Exit through one of the exit items (or Ctrl+C) to finish the test.");

        var exitReason = "unknown";

        using (var cts = new CancellationTokenSource())
        using (var handler = new LeftClickBalloonHandler())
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

            var exitDispose = new MenuItem
            {
                Text = "Exit via Dispose() inside the click handler",
                Clicked = _ =>
                {
                    exitReason = "Dispose inside click handler";
                    icon.Dispose();

                    // Dispose doesn't cancel the token, which is what keeps this test running
                    cts.Cancel();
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
                Text = "Throw in click handler (crashes the test, icon must disappear first)",
                Clicked = _ =>
                {
                    checker.PrintSummary();
                    throw new InvalidOperationException("Thrown on purpose by the DotTray test");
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
                // A tray-only application keeps running like this, the icon thread doesn't keep the process alive
                await Task.Run(cts.Token.WaitHandle.WaitOne);
                Console.WriteLine($"Exited via: {exitReason}");
            }

            Console.CancelKeyPress -= onCtrlC;

            checker.Check("Icon is gone after the interactive exit", () =>
            {
                Assert(WaitStopped(icon), "icon still running 2s after exit");
                ExpectThrows<ObjectDisposedException>(() => icon.SetToolTip("after exit"));
            });
        }
    }

    private static bool WaitStopped<THandler>(NotifyIcon<THandler> icon) where THandler : class, INotifyIconHandler
        => SpinWait.SpinUntil(() => icon.NativeWindowHandle == nint.Zero, StopTimeout);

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

    private sealed class LeftClickBalloonHandler : DefaultPopupMenuHandler
    {
        protected override void Show<THandler>(NotifyIcon<THandler> owner, MousePosition mousePosition)
            => owner.ShowBalloon(new BalloonNotification
            {
                Title = "Left click",
                Message = $"Clicked at {mousePosition.X}, {mousePosition.Y}. Right click opens the menu",
                Icon = BalloonNotificationIcon.User,
                NoSound = true
            });
    }

    private sealed class Checker
    {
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

        public void PrintSummary()
        {
            var color = failed == 0 ? ConsoleColor.Green : ConsoleColor.Red;
            WriteLine(color, "DONE", $"{passed} passed, {failed} failed");
        }

        private void Pass(string name)
        {
            passed++;
            WriteLine(ConsoleColor.Green, "PASS", name);
        }

        private void Fail(string name, Exception ex)
        {
            failed++;
            WriteLine(ConsoleColor.Red, "FAIL", $"{name}: {ex.GetType().Name}: {ex.Message}");
        }

        private static void WriteLine(ConsoleColor color, string label, string text)
        {
            var previous = Console.ForegroundColor;

            Console.ForegroundColor = color;
            Console.Write($"  {label} ");
            Console.ForegroundColor = previous;
            Console.WriteLine(text);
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

        private static byte[] GetIcoBytes(StockIconId id)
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