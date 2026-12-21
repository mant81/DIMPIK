if (-not ('DimpikTrayCheck' -as [type])) {
    Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class DimpikTrayCheck {
    [StructLayout(LayoutKind.Sequential)]
    struct IconId { public uint size; public IntPtr window; public uint id; public Guid guid; }
    [StructLayout(LayoutKind.Sequential)]
    struct Rect { public int left, top, right, bottom; }
    [DllImport("user32.dll", CharSet=CharSet.Unicode)]
    static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("shell32.dll")]
    static extern int Shell_NotifyIconGetRect(ref IconId icon, out Rect rect);
    public static bool Registered(uint expected) {
        var icon = new IconId { size=(uint)Marshal.SizeOf(typeof(IconId)), window=FindWindow("DIMPIK.Tray", null), id=1 };
        uint pid;
        Rect rect;
        return GetWindowThreadProcessId(icon.window, out pid) != 0 && pid == expected &&
            Shell_NotifyIconGetRect(ref icon, out rect) == 0;
    }
}
'@
}
