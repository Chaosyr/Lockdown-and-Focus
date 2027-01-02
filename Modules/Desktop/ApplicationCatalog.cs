using Lockdown_and_Focus.Session;

namespace Lockdown_and_Focus.Desktop;

/// <summary>A convenience association for a known Windows executable filename.</summary>
/// <param name="Category">Work category.</param>
/// <param name="Name">Friendly application name.</param>
/// <param name="Executable">Exact executable filename to discover.</param>
internal sealed record ApplicationPreset(string Category, string Name, string Executable)
{
    /// <summary>Text shown in the catalogue.</summary>
    public string Label => $"{Category} | {Name} ({Executable})";
    /// <summary>Secondary description for catalogue selection cards.</summary>
    public string Description => $"{Category} · {Executable}";
}

/// <summary>Discovery shortcuts, not a native hosting compatibility certification.</summary>
internal static class ApplicationCatalog
{
    /// <summary>Known executable names without installation path assumptions.</summary>
    internal static IReadOnlyList<ApplicationPreset> All { get; } = Array.AsReadOnly(new ApplicationPreset[]
    {
        new("Coding", "Visual Studio Code", "Code.exe"),
        new("Coding", "Visual Studio", "devenv.exe"),
        new("Coding", "IntelliJ IDEA", "idea64.exe"),
        new("Coding", "JetBrains Rider", "rider64.exe"),
        new("Coding", "PyCharm", "pycharm64.exe"),
        new("Coding", "WebStorm", "webstorm64.exe"),
        new("Coding", "CLion", "clion64.exe"),
        new("Coding", "GoLand", "goland64.exe"),
        new("Coding", "RustRover", "rustrover64.exe"),
        new("Coding", "DataGrip", "datagrip64.exe"),
        new("Coding", "Notepad++", "notepad++.exe"),
        new("Writing & Office", "Microsoft Word", "WINWORD.EXE"),
        new("Writing & Office", "Microsoft Excel", "EXCEL.EXE"),
        new("Writing & Office", "Microsoft PowerPoint", "POWERPNT.EXE"),
        new("Writing & Office", "Microsoft OneNote (desktop)", "ONENOTE.EXE"),
        new("Writing & Office", "LibreOffice", "soffice.exe"),
        new("Notes & Research", "Notion", "Notion.exe"),
        new("Notes & Research", "Obsidian", "Obsidian.exe"),
        new("Notes & Research", "Zotero", "zotero.exe"),
        new("Reading", "Adobe Acrobat", "Acrobat.exe"),
        new("Reading", "Adobe Acrobat Reader (legacy)", "AcroRd32.exe"),
        new("Reading", "SumatraPDF", "SumatraPDF.exe"),
        new("Creative", "Blender", "blender.exe"),
        new("Creative", "Krita", "krita.exe"),
        new("Creative", "Aseprite", "aseprite.exe"),
        new("Audio", "Spotify", "Spotify.exe"),
        new("Audio", "VLC", "vlc.exe")
    });

    /// <summary>Filters the static catalogue using an explicit name or executable match mode.</summary>
    /// <param name="query">Entered search text, with surrounding whitespace ignored.</param>
    /// <param name="category">Optional exact category.</param>
    /// <param name="mode">0 for ordinary multi-term search, 1 for exact application name, 2 for exact filename, 3 for filename prefix.</param>
    /// <returns>Catalogue entries in their original order; no filesystem or launch operation is performed.</returns>
    internal static IEnumerable<ApplicationPreset> SearchByMode(string query, string? category, int mode)
    {
        string value = query.Trim();
        if (mode == 0 || value.Length == 0) return Search(value, category);
        return Search("", category).Where(item => mode switch
        {
            1 => item.Name.Equals(value, StringComparison.OrdinalIgnoreCase),
            2 => item.Executable.Equals(value, StringComparison.OrdinalIgnoreCase),
            3 => item.Executable.StartsWith(value, StringComparison.OrdinalIgnoreCase),
            _ => false
        });
    }

    /// <summary>Formats static catalogue values as a copyable table, without probing local installations.</summary>
    /// <param name="items">Explicitly selected static entries.</param>
    /// <returns>A header and tab-separated rows, in the supplied order.</returns>
    internal static string CopyTable(IEnumerable<ApplicationPreset> items) =>
        string.Join(Environment.NewLine, new[] { "Application\tCategory\tExecutable" }.Concat(items.Select(item => $"{item.Name}\t{item.Category}\t{item.Executable}")));

    /// <summary>Filters by category, application name or executable filename.</summary>
    /// <param name="query">Case-insensitive search text.</param>
    /// <param name="category">Exact category name, compared without case, or null to include every category.</param>
    /// <returns>Matching presets in catalogue order.</returns>
    internal static IEnumerable<ApplicationPreset> Search(string query, string? category = null) =>
        All.Where(item => (category is null || item.Category.Equals(category, StringComparison.OrdinalIgnoreCase)) &&
            FocusCompanion.ResourceSearchMatches(item.Label, query));
}
