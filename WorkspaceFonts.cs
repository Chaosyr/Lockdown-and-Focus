using System.Windows.Media;

namespace Lockdown_and_Focus;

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

    /// <summary>Resolves a local name with a role-appropriate safe fallback.</summary>
    internal static FontFamily Resolve(string name, string fallback = "Segoe UI") =>
        Installed.Value.TryGetValue(name, out var family) ? family :
        Installed.Value.TryGetValue(fallback, out var substitute) ? substitute : new FontFamily("Global User Interface");
}
