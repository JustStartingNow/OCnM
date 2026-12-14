using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using OCnM.App.Services;

namespace OCnM.App.Platform.Windows;

/// <summary>
/// Opens a folder as a new tab in a File Explorer window that is already open. Used automatically on Windows 11 22H2
/// or newer; older Windows only when the person says their Explorer has tabs (an add-on) in Settings.
/// Explorer has no public API for tabs, so this brings the topmost Explorer window to the front and types
/// Ctrl+T, Ctrl+L, the path and Enter into it. If anything looks wrong (no Explorer window, no tabs on this
/// Windows, the window could not be focused) it does nothing and returns false so the caller can open a window.
/// </summary>
[SupportedOSPlatform("windows")]
internal static partial class ExplorerTabs
{
    /// <summary>Windows 11 22H2, the first build whose File Explorer has tabs.</summary>
    private const int FirstBuildWithTabs = 22621;

    private const int SW_RESTORE = 9;
    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_UNICODE = 0x0004;
    private const ushort VK_RETURN = 0x0D;
    private const ushort VK_CONTROL = 0x11;
    private const ushort VK_T = 0x54;
    private const ushort VK_L = 0x4C;

    /// <summary>True on Windows 11 22H2 or newer, whose File Explorer has tabs built in.</summary>
    public static bool HasBuiltInTabs => Environment.OSVersion.Version.Build >= FirstBuildWithTabs;

    /// <param name="folder">The folder to open.</param>
    /// <param name="assumeTabs">
    /// The user says their Explorer has tabs even though this Windows is older (an add-on such as QTTabBar or Clover).
    /// Without it, older Windows is skipped, because Ctrl+T would do nothing and the typed path would replace the
    /// folder the person is looking at.
    /// </param>
    public static async Task<bool> TryOpenInTabAsync(string folder, bool assumeTabs = false)
    {
        try
        {
            if (!HasBuiltInTabs && !assumeTabs)
                return false;

            var window = FindExplorerWindow();
            if (window == 0)
                return false;

            if (!await FocusAsync(window).ConfigureAwait(false))
            {
                Log.Warn("Could not bring File Explorer to the front; opening a new window instead.");
                return false;
            }

            SendChord(VK_CONTROL, VK_T);          // new tab
            await Task.Delay(400).ConfigureAwait(false);
            if (GetForegroundWindow() != window)  // user switched away meanwhile: don't type into another app
                return false;

            SendChord(VK_CONTROL, VK_L);          // select the address bar
            await Task.Delay(120).ConfigureAwait(false);
            SendText(folder);
            SendKey(VK_RETURN);
            return true;
        }
        catch (Exception ex)
        {
            Log.Warn($"Could not open a tab in File Explorer ({ex.GetType().Name}: {ex.Message}); opening a new window instead.");
            return false;
        }
    }

    /// <summary>The topmost visible Explorer window (FindWindowEx walks top-level windows in Z-order).</summary>
    private static nint FindExplorerWindow()
    {
        nint current = 0;
        while ((current = FindWindowEx(0, current, "CabinetWClass", null)) != 0)
        {
            if (IsWindowVisible(current))
                return current;
        }
        return 0;
    }

    private static async Task<bool> FocusAsync(nint window)
    {
        if (IsIconic(window))
            ShowWindow(window, SW_RESTORE);

        if (GetForegroundWindow() != window)
        {
            // Windows only lets the process that last got input take the foreground, so join its input queue briefly.
            var foreground = GetForegroundWindow();
            var foregroundThread = foreground == 0 ? 0 : GetWindowThreadProcessId(foreground, out _);
            var ourThread = GetCurrentThreadId();
            var attached = foregroundThread != 0 && foregroundThread != ourThread
                           && AttachThreadInput(ourThread, foregroundThread, true);
            try { SetForegroundWindow(window); }
            finally { if (attached) AttachThreadInput(ourThread, foregroundThread, false); }
        }

        for (var i = 0; i < 10; i++)
        {
            if (GetForegroundWindow() == window)
                return true;
            await Task.Delay(30).ConfigureAwait(false);
        }
        return false;
    }

    private static void SendChord(ushort modifier, ushort key) =>
        Send(Key(modifier, false), Key(key, false), Key(key, true), Key(modifier, true));

    private static void SendKey(ushort key) => Send(Key(key, false), Key(key, true));

    private static void SendText(string text)
    {
        var inputs = new List<INPUT>(text.Length * 2);
        foreach (var c in text)
        {
            inputs.Add(Unicode(c, false));
            inputs.Add(Unicode(c, true));
        }
        Send(inputs.ToArray());
    }

    private static INPUT Key(ushort vk, bool up) => new()
    {
        type = INPUT_KEYBOARD,
        U = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = up ? KEYEVENTF_KEYUP : 0 } },
    };

    private static INPUT Unicode(char c, bool up) => new()
    {
        type = INPUT_KEYBOARD,
        U = new InputUnion { ki = new KEYBDINPUT { wScan = c, dwFlags = KEYEVENTF_UNICODE | (up ? KEYEVENTF_KEYUP : 0) } },
    };

    private static void Send(params INPUT[] inputs)
    {
        if (SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>()) != inputs.Length)
            throw new InvalidOperationException("Windows blocked the keyboard input.");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public nuint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public nuint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        // MOUSEINPUT is the largest member; it is here so INPUT has the size SendInput expects.
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [LibraryImport("user32.dll", EntryPoint = "FindWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindowEx(nint parent, nint childAfter, string? className, string? title);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(nint hWnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsIconic(nint hWnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindow(nint hWnd, int cmd);

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint hWnd);

    [LibraryImport("user32.dll")]
    private static partial uint GetWindowThreadProcessId(nint hWnd, out uint processId);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachThreadInput(uint idAttach, uint idAttachTo, [MarshalAs(UnmanagedType.Bool)] bool attach);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial uint SendInput(uint count, INPUT[] inputs, int size);
}
