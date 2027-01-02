using System.Windows.Media;

namespace Lockdown_and_Focus.Presentation;

/// <summary>Resolves font roles exclusively against installed system font families.</summary>
internal static class WorkspaceFonts
{
    private static readonly Lazy<Dictionary<string, FontFamily>> Installed = new(() =>
        Fonts.SystemFontFamilies.GroupBy(font => font.Source, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase));

    /// <summary>Lists local families for theme editing, including no remote or bundled fonts.</summary>
    internal static string[] Families() => Installed.Value.Keys.OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase).ToArray();

    /// <summary>Tests whether a saved family is available on this machine.</summary>
    internal static bool IsInstalled(string name) => Installed.Value.ContainsKey(name);

    /// <summary>Locally installed fallback families preserve the intended broad typographic character.</summary>
    private static readonly HashSet<string> SerifFamilies = new(new[]
    {
        "Georgia", "Cambria", "Constantia", "Palatino Linotype", "Book Antiqua", "Garamond", "Baskerville",
        "Bodoni MT", "Bitter", "Roboto Slab", "Bitter", "Century Schoolbook", "Charter", "Alegreya", "Alegreya SC",
        "Fraunces", "Literata", "Libre Baskerville", "Bookman Old Style", "Rockwell", "Lora", "Playfair Display",
        "Crimson Pro", "Cinzel", "Spectral", "Libre Caslon Display", "Libre Caslon Text", "EB Garamond", "Merriweather",
        "Cormorant", "Cormorant Garamond", "Vollkorn", "Crimson Text", "IM FELL English", "Newsreader", "Noto Serif",
        "Bodoni Moda", "Recoleta", "Source Serif 4", "Marcellus", "Cormorant Infant", "DM Serif Display", "DM Serif Text",
        "Uncial Antiqua", "Cardo", "Special Elite"
    }, StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> MonoFamilies = new(new[]
    {
        "Consolas", "Cascadia Mono", "Cascadia Code", "Fira Code", "Fira Mono", "JetBrains Mono", "Lucida Console",
        "Roboto Mono", "Source Code Pro", "IBM Plex Mono", "Courier New", "Inconsolata", "Space Mono", "Ubuntu Mono",
        "Courier Prime", "Victor Mono", "Iosevka", "Hack", "Monaspace Neon", "Monaspace Argon", "Geist Mono"
    }, StringComparer.OrdinalIgnoreCase);

    /// <summary>Resolves a local name, preserving serif/monospace intent for known catalogue fonts when possible.</summary>
    internal static FontFamily Resolve(string name, string fallback = "Segoe UI")
    {
        if (Installed.Value.TryGetValue(name, out var family))
            return family;
        string[] candidates = MonoFamilies.Contains(name) || fallback == "Consolas"
            ? new[] { "Cascadia Mono", "Consolas", "Courier New" }
            : SerifFamilies.Contains(name) ? new[] { "Georgia", "Cambria", "Times New Roman" }
            : new[] { fallback, "Segoe UI", "Arial" };
        foreach (string candidate in candidates)
            if (Installed.Value.TryGetValue(candidate, out var substitute))
                return substitute;
        return new FontFamily("Global User Interface");
    }
}
