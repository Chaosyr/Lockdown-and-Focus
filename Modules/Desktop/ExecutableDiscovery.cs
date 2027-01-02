using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Lockdown_and_Focus.Desktop;

/// <summary>Finds existing executables through Windows metadata, without launching or modifying applications.</summary>
internal static class ExecutableDiscovery
{
    /// <summary>Finds an exact executable name using registered paths, running processes, PATH and shortcuts.</summary>
    /// <param name="name">Executable filename.</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>Distinct existing paths, not a guarantee of binary authenticity.</returns>
    internal static string[] Find(string name, CancellationToken token)
    {
        if (!ExecutableFileSearch.IsName(name))
            throw new ArgumentException("Enter an exact executable filename, such as rider64.exe.", nameof(name));
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return;
            string path = Environment.ExpandEnvironmentVariables(value.Trim().Trim('"'));
            if (Path.IsPathFullyQualified(path) && string.Equals(Path.GetFileName(path), name, StringComparison.OrdinalIgnoreCase) && File.Exists(path))
                candidates.Add(Path.GetFullPath(path));
        }

        void AddDirectory(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return;
            string path = Environment.ExpandEnvironmentVariables(value.Trim().Trim('"'));
            if (Path.IsPathFullyQualified(path))
                Add(Path.Combine(path, name));
        }

        foreach (Process process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(name)))
        {
            using (process)
            {
                if (token.IsCancellationRequested)
                    continue;
                try { Add(process.MainModule?.FileName); }
                catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { }
            }
        }

        foreach (EnvironmentVariableTarget target in new[] { EnvironmentVariableTarget.Process, EnvironmentVariableTarget.User, EnvironmentVariableTarget.Machine })
        {
            token.ThrowIfCancellationRequested();
            foreach (string directory in (Environment.GetEnvironmentVariable("PATH", target) ?? "").Split(Path.PathSeparator))
                AddDirectory(directory);
        }

        foreach (RegistryHive hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
        foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var root = RegistryKey.OpenBaseKey(hive, view);
                using var app = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + name);
                Add(app?.GetValue(null) as string);
                using var uninstall = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
                if (uninstall is null)
                    continue;
                foreach (string keyName in uninstall.GetSubKeyNames())
                {
                    token.ThrowIfCancellationRequested();
                    using var key = uninstall.OpenSubKey(keyName);
                    AddDirectory(key?.GetValue("InstallLocation") as string);
                    if (key?.GetValue("DisplayIcon") is string icon)
                    {
                        // DisplayIcon may have an optional numeric resource index after its path.
                        int comma = icon.LastIndexOf(',');
                        if (comma >= 0 && int.TryParse(icon[(comma + 1)..].Trim(), out _))
                            icon = icon[..comma];
                        Add(icon);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException) { }
        }

        // Resolve existing shell shortcuts without executing their targets or saving any changes.
        token.ThrowIfCancellationRequested();
        Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is not null)
        {
            object? shell = null;
            try
            {
                shell = Activator.CreateInstance(shellType);
                if (shell is not null)
                {
                    foreach (Environment.SpecialFolder folder in new[] { Environment.SpecialFolder.Programs,
                        Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory })
                    {
                        token.ThrowIfCancellationRequested();
                        string directory = Environment.GetFolderPath(folder);
                        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                            continue;
                        var options = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 12,
                            IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
                        foreach (string link in Directory.EnumerateFiles(directory, "*.lnk", options).Take(5000))
                        {
                            token.ThrowIfCancellationRequested();
                            object? shortcut = null;
                            try
                            {
                                shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { link });
                                if (shortcut is not null)
                                    Add(shortcut.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, shortcut, null) as string);
                            }
                            catch (Exception exception) when (exception is COMException or TargetInvocationException or ArgumentException) { }
                            finally
                            {
                                if (shortcut is not null && Marshal.IsComObject(shortcut))
                                    Marshal.ReleaseComObject(shortcut);
                            }
                        }
                    }
                }
            }
            catch (Exception exception) when (exception is COMException or TargetInvocationException or IOException or UnauthorizedAccessException) { }
            finally
            {
                if (shell is not null && Marshal.IsComObject(shell))
                    Marshal.ReleaseComObject(shell);
            }
        }
        return candidates.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    /// <summary>Returns ready fixed-volume roots for an explicitly requested broader search.</summary>
    /// <returns>Local fixed-volume roots; removable and network drives are excluded.</returns>
    internal static string[] FixedRoots()
    {
        var roots = new List<string>();
        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType == DriveType.Fixed && drive.IsReady)
                    roots.Add(drive.RootDirectory.FullName);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
        }
        return roots.ToArray();
    }
}
