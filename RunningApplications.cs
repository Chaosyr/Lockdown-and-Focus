using System.Diagnostics;
using System.IO;

namespace Lockdown_and_Focus;

/// <summary>Snapshots running instances of an exact configured executable for explicit operator selection.</summary>
internal static class RunningApplications
{
    /// <summary>Selectable process identity and window title.</summary>
    /// <param name="Id">Process identifier.</param>
    /// <param name="StartTime">Process creation time, used to detect a reused identifier.</param>
    /// <param name="Label">Visible window title and process identifier.</param>
    internal sealed record Entry(int Id, DateTime StartTime, string Label);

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
                        items.Add(new Entry(candidate.Id, started, $"{candidate.MainWindowTitle} (PID {candidate.Id})"));
                }
                catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
                {
                    // Processes can disappear or become inaccessible during discovery.
                }
            }
        }
        return items;
    }

    /// <summary>Verifies the executable path, process creation identity and a live main window.</summary>
    /// <param name="process">Candidate process.</param>
    /// <param name="path">Configured executable path.</param>
    /// <param name="started">Expected process creation time.</param>
    /// <returns>True if the accessible process and its executable match.</returns>
    internal static bool Matches(Process process, string path, DateTime started)
    {
        try
        {
            return !process.HasExited && process.Id != Environment.ProcessId && process.StartTime == started &&
                process.MainWindowHandle != IntPtr.Zero && process.MainModule?.FileName is { } actual &&
                string.Equals(Path.GetFullPath(actual), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException or ArgumentException)
        {
            return false;
        }
    }
}
