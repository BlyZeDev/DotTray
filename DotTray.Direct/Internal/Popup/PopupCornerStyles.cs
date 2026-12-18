namespace DotTray.Direct.Internal.Popup;

using DotTray.Direct.Styling;

internal static class PopupCornerStyles
{
    public static float RadiusOf(PopupCornerStyle style) => style switch
    {
        PopupCornerStyle.Square => 0f,
        PopupCornerStyle.RoundSmall => 4f,
        PopupCornerStyle.Round => 8f,
        _ => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) ? 8f : 0f
    };
}