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

        using (var handler = new DefaultPopupMenuHandler())
        {
            checker.Throws<ArgumentException>("Run rejects an empty id", () => NotifyIcon.Run(icons.FileSource, handler, Guid.Empty));
            checker.Throws<OperationCanceledException>("Run rejects an already cancelled token", () => NotifyIcon.Run(icons.FileSource, handler, new CancellationToken(true)));

            checker.Check("Run, SetIcon with every source, tooltip, visibility, double Dispose", () =>
            {
                var icon = NotifyIcon.Run(icons.FileSource, handler);
                Assert(icon.NativeWindowHandle != nint.Zero, "no window handle after Run");

                foreach (var (_, source) in icons.All) icon.SetIcon(source);

                icon.SetToolTip(new string('x', 500));
                Assert(icon.ToolTip?.Length == NotifyIcon.MaxToolTipLength, $"tooltip length {icon.ToolTip?.Length}");

                icon.Hide();
                Assert(!icon.IsVisible, "still visible after Hide");
                icon.Show();
                Assert(icon.IsVisible, "not visible after Show");

                icon.ShowBalloon(new BalloonNotification { Title = "DotTray test", Message = "Automatic checks are running", NoSound = true });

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
                    var icon = NotifyIcon.Run(icons.FileSource, handler, cts.Token);
                    cts.Cancel();

                    Assert(SpinWait.SpinUntil(() => icon.NativeWindowHandle == nint.Zero, TimeSpan.FromSeconds(2)), "icon still running 2s after cancel");
                    ExpectThrows<ObjectDisposedException>(icon.Show);

                    icon.Dispose();
                }
            });

            await checker.CheckAsync("RunAsync starts and Dispose stops", async () =>
            {
                var icon = await NotifyIcon.RunAsync(icons.StreamSource, handler);
                Assert(icon.NativeWindowHandle != nint.Zero, "no window handle after RunAsync");

                icon.Dispose();
            });

            checker.Check("30 start/stop cycles", () =>
            {
                var watch = Stopwatch.StartNew();

                for (var i = 0; i < 30; i++)
                {
                    using (NotifyIcon.Run(icons.BytesSource, handler)) { }
                }

                Console.WriteLine($"         {watch.ElapsedMilliseconds} ms total");
                Assert(watch.Elapsed < TimeSpan.FromSeconds(15), "took longer than 15s");
            });

            checker.Info("Two running icons with the same fixed id", () =>
            {
                var id = Guid.NewGuid();

                using (NotifyIcon.Run(icons.FileSource, handler, id))
                {
                    try
                    {
                        using (NotifyIcon.Run(icons.FileSource, handler, id)) { }
                        return "second icon was accepted";
                    }
                    catch (InvalidOperationException)
                    {
                        return "second icon was rejected with InvalidOperationException";
                    }
                }
            });
        }

        await checker.CheckAsync("Items can be changed from 8 threads at once", async () =>
        {
            using (var handler = new DefaultPopupMenuHandler())
            using (await NotifyIcon.RunAsync(icons.FileSource, handler))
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
        Console.WriteLine("Exit through one of the two exit items (or Ctrl+C) to finish the test.");

        var exited = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        using (var cts = new CancellationTokenSource())
        using (var handler = new LeftClickBalloonHandler())
        using (var icon = await NotifyIcon.RunAsync(icons.FileSource, handler, cts.Token))
        {
            ConsoleCancelEventHandler onCtrlC = (_, e) =>
            {
                e.Cancel = true;
                cts.Cancel();
                exited.TrySetResult("Ctrl+C");
            };
            Console.CancelKeyPress += onCtrlC;

            var startedAt = DateTime.Now;
            var iconIndex = 0;
            var addedCount = 0;

            icon.SetToolTip($"DotTray test ({icons.All[0].Name})");

            var status = new MenuItem { Text = "Uptime: 00:00:00", IsDisabled = true };
            var liveUpdates = new CheckItem { Text = "Live updates (menu refreshes every second)" };
            var logInteractions = new CheckItem { Text = "Log icon interactions to console", IsChecked = true };

            icon.Interacted += e =>
            {
                if (logInteractions.IsChecked && e.Type != IconInteractionType.MouseMove)
                {
                    Console.WriteLine($"  [{Environment.CurrentManagedThreadId}] {e.Type} at {e.MousePosition.X}, {e.MousePosition.Y}");
                }
            };

            var cycleIcon = new MenuItem
            {
                Text = $"Cycle icon (now: {icons.All[0].Name})",
                Clicked = item =>
                {
                    iconIndex = (iconIndex + 1) % icons.All.Count;
                    var (name, source) = icons.All[iconIndex];

                    icon.SetIcon(source);
                    icon.SetToolTip($"DotTray test ({name})");
                    item.Text = $"Cycle icon (now: {name})";
                }
            };

            var hide = new MenuItem
            {
                Text = "Hide for 3 seconds (Show from a background thread)",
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

            var balloons = new SubmenuItem { Text = "Balloons" };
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
                Text = "Very long text (truncated)",
                Clicked = _ => icon.ShowBalloon(new BalloonNotification { Title = string.Concat(Enumerable.Repeat("Long title ", 20)), Message = string.Concat(Enumerable.Repeat("Very long message. ", 40)) })
            });

            var dynamicItems = new SubmenuItem { Text = "Dynamic items (empty submenu is clickable)" };
            var addItem = new MenuItem
            {
                Text = "Add item",
                Clicked = _ => dynamicItems.Items.Add(new MenuItem
                {
                    Text = $"Added item {++addedCount}",
                    Clicked = item => item.Text = $"{item.Text.Split(" (")[0]} (clicked {DateTime.Now:HH:mm:ss})"
                })
            };
            var addFromThreads = new MenuItem
            {
                Text = "Add 5 items from background threads",
                Clicked = _ => Parallel.For(0, 5, i => dynamicItems.Items.Add(new MenuItem { Text = $"Thread item {i} ({Environment.CurrentManagedThreadId})" }))
            };
            var removeItem = new MenuItem
            {
                Text = "Remove last item",
                Clicked = _ =>
                {
                    if (dynamicItems.Items.Count > 0) dynamicItems.Items.RemoveAt(dynamicItems.Items.Count - 1);
                }
            };
            var clearItems = new MenuItem { Text = "Clear items", Clicked = _ => dynamicItems.Items.Clear() };
            dynamicItems.Clicked = _ => Console.WriteLine("  Empty submenu was clicked like a normal item");

            var exitDispose = new MenuItem
            {
                Text = "Exit via Dispose() inside the click handler",
                Clicked = _ =>
                {
                    icon.Dispose();
                    exited.TrySetResult("Dispose inside click handler");
                }
            };
            var exitToken = new MenuItem
            {
                Text = "Exit via cancellation token",
                Clicked = _ =>
                {
                    cts.Cancel();
                    exited.TrySetResult("Cancellation token");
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
                dynamicItems,
                addItem,
                addFromThreads,
                removeItem,
                clearItems,
                new MenuItem { Text = "Disabled item", IsDisabled = true },
                SeparatorItem.Instance,
                exitDispose,
                exitToken
            ]);

            using (var timer = new Timer(_ =>
            {
                var uptime = DateTime.Now - startedAt;
                if (liveUpdates.IsChecked) status.Text = $"Uptime: {uptime:hh\\:mm\\:ss}";
            }, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1)))
            {
                var reason = await exited.Task;
                Console.WriteLine($"Exited via: {reason}");
            }

            Console.CancelKeyPress -= onCtrlC;

            checker.Check("Icon is gone after the interactive exit", () =>
            {
                Assert(SpinWait.SpinUntil(() => icon.NativeWindowHandle == nint.Zero, TimeSpan.FromSeconds(2)), "icon still running 2s after exit");
                ExpectThrows<ObjectDisposedException>(() => icon.SetToolTip("after exit"));
            });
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

        public void Info(string name, Func<string> test)
        {
            try
            {
                WriteLine(ConsoleColor.Cyan, "INFO", $"{name}: {test()}");
            }
            catch (Exception ex)
            {
                WriteLine(ConsoleColor.Cyan, "INFO", $"{name}: {ex.GetType().Name}: {ex.Message}");
            }
        }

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