namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Primitives;

internal readonly record struct OpenRequest(Pos? Anchor, Rect? Exclude, NotifyIcon Owner, bool FromIcon, bool FromKeyboard);