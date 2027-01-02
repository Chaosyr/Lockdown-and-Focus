namespace Lockdown_and_Focus.Settings;

/// <summary>Local font-family names for distinct interface, heading, source, prose and code roles.</summary>
internal sealed record WorkspaceTypography(string Interface, string Heading, string Source, string Prose, string Code)
{
    /// <summary>Original notebook and workspace fonts.</summary>
    internal static WorkspaceTypography Default { get; } = new("Segoe UI", "Segoe UI", "Segoe UI", "Segoe UI", "Consolas");

    /// <summary>Accepts plain family names only, never external paths, URIs or WPF font-file references.</summary>
    internal bool IsValid => new[] { Interface, Heading, Source, Prose, Code }.All(IsFamilyName);

    internal static bool IsFamilyName(string? value) => !string.IsNullOrWhiteSpace(value) &&
        value == value.Trim() && !value.Any(character => char.IsControl(character) || "\\/:#<>,|?*".Contains(character));
}

/// <summary>Optional local font roles. A null family inherits the corresponding underlying role.</summary>
internal sealed record WorkspaceFontOverrides(string? Interface = null, string? Heading = null, string? Source = null, string? Prose = null, string? Code = null)
{
    /// <summary>No personal or task-level overrides.</summary>
    internal static WorkspaceFontOverrides Empty { get; } = new();

    /// <summary>Rejects paths, remote references and malformed family names while allowing inheritance.</summary>
    internal bool IsValid => new[] { Interface, Heading, Source, Prose, Code }
        .All(family => family is null || WorkspaceTypography.IsFamilyName(family));

    /// <summary>Returns all five explicitly specified font families.</summary>
    internal static WorkspaceFontOverrides From(WorkspaceTypography value) =>
        new(value.Interface, value.Heading, value.Source, value.Prose, value.Code);

    /// <summary>Applies only named roles, preserving the inherited fonts for the rest.</summary>
    internal WorkspaceTypography Apply(WorkspaceTypography inherited) =>
        new(Interface ?? inherited.Interface, Heading ?? inherited.Heading, Source ?? inherited.Source,
            Prose ?? inherited.Prose, Code ?? inherited.Code);

    /// <summary>Retains the selected roles for a portable theme or task override.</summary>
    internal WorkspaceFontOverrides Select(bool ui, bool heading, bool source, bool prose, bool code) =>
        new(ui ? Interface : null, heading ? Heading : null, source ? Source : null,
            prose ? Prose : null, code ? Code : null);
}

/// <summary>Portable colors and optional typography; no task data, behavior preferences or executable content.</summary>
internal sealed record WorkspacePalette(string Background, string Toolbar, string Selection, string TextColor, string Accent, string Separator)
{
    /// <summary>Null represents an older color-only palette and inherits the recipient's fonts.</summary>
    public WorkspaceFontOverrides? Typography { get; init; }

    internal static WorkspacePalette From(WorkspacePreferences value) =>
        new(value.Background, value.Toolbar, value.Selection, value.TextColor, value.Accent, value.Separator)
        { Typography = WorkspaceFontOverrides.From(value.Typography) };

    /// <summary>Applies theme colors and supplied typography, preserving sizing and other preferences.</summary>
    internal WorkspacePreferences Apply(WorkspacePreferences value) => value with
    {
        Background = Background, Toolbar = Toolbar, Selection = Selection, TextColor = TextColor, Accent = Accent, Separator = Separator,
        Typography = Typography?.Apply(value.Typography) ?? value.Typography
    };

    internal bool IsValid => (Typography is null || Typography.IsValid) && Apply(WorkspacePreferences.Default).IsValid;
}
