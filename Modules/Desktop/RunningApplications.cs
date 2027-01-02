using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Lockdown_and_Focus.Desktop;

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
                        {
                            var entry = new Entry(candidate.Id, started, $"{window.Title} (PID {candidate.Id})", window.Handle);
                            if (IsDocumentCandidate(entry, path))
                                items.Add(entry);
                        }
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

    /// <summary>Returns the known editor frame class for a supported multi-document Office executable.</summary>
    /// <param name="path">Configured executable path.</param>
    /// <returns>Expected editor frame class, or null for ordinary application discovery.</returns>
    internal static string? OfficeFrameClass(string path) => Path.GetFileName(path).ToUpperInvariant() switch
    {
        "WINWORD.EXE" => "OpusApp",
        "POWERPNT.EXE" => "PPTFrameClass",
        "EXCEL.EXE" => "XLMAIN",
        _ => null
    };

    /// <summary>Snapshots existing process IDs, including processes without visible windows, before an explicit launch.</summary>
    /// <param name="path">Configured executable path.</param>
    /// <returns>Existing process IDs, conservatively excluded from automatic startup discovery.</returns>
    internal static HashSet<int> ExistingProcessIds(string path)
    {
        var result = new HashSet<int>();
        foreach (Process candidate in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path)))
        {
            using (candidate)
                result.Add(candidate.Id);
        }
        return result;
    }

    /// <summary>Collects independent enabled editor frames from the directly launched, verified Office process.</summary>
    /// <param name="process">Directly launched process.</param>
    /// <param name="path">Exact configured executable.</param>
    /// <param name="started">Expected process creation time.</param>
    /// <returns>Verified document candidates, excluding known dialog, splash and slideshow classes.</returns>
    internal static List<Entry> LaunchedOfficeDocuments(Process process, string path, DateTime started)
    {
        var result = new List<Entry>();
        string? frame = OfficeFrameClass(path);
        if (frame is null || !Matches(process, path, started))
            return result;
        foreach (var window in Windows(process.Id))
        {
            var entry = new Entry(process.Id, started, $"{window.Title} (PID {process.Id})", window.Handle);
            if (IsDocumentCandidate(entry, path))
                result.Add(entry);
        }
        return result;
    }

    /// <summary>Chooses the foreground document among verified candidates, otherwise the first enumerated document.</summary>
    /// <param name="documents">Nonempty list of verified documents.</param>
    /// <returns>Primary startup document.</returns>
    internal static Entry PrimaryOfficeDocument(IReadOnlyList<Entry> documents)
    {
        IntPtr foreground = GetForegroundWindow();
        return documents.FirstOrDefault(document => document.Handle == foreground) ?? documents[0];
    }

    /// <summary>Validates a document candidate, including the known editor frame class for Office applications.</summary>
    /// <param name="entry">Selected window identity.</param>
    /// <param name="path">Configured executable.</param>
    /// <returns>True for an independent enabled document window, not a known dialog or slideshow.</returns>
    internal static bool IsDocumentCandidate(Entry entry, string path)
    {
        if (!IsCandidate(entry.Handle, entry.Id) || !IsWindowEnabled(entry.Handle))
            return false;
        string? frame = OfficeFrameClass(path);
        if (frame is null)
            return true;
        var name = new StringBuilder(64);
        return GetClassName(entry.Handle, name, name.Capacity) > 0 &&
            name.ToString().Equals(frame, StringComparison.Ordinal);
    }

    /// <summary>Checks whether the exact process still owns a window, including hosted or temporarily hidden windows.</summary>
    internal static bool WindowExists(IntPtr handle, int id) => SameProcess(handle, id);

    /// <summary>Reads a bounded document caption without inspecting document contents.</summary>
    internal static string? DocumentCaption(IntPtr handle, int id)
    {
        if (!SameProcess(handle, id))
            return null;
        int length = Math.Min(GetWindowTextLength(handle), 4096);
        if (length <= 0)
            return null;
        var title = new StringBuilder(length + 1);
        return GetWindowText(handle, title, title.Capacity) > 0 ? title.ToString() : null;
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
        !IsStandardDialog(handle) &&
        GetWindowThreadProcessId(handle, out uint owner) != 0 && owner == (uint)id;

    /// <summary>Excludes ordinary Win32 dialog windows from document selection, even when unowned.</summary>
    private static bool IsStandardDialog(IntPtr window)
    {
        var name = new StringBuilder(64);
        return GetClassName(window, name, name.Capacity) > 0 && name.ToString() == "#32770";
    }

    /// <summary>Finds an independently displayed, enabled popup owned by the selected document, including nested owner chains.</summary>
    /// <param name="document">Exact selected document HWND, which may currently be hosted.</param>
    /// <param name="id">Verified document process identifier.</param>
    /// <returns>A related visible popup, or zero. Unowned windows and other processes are never treated as dialogs.</returns>
    internal static IntPtr OwnedPopup(IntPtr document, int id)
    {
        if (!SameProcess(document, id))
            return IntPtr.Zero;
        IntPtr found = IntPtr.Zero;
        IntPtr foreground = GetForegroundWindow();
        EnumWindows((window, parameter) =>
        {
            if (!IsOwnedPopup(window, document, id))
                return true;
            if (found == IntPtr.Zero || window == foreground)
                found = window;
            return window != foreground;
        }, IntPtr.Zero);
        return found;
    }

    /// <summary>Validates a popup and its owner chain without inspecting its title or changing native state.</summary>
    private static bool IsOwnedPopup(IntPtr window, IntPtr document, int id)
    {
        if (window == document || !SameProcess(window, id) || !IsWindowVisible(window) ||
            !IsWindowEnabled(window) || GetAncestor(window, 2) != window ||
            (GetWindowLong(window, -16) & 0x40000000) != 0)
            return false;
        IntPtr owner = GetWindow(window, 4);
        for (int depth = 0; depth < 16 && owner != IntPtr.Zero; depth++)
        {
            if (!SameProcess(owner, id))
                return false;
            if (owner == document)
                return true;
            owner = GetWindow(owner, 4);
        }
        return false;
    }

    /// <summary>Requests normal foreground activation of a verified owned popup only on explicit user action.</summary>
    internal static bool ActivateOwnedPopup(IntPtr popup, IntPtr document, int id) =>
        SameProcess(document, id) && IsOwnedPopup(popup, document, id) &&
        (GetForegroundWindow() == popup || SetForegroundWindow(popup));

    /// <summary>Checks a live window's process without reading its contents.</summary>
    private static bool SameProcess(IntPtr window, int id) => window != IntPtr.Zero && id > 0 &&
        IsWindow(window) && GetWindowThreadProcessId(window, out uint owner) != 0 && owner == (uint)id;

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
    [DllImport("user32.dll")] private static extern bool IsWindowEnabled(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr window, uint command);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextLength(IntPtr window);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder title, int capacity);
}
