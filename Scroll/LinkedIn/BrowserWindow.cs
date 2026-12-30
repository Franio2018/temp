using System.Diagnostics;
using System.Runtime.InteropServices;

// Opening a link sometimes activates a hidden Firefox window instead of the visible one.
// Scrolling still works then, because it goes to the window under the cursor, but key presses are lost.
internal static class BrowserWindow
{
    // Makes the visible Firefox window active. Call it before every key press.
    public static bool Activate()
    {
        IntPtr window = Process.GetProcessesByName("firefox")
            .Select(p => p.MainWindowHandle)
            .FirstOrDefault(h => h != IntPtr.Zero);
        if (window == IntPtr.Zero) return false;
        if (GetForegroundWindow() == window) return true;

        // Windows lets a program change the active window only when it shares input with the current one
        uint current = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
        AttachThreadInput(GetCurrentThreadId(), current, true);
        SetForegroundWindow(window);
        AttachThreadInput(GetCurrentThreadId(), current, false);
        Thread.Sleep(300);
        if (GetForegroundWindow() == window) return true;

        // Restoring a minimized window always activates it
        ShowWindow(window, 6); // minimize
        ShowWindow(window, 9); // restore
        Thread.Sleep(700);
        return GetForegroundWindow() == window;
    }

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, IntPtr pid);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint from, uint to, bool attach);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
}
