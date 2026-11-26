using System.Windows.Input;

namespace HaxelTimer.App.Hotkeys;

/// <summary>
/// Maps common WPF <see cref="Key"/> values to Win32 virtual-key codes for <c>RegisterHotKey</c>.
/// </summary>
public static class VirtualKeyMap
{
    /// <summary>
    /// Returns the Win32 VK for function keys F1–F12; otherwise <c>null</c>.
    /// </summary>
    public static int? FromWpfKey(Key key) => key switch
    {
        Key.F1 => 0x70,
        Key.F2 => 0x71,
        Key.F3 => 0x72,
        Key.F4 => 0x73,
        Key.F5 => 0x74,
        Key.F6 => 0x75,
        Key.F7 => 0x76,
        Key.F8 => 0x77,
        Key.F9 => 0x78,
        Key.F10 => 0x79,
        Key.F11 => 0x7A,
        Key.F12 => 0x7B,
        _ => null
    };
}
