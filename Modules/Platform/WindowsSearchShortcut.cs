using System.IO;
using System.Runtime.InteropServices;

namespace Lockdown_and_Focus.Platform;

/// <summary>Manages a single explicit current-user Start menu shortcut for normal Windows Search discovery.</summary>
/// <remarks>No startup registration, indexing service changes, elevation or automatic repair.</remarks>
internal static class WindowsSearchShortcut
{
    /// <summary>Path to this application's shortcut in the current user's Programs folder.</summary>
    internal static string Location
    {
        get
        {
            string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            if (string.IsNullOrWhiteSpace(programs)) throw new IOException("The current-user Start menu Programs folder is unavailable.");
            return Path.Combine(programs, "Lockdown and Focus.lnk");
        }
    }

    /// <summary>Reports whether the shortcut is present, not whether Windows has indexed it.</summary>
    internal static bool Exists() => File.Exists(Location);

    /// <summary>Creates or updates a standard Shell link targeting the actual running executable.</summary>
    internal static void Register()
    {
        string? executable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executable) || !Path.IsPathFullyQualified(executable) || !File.Exists(executable) ||
            !Path.GetExtension(executable).Equals(".exe", StringComparison.OrdinalIgnoreCase) ||
            Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Launch the built application executable before registering it.");

        string destination = Location;
        string directory = Path.GetDirectoryName(destination) ?? throw new IOException("Start menu folder unavailable.");
        Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, "Lockdown and Focus-" + Guid.NewGuid().ToString("N") + ".lnk");
        object? shell = null, link = null;
        try
        {
            Type type = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("Windows Shell shortcut service unavailable.");
            shell = Activator.CreateInstance(type) ?? throw new InvalidOperationException("Windows Shell shortcut service unavailable.");
            link = ((dynamic)shell).CreateShortcut(temporary);
            dynamic shortcut = link;
            shortcut.TargetPath = executable;
            shortcut.WorkingDirectory = Path.GetDirectoryName(executable) ?? directory;
            shortcut.Description = "Lockdown and Focus - personal focus workspace";
            shortcut.IconLocation = executable + ",0";
            shortcut.Save();
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            if (link is not null && Marshal.IsComObject(link)) Marshal.FinalReleaseComObject(link);
            if (shell is not null && Marshal.IsComObject(shell)) Marshal.FinalReleaseComObject(shell);
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    /// <summary>Removes only the application's named Start menu shortcut, leaving the executable and preferences untouched.</summary>
    internal static void Remove() => File.Delete(Location);
}
