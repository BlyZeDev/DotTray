<div align="center">

<img src="https://raw.githubusercontent.com/BlyZeDev/DotTray/master/icon.png" alt="DotTray Icon" width="128" height="128" />

# DotTray

**Lightweight, NativeAOT-ready Windows tray icons for .NET 10**

[![DotTray on NuGet](https://img.shields.io/nuget/v/DotTray?style=for-the-badge&logo=nuget&logoColor=white&logoSize=auto&label=DotTray&labelColor=%23101010&color=white)](https://www.nuget.org/packages/DotTray)
[![DotTray.Direct on NuGet](https://img.shields.io/nuget/v/DotTray.Direct?style=for-the-badge&logo=nuget&logoColor=white&logoSize=auto&label=DotTray.Direct&labelColor=%23101010&color=white)](https://www.nuget.org/packages/DotTray.Direct)

**[📖 Documentation](https://github.com/BlyZeDev/DotTray/wiki)**

</div>

---

## Packages

| Package | What it is |
| --- | --- |
| **DotTray** | The tray icon: icons, tooltips, balloons, interactions and a native Windows menu. No dependencies. |
| **DotTray.Direct** | Custom popup menus drawn with Direct2D: themes, gradients, images, animations and your own items. Builds on DotTray. |

Both are released together with the same version. Start with DotTray and add DotTray.Direct when the native menu isn't enough.

## DotTray

```shell
dotnet add package DotTray
```

```csharp
using DotTray;
using DotTray.Items;

using var handler = new DefaultPopupMenuHandler();
using var icon = NotifyIcon.Create(IconSource.FromFile("app.ico"), handler);

icon.SetToolTip("My first tray icon");
handler.Items.Add(new CheckItem { Text = "&Start with Windows", Clicked = item => SaveAutoStart(item.IsChecked) });
handler.Items.Add(new MenuItem { Text = "E&xit", Clicked = _ => icon.Dispose() });

icon.WaitForCompletion(); // blocks until Exit is clicked
```

- **NativeAOT and trimming compatible**, talks to the Win32 shell API directly
- **Live menu:** change items from any thread, even while the menu is open
- **Dark mode** and **keyboard access**, like every native Windows menu
- **Self-healing:** comes back after an Explorer restart, after sleep and when your app starts before the taskbar
- **Balloons, tooltips, show/hide** and changing the icon at runtime

## DotTray.Direct

```shell
dotnet add package DotTray.Direct
```

```csharp
using DotTray;
using DotTray.Direct;
using DotTray.Direct.Imaging;
using DotTray.Direct.Interaction;
using DotTray.Direct.Items;

using var handler = new DirectPopupMenuHandler();
using var icon = NotifyIcon.Create(IconSource.FromFile("app.ico"), handler);

handler.Menu.Items.Add<IconItem>(item =>
{
    item.Text = "Settings";
    item.Icon = DirectImage.FromFile("settings.png");
    item.ShortcutText = "Ctrl+,";
    item.Interacted = interaction => interaction.OnActivated(_ => OpenSettings());
});
handler.Menu.Items.Add<SeparatorItem>();
handler.Menu.Items.Add<MenuItem>(item =>
{
    item.Text = "Exit";
    item.Interacted = interaction => interaction.OnActivated(_ => icon.Dispose());
});

icon.WaitForCompletion();
```

- **Looks like Windows 11** out of the box and follows light, dark and high contrast
- **Every look is yours:** colors, gradients, fonts, corners, shadows and animations, per handler, menu or item
- **Icons, check and radio items, shortcut hints and submenus** built in
- **Custom items:** measure and draw your own with Direct2D, from badges to sliders
- **Smooth and frugal:** animations run in the Windows compositor, and the GPU device is released when no menu was open for a minute

## Documentation

The [wiki](https://github.com/BlyZeDev/DotTray/wiki) covers both packages:

| DotTray | DotTray.Direct |
| --- | --- |
| [Getting Started](https://github.com/BlyZeDev/DotTray/wiki/DotTray-Getting-Started) | [Getting Started](https://github.com/BlyZeDev/DotTray/wiki/Direct-Getting-Started) |
| [Icons](https://github.com/BlyZeDev/DotTray/wiki/DotTray-Icons) | [Menus and Items](https://github.com/BlyZeDev/DotTray/wiki/Direct-Menus-and-Items) |
| [Native Menu](https://github.com/BlyZeDev/DotTray/wiki/DotTray-Native-Menu) | [Interaction](https://github.com/BlyZeDev/DotTray/wiki/Direct-Interaction) |
| [Tooltips and Balloons](https://github.com/BlyZeDev/DotTray/wiki/DotTray-Tooltips-and-Balloons) | [Styling and Themes](https://github.com/BlyZeDev/DotTray/wiki/Direct-Styling-and-Themes) |
| [Interactions](https://github.com/BlyZeDev/DotTray/wiki/DotTray-Interactions) | [Animations](https://github.com/BlyZeDev/DotTray/wiki/Direct-Animations) |
| [Lifetime, Threading and Errors](https://github.com/BlyZeDev/DotTray/wiki/DotTray-Lifetime-Threading-and-Errors) | [Custom Items](https://github.com/BlyZeDev/DotTray/wiki/Direct-Custom-Items) |
| [Custom Handlers](https://github.com/BlyZeDev/DotTray/wiki/DotTray-Custom-Handlers) | [More...](https://github.com/BlyZeDev/DotTray/wiki#dottraydirect) |

Upgrading from 3.x? See [Upgrading to 4.0](https://github.com/BlyZeDev/DotTray/wiki/Upgrading-to-v4).

## Requirements

- .NET 10 or newer
- Windows

## License

[MIT](https://github.com/BlyZeDev/DotTray/blob/master/LICENSE)

<sub>📝 **Documentation notice:** This README was drafted with AI assistance. All content has been read and tested by me. If you spot an error or something unclear, please [open an issue](https://github.com/BlyZeDev/DotTray/issues).</sub>