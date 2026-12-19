namespace DotTray;

using DotTray.Internal;

/// <summary>
/// The type of an interaction with a <see cref="NotifyIcon"/> or its balloon
/// </summary>
public enum IconInteractionType : uint
{
    /// <summary>The pointer moved over the icon</summary>
    MouseMove = PInvoke.WM_MOUSEMOVE,
    /// <summary>The left button was pressed over the icon</summary>
    LeftButtonDown = PInvoke.WM_LBUTTONDOWN,
    /// <summary>The left button was released over the icon</summary>
    LeftButtonUp = PInvoke.WM_LBUTTONUP,
    /// <summary>The icon was double-clicked with the left button</summary>
    LeftButtonDoubleClick = PInvoke.WM_LBUTTONDBLCLK,
    /// <summary>The right button was pressed over the icon</summary>
    RightButtonDown = PInvoke.WM_RBUTTONDOWN,
    /// <summary>The right button was released over the icon</summary>
    RightButtonUp = PInvoke.WM_RBUTTONUP,
    /// <summary>The icon was double-clicked with the right button</summary>
    RightButtonDoubleClick = PInvoke.WM_RBUTTONDBLCLK,
    /// <summary>The middle button was pressed over the icon</summary>
    MiddleButtonDown = PInvoke.WM_MBUTTONDOWN,
    /// <summary>The middle button was released over the icon</summary>
    MiddleButtonUp = PInvoke.WM_MBUTTONUP,
    /// <summary>The icon was double-clicked with the middle button</summary>
    MiddleButtonDoubleClick = PInvoke.WM_MBUTTONDBLCLK,
    /// <summary>A context menu was requested, eg. by a right click or the menu key</summary>
    ContextMenu = PInvoke.WM_CONTEXTMENU,
    /// <summary>The icon was selected with the mouse or the keyboard</summary>
    Select = PInvoke.NIN_SELECT,
    /// <summary>The icon was selected with the keyboard and Space or Enter was pressed</summary>
    KeySelect = PInvoke.NIN_KEYSELECT,
    /// <summary>A balloon was shown</summary>
    BalloonShow = PInvoke.NIN_BALLOONSHOW,

    /// <summary>
    /// A balloon was hidden, eg. because the icon was removed or another balloon replaced it
    /// </summary>
    /// <remarks>
    /// Not raised when the balloon is clicked or times out
    /// </remarks>
    BalloonHide = PInvoke.NIN_BALLOONHIDE,

    /// <summary>A balloon timed out or was closed by the user</summary>
    BalloonTimeout = PInvoke.NIN_BALLOONTIMEOUT,
    /// <summary>A balloon was clicked</summary>
    BalloonUserClick = PInvoke.NIN_BALLOONUSERCLICK,

    /// <summary>
    /// The pointer rests on the icon and a custom tooltip can be shown
    /// </summary>
    /// <remarks>
    /// Only raised while the icon has no tooltip, see <see cref="NotifyIcon.SetToolTip(string?)"/>
    /// </remarks>
    PopupOpen = PInvoke.NIN_POPUPOPEN,

    /// <summary>
    /// The custom tooltip should be hidden
    /// </summary>
    /// <remarks>
    /// Only raised while the icon has no tooltip, see <see cref="NotifyIcon.SetToolTip(string?)"/>
    /// </remarks>
    PopupClose = PInvoke.NIN_POPUPCLOSE
}