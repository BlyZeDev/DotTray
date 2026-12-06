namespace DotTray.Direct.Interaction;

/// <summary>
/// The virtual keys Windows reports, with the values of the Win32 virtual-key codes
/// </summary>
/// <remarks>
/// The values can be cast from and to the raw virtual-key codes. See the <see href="https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes">Win32 documentation</see>
/// </remarks>
public enum Key : ushort
{
    /// <summary>
    /// No key
    /// </summary>
    None = 0,

    /// <summary>
    /// Left mouse button
    /// </summary>
    LeftButton = 0x01,

    /// <summary>
    /// Right mouse button
    /// </summary>
    RightButton = 0x02,

    /// <summary>
    /// Control-break processing
    /// </summary>
    Cancel = 0x03,

    /// <summary>
    /// Middle mouse button
    /// </summary>
    MiddleButton = 0x04,

    /// <summary>
    /// X1 mouse button
    /// </summary>
    XButton1 = 0x05,

    /// <summary>
    /// X2 mouse button
    /// </summary>
    XButton2 = 0x06,

    /// <summary>
    /// Backspace key
    /// </summary>
    Backspace = 0x08,

    /// <summary>
    /// Tab key
    /// </summary>
    Tab = 0x09,

    /// <summary>
    /// Clear key
    /// </summary>
    Clear = 0x0C,

    /// <summary>
    /// Enter key
    /// </summary>
    Enter = 0x0D,

    /// <summary>
    /// Shift key
    /// </summary>
    Shift = 0x10,

    /// <summary>
    /// Ctrl key
    /// </summary>
    Control = 0x11,

    /// <summary>
    /// Alt key
    /// </summary>
    Alt = 0x12,

    /// <summary>
    /// Pause key
    /// </summary>
    Pause = 0x13,

    /// <summary>
    /// Caps lock key
    /// </summary>
    CapsLock = 0x14,

    /// <summary>
    /// IME Kana mode
    /// </summary>
    Kana = 0x15,

    /// <summary>
    /// IME Hangul mode
    /// </summary>
    Hangul = 0x15,

    /// <summary>
    /// IME On
    /// </summary>
    ImeOn = 0x16,

    /// <summary>
    /// IME Junja mode
    /// </summary>
    Junja = 0x17,

    /// <summary>
    /// IME final mode
    /// </summary>
    Final = 0x18,

    /// <summary>
    /// IME Hanja mode
    /// </summary>
    Hanja = 0x19,

    /// <summary>
    /// IME Kanji mode
    /// </summary>
    Kanji = 0x19,

    /// <summary>
    /// IME Off
    /// </summary>
    ImeOff = 0x1A,

    /// <summary>
    /// Esc key
    /// </summary>
    Escape = 0x1B,

    /// <summary>
    /// IME convert
    /// </summary>
    Convert = 0x1C,

    /// <summary>
    /// IME nonconvert
    /// </summary>
    NonConvert = 0x1D,

    /// <summary>
    /// IME accept
    /// </summary>
    Accept = 0x1E,

    /// <summary>
    /// IME mode change request
    /// </summary>
    ModeChange = 0x1F,

    /// <summary>
    /// Spacebar key
    /// </summary>
    Space = 0x20,

    /// <summary>
    /// Page up key
    /// </summary>
    PageUp = 0x21,

    /// <summary>
    /// Page down key
    /// </summary>
    PageDown = 0x22,

    /// <summary>
    /// End key
    /// </summary>
    End = 0x23,

    /// <summary>
    /// Home key
    /// </summary>
    Home = 0x24,

    /// <summary>
    /// Left arrow key
    /// </summary>
    Left = 0x25,

    /// <summary>
    /// Up arrow key
    /// </summary>
    Up = 0x26,

    /// <summary>
    /// Right arrow key
    /// </summary>
    Right = 0x27,

    /// <summary>
    /// Down arrow key
    /// </summary>
    Down = 0x28,

    /// <summary>
    /// Select key
    /// </summary>
    Select = 0x29,

    /// <summary>
    /// Print key
    /// </summary>
    Print = 0x2A,

    /// <summary>
    /// Execute key
    /// </summary>
    Execute = 0x2B,

    /// <summary>
    /// Print screen key
    /// </summary>
    PrintScreen = 0x2C,

    /// <summary>
    /// Insert key
    /// </summary>
    Insert = 0x2D,

    /// <summary>
    /// Delete key
    /// </summary>
    Delete = 0x2E,

    /// <summary>
    /// Help key
    /// </summary>
    Help = 0x2F,

    /// <summary>
    /// The 0 key above the letters
    /// </summary>
    D0 = 0x30,

    /// <summary>
    /// The 1 key above the letters
    /// </summary>
    D1 = 0x31,

    /// <summary>
    /// The 2 key above the letters
    /// </summary>
    D2 = 0x32,

    /// <summary>
    /// The 3 key above the letters
    /// </summary>
    D3 = 0x33,

    /// <summary>
    /// The 4 key above the letters
    /// </summary>
    D4 = 0x34,

    /// <summary>
    /// The 5 key above the letters
    /// </summary>
    D5 = 0x35,

    /// <summary>
    /// The 6 key above the letters
    /// </summary>
    D6 = 0x36,

    /// <summary>
    /// The 7 key above the letters
    /// </summary>
    D7 = 0x37,

    /// <summary>
    /// The 8 key above the letters
    /// </summary>
    D8 = 0x38,

    /// <summary>
    /// The 9 key above the letters
    /// </summary>
    D9 = 0x39,

    /// <summary>
    /// The A key
    /// </summary>
    A = 0x41,

    /// <summary>
    /// The B key
    /// </summary>
    B = 0x42,

    /// <summary>
    /// The C key
    /// </summary>
    C = 0x43,

    /// <summary>
    /// The D key
    /// </summary>
    D = 0x44,

    /// <summary>
    /// The E key
    /// </summary>
    E = 0x45,

    /// <summary>
    /// The F key
    /// </summary>
    F = 0x46,

    /// <summary>
    /// The G key
    /// </summary>
    G = 0x47,

    /// <summary>
    /// The H key
    /// </summary>
    H = 0x48,

    /// <summary>
    /// The I key
    /// </summary>
    I = 0x49,

    /// <summary>
    /// The J key
    /// </summary>
    J = 0x4A,

    /// <summary>
    /// The K key
    /// </summary>
    K = 0x4B,

    /// <summary>
    /// The L key
    /// </summary>
    L = 0x4C,

    /// <summary>
    /// The M key
    /// </summary>
    M = 0x4D,

    /// <summary>
    /// The N key
    /// </summary>
    N = 0x4E,

    /// <summary>
    /// The O key
    /// </summary>
    O = 0x4F,

    /// <summary>
    /// The P key
    /// </summary>
    P = 0x50,

    /// <summary>
    /// The Q key
    /// </summary>
    Q = 0x51,

    /// <summary>
    /// The R key
    /// </summary>
    R = 0x52,

    /// <summary>
    /// The S key
    /// </summary>
    S = 0x53,

    /// <summary>
    /// The T key
    /// </summary>
    T = 0x54,

    /// <summary>
    /// The U key
    /// </summary>
    U = 0x55,

    /// <summary>
    /// The V key
    /// </summary>
    V = 0x56,

    /// <summary>
    /// The W key
    /// </summary>
    W = 0x57,

    /// <summary>
    /// The X key
    /// </summary>
    X = 0x58,

    /// <summary>
    /// The Y key
    /// </summary>
    Y = 0x59,

    /// <summary>
    /// The Z key
    /// </summary>
    Z = 0x5A,

    /// <summary>
    /// Left Windows logo key
    /// </summary>
    LeftWindows = 0x5B,

    /// <summary>
    /// Right Windows logo key
    /// </summary>
    RightWindows = 0x5C,

    /// <summary>
    /// Application key
    /// </summary>
    Applications = 0x5D,

    /// <summary>
    /// Computer Sleep key
    /// </summary>
    Sleep = 0x5F,

    /// <summary>
    /// Numeric keypad 0 key
    /// </summary>
    NumPad0 = 0x60,

    /// <summary>
    /// Numeric keypad 1 key
    /// </summary>
    NumPad1 = 0x61,

    /// <summary>
    /// Numeric keypad 2 key
    /// </summary>
    NumPad2 = 0x62,

    /// <summary>
    /// Numeric keypad 3 key
    /// </summary>
    NumPad3 = 0x63,

    /// <summary>
    /// Numeric keypad 4 key
    /// </summary>
    NumPad4 = 0x64,

    /// <summary>
    /// Numeric keypad 5 key
    /// </summary>
    NumPad5 = 0x65,

    /// <summary>
    /// Numeric keypad 6 key
    /// </summary>
    NumPad6 = 0x66,

    /// <summary>
    /// Numeric keypad 7 key
    /// </summary>
    NumPad7 = 0x67,

    /// <summary>
    /// Numeric keypad 8 key
    /// </summary>
    NumPad8 = 0x68,

    /// <summary>
    /// Numeric keypad 9 key
    /// </summary>
    NumPad9 = 0x69,

    /// <summary>
    /// Multiply key
    /// </summary>
    Multiply = 0x6A,

    /// <summary>
    /// Add key
    /// </summary>
    Add = 0x6B,

    /// <summary>
    /// Separator key
    /// </summary>
    Separator = 0x6C,

    /// <summary>
    /// Subtract key
    /// </summary>
    Subtract = 0x6D,

    /// <summary>
    /// Decimal key
    /// </summary>
    Decimal = 0x6E,

    /// <summary>
    /// Divide key
    /// </summary>
    Divide = 0x6F,

    /// <summary>
    /// F1 key
    /// </summary>
    F1 = 0x70,

    /// <summary>
    /// F2 key
    /// </summary>
    F2 = 0x71,

    /// <summary>
    /// F3 key
    /// </summary>
    F3 = 0x72,

    /// <summary>
    /// F4 key
    /// </summary>
    F4 = 0x73,

    /// <summary>
    /// F5 key
    /// </summary>
    F5 = 0x74,

    /// <summary>
    /// F6 key
    /// </summary>
    F6 = 0x75,

    /// <summary>
    /// F7 key
    /// </summary>
    F7 = 0x76,

    /// <summary>
    /// F8 key
    /// </summary>
    F8 = 0x77,

    /// <summary>
    /// F9 key
    /// </summary>
    F9 = 0x78,

    /// <summary>
    /// F10 key
    /// </summary>
    F10 = 0x79,

    /// <summary>
    /// F11 key
    /// </summary>
    F11 = 0x7A,

    /// <summary>
    /// F12 key
    /// </summary>
    F12 = 0x7B,

    /// <summary>
    /// F13 key
    /// </summary>
    F13 = 0x7C,

    /// <summary>
    /// F14 key
    /// </summary>
    F14 = 0x7D,

    /// <summary>
    /// F15 key
    /// </summary>
    F15 = 0x7E,

    /// <summary>
    /// F16 key
    /// </summary>
    F16 = 0x7F,

    /// <summary>
    /// F17 key
    /// </summary>
    F17 = 0x80,

    /// <summary>
    /// F18 key
    /// </summary>
    F18 = 0x81,

    /// <summary>
    /// F19 key
    /// </summary>
    F19 = 0x82,

    /// <summary>
    /// F20 key
    /// </summary>
    F20 = 0x83,

    /// <summary>
    /// F21 key
    /// </summary>
    F21 = 0x84,

    /// <summary>
    /// F22 key
    /// </summary>
    F22 = 0x85,

    /// <summary>
    /// F23 key
    /// </summary>
    F23 = 0x86,

    /// <summary>
    /// F24 key
    /// </summary>
    F24 = 0x87,

    /// <summary>
    /// Num lock key
    /// </summary>
    NumLock = 0x90,

    /// <summary>
    /// Scroll lock key
    /// </summary>
    ScrollLock = 0x91,

    /// <summary>
    /// Left Shift key
    /// </summary>
    LeftShift = 0xA0,

    /// <summary>
    /// Right Shift key
    /// </summary>
    RightShift = 0xA1,

    /// <summary>
    /// Left Ctrl key
    /// </summary>
    LeftControl = 0xA2,

    /// <summary>
    /// Right Ctrl key
    /// </summary>
    RightControl = 0xA3,

    /// <summary>
    /// Left Alt key
    /// </summary>
    LeftAlt = 0xA4,

    /// <summary>
    /// Right Alt key
    /// </summary>
    RightAlt = 0xA5,

    /// <summary>
    /// Browser Back key
    /// </summary>
    BrowserBack = 0xA6,

    /// <summary>
    /// Browser Forward key
    /// </summary>
    BrowserForward = 0xA7,

    /// <summary>
    /// Browser Refresh key
    /// </summary>
    BrowserRefresh = 0xA8,

    /// <summary>
    /// Browser Stop key
    /// </summary>
    BrowserStop = 0xA9,

    /// <summary>
    /// Browser Search key
    /// </summary>
    BrowserSearch = 0xAA,

    /// <summary>
    /// Browser Favorites key
    /// </summary>
    BrowserFavorites = 0xAB,

    /// <summary>
    /// Browser Start and Home key
    /// </summary>
    BrowserHome = 0xAC,

    /// <summary>
    /// Volume Mute key
    /// </summary>
    VolumeMute = 0xAD,

    /// <summary>
    /// Volume Down key
    /// </summary>
    VolumeDown = 0xAE,

    /// <summary>
    /// Volume Up key
    /// </summary>
    VolumeUp = 0xAF,

    /// <summary>
    /// Next Track key
    /// </summary>
    MediaNextTrack = 0xB0,

    /// <summary>
    /// Previous Track key
    /// </summary>
    MediaPreviousTrack = 0xB1,

    /// <summary>
    /// Stop Media key
    /// </summary>
    MediaStop = 0xB2,

    /// <summary>
    /// Play/Pause Media key
    /// </summary>
    MediaPlayPause = 0xB3,

    /// <summary>
    /// Start Mail key
    /// </summary>
    LaunchMail = 0xB4,

    /// <summary>
    /// Select Media key
    /// </summary>
    LaunchMediaSelect = 0xB5,

    /// <summary>
    /// Start Application 1 key
    /// </summary>
    LaunchApp1 = 0xB6,

    /// <summary>
    /// Start Application 2 key
    /// </summary>
    LaunchApp2 = 0xB7,

    /// <summary>
    /// It can vary by keyboard. For the US ANSI keyboard, the Semicolon and Colon key
    /// </summary>
    Oem1 = 0xBA,

    /// <summary>
    /// For any country/region, the Equals and Plus key
    /// </summary>
    OemPlus = 0xBB,

    /// <summary>
    /// For any country/region, the Comma and Less Than key
    /// </summary>
    OemComma = 0xBC,

    /// <summary>
    /// For any country/region, the Dash and Underscore key
    /// </summary>
    OemMinus = 0xBD,

    /// <summary>
    /// For any country/region, the Period and Greater Than key
    /// </summary>
    OemPeriod = 0xBE,

    /// <summary>
    /// It can vary by keyboard. For the US ANSI keyboard, the Forward Slash and Question Mark key
    /// </summary>
    Oem2 = 0xBF,

    /// <summary>
    /// It can vary by keyboard. For the US ANSI keyboard, the Grave Accent and Tilde key
    /// </summary>
    Oem3 = 0xC0,

    /// <summary>
    /// Gamepad A button
    /// </summary>
    GamepadA = 0xC3,

    /// <summary>
    /// Gamepad B button
    /// </summary>
    GamepadB = 0xC4,

    /// <summary>
    /// Gamepad X button
    /// </summary>
    GamepadX = 0xC5,

    /// <summary>
    /// Gamepad Y button
    /// </summary>
    GamepadY = 0xC6,

    /// <summary>
    /// Gamepad Right Shoulder button
    /// </summary>
    GamepadRightShoulder = 0xC7,

    /// <summary>
    /// Gamepad Left Shoulder button
    /// </summary>
    GamepadLeftShoulder = 0xC8,

    /// <summary>
    /// Gamepad Left Trigger button
    /// </summary>
    GamepadLeftTrigger = 0xC9,

    /// <summary>
    /// Gamepad Right Trigger button
    /// </summary>
    GamepadRightTrigger = 0xCA,

    /// <summary>
    /// Gamepad D-pad Up button
    /// </summary>
    GamepadDPadUp = 0xCB,

    /// <summary>
    /// Gamepad D-pad Down button
    /// </summary>
    GamepadDPadDown = 0xCC,

    /// <summary>
    /// Gamepad D-pad Left button
    /// </summary>
    GamepadDPadLeft = 0xCD,

    /// <summary>
    /// Gamepad D-pad Right button
    /// </summary>
    GamepadDPadRight = 0xCE,

    /// <summary>
    /// Gamepad Menu/Start button
    /// </summary>
    GamepadMenu = 0xCF,

    /// <summary>
    /// Gamepad View/Back button
    /// </summary>
    GamepadView = 0xD0,

    /// <summary>
    /// Gamepad Left Thumbstick button
    /// </summary>
    GamepadLeftThumbstickButton = 0xD1,

    /// <summary>
    /// Gamepad Right Thumbstick button
    /// </summary>
    GamepadRightThumbstickButton = 0xD2,

    /// <summary>
    /// Gamepad Left Thumbstick up
    /// </summary>
    GamepadLeftThumbstickUp = 0xD3,

    /// <summary>
    /// Gamepad Left Thumbstick down
    /// </summary>
    GamepadLeftThumbstickDown = 0xD4,

    /// <summary>
    /// Gamepad Left Thumbstick right
    /// </summary>
    GamepadLeftThumbstickRight = 0xD5,

    /// <summary>
    /// Gamepad Left Thumbstick left
    /// </summary>
    GamepadLeftThumbstickLeft = 0xD6,

    /// <summary>
    /// Gamepad Right Thumbstick up
    /// </summary>
    GamepadRightThumbstickUp = 0xD7,

    /// <summary>
    /// Gamepad Right Thumbstick down
    /// </summary>
    GamepadRightThumbstickDown = 0xD8,

    /// <summary>
    /// Gamepad Right Thumbstick right
    /// </summary>
    GamepadRightThumbstickRight = 0xD9,

    /// <summary>
    /// Gamepad Right Thumbstick left
    /// </summary>
    GamepadRightThumbstickLeft = 0xDA,

    /// <summary>
    /// It can vary by keyboard. For the US ANSI keyboard, the Left Brace key
    /// </summary>
    Oem4 = 0xDB,

    /// <summary>
    /// It can vary by keyboard. For the US ANSI keyboard, the Backslash and Pipe key
    /// </summary>
    Oem5 = 0xDC,

    /// <summary>
    /// It can vary by keyboard. For the US ANSI keyboard, the Right Brace key
    /// </summary>
    Oem6 = 0xDD,

    /// <summary>
    /// It can vary by keyboard. For the US ANSI keyboard, the Apostrophe and Double Quotation Mark key
    /// </summary>
    Oem7 = 0xDE,

    /// <summary>
    /// It can vary by keyboard. For the Canadian CSA keyboard, the Right Ctrl key
    /// </summary>
    Oem8 = 0xDF,

    /// <summary>
    /// It can vary by keyboard. For the European ISO keyboard, the Backslash and Pipe key
    /// </summary>
    Oem102 = 0xE2,

    /// <summary>
    /// IME PROCESS key
    /// </summary>
    ProcessKey = 0xE5,

    /// <summary>
    /// Used to pass Unicode characters as if they were keystrokes
    /// </summary>
    Packet = 0xE7,

    /// <summary>
    /// Attn key
    /// </summary>
    Attn = 0xF6,

    /// <summary>
    /// CrSel key
    /// </summary>
    CrSel = 0xF7,

    /// <summary>
    /// ExSel key
    /// </summary>
    ExSel = 0xF8,

    /// <summary>
    /// Erase EOF key
    /// </summary>
    EraseEof = 0xF9,

    /// <summary>
    /// Play key
    /// </summary>
    Play = 0xFA,

    /// <summary>
    /// Zoom key
    /// </summary>
    Zoom = 0xFB,

    /// <summary>
    /// Reserved
    /// </summary>
    NoName = 0xFC,

    /// <summary>
    /// PA1 key
    /// </summary>
    Pa1 = 0xFD,

    /// <summary>
    /// Clear key
    /// </summary>
    OemClear = 0xFE,
}