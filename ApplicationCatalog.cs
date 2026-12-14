namespace Lockdown_and_Focus;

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

    /// <summary>Filters by category, application name or executable filename.</summary>
    /// <param name="query">Case-insensitive search text.</param>
    /// <returns>Matching presets in catalogue order.</returns>
    internal static IEnumerable<ApplicationPreset> Search(string query, string? category = null) =>
        All.Where(item => (category is null || item.Category.Equals(category, StringComparison.OrdinalIgnoreCase)) &&
            item.Label.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase));
}
