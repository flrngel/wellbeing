using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;
using Screen = System.Windows.Forms.Screen;

namespace Wellbeing;

internal static class Desktop
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "Wellbeing";
    private static string Command => $"\"{Environment.ProcessPath}\" --background";

    internal static bool AutoStart
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return string.Equals(key?.GetValue(RunName) as string, Command, StringComparison.OrdinalIgnoreCase);
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) key.SetValue(RunName, Command);
            else if (AutoStart) key.DeleteValue(RunName, false);
        }
    }

    public static bool Idle
    {
        get
        {
            var input = new LastInput { Size = (uint)Marshal.SizeOf<LastInput>() };
            return GetLastInputInfo(ref input) && unchecked((uint)Environment.TickCount - input.Tick) >= 300_000;
        }
    }

    public static Screen CurrentScreen => Screen.FromHandle(GetForegroundWindow());

    public static bool FullScreen
    {
        get
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == 0 || !GetWindowRect(hwnd, out var r)) return false;
            var screen = Screen.FromHandle(hwnd).Bounds;
            if (r.Left > screen.Left || r.Right < screen.Right || r.Top > screen.Top || r.Bottom < screen.Bottom)
                return false;
            var type = new StringBuilder(128);
            GetClassName(hwnd, type, type.Capacity);
            return type.ToString() is not ("Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd");
        }
    }

    public static void PrepareOverlay(Window window, Screen screen)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        const int exStyle = -20, noActivate = 0x08000000, toolWindow = 0x80, transparent = 0x20;
        SetWindowLong(hwnd, exStyle, GetWindowLong(hwnd, exStyle) | noActivate | toolWindow | transparent);
        Center(window, screen);
    }

    // Screen.Bounds and GetWindowRect use physical pixels with PerMonitorV2.
    public static void Center(Window window, Screen screen)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == 0 || !GetWindowRect(hwnd, out var r)) return;
        var b = screen.WorkingArea;
        const int noActivate = 0x10, noSize = 0x01, noZOrder = 0x04;
        SetWindowPos(hwnd, 0, b.Left + (b.Width - (r.Right - r.Left)) / 2,
            b.Top + (b.Height - (r.Bottom - r.Top)) / 2, 0, 0, noActivate | noSize | noZOrder);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInput { public uint Size, Tick; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Bounds { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref LastInput input);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd, out Bounds bounds);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint hwnd, StringBuilder name, int count);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(nint hwnd, int index, int style);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, int flags);
}
