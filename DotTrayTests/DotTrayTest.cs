namespace DotTrayTests;

using DotTray;
using DotTray.Items;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing;
using static DotTrayTests.Checker;

public static class DotTrayTest
{
    private const string ThrownOnPurpose = "Thrown on purpose by the DotTray test";

    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan CallbackTimeout = TimeSpan.FromSeconds(2);

    public static async Task TestAsync()
    {
        using (var icons = new TestIcons())
        {
            var checker = new Checker();

            Console.WriteLine("=== Automatic checks ===");
            RunValueChecks(checker, icons);
            await RunIconChecksAsync(checker, icons);
            await RunCallbackChecksAsync(checker, icons);
            await RunMenuHandlerChecksAsync(checker, icons);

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
        checker.Throws<InvalidDataException>("IconSource.FromBytes rejects an .ico without images", () => IconSource.FromBytes([0, 0, 1, 0, 0, 0]));
        checker.Throws<FileNotFoundException>("IconSource.FromFile rejects a missing file", () => IconSource.FromFile("does-not-exist.ico"));
        checker.Throws<ArgumentException>("IconSource.FromHandle rejects a zero handle", () => IconSource.FromHandle(nint.Zero));
        checker.Throws<ArgumentException>("IconSource.FromStream rejects a stream that can't be read", () =>
        {
            var closed = new MemoryStream();
            closed.Dispose();
            IconSource.FromStream(closed);
        });
        checker.Throws<ArgumentOutOfRangeException>("IconSource.CreateHandle rejects a size of 0", () => icons.BytesSource.CreateHandle(0));

        checker.Check("IconSource.CreateHandle works for every source and size", () =>
        {
            foreach (var (name, source) in icons.All)
            {
                foreach (var size in (int[])[16, 20, 24, 32, 48, 256])
                {
                    var handle = source.CreateHandle(size);
                    Assert(handle != nint.Zero, $"{name} returned no handle for {size}");
                    TestAssets.DestroyIcon(handle);
                }
            }
        });

        checker.Check("A multi-size .ico with PNG images is accepted from bytes, a stream and a file", () =>
        {
            var data = TestAssets.MultiSizeIco();

            using (var stream = new MemoryStream(data))
            {
                Assert(IconSource.FromBytes(data).Data.Length == data.Length, "FromBytes");
                Assert(IconSource.FromStream(stream).Data.Length == data.Length, "FromStream");
            }

            Assert(icons.MultiSizeFileSource.FilePath.Length > 0, "FromFile");
        });

        checker.Check("BalloonNotification validates, truncates and defaults", () =>
        {
            ExpectThrows<ArgumentException>(() => new BalloonNotification { Title = "Title", Message = "" });
            ExpectThrows<ArgumentOutOfRangeException>(() => new BalloonNotification { Title = "Title", Message = "Message", Icon = (BalloonNotificationIcon)99 });

            var balloon = new BalloonNotification { Title = new string('t', 500), Message = new string('m', 1000) };
            Assert(balloon.Title.Length == BalloonNotification.MaxTitleLength && balloon.Message.Length == BalloonNotification.MaxMessageLength, "not truncated");
            Assert(balloon.Icon == BalloonNotificationIcon.None && !balloon.NoSound && !balloon.RespectQuietTime && !balloon.Realtime, "an option is not off by default");
        });

        checker.Check("MousePosition and IconBounds", () =>
        {
            var position = new MousePosition(-5, 7);
            var bounds = new IconBounds(10, 20, 34, 44);

            Assert(position.X == -5 && position.Y == 7, "MousePosition");
            Assert(bounds.Width == 24 && bounds.Height == 24 && !bounds.IsEmpty && new IconBounds(5, 5, 5, 9).IsEmpty, "IconBounds");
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

        checker.Check("Items can be set with a collection initializer", () =>
        {
            using (var handler = new DefaultPopupMenuHandler { Items = { new MenuItem { Text = "A" }, SeparatorItem.Instance, new CheckItem { Text = "B", IsChecked = true } } })
            {
                Assert(handler.Items.Count == 3 && handler.Items[2] is CheckItem { IsChecked: true }, "unexpected items");
            }
        });

        checker.Check("A submenu can't contain itself or its parent", () =>
        {
            var outer = new SubmenuItem { Text = "Outer" };
            var inner = new SubmenuItem { Text = "Inner" };
            outer.Items.Add(inner);

            ExpectThrows<InvalidOperationException>(() => outer.Items.Add(outer));
            ExpectThrows<InvalidOperationException>(() => inner.Items.Add(outer));
            ExpectThrows<InvalidOperationException>(() => inner.Items.Insert(0, outer));

            new SubmenuItem().Items.Add(inner);
        });

        checker.Check("INotifyIconHandler.None exists", () => Assert(INotifyIconHandler.None is not null, "no handler"));
    }

    private static async Task RunIconChecksAsync(Checker checker, TestIcons icons)
    {
        using (var handler = new DefaultPopupMenuHandler())
        {
            checker.Throws<ArgumentException>("Create rejects an empty id", () => NotifyIcon.Create(icons.FileSource, handler, Guid.Empty));
            checker.Throws<OperationCanceledException>("Create rejects a cancelled token", () => NotifyIcon.Create(icons.FileSource, handler, new CancellationToken(true)));
            await checker.ThrowsAsync<OperationCanceledException>("CreateAsync rejects a cancelled token", () => NotifyIcon.CreateAsync(icons.FileSource, handler, new CancellationToken(true)));

            checker.Check("A running icon: every source, tooltip, visibility, bounds, focus, balloons, double Dispose", () =>
            {
                var icon = NotifyIcon.Create(icons.FileSource, handler);
                Assert(icon.NativeWindowHandle != nint.Zero && icon.Id is null && ReferenceEquals(icon.Handler, handler) && icon.IsVisible, "unexpected state after Create");

                foreach (var (_, source) in icons.All) icon.SetIcon(source);

                icon.SetToolTip(new string('x', 500));
                Assert(icon.ToolTip?.Length == NotifyIcon.MaxToolTipLength, $"tooltip length {icon.ToolTip?.Length}");
                icon.SetToolTip(null);
                Assert(icon.ToolTip is null, "tooltip not removed");

                icon.Hide();
                Assert(!icon.IsVisible && !icon.TryGetBounds(out _), "still visible after Hide");
                icon.Show();
                Assert(icon.IsVisible, "not visible after Show");

                if (icon.TryGetBounds(out var bounds)) Assert(!bounds.IsEmpty, "empty bounds");
                else Info("no bounds, the icon is probably in the hidden icons");

                icon.ReturnFocus();

                foreach (var kind in Enum.GetValues<BalloonNotificationIcon>())
                {
                    icon.ShowBalloon(new BalloonNotification { Title = "DotTray test", Message = $"{kind}, replaced by the next one", Icon = kind, NoSound = true, Realtime = true });
                }

                icon.Dispose();
                icon.Dispose();

                ExpectThrows<ObjectDisposedException>(() => icon.SetToolTip("after dispose"));
                ExpectThrows<ObjectDisposedException>(() => icon.SetIcon(icons.BytesSource));
                ExpectThrows<ObjectDisposedException>(icon.Show);
                Assert(!icon.TryGetBounds(out _), "bounds after Dispose");
                icon.ReturnFocus();

                Assert(WaitStopped(icon) && icon.NativeWindowHandle == nint.Zero, "icon still running 2s after Dispose");
            });

            checker.Check("Cancelling the creation token after the icon is shown has no effect", () =>
            {
                using (var cts = new CancellationTokenSource())
                {
                    var icon = NotifyIcon.Create(icons.FileSource, handler, cts.Token);
                    cts.Cancel();

                    Thread.Sleep(300);
                    Assert(icon.NativeWindowHandle != nint.Zero, "the icon stopped after the token was cancelled");
                    icon.SetToolTip("still running");

                    icon.Dispose();
                    Assert(WaitStopped(icon), "icon still running 2s after Dispose");
                }
            });

            await checker.CheckAsync("Cancelling during the creation never leaves an icon behind", async () =>
            {
                var id = Guid.NewGuid();
                var cancelled = 0;

                for (var i = 0; i < 20; i++)
                {
                    using (var cts = new CancellationTokenSource())
                    {
                        var creating = NotifyIcon.CreateAsync(icons.BytesSource, handler, id, cts.Token);
                        if (i % 2 == 1) await Task.Delay(i);
                        cts.Cancel();

                        try
                        {
                            var icon = await creating;
                            icon.Dispose();
                            Assert(WaitStopped(icon), $"cycle {i}: icon still running 2s after Dispose");
                        }
                        catch (OperationCanceledException)
                        {
                            cancelled++;
                        }
                    }
                }

                using (var probe = await NotifyIcon.CreateAsync(icons.BytesSource, handler, id))
                {
                    Assert(probe.Id == id, "an icon with the id was left behind, the probe fell back to a number");
                }

                Info($"{cancelled} of 20 creations were cancelled");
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

                Info($"{watch.ElapsedMilliseconds} ms total");
            });

            await checker.CheckAsync("8 icons created in parallel all run and stop", async () =>
            {
                var created = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => NotifyIcon.CreateAsync(icons.BytesSource, handler))));

                Assert(created.All(icon => icon.NativeWindowHandle != nint.Zero), "an icon is not running");
                Assert(created.Select(icon => icon.NativeWindowHandle).Distinct().Count() == created.Length, "two icons share a window");

                foreach (var icon in created) icon.Dispose();
                Assert(created.All(WaitStopped), "an icon still runs 2s after Dispose");
            });

            checker.Check("A fixed id is used, a second icon with the same id falls back", () =>
            {
                var id = Guid.NewGuid();

                using (var first = NotifyIcon.Create(icons.FileSource, handler, id))
                using (var second = NotifyIcon.Create(icons.FileSource, handler, id))
                {
                    Assert(first.Id == id, $"first icon has Id {first.Id?.ToString() ?? "null"}");
                    Assert(TestAssets.IconExists(first.NativeWindowHandle, id), "Windows doesn't know the first icon");
                    Assert(second.Id is null && second.NativeWindowHandle != nint.Zero, "second icon kept the id or is not running");
                }
            });

            checker.Check("Disposing and recreating with the same id keeps the new icon", () =>
            {
                var id = Guid.NewGuid();

                for (var i = 0; i < 10; i++)
                {
                    var old = NotifyIcon.Create(icons.FileSource, handler, id);
                    old.SetToolTip("queued before Dispose");
                    old.Dispose();

                    using (var recreated = NotifyIcon.Create(icons.BytesSource, handler, id))
                    {
                        Assert(WaitStopped(old), $"cycle {i}: the old icon still runs");
                        Assert(recreated.Id == id, $"cycle {i}: the new icon lost the id");
                        Assert(TestAssets.IconExists(recreated.NativeWindowHandle, id), $"cycle {i}: the old icon thread removed the new icon");
                    }
                }
            });
        }
    }

    private static async Task RunCallbackChecksAsync(Checker checker, TestIcons icons)
    {
        await checker.CheckAsync("Interactions reach Interacted first, then the matching PopupMenuHandler method, on the icon thread", async () =>
        {
            var handler = new RecordingHandler();

            using (var icon = await NotifyIcon.CreateAsync(icons.FileSource, handler))
            {
                var threads = new ConcurrentBag<string?>();

                icon.Interacted += args =>
                {
                    threads.Add(Thread.CurrentThread.Name);
                    handler.Calls.Enqueue($"Interacted {args.Type}");
                };

                IconInteractionType[] simulated =
                [
                    IconInteractionType.Select,
                    IconInteractionType.KeySelect,
                    IconInteractionType.ContextMenu,
                    IconInteractionType.PopupOpen,
                    IconInteractionType.PopupClose,
                    IconInteractionType.MouseMove,
                    IconInteractionType.LeftButtonDoubleClick
                ];

                foreach (var type in simulated) TestAssets.SimulateInteraction(icon, type, -120, 340);

                Assert(WaitUntil(() => handler.Calls.Count >= 12, CallbackTimeout), $"only {handler.Calls.Count} calls arrived");

                string[] expected =
                [
                    "Interacted Select", "Show fromKeyboard=False at -120,340",
                    "Interacted KeySelect", "Show fromKeyboard=True at -120,340",
                    "Interacted ContextMenu", "ShowContext at -120,340",
                    "Interacted PopupOpen", "ShowToolTip at -120,340",
                    "Interacted PopupClose", "HideToolTip at -120,340",
                    "Interacted MouseMove",
                    "Interacted LeftButtonDoubleClick"
                ];

                var actual = handler.Calls.ToArray();
                Assert(actual.SequenceEqual(expected), $"got: {string.Join(" | ", actual)}");
                Assert(threads.All(name => name?.StartsWith(nameof(NotifyIcon), StringComparison.Ordinal) == true), "a callback ran on another thread");
            }
        });

        await checker.CheckAsync("A throwing callback reaches UnhandledException on the icon thread, Handled keeps the icon running", async () =>
        {
            using (var icon = await NotifyIcon.CreateAsync(icons.FileSource, INotifyIconHandler.None))
            {
                Exception? reported = null;
                string? thread = null;

                icon.Interacted += _ => throw new InvalidOperationException(ThrownOnPurpose);
                icon.UnhandledException += args =>
                {
                    reported = args.Exception;
                    thread = Thread.CurrentThread.Name;
                    args.Handled = true;
                };

                TestAssets.SimulateInteraction(icon, IconInteractionType.Select);

                Assert(WaitUntil(() => Volatile.Read(ref reported) is not null, CallbackTimeout), "UnhandledException was not raised");
                Assert(reported is InvalidOperationException { Message: ThrownOnPurpose }, "wrong exception");
                Assert(thread?.StartsWith(nameof(NotifyIcon), StringComparison.Ordinal) == true, "raised on another thread");

                Thread.Sleep(200);
                Assert(icon.NativeWindowHandle != nint.Zero, "the icon stopped although the exception was handled");
            }
        });

        await checker.CheckAsync("WaitForCompletion is refused inside a callback", async () =>
        {
            using (var icon = await NotifyIcon.CreateAsync(icons.FileSource, INotifyIconHandler.None))
            {
                Exception? thrown = null;
                var done = false;

                icon.Interacted += _ =>
                {
                    try
                    {
                        icon.WaitForCompletion();
                    }
                    catch (Exception ex)
                    {
                        thrown = ex;
                    }

                    Volatile.Write(ref done, true);
                };

                TestAssets.SimulateInteraction(icon, IconInteractionType.Select);

                Assert(WaitUntil(() => Volatile.Read(ref done), CallbackTimeout), "the callback did not run");
                Assert(thrown is InvalidOperationException, $"got {thrown?.GetType().Name ?? "nothing"}");
            }
        });

        await checker.CheckAsync("Dispose inside a callback removes the icon and stops its thread", async () =>
        {
            var icon = await NotifyIcon.CreateAsync(icons.FileSource, INotifyIconHandler.None);
            icon.Interacted += _ => icon.Dispose();

            TestAssets.SimulateInteraction(icon, IconInteractionType.Select);

            Assert(WaitStopped(icon) && icon.NativeWindowHandle == nint.Zero, "icon still running 2s after Dispose in a callback");
        });

        await checker.CheckAsync("Recreating an icon with the same id inside its own callback keeps the new icon", async () =>
        {
            var id = Guid.NewGuid();
            var old = await NotifyIcon.CreateAsync(icons.FileSource, INotifyIconHandler.None, id);
            NotifyIcon? recreated = null;

            old.Interacted += _ =>
            {
                old.SetToolTip("queued before Dispose");
                old.ShowBalloon(new BalloonNotification { Title = "Queued", Message = "Must not reach the new icon", NoSound = true, Realtime = true });
                old.Dispose();

                Volatile.Write(ref recreated, NotifyIcon.Create(icons.BytesSource, INotifyIconHandler.None, id));
            };

            TestAssets.SimulateInteraction(old, IconInteractionType.Select);

            Assert(WaitStopped(old), "the old icon still runs");
            Assert(WaitUntil(() => Volatile.Read(ref recreated) is not null, CallbackTimeout), "the new icon was not created");

            using (recreated)
            {
                Assert(recreated!.Id == id, "the new icon lost the id");
                Assert(TestAssets.IconExists(recreated.NativeWindowHandle, id), "the old icon thread removed the new icon");
            }
        });
    }

    private static async Task RunMenuHandlerChecksAsync(Checker checker, TestIcons icons)
    {
        checker.Check("Close and Dispose of a handler without an open menu do nothing", () =>
        {
            var unused = new DefaultPopupMenuHandler();
            unused.Close();
            unused.Dispose();
            unused.Dispose();
            unused.Close();

            Assert(!unused.IsOpen, "IsOpen without a menu");
        });

        await checker.CheckAsync("RunMenu is refused off the icon thread, Open is refused after Dispose", async () =>
        {
            var handler = new ExposedHandler();

            using (var icon = await NotifyIcon.CreateAsync(icons.FileSource, handler))
            {
                ExpectThrows<InvalidOperationException>(() => handler.RunOutsideTheIconThread(icon));

                handler.Dispose();
                ExpectThrows<ObjectDisposedException>(() => handler.Open(icon));
            }
        });

        await checker.CheckAsync("Open from another thread and Close from another thread", async () =>
        {
            using (var handler = new DefaultPopupMenuHandler { Items = { new MenuItem { Text = "Opened by the automatic checks" } } })
            using (var icon = await NotifyIcon.CreateAsync(icons.FileSource, handler))
            {
                handler.Open(icon);
                handler.Open(icon, new MousePosition(200, 200));

                await Task.Delay(500);
                Info(handler.IsOpen ? "the menu opened" : "the menu did not open, Windows refused the focus");

                handler.Close();
                Assert(WaitUntil(() => !handler.IsOpen, StopTimeout), "the menu is still open 2s after Close");
            }
        });

        await checker.CheckAsync("An open menu stays open while its items change quickly", async () =>
        {
            using (var handler = new DefaultPopupMenuHandler { Items = { new MenuItem { Text = "Refreshed by the automatic checks" } } })
            using (var icon = await NotifyIcon.CreateAsync(icons.FileSource, handler))
            {
                handler.Open(icon);
                await Task.Delay(500);

                SkipIf(!handler.IsOpen, "Windows refused the focus, run the interactive stress item instead");

                var closedEarly = false;
                var watch = Stopwatch.StartNew();

                for (var i = 0; watch.Elapsed < TimeSpan.FromSeconds(2); i++)
                {
                    var item = new MenuItem { Text = $"Refresh {i}" };
                    handler.Items.Add(item);
                    handler.Items.Remove(item);

                    if (!handler.IsOpen) closedEarly = true;
                    await Task.Delay(i % 3);
                }

                handler.Close();

                Assert(!closedEarly, "the menu closed by itself while refreshing");
                Assert(WaitUntil(() => !handler.IsOpen, StopTimeout), "the menu is still open 2s after Close");
            }
        });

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
        Console.WriteLine("Keyboard: Win+B, arrow keys to the icon, Enter: the menu opens with its first item selected. Esc in the menu returns the focus to the tray.");
        Console.WriteLine("Switch Windows between light and dark mode, also while the menu is open: the next menu follows the taskbar theme.");
        Console.WriteLine("Finish through one of the exit items or Ctrl+C.");

        var exitReason = "unknown";

        using (var handler = new TestHandler())
        using (var icon = await NotifyIcon.CreateAsync(icons.FileSource, handler))
        {
            ConsoleCancelEventHandler onCtrlC = (_, e) =>
            {
                e.Cancel = true;
                exitReason = "Ctrl+C";
                icon.Dispose();
            };
            Console.CancelKeyPress += onCtrlC;

            var startedAt = DateTime.Now;
            var iconIndex = 0;
            var added = 0;

            icon.SetToolTip("DotTray test");
            icon.Interacted += e =>
            {
                if (e.Type is not IconInteractionType.MouseMove) Console.WriteLine($"  [{Thread.CurrentThread.Name}] {e.Type} at {e.MousePosition.X}, {e.MousePosition.Y}");
            };

            var status = new MenuItem { Text = "Uptime: 00:00:00", IsDisabled = true };
            var liveUpdates = new CheckItem { Text = "&Live updates (refreshes every second, the open menu stays open)" };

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
                new MenuItem
                {
                    Text = "Multi-size .ico, change the display scale: the color must match the size",
                    Clicked = _ =>
                    {
                        icon.SetIcon(icons.MultiSizeFileSource);
                        Console.WriteLine($"  Multi-size icon: {TestAssets.FrameColorLegend}");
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
                    Clicked = _ =>
                    {
                        icon.Hide();
                        Task.Delay(3000).ContinueWith(_ =>
                        {
                            try
                            {
                                icon.Show();
                            }
                            catch (ObjectDisposedException) { }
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
                    Text = "&Stress: change the dynamic items every 20 ms for 10 seconds, keep the menu open meanwhile",
                    Clicked = _ => Task.Run(async () =>
                    {
                        var watch = Stopwatch.StartNew();

                        for (var i = 0; watch.Elapsed < TimeSpan.FromSeconds(10); i++)
                        {
                            dynamicItems.Items.Add(new MenuItem { Text = $"Stress {i}" });
                            if (dynamicItems.Items.Count > 5) dynamicItems.Items.RemoveAt(0);

                            await Task.Delay(20);
                        }

                        Console.WriteLine("  Stress finished, the menu must not have closed by itself");
                    })
                },
                SeparatorItem.Instance,
                new MenuItem { Text = "&Underlined U, press U" },
                new MenuItem { Text = MenuItemBase.EscapeMnemonics("Escaped: Tom & Jerry") },
                new MenuItem { Text = "Disabled item", IsDisabled = true }
            ]);

            var opening = new SubmenuItem { Text = "&Open and close" };
            opening.Items.AddRange(
            [
                new MenuItem
                {
                    Text = "Open again via Open(owner) after 2 seconds, at the cursor",
                    Clicked = _ => Task.Delay(2000).ContinueWith(_ => handler.Open(icon))
                },
                new MenuItem
                {
                    Text = "Open again via Open(owner, position) after 2 seconds, at 200, 200",
                    Clicked = _ => Task.Delay(2000).ContinueWith(_ => handler.Open(icon, new MousePosition(200, 200)))
                },
                new MenuItem
                {
                    Text = "Close the menu from another thread, open it again within 3 seconds",
                    Clicked = _ => Task.Delay(3000).ContinueWith(_ =>
                    {
                        Console.WriteLine($"  Close() while IsOpen: {handler.IsOpen}");
                        handler.Close();
                    })
                }
            ]);

            var exits = new SubmenuItem { Text = "E&xit" };
            exits.Items.AddRange(
            [
                new MenuItem
                {
                    Text = "WaitForCompletion in the click handler (must be refused, keeps running)",
                    Clicked = _ => checker.Throws<InvalidOperationException>("WaitForCompletion is refused in a click handler", () => icon.WaitForCompletion())
                },
                SeparatorItem.Instance,
                new MenuItem { Text = "Via &Dispose in the click handler", Clicked = _ => { exitReason = "Dispose"; icon.Dispose(); } },
                new MenuItem { Text = "&Throw (UnhandledException handles it, the icon keeps running)", Clicked = _ => throw new InvalidOperationException(ThrownOnPurpose) }
            ]);

            icon.UnhandledException += args =>
            {
                if (args.Exception is not InvalidOperationException { Message: ThrownOnPurpose }) return;

                checker.Pass("The exception from the click handler reached UnhandledException on the icon thread");
                args.Handled = true;
            };

            handler.Items.AddRange([status, liveUpdates, SeparatorItem.Instance, iconMenu, balloons, itemsMenu, opening, SeparatorItem.Instance, exits]);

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
        Console.WriteLine("1 = throw in a click handler that UnhandledException doesn't handle: the icon must disappear, then the process crashes");
        Console.WriteLine("2 = Environment.Exit in a click handler without Dispose: the icon must disappear");
        Console.WriteLine("3 = throw on a background thread that has nothing to do with the icon: the icon must disappear, then the process crashes");
        Console.WriteLine("Any other key = quit");

        var key = Console.ReadKey(intercept: true).KeyChar;
        if (key is not ('1' or '2' or '3')) return;

        var handler = new DefaultPopupMenuHandler();
        var icon = NotifyIcon.Create(IconSource.FromBytes(TestAssets.StockIco(StockIconId.Error)), handler);

        handler.Items.Add(key switch
        {
            '1' => new MenuItem { Text = "Throw (the process crashes)", Clicked = _ => throw new InvalidOperationException(ThrownOnPurpose) },
            '2' => new MenuItem { Text = "Environment.Exit without Dispose", Clicked = _ => Environment.Exit(0) },
            _ => new MenuItem { Text = "Throw on a background thread (the process crashes)", Clicked = _ => new Thread(() => throw new InvalidOperationException(ThrownOnPurpose)).Start() }
        });

        icon.SetToolTip("DotTray test: open the menu and click the item");
        Console.WriteLine("Open the menu of the red icon, click its item, then check that no icon is left in the tray");

        Thread.Sleep(Timeout.Infinite);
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

            return true;
        }
    }

    private sealed class RecordingHandler : PopupMenuHandler
    {
        public ConcurrentQueue<string> Calls { get; } = new ConcurrentQueue<string>();

        protected override void Show(NotifyIcon owner, MousePosition mousePosition, bool fromKeyboard) => Calls.Enqueue($"Show fromKeyboard={fromKeyboard} at {mousePosition.X},{mousePosition.Y}");

        protected override void ShowContext(NotifyIcon owner, MousePosition mousePosition, bool fromKeyboard) => Calls.Enqueue($"ShowContext at {mousePosition.X},{mousePosition.Y}");

        protected override void ShowToolTip(NotifyIcon owner, MousePosition mousePosition) => Calls.Enqueue($"ShowToolTip at {mousePosition.X},{mousePosition.Y}");

        protected override void HideToolTip(NotifyIcon owner, MousePosition mousePosition) => Calls.Enqueue($"HideToolTip at {mousePosition.X},{mousePosition.Y}");
    }

    private sealed class ExposedHandler : DefaultPopupMenuHandler
    {
        public void RunOutsideTheIconThread(NotifyIcon owner) => RunMenu(owner, default);
    }

    private sealed class TestHandler : DefaultPopupMenuHandler
    {
        protected override void HandleInteraction(NotifyIcon owner, NotifyIconInteractedEventArgs args)
        {
            if (args.Type == IconInteractionType.LeftButtonDoubleClick) Console.WriteLine("  Handler: double click");

            base.HandleInteraction(owner, args);
        }

        protected override void Show(NotifyIcon owner, MousePosition mousePosition, bool fromKeyboard)
        {
            Console.WriteLine($"  Handler: Show, from the keyboard: {fromKeyboard}");
            base.Show(owner, mousePosition, fromKeyboard);
        }

        protected override void ShowContext(NotifyIcon owner, MousePosition mousePosition, bool fromKeyboard) => owner.ShowBalloon(new BalloonNotification
        {
            Title = "Right click",
            Message = $"Clicked at {mousePosition.X}, {mousePosition.Y}. Left click or Enter opens the menu",
            Icon = BalloonNotificationIcon.User,
            NoSound = true
        });

        protected override void ShowToolTip(NotifyIcon owner, MousePosition mousePosition) => Console.WriteLine($"  Handler: show a custom tooltip at {mousePosition.X}, {mousePosition.Y}");

        protected override void HideToolTip(NotifyIcon owner, MousePosition mousePosition) => Console.WriteLine("  Handler: hide the custom tooltip");
    }

    private sealed class TestIcons : IDisposable
    {
        private readonly Icon _handleIcon;
        private readonly string _filePath;
        private readonly string _multiSizePath;

        public FileIconSource FileSource { get; }

        public FileIconSource MultiSizeFileSource { get; }

        public DataIconSource StreamSource { get; }

        public DataIconSource BytesSource { get; }

        public IReadOnlyList<(string Name, IconSource Source)> All { get; }

        public TestIcons()
        {
            _filePath = TestAssets.WriteTempFile(TestAssets.StockIco(StockIconId.Application), ".ico");
            FileSource = IconSource.FromFile(_filePath);

            _multiSizePath = TestAssets.WriteTempFile(TestAssets.MultiSizeIco(), ".ico");
            MultiSizeFileSource = IconSource.FromFile(_multiSizePath);

            using (var stream = new MemoryStream(TestAssets.StockIco(StockIconId.Info)))
            {
                StreamSource = IconSource.FromStream(stream);
            }

            BytesSource = IconSource.FromBytes(TestAssets.StockIco(StockIconId.Warning));

            _handleIcon = SystemIcons.GetStockIcon(StockIconId.Shield, StockIconOptions.SmallIcon);

            All =
            [
                ("file", FileSource),
                ("stream", StreamSource),
                ("bytes", BytesSource),
                ("handle", IconSource.FromHandle(_handleIcon.Handle)),
                ("multi-size file", MultiSizeFileSource),
                ("multi-size bytes", IconSource.FromBytes(TestAssets.MultiSizeIco()))
            ];
        }

        public void Dispose()
        {
            _handleIcon.Dispose();

            foreach (var path in (string[])[_filePath, _multiSizePath])
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}