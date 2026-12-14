using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Lockdown_and_Focus;

/// <summary>Snapshots running instances of an exact configured executable for explicit operator selection.</summary>
internal static class RunningApplications
{
    /// <summary>Selectable process identity and window title.</summary>
    /// <param name="Id">Process identifier.</param>
    /// <param name="StartTime">Process creation time, used to detect a reused identifier.</param>
    /// <param name="Label">Visible window title and process identifier.</param>
    /// <param name="Handle">Specific native window.</param>
    internal sealed record Entry(int Id, DateTime StartTime, string Label, IntPtr Handle);

    /// <summary>Collects matching process identities without attaching or changing any windows.</summary>
    /// <param name="path">Exact configured executable path.</param>
    /// <returns>Accessible matching windows.</returns>
    internal static List<Entry> Find(string path)
    {
        var items = new List<Entry>();
        foreach (Process candidate in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path)))
        {
            using (candidate)
            {
                try
                {
                    DateTime started = candidate.StartTime;
                    if (Matches(candidate, path, started))
                        foreach (var window in Windows(candidate.Id))
                            items.Add(new Entry(candidate.Id, started, $"{window.Title} (PID {candidate.Id})", window.Handle));
                }
                catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
                {
                    // Processes can disappear or become inaccessible during discovery.
                }
            }
        }
        return items;
    }

    /// <summary>Verifies the executable path and process creation identity independently of window availability.</summary>
    /// <param name="process">Candidate process.</param>
    /// <param name="path">Configured executable path.</param>
    /// <param name="started">Expected process creation time.</param>
    /// <returns>True if the accessible process and its executable match.</returns>
    internal static bool Matches(Process process, string path, DateTime started)
    {
        try
        {
            return !process.HasExited && process.Id != Environment.ProcessId && process.StartTime == started &&
                process.MainModule?.FileName is { } actual &&
                string.Equals(Path.GetFullPath(actual), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Enumerates visible unowned top-level windows of a verified process.</summary>
    /// <param name="id">Expected process identifier.</param>
    /// <returns>Individual window handles and titles.</returns>
    internal static List<(IntPtr Handle, string Title)> Windows(int id)
    {
        var results = new List<(IntPtr, string)>();
        EnumWindows((handle, _) =>
        {
            if (!IsCandidate(handle, id))
                return true;
            int length = Math.Min(GetWindowTextLength(handle), 4096);
            if (length <= 0)
                return true;
            var title = new StringBuilder(length + 1);
            if (GetWindowText(handle, title, title.Capacity) > 0)
                results.Add((handle, title.ToString()));
            return true;
        }, IntPtr.Zero);
        return results;
    }

    /// <summary>Validates a candidate native window before attempting attachment.</summary>
    /// <param name="handle">Specific window handle.</param>
    /// <param name="id">Expected process identifier.</param>
    /// <returns>True for a visible, unowned top-level window in the expected process.</returns>
    internal static bool IsCandidate(IntPtr handle, int id) =>
        handle != IntPtr.Zero && IsWindow(handle) && IsWindowVisible(handle) &&
        GetAncestor(handle, 2) == handle && GetWindow(handle, 4) == IntPtr.Zero &&
        (GetWindowLong(handle, -16) & 0x40000000) == 0 && // WS_CHILD, including orphaned desktop children.
        (GetWindowLong(handle, -20) & 0x80) == 0 &&
        GetWindowThreadProcessId(handle, out uint owner) != 0 && owner == (uint)id;

    /// <summary>Requests normal closure of a specific verified top-level window.</summary>
    /// <param name="handle">Selected window.</param>
    /// <param name="id">Expected process identifier.</param>
    /// <returns>True if Windows accepted the close message.</returns>
    internal static bool RequestClose(IntPtr handle, int id) => IsCandidate(handle, id) && PostMessage(handle, 0x0010, IntPtr.Zero, IntPtr.Zero);

    [DllImport("user32.dll", SetLastError = true)] private static extern bool PostMessage(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam);
    private delegate bool EnumWindowCallback(IntPtr window, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowCallback callback, IntPtr parameter);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr window, uint command);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextLength(IntPtr window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder title, int capacity);
}
