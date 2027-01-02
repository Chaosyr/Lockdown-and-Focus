using System.Runtime.InteropServices;

namespace Lockdown_and_Focus.Desktop;

/// <summary>Read-only snapshots of native window state for explicit hosting troubleshooting.</summary>
internal static class NativeWindowDiagnostics
{
    /// <summary>Captures window identity, topology, display state, DPI and GUI-thread activation state.</summary>
    /// <param name="window">Selected native window.</param>
    /// <param name="expectedProcess">Verified process identifier.</param>
    /// <param name="workspace">Reference host or workspace handle.</param>
    /// <returns>Diagnostic text without titles, paths or input contents.</returns>
    internal static string Snapshot(IntPtr window, int expectedProcess, IntPtr workspace)
    {
        try
        {
            if (window == IntPtr.Zero || expectedProcess <= 0 || !IsWindow(window))
                return "No verified live window.";
            uint thread = GetWindowThreadProcessId(window, out uint process);
            if (thread == 0 || process != (uint)expectedProcess)
                return "Window identity no longer matches.";
            var gui = new GuiThreadInfo { Size = (uint)Marshal.SizeOf<GuiThreadInfo>() };
            bool hasGui = GetGUIThreadInfo(thread, ref gui);
            bool hasBounds = GetWindowRect(window, out var bounds);
            IntPtr context = GetWindowDpiAwarenessContext(window);
            IntPtr hostContext = workspace == IntPtr.Zero ? IntPtr.Zero : GetWindowDpiAwarenessContext(workspace);
            return $"HWND={Format(window)} PID={process} TID={thread}; parent={Format(GetAncestor(window, 1))}; root={Format(GetAncestor(window, 2))}; owner={Format(GetWindow(window, 4))}; " +
                $"style=0x{GetWindowLong(window, -16):X8}; exstyle=0x{GetWindowLong(window, -20):X8}; visible={IsWindowVisible(window)}; enabled={IsWindowEnabled(window)}; minimized={IsIconic(window)}; maximized={IsZoomed(window)}; " +
                $"bounds={(hasBounds ? $"{bounds.Left},{bounds.Top},{bounds.Right},{bounds.Bottom}" : "unknown")}; DPI={GetDpiForWindow(window)}; awareness={DescribeDpi(context)}; host awareness={DescribeDpi(hostContext)}; " +
                $"foreground={Format(GetForegroundWindow())}; workspace={Format(workspace)}; " +
                (hasGui ? $"GUI active={Format(gui.Active)}; focus={Format(gui.Focus)}; capture={Format(gui.Capture)}; flags=0x{gui.Flags:X}" : "GUI state unavailable");
        }
        catch (Exception exception)
        {
            return "Window diagnostic unavailable: " + exception.GetType().Name;
        }
    }

    /// <summary>Reports whether a verified document is disabled, without changing foreign input state.</summary>
    internal static bool IsDisabled(IntPtr window, int expectedProcess) =>
        window != IntPtr.Zero && expectedProcess > 0 && IsWindow(window) &&
        GetWindowThreadProcessId(window, out uint process) != 0 && process == (uint)expectedProcess && !IsWindowEnabled(window);

    /// <summary>Reports whether recorded GUI focus, capture and menu ownership belong to the selected document tree.</summary>
    /// <remarks>A copy action can itself move focus. This is a snapshot, not proof that ribbon clicks reach their target.</remarks>
    internal static string InputTopology(IntPtr window, int expectedProcess)
    {
        if (window == IntPtr.Zero || expectedProcess <= 0 || !IsWindow(window))
            return "No verified live document.";
        uint thread = GetWindowThreadProcessId(window, out uint process);
        if (thread == 0 || process != (uint)expectedProcess)
            return "Document identity no longer matches.";
        var gui = new GuiThreadInfo { Size = (uint)Marshal.SizeOf<GuiThreadInfo>() };
        if (!GetGUIThreadInfo(thread, ref gui))
            return "GUI state unavailable.";
        bool InDocument(IntPtr handle) => handle != IntPtr.Zero && (handle == window || IsChild(window, handle));
        return $"enabled={IsWindowEnabled(window)}; focus in document={InDocument(gui.Focus)}; capture in document={InDocument(gui.Capture)}; menu owner in document={InDocument(gui.MenuOwner)}; menu owner={Format(gui.MenuOwner)}; move/size={Format(gui.MoveSize)}";
    }

    /// <summary>Formats a native handle for comparison across snapshots.</summary>
    private static string Format(IntPtr handle) => $"0x{handle.ToInt64():X}";

    /// <summary>Reports the documented awareness context without changing process or thread DPI.</summary>
    private static string DescribeDpi(IntPtr context)
    {
        if (context == IntPtr.Zero)
            return "unknown";
        for (int value = -1; value >= -5; value--)
            if (AreDpiAwarenessContextsEqual(context, (IntPtr)value))
                return value switch { -1 => "Unaware", -2 => "System", -3 => "Per-monitor", -4 => "Per-monitor V2", _ => "Unaware GDI scaled" };
        return "other";
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rectangle { internal int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct GuiThreadInfo
    {
        internal uint Size, Flags;
        internal IntPtr Active, Focus, Capture, MenuOwner, MoveSize, Caret;
        internal Rectangle CaretBounds;
    }

    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr handle);
    [DllImport("user32.dll")] private static extern bool IsChild(IntPtr parent, IntPtr child);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr handle);
    [DllImport("user32.dll")] private static extern bool IsWindowEnabled(IntPtr handle);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr handle);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr handle);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint process);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr handle, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr handle, uint command);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr handle, int index);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr handle, out Rectangle rectangle);
    [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint thread, ref GuiThreadInfo info);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr handle);
    [DllImport("user32.dll")] private static extern IntPtr GetWindowDpiAwarenessContext(IntPtr handle);
    [DllImport("user32.dll")] private static extern bool AreDpiAwarenessContextsEqual(IntPtr first, IntPtr second);
}
