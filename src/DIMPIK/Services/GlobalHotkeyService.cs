using System.Runtime.InteropServices;

namespace DIMPIK.Services;

public sealed record HotkeyAvailability(bool Available, string Message);

public sealed class GlobalHotkeyService(IntPtr handle) : IDisposable
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    private readonly Dictionary<int, Keys> registered = [];
    private static bool Valid(Keys keys) => (keys & Keys.KeyCode) is not (Keys.None or Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin or Keys.F12)
        && (keys & Keys.KeyCode) <= (Keys)255 && (keys & ~(Keys.KeyCode | Keys.Control | Keys.Shift | Keys.Alt)) == 0;
    private static uint Modifiers(Keys keys)
    {
        uint modifiers = 0x4000;
        if ((keys & Keys.Control) != 0) modifiers |= 2;
        if ((keys & Keys.Shift) != 0) modifiers |= 4;
        if ((keys & Keys.Alt) != 0) modifiers |= 1;
        return modifiers;
    }
    public HotkeyAvailability CheckAvailability(Keys keys)
    {
        const int probeId = 0x3FFF;
        if (registered.ContainsKey(probeId))
        {
            if (!UnregisterHotKey(handle, probeId)) return new(false, UiText.CouldNotReleaseThePreviousShortcut);
            registered.Remove(probeId);
        }
        if (!Valid(keys)) return new(false, UiText.ThisShortcutIsUnavailable);
        if (registered.ContainsValue(keys)) return new(true, UiText.AvailableAlreadyRegisteredByDIMPIK);
        if (!RegisterHotKey(handle, probeId, Modifiers(keys), (uint)(keys & Keys.KeyCode)))
        {
            int error = Marshal.GetLastWin32Error();
            return new(false, UiText.Format(UiText.HotkeyError, error));
        }
        // Probe only: do not replace either active capture shortcut.
        if (!UnregisterHotKey(handle, probeId))
        {
            registered[probeId] = keys;
            return new(false, UiText.CouldNotReleaseTheTestShortcut);
        }
        return new(true, UiText.AvailableConfirmedByWindows);
    }
    public bool Set(int id, Keys keys)
    {
        if (!Valid(keys)) return false;
        if (registered.TryGetValue(id, out var current) && current == keys) return true;
        if (registered.Any(pair => pair.Key != id && pair.Value == keys)) return false;
        var key = keys & Keys.KeyCode;
        if (key is Keys.None or Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin) return false;
        registered.TryGetValue(id, out var old);
        UnregisterHotKey(handle, id);
        if (RegisterHotKey(handle, id, Modifiers(keys), (uint)key)) { registered[id] = keys; return true; }
        registered.Remove(id);
        if (old != Keys.None) Set(id, old);
        return false;
    }
    public void Dispose() { foreach (var id in registered.Keys) UnregisterHotKey(handle, id); registered.Clear(); }
}
