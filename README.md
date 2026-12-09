<div align="center">

<img src="https://github.com/BlyZeDev/DotTray/blob/master/icon.png" alt="DotTray Icon" width="128" height="128" />

# DotTray

**A lightweight, customizable and NativeAOT-ready Windows notification icon for .NET 10**

[![NuGet](https://img.shields.io/nuget/v/DotTray?style=for-the-badge&logo=nuget&logoColor=white&logoSize=auto&label=NUGET%20Package&labelColor=%23101010&color=white)](https://www.nuget.org/packages/DotTray)

</div>

---

## Table of Contents

- [Installation](#installation)
- [Quickstart](#quickstart)
- [Features](#features)
- [Icons](#icons)
- [The default popup menu](#the-default-popup-menu)
- [Tooltips, visibility and balloons](#tooltips-visibility-and-balloons)
- [Interaction events](#interaction-events)
- [Lifetime and threading](#lifetime-and-threading)
- [Custom handlers](#custom-handlers)
- [Requirements](#requirements)

---

## Installation

```shell
dotnet add package DotTray
```

## Quickstart

```csharp
using DotTray;
using DotTray.Items;

using (var cts = new CancellationTokenSource())
using (var handler = new DefaultPopupMenuHandler())
{
    handler.Items.Add(new MenuItem { Text = "Exit", Clicked = _ => cts.Cancel() });

    using (var icon = NotifyIcon.Create(IconSource.FromFile("app.ico"), handler, cts.Token))
    {
        icon.SetToolTip("My first tray icon");
        cts.Token.WaitHandle.WaitOne(); // keep the app alive until "Exit" is clicked
    }
}
```

Left- or right-click the icon to open the menu. Keyboard users can also open it with Enter, Space or the Menu key while the icon is focused (Win+B).

## Features

- **NativeAOT and trimming compatible:** no reflection, no runtime code generation.
- **Lightweight:** talks directly to the Win32 shell API. No WinForms, no WPF, no dependencies.
- **Live menu updates:** change, add or remove items from any thread, even while the menu is open.
- **Dark mode:** the native menu follows the Windows theme, also when it is switched while your app runs.
- **Keyboard accessible:** Enter, Space and the Menu key open the menu, access keys (`&File`) work like in every native menu.
- **Changeable icon:** swap the icon at runtime, eg. for status icons.
- **Icons from anywhere:** `.ico` files, streams, byte arrays or existing `HICON`s.
- **Balloon notifications, tooltips, show/hide.**
- **Self-healing:** the icon comes back after an Explorer restart, after sleep, and when the app starts before the taskbar (autostart).
- **Extensible:** derive from the default menu, write a `PopupMenuHandler`, or implement `INotifyIconHandler` yourself.

## Icons

```csharp
// Blocks until the icon is shown
var icon = NotifyIcon.Create(IconSource.FromFile("app.ico"), handler);

// Or asynchronously
var icon = await NotifyIcon.CreateAsync(IconSource.FromFile("app.ico"), handler);

// Change it at any time
icon.SetIcon(IconSource.FromFile("busy.ico"));
```

| Source | Notes |
| --- | --- |
| `IconSource.FromFile(path)` | Re-read every time it is applied. |
| `IconSource.FromStream(stream)` / `FromBytes(data)` | Copied once, the stream is not needed afterwards. |
| `IconSource.FromHandle(hIcon)` | Copied every time it is applied. **You** own the handle and must keep it valid while the source is used. |

Sources are validated when created (`InvalidDataException` for non-`.ico` data) and can be reused, so you can create your status icons once and switch between them.

> [!TIP]
> Use an `.ico` with **16x16, 20x20, 24x24 and 32x32** images in **32-bit color**. DotTray picks the best size for the current display scaling.

### Icon id

Windows remembers user settings like *"always show this icon"* per icon. By default DotTray lets Windows identify the icon by the path of your executable and a number that is unique within your process (the first icon gets 1, the second 2, ...). As long as your app creates its icons in the same order, those settings are kept across restarts. This is the right choice for almost every app.

If you need an identity that doesn't depend on the order of creation, pass a fixed `Guid`:

```csharp
var icon = NotifyIcon.Create(source, handler, new Guid("6f1f6d2a-3c41-4c5e-9a57-2b7f0d6c9e11"), cts.Token);

if (icon.Id is null) Console.WriteLine("Windows refused the id, the icon is identified automatically instead");
```

> [!NOTE]
> Windows binds a fixed id to the path of the executable that first used it ([docs](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/ns-shellapi-notifyicondataw#troubleshooting)) and allows only one icon per id at a time.
> If Windows refuses the id, eg. from another path (Debug and Release builds) or from a second running instance, the icon is still shown, identified automatically, and `icon.Id` is `null`.

## The default popup menu

`DefaultPopupMenuHandler` shows a native Win32 menu built from its `Items`.

| Item | Description |
| --- | --- |
| `MenuItem` | A clickable entry. |
| `CheckItem` | An entry with a check mark. `IsChecked` is toggled automatically before `Clicked` runs. |
| `SubmenuItem` | Opens a nested menu from its own `Items`. It can't be clicked itself and is shown disabled while empty. |
| `SeparatorItem.Instance` | A separator line. |

All entries have `Text` and `IsDisabled`. `MenuItem` and `CheckItem` also have `Clicked` (an `Action<T>` that receives the item itself).

```csharp
var status = new MenuItem { Text = "Status: Idle", IsDisabled = true };
var autoStart = new CheckItem { Text = "Start with Windows", Clicked = item => Console.WriteLine(item.IsChecked) };
var more = new SubmenuItem { Text = "More", Items = { new MenuItem { Text = "About" }, SeparatorItem.Instance, new MenuItem { Text = "Help" } } };

handler.Items.AddRange([status, autoStart, SeparatorItem.Instance, more]);

// Later, from any thread, an open menu is rebuilt in place
status.Text = "Status: Working...";
more.Items.Remove(more.Items[0]);
```

### Access keys

An `&` in `Text` marks the next character as the access key: `"&Open"` underlines the O and pressing O while the menu is open clicks the item. Windows only shows the underline while the keyboard is used, unless *Underline access keys* is turned on in the accessibility settings.

To show a plain `&`, write it twice (`"Save && Exit"`). For text you don't control, like file names, use `MenuItemBase.EscapeMnemonics(text)`.

### Collections

`Items` is a thread-safe `MenuItemCollection` (`Add`, `AddRange`, `Insert`, `Move`, `Remove`, `Clear`, ...). Enumerating it returns a snapshot.

The handler can be shared by several icons. `CloseMenu()` closes an open menu from any thread and `IsOpen` tells you whether it is open.

## Tooltips, visibility and balloons

```csharp
icon.SetToolTip("Hello from the tray!"); // null removes it, truncated to NotifyIcon.MaxToolTipLength
icon.Hide();                              // keeps running, IsVisible is false
icon.Show();

icon.ShowBalloon(new BalloonNotification
{
    Title = "Download finished",       // required, truncated to MaxTitleLength
    Message = "Your file is ready.",   // required and not empty, truncated to MaxMessageLength
    Icon = BalloonNotificationIcon.Info, // None (default), Info, Warning, Error or User (your tray icon)
    NoSound = false,                     // true plays no sound
    Realtime = false,                    // true drops the balloon if it can't be shown right now
    RespectQuietTime = false             // true hides it in the first hour after a user's first logon on a new machine
});
```

Windows 10 and 11 show balloons as toast notifications. `RespectQuietTime` is not Focus Assist or Do Not Disturb, Windows applies those on its own.

## Interaction events

```csharp
icon.Interacted += args =>
{
    if (args.Type is IconInteractionType.BalloonUserClick) Console.WriteLine("Balloon clicked");
};
```

`args.MousePosition` is in screen coordinates.

| Category | `IconInteractionType` values |
| --- | --- |
| **Mouse** | `MouseMove`, `LeftButtonDown`, `LeftButtonUp`, `LeftButtonDoubleClick`, `RightButtonDown`, `RightButtonUp`, `MiddleButtonDown`, `MiddleButtonUp` |
| **Selection / Menu** | `Select`, `KeySelect`, `ContextMenu` |
| **Balloons** | `BalloonShow`, `BalloonHide`, `BalloonTimeout`, `BalloonUserClick` |
| **Hover** | `PopupOpen`, `PopupClose` |

## Lifetime and threading

- `Dispose()` owns the lifetime: it removes the icon and waits until its thread has ended. It can be called multiple times, from any thread, **including from a `Clicked` or `Interacted` callback**. There it returns immediately and the icon is removed once the callback is done.
- Cancelling the optional `CancellationToken` also removes the icon, the same as `Dispose()` without waiting.
- After the icon is stopped, its methods throw `ObjectDisposedException`.
- `Create` / `CreateAsync` throw `InvalidOperationException` if Windows refuses to add the icon at all. Cancelling the token while they wait throws `OperationCanceledException`, the icon is removed again.
- An exception thrown in a callback removes the icon and is then rethrown as an unhandled exception. Catch exceptions in your callbacks if your app should keep running.

> [!IMPORTANT]
> Each icon runs on its own STA thread. `Clicked` callbacks, `Interacted` and all handler methods run on that thread: marshal to your UI thread when touching WPF/WinForms, and move long-running work to a `Task`.
>
> The icon thread is a background thread and doesn't keep your process alive. A tray-only app has to block itself, eg. with `cts.Token.WaitHandle.WaitOne()` like in the [Quickstart](#quickstart). Dispose the icon before your app exits, otherwise Windows shows it until the mouse moves over it.

## Custom handlers

```
INotifyIconHandler              ← full control over every raw interaction
  └── PopupMenuHandler          ← outline for menus / flyouts
        └── DefaultPopupMenuHandler ← the built-in native menu
```

| I want... | Use |
| --- | --- |
| The native menu, but different click behavior | Derive from `DefaultPopupMenuHandler` |
| My own popup window or menu | Derive from `PopupMenuHandler` |
| Every raw interaction (double clicks, middle clicks, ...) | Implement `INotifyIconHandler` |

### Changing the default menu's click behavior

Override `Show` (left click / keyboard select) or `ShowContext` (right click / menu key). Call `OpenMenu` wherever the menu should open:

```csharp
public sealed class MainWindowOnLeftClickHandler : DefaultPopupMenuHandler
{
    private readonly Action _openMainWindow;

    public MainWindowOnLeftClickHandler(Action openMainWindow) => _openMainWindow = openMainWindow;

    // Left click opens the main window, right click still opens the menu
    protected override void Show<THandler>(NotifyIcon<THandler> owner, MousePosition mousePosition) => _openMainWindow();
}
```

### `PopupMenuHandler`

Implement `Show` and `ShowContext`. `ShowToolTip` / `HideToolTip` (hover) are optional. If you use them, call `icon.SetToolTip(null)` so the default tooltip doesn't clash.

```csharp
public sealed class FlyoutHandler : PopupMenuHandler
{
    private readonly MyFlyoutWindow _flyout; // your own UI

    public FlyoutHandler(MyFlyoutWindow flyout) => _flyout = flyout;

    protected override void Show<THandler>(NotifyIcon<THandler> owner, MousePosition mousePosition)
    {
        if (_flyout.IsOpen) _flyout.Close();
        else _flyout.OpenAt(mousePosition.X, mousePosition.Y);
    }

    protected override void ShowContext<THandler>(NotifyIcon<THandler> owner, MousePosition mousePosition) => Show(owner, mousePosition);
}
```

### `INotifyIconHandler`

One method, called for every interaction:

```csharp
public sealed class QuickActionHandler : INotifyIconHandler
{
    public void HandleInteraction<THandler>(NotifyIcon<THandler> owner, NotifyIconInteractedEventArgs args)
        where THandler : class, INotifyIconHandler
    {
        switch (args.Type)
        {
            case IconInteractionType.LeftButtonDoubleClick:
                owner.ShowBalloon(new BalloonNotification { Title = "Hi", Message = "You double-clicked." });
                break;

            case IconInteractionType.ContextMenu:
                owner.Dispose(); // allowed inside a callback
                break;
        }
    }
}
```

`owner.NativeWindowHandle` is the window behind the icon. You can use it as the owner of your own windows, but use it with caution.

## Requirements

- **.NET 10** or newer
- **Windows** (the library uses the Win32 shell API and is annotated with `SupportedOSPlatform("windows")`)

<sub>📝 **Documentation notice:** This README was drafted with AI assistance. All content has been read and tested by me. If you spot an error or something unclear, please [open an issue](https://github.com/BlyZeDev/DotTray/issues).</sub>