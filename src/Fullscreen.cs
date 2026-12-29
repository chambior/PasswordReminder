using System.Runtime.InteropServices;
using System.Text;

namespace PasswordReminder;

/// <summary>Tells whether showing a window now would disturb a game, a video or a presentation.</summary>
internal static class Fullscreen
{
    public static bool IsActive() => WindowsSaysBusy() || AnyFullscreenWindow();

    /// <summary>Exclusive full screen, presentation mode, or session locked.</summary>
    private static bool WindowsSaysBusy() =>
        SHQueryUserNotificationState(out int state) == 0
        && state is QUNS_NOT_PRESENT or QUNS_BUSY or QUNS_RUNNING_D3D_FULL_SCREEN or QUNS_PRESENTATION_MODE;

    /// <summary>
    /// Borderless games are ordinary windows that cover a whole screen. All windows are checked, not
    /// just the active one: the game may be on one screen while the user is typing on another.
    /// </summary>
    private static bool AnyFullscreenWindow()
    {
        bool found = false;
        EnumWindows((window, _) =>
        {
            found = IsFullscreen(window);
            return !found; // Stop at the first match.
        }, 0);
        return found;
    }

    private static bool IsFullscreen(nint window)
    {
        if (!IsWindowVisible(window) || IsIconic(window)) return false;

        long style = GetWindowLongPtr(window, GWL_STYLE);
        long extendedStyle = GetWindowLongPtr(window, GWL_EXSTYLE);

        // Invisible overlays (GPU, voice chat...) often cover the screen permanently.
        if ((extendedStyle & (WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE)) != 0) return false;

        // A normal maximized window covers the screen when the taskbar hides itself.
        if (IsZoomed(window) && (style & WS_CAPTION) == WS_CAPTION) return false;

        // Windows keeps suspended apps and other virtual desktops "visible" but cloaked.
        if (DwmGetWindowAttribute(window, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return false;

        if (!GetWindowRect(window, out Rect rect)) return false;
        Rectangle bounds = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        return bounds.Contains(Screen.FromHandle(window).Bounds) && !IsDesktop(window);
    }

    private static bool IsDesktop(nint window)
    {
        var name = new StringBuilder(64);
        GetClassName(window, name, name.Capacity);
        return name.ToString() is "Progman" or "WorkerW";
    }

    private const int QUNS_NOT_PRESENT = 1;
    private const int QUNS_BUSY = 2;
    private const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;
    private const int QUNS_PRESENTATION_MODE = 4;
    private const int GWL_STYLE = -16;
    private const int GWL_EXSTYLE = -20;
    private const long WS_CAPTION = 0x00C00000;
    private const long WS_EX_TRANSPARENT = 0x00000020;
    private const long WS_EX_TOOLWINDOW = 0x00000080;
    private const long WS_EX_NOACTIVATE = 0x08000000;
    private const int DWMWA_CLOAKED = 14;

    private struct Rect { public int Left, Top, Right, Bottom; }

    private delegate bool EnumWindowsCallback(nint window, nint parameter);

    [DllImport("shell32.dll")] private static extern int SHQueryUserNotificationState(out int state);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsCallback callback, nint parameter);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint window);
    [DllImport("user32.dll")] private static extern bool IsZoomed(nint window);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window, out Rect rect);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(nint window, int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint window, StringBuilder name, int capacity);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint window, int attribute, out int value, int size);
}
