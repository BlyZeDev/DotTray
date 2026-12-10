<div align="center">

<img src="https://raw.githubusercontent.com/BlyZeDev/DotTray/master/icon.png" alt="DotTray Icon" width="128" height="128" />

# DotTray

**A lightweight, NativeAOT-ready Windows tray icon for .NET 10**

[![NuGet](https://img.shields.io/nuget/v/DotTray?style=for-the-badge&logo=nuget&logoColor=white&logoSize=auto&label=NUGET%20Package&labelColor=%23101010&color=white)](https://www.nuget.org/packages/DotTray)

</div>

---

## Installation

```shell
dotnet add package DotTray
```

## Quickstart

```csharp
using DotTray;
using DotTray.Items;

using var handler = new DefaultPopupMenuHandler();
using var icon = NotifyIcon.Create(IconSource.FromFile("app.ico"), handler);

icon.SetToolTip("My first tray icon");
handler.Items.Add(new MenuItem { Text = "Exit", Clicked = _ => icon.Dispose() });

icon.WaitForCompletion(); // keeps a tray-only app alive until "Exit" is clicked
```

Left or right click the icon to open the menu. Keyboard users can open it with Enter, Space or the Menu key (Win+B focuses the tray).

## Features

- **NativeAOT and trimming compatible.** No WinForms, no WPF, no dependencies.
- **Live menu:** change items from any thread, even while the menu is open.
- **Dark mode** that follows the Windows theme.
- **Keyboard accessible**, including access keys like `&File`.
- **Self-healing:** the icon comes back after an Explorer restart, after sleep and when your app starts before the taskbar.
- **Balloons, tooltips, show/hide** and changing the icon at runtime.

## Icons

```csharp
var busy = IconSource.FromFile("busy.ico"); // or FromStream, FromBytes, FromHandle
icon.SetIcon(busy);
```

| Source | Notes |
| --- | --- |
| `FromFile(path)` | Re-read every time it is applied |
| `FromStream(stream)` / `FromBytes(data)` | Copied once |
| `FromHandle(hIcon)` | You own the handle and keep it valid while the source is used |

Sources are validated when created and can be reused, so create your status icons once and switch between them.

> [!TIP]
> Use an `.ico` with **16, 20, 24 and 32 px** images in **32-bit color**. DotTray picks the best size for the display scaling.

**Icon id:** Windows remembers settings like *"always show this icon"* per icon. By default DotTray identifies an icon by your executable's path and its creation order, which keeps those settings across restarts as long as you create your icons in the same order. If you need a fixed identity, pass a `Guid` to `Create`. If Windows refuses it (eg. a second instance, or a different exe path), the icon is still shown and `icon.Id` is `null`.

## The default menu

`DefaultPopupMenuHandler` shows a native Windows menu built from its `Items`:

| Item | |
| --- | --- |
| `MenuItem` | A clickable entry |
| `CheckItem` | A check mark, toggled automatically before `Clicked` runs |
| `SubmenuItem` | A nested menu, shown disabled while empty |
| `SeparatorItem.Instance` | A separator line |

```csharp
var status = new MenuItem { Text = "Status: Idle", IsDisabled = true };
var autoStart = new CheckItem { Text = "&Start with Windows", Clicked = item => Save(item.IsChecked) };
var more = new SubmenuItem { Text = "More", Items = { new MenuItem { Text = "About" }, new MenuItem { Text = "Help" } } };

handler.Items.AddRange([status, autoStart, SeparatorItem.Instance, more]);

status.Text = "Status: Working..."; // from any thread, an open menu updates in place
```

An `&` marks the access key (`"&Open"`). Write `&&` for a plain `&`, or use `MenuItemBase.EscapeMnemonics(text)` for text you don't control.

## Tooltips, visibility and balloons

```csharp
icon.SetToolTip("Hello!"); // null removes it
icon.Hide();
icon.Show();

icon.ShowBalloon(new BalloonNotification
{
    Title = "Download finished",
    Message = "Your file is ready.",
    Icon = BalloonNotificationIcon.Info, // None, Info, Warning, Error or User (your tray icon)
    NoSound = true,                      // optional, also Realtime and RespectQuietTime
});
```

Windows 10 and 11 show balloons as toast notifications.

## Interactions

```csharp
icon.Interacted += args =>
{
    if (args.Type is IconInteractionType.BalloonUserClick) Console.WriteLine("Balloon clicked");
};
```

`IconInteractionType` covers mouse buttons and double clicks, `Select`/`KeySelect`/`ContextMenu`, balloon events and hover (`PopupOpen`/`PopupClose`). `args.MousePosition` is in screen coordinates.

## Lifetime, threading and errors

- **`Dispose()`** removes the icon immediately. It never blocks, so it's safe from any thread, including callbacks. It doesn't dispose the handler.
- **`WaitForCompletion()` / `WaitForCompletionAsync()`** wait until the icon has stopped. Tray-only apps use it to stay alive; WPF, WinForms or service apps usually don't need it.
- **Cancelling** the optional `CancellationToken` of `Create` stops the icon like `Dispose()`.
- **On process exit** the icon is removed automatically, even without `Dispose()`.
- **Exceptions in callbacks** stop the icon. If something is waiting in `WaitForCompletion`, the exception is thrown there and can be caught. Otherwise it ends the process.

```csharp
try
{
    await icon.WaitForCompletionAsync();
}
catch (Exception ex)
{
    // a callback threw
}
```

> [!IMPORTANT]
> Each icon runs on its own thread. `Clicked`, `Interacted` and handler methods run there, so marshal to your UI thread for WPF/WinForms and move long work to a `Task`.

## Custom handlers

| I want... | Use |
| --- | --- |
| The native menu with different click behavior | Derive from `DefaultPopupMenuHandler` |
| My own popup window or flyout | Derive from `PopupMenuHandler` |
| Every raw interaction | Implement `INotifyIconHandler` |

```csharp
// Left click opens the main window, right click still opens the menu
public sealed class MainWindowHandler(Action openMainWindow) : DefaultPopupMenuHandler
{
    protected override void Show(NotifyIcon owner, MousePosition mousePosition) => openMainWindow();
}

// Full control over every interaction
public sealed class QuickActionHandler : INotifyIconHandler
{
    public void HandleInteraction(NotifyIcon owner, NotifyIconInteractedEventArgs args)
    {
        if (args.Type is IconInteractionType.LeftButtonDoubleClick)
            owner.ShowBalloon(new BalloonNotification { Title = "Hi", Message = "You double-clicked." });
    }
}
```

A `PopupMenuHandler` implements `Show` (left click, keyboard) and `ShowContext` (right click, Menu key); `ShowToolTip`/`HideToolTip` are optional hover hooks. If you use them, call `icon.SetToolTip(null)` so the default tooltip doesn't clash.

## Requirements

- **.NET 10** or newer
- **Windows**

<sub>📝 **Documentation notice:** This README was drafted with AI assistance. All content has been read and tested by me. If you spot an error or something unclear, please [open an issue](https://github.com/BlyZeDev/DotTray/issues).</sub>