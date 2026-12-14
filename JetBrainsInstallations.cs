using System.IO;

namespace Lockdown_and_Focus;

/// <summary>Identifies JetBrains launchers that require explicit project-window selection.</summary>
internal static class JetBrainsInstallations
{
    /// <summary>Identifies the supported Windows IDE launchers by filename.</summary>
    /// <param name="path">Configured executable path.</param>
    /// <returns>True for a recognized launcher name, not a guarantee of binary authenticity.</returns>
    internal static bool IsLauncher(string path) =>
        string.Equals(Path.GetFileName(path), "idea64.exe", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(Path.GetFileName(path), "rider64.exe", StringComparison.OrdinalIgnoreCase);
}
