namespace Lockdown_and_Focus.Settings;

/// <summary>Resolves named presets through the catalogue's alias and subphase rules, independently of gallery filters.</summary>
internal static class ThemeVariants
{
    /// <summary>Lightest to darkest, using the same order as the visual report.</summary>
    internal static readonly string[] Appearances =
    [
        "Brilliant daylight", "Soft daylight", "Late dawn", "Early dawn",
        "Early dusk", "Late dusk", "Soft night", "Deep night"
    ];

    /// <summary>One immutable lookup per family and measured appearance. Saved identities remain untouched.</summary>
    private static readonly Dictionary<(string Family, string Appearance), WorkspacePreferences> Index =
        WorkspacePreferences.Palettes.ToDictionary(
            item => (WorkspacePreferences.ThemeFamilyName(item.Name, item.Category), Label(item.Colors)), item => item.Colors);

    /// <summary>Sorted display names for the family selector.</summary>
    internal static readonly string[] Families = Index.Keys.Select(key => key.Family)
        .Distinct(StringComparer.Ordinal).OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>Uses measured polarity and brightness even for older presets with unrelated names.</summary>
    /// <param name="colors">Preset or custom draft.</param>
    /// <returns>The appearance label without its phase prefix.</returns>
    internal static string Label(WorkspacePreferences colors) => colors.PaletteSubphase.Split(" · ").Last();

    /// <summary>Finds an existing preset without manufacturing a missing color or altering the draft.</summary>
    /// <param name="family">Exact catalogue family.</param>
    /// <param name="appearance">Selected appearance.</param>
    /// <returns>The corresponding preset, or null for an unrecognized combination.</returns>
    internal static WorkspacePreferences? Find(string family, string appearance) =>
        Index.GetValueOrDefault((family, appearance));
}
