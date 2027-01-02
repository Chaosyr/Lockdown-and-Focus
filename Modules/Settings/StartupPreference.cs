using Microsoft.Win32;
using System.IO;

namespace Lockdown_and_Focus.Settings;

/// <summary>
/// Manages the explicitly chosen, standard per-user Windows launch-on-sign-in preference.
/// </summary>
/// <remarks>Does not require elevation, restart a closed application, or repair a removed startup entry.</remarks>
internal static class StartupPreference
{
    /// <summary>Standard per-user Windows startup registration location.</summary>
    private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    /// <summary>Named startup entry owned by this application.</summary>
    private const string EntryName = "Lockdown and Focus";

    /// <summary>Reads whether the startup entry exists; Windows startup controls may additionally disable it.</summary>
    /// <returns>True if a nonempty application entry is registered.</returns>
    internal static bool IsRegistered()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunPath);
        return key?.GetValue(EntryName) is string value && !string.IsNullOrWhiteSpace(value);
    }

    /// <summary>Registers or removes the explicitly chosen startup entry.</summary>
    /// <param name="enabled">Whether to open the workspace at the next Windows sign-in.</param>
    internal static void Set(bool enabled)
    {
        if (!enabled)
        {
            using RegistryKey? existing = Registry.CurrentUser.OpenSubKey(RunPath, writable: true);
            existing?.DeleteValue(EntryName, throwOnMissingValue: false);
            return;
        }

        string? path = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path) || !File.Exists(path) ||
            !Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase) ||
            Path.GetFileNameWithoutExtension(path).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Launch the built application executable before enabling startup.");

        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunPath, writable: true) ??
            throw new IOException("Windows startup registration is unavailable.");
        key.SetValue(EntryName, "\"" + path + "\"", RegistryValueKind.String);
    }
}
