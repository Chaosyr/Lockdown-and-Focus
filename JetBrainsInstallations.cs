using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace Lockdown_and_Focus;

/// <summary>Discovers candidate IDE paths without launching or modifying installations.</summary>
internal static class JetBrainsInstallations
{
    /// <summary>Identifies the supported Windows IDE launchers by filename.</summary>
    /// <param name="path">Configured executable path.</param>
    /// <returns>True for a recognized launcher name, not a guarantee of binary authenticity.</returns>
    internal static bool IsLauncher(string path) =>
        string.Equals(Path.GetFileName(path), "idea64.exe", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(Path.GetFileName(path), "rider64.exe", StringComparison.OrdinalIgnoreCase);

    /// <summary>Collects existing launcher paths for explicit selection.</summary>
    /// <param name="executable">Expected launcher filename.</param>
    /// <returns>Distinct candidate paths from installed or running IDEs.</returns>
    internal static string[] Find(string executable)
    {
        if (!IsLauncher(executable) || Path.GetFileName(executable) != executable)
            throw new ArgumentException("Expected a supported IDE launcher filename.", nameof(executable));

        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string product = executable.Equals("idea64.exe", StringComparison.OrdinalIgnoreCase) ? "IntelliJ IDEA" : "Rider";

        void Add(string? path)
        {
            if (!string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path) &&
                string.Equals(Path.GetFileName(path), executable, StringComparison.OrdinalIgnoreCase) && File.Exists(path))
                candidates.Add(Path.GetFullPath(path));
        }

        void CheckDirectory(string? directory)
        {
            if (!string.IsNullOrWhiteSpace(directory) && Path.IsPathFullyQualified(directory))
            {
                Add(Path.Combine(directory, executable));
                Add(Path.Combine(directory, "bin", executable));
            }
        }

        foreach (Process process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(executable)))
        {
            using (process)
            {
                try { Add(process.MainModule?.FileName); }
                catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { }
            }
        }

        foreach (RegistryHive hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
        foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(hive, view);
                using var uninstall = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
                if (uninstall is null)
                    continue;
                foreach (string keyName in uninstall.GetSubKeyNames())
                {
                    using var key = uninstall.OpenSubKey(keyName);
                    if (key?.GetValue("DisplayName") is string name && name.Contains(product, StringComparison.OrdinalIgnoreCase))
                        CheckDirectory(key.GetValue("InstallLocation") as string);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException) { }
        }

        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        bool ProductFolder(string name) => name.Contains(product, StringComparison.OrdinalIgnoreCase) ||
            (product == "IntelliJ IDEA" && (name.StartsWith("IDEA-", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("ideaIU", StringComparison.OrdinalIgnoreCase) || name.StartsWith("ideaIC", StringComparison.OrdinalIgnoreCase)));

        IEnumerable<string> Children(string path)
        {
            try
            {
                return Directory.Exists(path) ? Directory.EnumerateDirectories(path).Take(256).Where(directory =>
                    (File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0).ToArray() : Array.Empty<string>();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return Array.Empty<string>();
            }
        }

        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string directory in new[] { programFiles, programFilesX86, local })
        {
            if (string.IsNullOrWhiteSpace(directory))
                continue;
            roots.Add(Path.Combine(directory, "JetBrains"));
            if (directory == local)
            {
                roots.Add(Path.Combine(directory, "Programs"));
                roots.Add(Path.Combine(directory, "Programs", "JetBrains"));
            }
        }

        // Custom installations often share a JetBrains directory at the root of a local drive.
        // Check only that named directory, not the entire drive or network/removable volumes.
        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType == DriveType.Fixed && drive.IsReady)
                    roots.Add(Path.Combine(drive.RootDirectory.FullName, "JetBrains"));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // A volume can disappear or become inaccessible during discovery.
            }
        }

        foreach (string root in roots)
        {
            CheckDirectory(root);
            foreach (string directory in Children(root).Where(directory => ProductFolder(Path.GetFileName(directory))))
                CheckDirectory(directory);
        }

        // Older Toolbox layouts commonly contain product/channel/build directories.
        foreach (string directory in Children(Path.Combine(local, "JetBrains", "Toolbox", "apps"))
            .Where(directory => ProductFolder(Path.GetFileName(directory))))
        {
            CheckDirectory(directory);
            foreach (string channel in Children(directory).Take(32))
            {
                CheckDirectory(channel);
                foreach (string build in Children(channel).Take(32))
                    CheckDirectory(build);
            }
        }

        return candidates.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
