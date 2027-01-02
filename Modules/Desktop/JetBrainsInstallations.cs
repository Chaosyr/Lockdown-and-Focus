using System.IO;

namespace Lockdown_and_Focus.Desktop;

/// <summary>Identifies JetBrains launchers that require explicit project-window selection.</summary>
internal static class JetBrainsInstallations
{
    /// <summary>Identifies the supported Windows IDE launchers by filename.</summary>
    /// <param name="path">Configured executable path.</param>
    /// <returns>True for a recognized launcher name, not a guarantee of binary authenticity.</returns>
    internal static bool IsLauncher(string path) => new[] { "idea64.exe", "rider64.exe", "pycharm64.exe", "webstorm64.exe",
        "clion64.exe", "goland64.exe", "rustrover64.exe", "datagrip64.exe" }
        .Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase);
}
