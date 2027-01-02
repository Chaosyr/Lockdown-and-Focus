namespace Lockdown_and_Focus.Settings;

/// <summary>Identifies one ordered workspace preference shown in settings comparison and scoped restore.</summary>
internal enum WorkspaceSettingKey
{
    HeadingSize,
    InstructionSize,
    ContentMargin,
    DensityPreset,
    AutoFitInstructions,
    MinimumInstructionSize,
    ToolbarTextSize,
    IconSize,
    TabSpacing,
    TabVerticalSpacing,
    DetailSize,
    FooterSize,
    WorkspaceZoom,
    NotebookFontSize,
    NotebookPreviewZoom,
    NotebookSpellCheck,
    PlainNotebookPreview,
    ShowNextAction,
    ShowHelper,
    ShowClock,
    ShowBreakReturn,
    ShowIcons,
    ShowQuickCapture,
    ShowProgressStrip,
    ShowLocalClock,
    LocalClock24Hour,
    LocalClockSeconds,
    FollowWindowsClock,
    ShowLocalDate,
    ShowSystemStatus,
    ShowEmojiPicker,
    CompactSystemStatus,
    StartCompact,
    ExtendedShortcuts,
    MaskWindowsKey,
    LegacyLocalKeys,
    RecordHistoryByDefault,
    SpokenRemindersByDefault,
    StatusAnnouncementLevel,
    IntentionReminderMinutes,
    ComfortMode,
    ComfortStrength,
    ComfortTint,
    Background,
    Toolbar,
    Selection,
    TextColor,
    Accent,
    Separator,
    Typography,
    UseThemeTypography,
    FontOverrides
}

/// <summary>One current, saved and default setting row used by the filterable comparison view.</summary>
/// <param name="Key">Stable setting identity.</param>
/// <param name="Category">Reader-facing settings section.</param>
/// <param name="Label">Short setting name.</param>
/// <param name="CurrentValue">Draft value currently shown by the controls.</param>
/// <param name="SavedValue">Accepted saved value.</param>
/// <param name="DefaultValue">Reset default value.</param>
internal sealed record WorkspaceSettingComparisonRow(WorkspaceSettingKey Key, string Category, string Label,
    string CurrentValue, string SavedValue, string DefaultValue)
{
    /// <summary>Whether the draft differs from the accepted saved value.</summary>
    internal bool DiffersFromSaved => !string.Equals(CurrentValue, SavedValue, StringComparison.Ordinal);

    /// <summary>Whether the draft differs from the reset default.</summary>
    internal bool DiffersFromDefault => !string.Equals(CurrentValue, DefaultValue, StringComparison.Ordinal);

    /// <summary>Compact filterable text with all three values and explicit changed markers.</summary>
    public string Summary => $"{(DiffersFromSaved ? "DRAFT DIFF" : "SAME")} · {Category} · {Label}: draft {CurrentValue}; saved {SavedValue}; default {DefaultValue}";

    /// <summary>Readable Markdown line for copied comparison summaries.</summary>
    public string MarkdownLine => $"- **{Category} · {Label}**: draft `{CurrentValue}`; saved `{SavedValue}`; default `{DefaultValue}`" +
        (DiffersFromSaved ? " · **differs from saved**" : "");
}

/// <summary>One presentation value that a named focus profile would change.</summary>
/// <param name="Setting">Setting key changed by the profile.</param>
/// <param name="Label">Short setting name.</param>
/// <param name="CurrentValue">Value in the current draft.</param>
/// <param name="ProposedValue">Value the profile would apply.</param>
internal sealed record WorkspaceProfileChange(WorkspaceSettingKey Setting, string Label, string CurrentValue, string ProposedValue)
{
    /// <summary>Whether applying the profile changes this draft value.</summary>
    internal bool Changed => !string.Equals(CurrentValue, ProposedValue, StringComparison.Ordinal);

    /// <summary>Readable preview line for the profile list and copied summary.</summary>
    public string Summary => (Changed ? "CHANGE" : "SAME") + $" · {Label}: {CurrentValue} → {ProposedValue}";
}

/// <summary>A named presentation-only preset layered onto existing workspace preferences.</summary>
/// <param name="Id">Stable lowercase profile identity.</param>
/// <param name="Name">Reader-facing preset name.</param>
/// <param name="Description">Purpose and scope note; never includes restrictions or storage changes.</param>
/// <param name="Values">Presentation values copied only for <see cref="WorkspaceProfiles.ChangedKeys"/>.</param>
internal sealed record WorkspaceProfile(string Id, string Name, string Description, WorkspacePreferences Values)
{
    /// <summary>Readable composer label.</summary>
    public override string ToString() => Name + " — " + Description;
}

/// <summary>Reads, displays and copies individual workspace settings without touching unrelated preferences.</summary>
internal static class WorkspaceSettingValues
{
    /// <summary>All comparison keys in stable settings order.</summary>
    internal static WorkspaceSettingKey[] All { get; } = Enum.GetValues<WorkspaceSettingKey>();

    /// <summary>Returns the reader-facing settings section for one key.</summary>
    /// <param name="key">Setting identity.</param>
    /// <returns>Section label matching the settings dialog.</returns>
    internal static string Category(WorkspaceSettingKey key) => key switch
    {
        WorkspaceSettingKey.HeadingSize or WorkspaceSettingKey.InstructionSize or WorkspaceSettingKey.ContentMargin or WorkspaceSettingKey.DensityPreset or
        WorkspaceSettingKey.AutoFitInstructions or WorkspaceSettingKey.MinimumInstructionSize or WorkspaceSettingKey.ToolbarTextSize or
        WorkspaceSettingKey.IconSize or WorkspaceSettingKey.TabSpacing or WorkspaceSettingKey.TabVerticalSpacing or
        WorkspaceSettingKey.DetailSize or WorkspaceSettingKey.FooterSize or WorkspaceSettingKey.WorkspaceZoom => "Sizing & spacing",
        WorkspaceSettingKey.NotebookFontSize or WorkspaceSettingKey.NotebookPreviewZoom or WorkspaceSettingKey.NotebookSpellCheck or
        WorkspaceSettingKey.PlainNotebookPreview => "Notebook",
        WorkspaceSettingKey.ShowNextAction or WorkspaceSettingKey.ShowHelper or WorkspaceSettingKey.ShowClock or
        WorkspaceSettingKey.ShowBreakReturn or WorkspaceSettingKey.ShowIcons or WorkspaceSettingKey.ShowQuickCapture or
        WorkspaceSettingKey.ShowProgressStrip or WorkspaceSettingKey.ShowLocalClock or WorkspaceSettingKey.LocalClock24Hour or
        WorkspaceSettingKey.LocalClockSeconds or WorkspaceSettingKey.FollowWindowsClock or WorkspaceSettingKey.ShowLocalDate or
        WorkspaceSettingKey.ShowSystemStatus or WorkspaceSettingKey.ShowEmojiPicker or WorkspaceSettingKey.CompactSystemStatus or
        WorkspaceSettingKey.StartCompact => "Visibility",
        WorkspaceSettingKey.ExtendedShortcuts or WorkspaceSettingKey.MaskWindowsKey or WorkspaceSettingKey.LegacyLocalKeys or
        WorkspaceSettingKey.RecordHistoryByDefault or WorkspaceSettingKey.SpokenRemindersByDefault or
        WorkspaceSettingKey.StatusAnnouncementLevel or WorkspaceSettingKey.IntentionReminderMinutes => "Session behavior",
        WorkspaceSettingKey.ComfortMode or WorkspaceSettingKey.ComfortStrength or WorkspaceSettingKey.ComfortTint => "Visual comfort",
        WorkspaceSettingKey.Typography or WorkspaceSettingKey.UseThemeTypography or WorkspaceSettingKey.FontOverrides => "Typography",
        _ => "Theme"
    };

    /// <summary>Returns a short reader-facing name for one setting key.</summary>
    /// <param name="key">Setting identity.</param>
    /// <returns>Concise label without the category prefix.</returns>
    internal static string Label(WorkspaceSettingKey key) => key switch
    {
        WorkspaceSettingKey.HeadingSize => "Title size",
        WorkspaceSettingKey.InstructionSize => "Instruction size",
        WorkspaceSettingKey.ContentMargin => "Application content margin",
        WorkspaceSettingKey.DensityPreset => "Spacing density preset",
        WorkspaceSettingKey.AutoFitInstructions => "Auto-fit instructions",
        WorkspaceSettingKey.MinimumInstructionSize => "Minimum fitted instruction size",
        WorkspaceSettingKey.ToolbarTextSize => "Toolbar text size",
        WorkspaceSettingKey.IconSize => "Tool icon size",
        WorkspaceSettingKey.TabSpacing => "Horizontal tab padding",
        WorkspaceSettingKey.TabVerticalSpacing => "Vertical tab padding",
        WorkspaceSettingKey.DetailSize => "Helper and next-action size",
        WorkspaceSettingKey.FooterSize => "Footer text size",
        WorkspaceSettingKey.WorkspaceZoom => "Workspace UI zoom",
        WorkspaceSettingKey.NotebookFontSize => "Notebook source text size",
        WorkspaceSettingKey.NotebookPreviewZoom => "Notebook rendered zoom",
        WorkspaceSettingKey.NotebookSpellCheck => "Check notebook spelling",
        WorkspaceSettingKey.PlainNotebookPreview => "Plain rendered notebook fonts",
        WorkspaceSettingKey.ShowNextAction => "Show next action",
        WorkspaceSettingKey.ShowHelper => "Show toolbar helper",
        WorkspaceSettingKey.ShowClock => "Show session elapsed time",
        WorkspaceSettingKey.ShowBreakReturn => "Show break return card",
        WorkspaceSettingKey.ShowIcons => "Show application icons",
        WorkspaceSettingKey.ShowQuickCapture => "Show quick thought capture",
        WorkspaceSettingKey.ShowProgressStrip => "Show recorded progress strip",
        WorkspaceSettingKey.ShowLocalClock => "Show local clock",
        WorkspaceSettingKey.LocalClock24Hour => "24-hour local clock",
        WorkspaceSettingKey.LocalClockSeconds => "Show local clock seconds",
        WorkspaceSettingKey.FollowWindowsClock => "Follow Windows regional clock format",
        WorkspaceSettingKey.ShowLocalDate => "Show local date",
        WorkspaceSettingKey.ShowSystemStatus => "Show system status",
        WorkspaceSettingKey.ShowEmojiPicker => "Show emoji and more",
        WorkspaceSettingKey.CompactSystemStatus => "Compact system status",
        WorkspaceSettingKey.StartCompact => "Start in compact view",
        WorkspaceSettingKey.ExtendedShortcuts => "Extended distraction shortcut filtering",
        WorkspaceSettingKey.MaskWindowsKey => "Mask standalone Windows-key Start activation",
        WorkspaceSettingKey.LegacyLocalKeys => "Legacy local browser key behavior",
        WorkspaceSettingKey.RecordHistoryByDefault => "Record local history by default",
        WorkspaceSettingKey.SpokenRemindersByDefault => "Speak timed reminders by default",
        WorkspaceSettingKey.StatusAnnouncementLevel => "Accessible status announcement verbosity",
        WorkspaceSettingKey.IntentionReminderMinutes => "Intention reminder interval",
        WorkspaceSettingKey.ComfortMode => "Visual comfort mode",
        WorkspaceSettingKey.ComfortStrength => "Visual comfort strength",
        WorkspaceSettingKey.ComfortTint => "Reading tint color",
        WorkspaceSettingKey.Background => "Workspace background",
        WorkspaceSettingKey.Toolbar => "Toolbar background",
        WorkspaceSettingKey.Selection => "Selected and hovered tab",
        WorkspaceSettingKey.TextColor => "Text color",
        WorkspaceSettingKey.Accent => "Accent color",
        WorkspaceSettingKey.Separator => "Separator color",
        WorkspaceSettingKey.Typography => "Theme font roles",
        WorkspaceSettingKey.UseThemeTypography => "Use theme typography",
        WorkspaceSettingKey.FontOverrides => "Personal font overrides",
        _ => key.ToString()
    };

    /// <summary>Formats one setting value for comparison and preview text.</summary>
    /// <param name="preferences">Preferences to inspect.</param>
    /// <param name="key">Setting identity.</param>
    /// <returns>Human-readable current value.</returns>
    internal static string Display(WorkspacePreferences preferences, WorkspaceSettingKey key) => key switch
    {
        WorkspaceSettingKey.HeadingSize => preferences.HeadingSize.ToString(),
        WorkspaceSettingKey.InstructionSize => preferences.InstructionSize is int size ? size.ToString() : "Inherit title size",
        WorkspaceSettingKey.ContentMargin => preferences.ContentMargin.ToString(),
        WorkspaceSettingKey.DensityPreset => WorkspaceDensity.Resolve(preferences.DensityPreset).Name,
        WorkspaceSettingKey.AutoFitInstructions => OnOff(preferences.AutoFitInstructions),
        WorkspaceSettingKey.MinimumInstructionSize => preferences.MinimumInstructionSize.ToString(),
        WorkspaceSettingKey.ToolbarTextSize => preferences.ToolbarTextSize.ToString(),
        WorkspaceSettingKey.IconSize => preferences.IconSize.ToString(),
        WorkspaceSettingKey.TabSpacing => preferences.TabSpacing.ToString(),
        WorkspaceSettingKey.TabVerticalSpacing => preferences.TabVerticalSpacing.ToString(),
        WorkspaceSettingKey.DetailSize => preferences.DetailSize.ToString(),
        WorkspaceSettingKey.FooterSize => preferences.FooterSize.ToString(),
        WorkspaceSettingKey.WorkspaceZoom => preferences.WorkspaceZoom + "%",
        WorkspaceSettingKey.NotebookFontSize => preferences.NotebookFontSize.ToString(),
        WorkspaceSettingKey.NotebookPreviewZoom => preferences.NotebookPreviewZoom + "%",
        WorkspaceSettingKey.NotebookSpellCheck => OnOff(preferences.NotebookSpellCheck),
        WorkspaceSettingKey.PlainNotebookPreview => OnOff(preferences.PlainNotebookPreview),
        WorkspaceSettingKey.ShowNextAction => OnOff(preferences.ShowNextAction),
        WorkspaceSettingKey.ShowHelper => OnOff(preferences.ShowHelper),
        WorkspaceSettingKey.ShowClock => OnOff(preferences.ShowClock),
        WorkspaceSettingKey.ShowBreakReturn => OnOff(preferences.ShowBreakReturn),
        WorkspaceSettingKey.ShowIcons => OnOff(preferences.ShowIcons),
        WorkspaceSettingKey.ShowQuickCapture => OnOff(preferences.ShowQuickCapture),
        WorkspaceSettingKey.ShowProgressStrip => OnOff(preferences.ShowProgressStrip),
        WorkspaceSettingKey.ShowLocalClock => OnOff(preferences.ShowLocalClock),
        WorkspaceSettingKey.LocalClock24Hour => OnOff(preferences.LocalClock24Hour),
        WorkspaceSettingKey.LocalClockSeconds => OnOff(preferences.LocalClockSeconds),
        WorkspaceSettingKey.FollowWindowsClock => OnOff(preferences.FollowWindowsClock),
        WorkspaceSettingKey.ShowLocalDate => OnOff(preferences.ShowLocalDate),
        WorkspaceSettingKey.ShowSystemStatus => OnOff(preferences.ShowSystemStatus),
        WorkspaceSettingKey.ShowEmojiPicker => OnOff(preferences.ShowEmojiPicker),
        WorkspaceSettingKey.CompactSystemStatus => OnOff(preferences.CompactSystemStatus),
        WorkspaceSettingKey.StartCompact => OnOff(preferences.StartCompact),
        WorkspaceSettingKey.ExtendedShortcuts => OnOff(preferences.ExtendedShortcuts),
        WorkspaceSettingKey.MaskWindowsKey => OnOff(preferences.MaskWindowsKey),
        WorkspaceSettingKey.LegacyLocalKeys => OnOff(preferences.LegacyLocalKeys),
        WorkspaceSettingKey.RecordHistoryByDefault => OnOff(preferences.RecordHistoryByDefault),
        WorkspaceSettingKey.SpokenRemindersByDefault => OnOff(preferences.SpokenRemindersByDefault),
        WorkspaceSettingKey.StatusAnnouncementLevel => preferences.StatusAnnouncementLevel,
        WorkspaceSettingKey.IntentionReminderMinutes => preferences.IntentionReminderMinutes == 0 ? "Off" : preferences.IntentionReminderMinutes + " min",
        WorkspaceSettingKey.ComfortMode => preferences.ComfortMode,
        WorkspaceSettingKey.ComfortStrength => preferences.ComfortStrength + "%",
        WorkspaceSettingKey.ComfortTint => preferences.ComfortTint,
        WorkspaceSettingKey.Background => preferences.Background,
        WorkspaceSettingKey.Toolbar => preferences.Toolbar,
        WorkspaceSettingKey.Selection => preferences.Selection,
        WorkspaceSettingKey.TextColor => preferences.TextColor,
        WorkspaceSettingKey.Accent => preferences.Accent,
        WorkspaceSettingKey.Separator => preferences.Separator,
        WorkspaceSettingKey.Typography => $"Interface {preferences.Typography.Interface}; Heading {preferences.Typography.Heading}; Source {preferences.Typography.Source}; Prose {preferences.Typography.Prose}; Code {preferences.Typography.Code}",
        WorkspaceSettingKey.UseThemeTypography => OnOff(preferences.UseThemeTypography),
        WorkspaceSettingKey.FontOverrides => DescribeOverrides(preferences.FontOverrides),
        _ => ""
    };

    /// <summary>Copies only the selected setting value from a source snapshot into the current draft.</summary>
    /// <param name="target">Current draft to update.</param>
    /// <param name="key">Single setting to restore.</param>
    /// <param name="source">Saved or default snapshot supplying the value.</param>
    /// <returns>Draft with only the selected setting changed.</returns>
    internal static WorkspacePreferences Apply(WorkspacePreferences target, WorkspaceSettingKey key, WorkspacePreferences source) => key switch
    {
        WorkspaceSettingKey.HeadingSize => target with { HeadingSize = source.HeadingSize },
        WorkspaceSettingKey.InstructionSize => target with { InstructionSize = source.InstructionSize },
        WorkspaceSettingKey.ContentMargin => target with { ContentMargin = source.ContentMargin },
        WorkspaceSettingKey.DensityPreset => target with { DensityPreset = source.DensityPreset },
        WorkspaceSettingKey.AutoFitInstructions => target with { AutoFitInstructions = source.AutoFitInstructions },
        WorkspaceSettingKey.MinimumInstructionSize => target with { MinimumInstructionSize = source.MinimumInstructionSize },
        WorkspaceSettingKey.ToolbarTextSize => target with { ToolbarTextSize = source.ToolbarTextSize },
        WorkspaceSettingKey.IconSize => target with { IconSize = source.IconSize },
        WorkspaceSettingKey.TabSpacing => target with { TabSpacing = source.TabSpacing },
        WorkspaceSettingKey.TabVerticalSpacing => target with { TabVerticalSpacing = source.TabVerticalSpacing },
        WorkspaceSettingKey.DetailSize => target with { DetailSize = source.DetailSize },
        WorkspaceSettingKey.FooterSize => target with { FooterSize = source.FooterSize },
        WorkspaceSettingKey.WorkspaceZoom => target with { WorkspaceZoom = source.WorkspaceZoom },
        WorkspaceSettingKey.NotebookFontSize => target with { NotebookFontSize = source.NotebookFontSize },
        WorkspaceSettingKey.NotebookPreviewZoom => target with { NotebookPreviewZoom = source.NotebookPreviewZoom },
        WorkspaceSettingKey.NotebookSpellCheck => target with { NotebookSpellCheck = source.NotebookSpellCheck },
        WorkspaceSettingKey.PlainNotebookPreview => target with { PlainNotebookPreview = source.PlainNotebookPreview },
        WorkspaceSettingKey.ShowNextAction => target with { ShowNextAction = source.ShowNextAction },
        WorkspaceSettingKey.ShowHelper => target with { ShowHelper = source.ShowHelper },
        WorkspaceSettingKey.ShowClock => target with { ShowClock = source.ShowClock },
        WorkspaceSettingKey.ShowBreakReturn => target with { ShowBreakReturn = source.ShowBreakReturn },
        WorkspaceSettingKey.ShowIcons => target with { ShowIcons = source.ShowIcons },
        WorkspaceSettingKey.ShowQuickCapture => target with { ShowQuickCapture = source.ShowQuickCapture },
        WorkspaceSettingKey.ShowProgressStrip => target with { ShowProgressStrip = source.ShowProgressStrip },
        WorkspaceSettingKey.ShowLocalClock => target with { ShowLocalClock = source.ShowLocalClock },
        WorkspaceSettingKey.LocalClock24Hour => target with { LocalClock24Hour = source.LocalClock24Hour },
        WorkspaceSettingKey.LocalClockSeconds => target with { LocalClockSeconds = source.LocalClockSeconds },
        WorkspaceSettingKey.FollowWindowsClock => target with { FollowWindowsClock = source.FollowWindowsClock },
        WorkspaceSettingKey.ShowLocalDate => target with { ShowLocalDate = source.ShowLocalDate },
        WorkspaceSettingKey.ShowSystemStatus => target with { ShowSystemStatus = source.ShowSystemStatus },
        WorkspaceSettingKey.ShowEmojiPicker => target with { ShowEmojiPicker = source.ShowEmojiPicker },
        WorkspaceSettingKey.CompactSystemStatus => target with { CompactSystemStatus = source.CompactSystemStatus },
        WorkspaceSettingKey.StartCompact => target with { StartCompact = source.StartCompact },
        WorkspaceSettingKey.ExtendedShortcuts => target with { ExtendedShortcuts = source.ExtendedShortcuts },
        WorkspaceSettingKey.MaskWindowsKey => target with { MaskWindowsKey = source.MaskWindowsKey },
        WorkspaceSettingKey.LegacyLocalKeys => target with { LegacyLocalKeys = source.LegacyLocalKeys },
        WorkspaceSettingKey.RecordHistoryByDefault => target with { RecordHistoryByDefault = source.RecordHistoryByDefault },
        WorkspaceSettingKey.SpokenRemindersByDefault => target with { SpokenRemindersByDefault = source.SpokenRemindersByDefault },
        WorkspaceSettingKey.StatusAnnouncementLevel => target with { StatusAnnouncementLevel = source.StatusAnnouncementLevel },
        WorkspaceSettingKey.IntentionReminderMinutes => target with { IntentionReminderMinutes = source.IntentionReminderMinutes },
        WorkspaceSettingKey.ComfortMode => target with { ComfortMode = source.ComfortMode },
        WorkspaceSettingKey.ComfortStrength => target with { ComfortStrength = source.ComfortStrength },
        WorkspaceSettingKey.ComfortTint => target with { ComfortTint = source.ComfortTint },
        WorkspaceSettingKey.Background => target with { Background = source.Background },
        WorkspaceSettingKey.Toolbar => target with { Toolbar = source.Toolbar },
        WorkspaceSettingKey.Selection => target with { Selection = source.Selection },
        WorkspaceSettingKey.TextColor => target with { TextColor = source.TextColor },
        WorkspaceSettingKey.Accent => target with { Accent = source.Accent },
        WorkspaceSettingKey.Separator => target with { Separator = source.Separator },
        WorkspaceSettingKey.Typography => target with { Typography = source.Typography },
        WorkspaceSettingKey.UseThemeTypography => target with { UseThemeTypography = source.UseThemeTypography },
        WorkspaceSettingKey.FontOverrides => target with { FontOverrides = source.FontOverrides },
        _ => target
    };

    private static string OnOff(bool value) => value ? "On" : "Off";

    private static string DescribeOverrides(WorkspaceFontOverrides overrides)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(overrides.Interface)) parts.Add("Interface: " + overrides.Interface);
        if (!string.IsNullOrWhiteSpace(overrides.Heading)) parts.Add("Heading: " + overrides.Heading);
        if (!string.IsNullOrWhiteSpace(overrides.Source)) parts.Add("Source: " + overrides.Source);
        if (!string.IsNullOrWhiteSpace(overrides.Prose)) parts.Add("Prose: " + overrides.Prose);
        if (!string.IsNullOrWhiteSpace(overrides.Code)) parts.Add("Code: " + overrides.Code);
        return parts.Count == 0 ? "No personal overrides" : string.Join("; ", parts);
    }
}

/// <summary>Builds and filters draft, saved and default settings rows and restores only selected rows.</summary>
internal static class WorkspaceSettingsComparison
{
    /// <summary>Builds one row per catalogued setting in stable order.</summary>
    /// <param name="current">Draft settings.</param>
    /// <param name="saved">Accepted saved settings.</param>
    /// <param name="defaults">Reset defaults; null uses <see cref="WorkspacePreferences.Default"/>.</param>
    /// <returns>Complete comparison rows including unchanged values.</returns>
    internal static WorkspaceSettingComparisonRow[] Build(WorkspacePreferences current, WorkspacePreferences saved,
        WorkspacePreferences? defaults = null)
    {
        WorkspacePreferences reset = defaults ?? WorkspacePreferences.Default;
        return WorkspaceSettingValues.All.Select(key => new WorkspaceSettingComparisonRow(key,
            WorkspaceSettingValues.Category(key), WorkspaceSettingValues.Label(key),
            WorkspaceSettingValues.Display(current, key), WorkspaceSettingValues.Display(saved, key),
            WorkspaceSettingValues.Display(reset, key))).ToArray();
    }

    /// <summary>Applies a literal trimmed case-insensitive filter to rows and their categories and values.</summary>
    /// <param name="rows">Rows to filter.</param>
    /// <param name="query">Optional filter text; blank returns all rows.</param>
    /// <returns>Matching rows in original order.</returns>
    internal static WorkspaceSettingComparisonRow[] Filter(IReadOnlyList<WorkspaceSettingComparisonRow> rows, string? query)
    {
        string term = (query ?? "").Trim();
        if (term.Length == 0)
            return rows.ToArray();
        return rows.Where(row => row.Summary.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            row.MarkdownLine.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    /// <summary>Restores only the selected setting keys from saved or default values into the current draft.</summary>
    /// <param name="current">Current draft.</param>
    /// <param name="saved">Saved accepted settings.</param>
    /// <param name="defaults">Reset defaults.</param>
    /// <param name="keys">Selected row identities; duplicates are ignored.</param>
    /// <param name="useDefaults">True to restore defaults; false to restore saved settings.</param>
    /// <returns>Draft with only selected settings changed.</returns>
    internal static WorkspacePreferences Restore(WorkspacePreferences current, WorkspacePreferences saved,
        WorkspacePreferences defaults, IEnumerable<WorkspaceSettingKey> keys, bool useDefaults)
    {
        WorkspacePreferences source = useDefaults ? defaults : saved;
        WorkspacePreferences result = current;
        foreach (WorkspaceSettingKey key in keys.Distinct())
            result = WorkspaceSettingValues.Apply(result, key, source);
        return result;
    }

    /// <summary>Builds a copyable Markdown comparison limited to rows currently differing from saved settings.</summary>
    /// <param name="rows">Comparison rows.</param>
    /// <returns>Markdown text with explicit draft/saved/default values.</returns>
    internal static string Markdown(IReadOnlyList<WorkspaceSettingComparisonRow> rows)
    {
        var lines = new List<string> { "# Workspace settings comparison", "",
            "Draft, saved and default values are shown as data. Restoring copies selected rows into the draft only; Save applies and Cancel discards." , "" };
        foreach (WorkspaceSettingComparisonRow row in rows.Where(item => item.DiffersFromSaved))
            lines.Add(row.MarkdownLine);
        if (lines.Count == 4)
            lines.Add("The current draft matches saved settings.");
        return string.Join(Environment.NewLine, lines);
    }
}

/// <summary>Defines the five named presentation-only focus profiles and their preview/apply helpers.</summary>
internal static class WorkspaceProfiles
{
    /// <summary>Presentation keys a profile may copy; colors, typography, keybindings, behavior and restrictions are never changed.</summary>
    internal static WorkspaceSettingKey[] ChangedKeys { get; } =
    {
        WorkspaceSettingKey.HeadingSize, WorkspaceSettingKey.InstructionSize, WorkspaceSettingKey.ContentMargin,
        WorkspaceSettingKey.AutoFitInstructions, WorkspaceSettingKey.MinimumInstructionSize, WorkspaceSettingKey.ToolbarTextSize,
        WorkspaceSettingKey.IconSize, WorkspaceSettingKey.TabSpacing, WorkspaceSettingKey.TabVerticalSpacing,
        WorkspaceSettingKey.DetailSize, WorkspaceSettingKey.FooterSize, WorkspaceSettingKey.WorkspaceZoom,
        WorkspaceSettingKey.NotebookFontSize, WorkspaceSettingKey.NotebookPreviewZoom, WorkspaceSettingKey.PlainNotebookPreview,
        WorkspaceSettingKey.ComfortMode, WorkspaceSettingKey.ComfortStrength, WorkspaceSettingKey.ComfortTint,
        WorkspaceSettingKey.ShowNextAction, WorkspaceSettingKey.ShowHelper, WorkspaceSettingKey.ShowClock,
        WorkspaceSettingKey.ShowIcons, WorkspaceSettingKey.ShowQuickCapture, WorkspaceSettingKey.ShowProgressStrip,
        WorkspaceSettingKey.ShowLocalClock, WorkspaceSettingKey.ShowLocalDate, WorkspaceSettingKey.ShowSystemStatus,
        WorkspaceSettingKey.ShowEmojiPicker
    };

    /// <summary>Named reading, writing, coding, research and revision presets.</summary>
    internal static WorkspaceProfile[] All { get; } =
    {
        Profile("reading", "Reading", "Larger prose, roomier margins, a warm reading tint and a calmer header.",
            Values(heading: 30, instruction: 28, margin: 20, autoFit: true, minimumInstruction: 18, toolbar: 14,
                icon: 28, tabSpacing: 8, tabVertical: 3, detail: 15, footer: 14, zoom: 100, notebookFont: 16,
                notebookZoom: 115, plainNotebook: true, comfortMode: "Reading tint", comfortStrength: 20,
                comfortTint: "#E6C890", next: true, helper: true, clock: false, icons: true, capture: true,
                strip: true, localClock: true, localDate: true, systemStatus: true, emojiPicker: true)),
        Profile("writing", "Writing", "Compact toolbar chrome, a larger notebook source and more note space.",
            Values(heading: 28, instruction: 26, margin: 12, autoFit: true, minimumInstruction: 17, toolbar: 13,
                icon: 26, tabSpacing: 6, tabVertical: 2, detail: 14, footer: 13, zoom: 100, notebookFont: 15,
                notebookZoom: 110, plainNotebook: false, comfortMode: "Off", comfortStrength: 30,
                comfortTint: "#E6C890", next: true, helper: true, clock: true, icons: true, capture: true,
                strip: true, localClock: true, localDate: false, systemStatus: false, emojiPicker: false)),
        Profile("coding", "Coding", "Tighter spacing, smaller chrome and more room for tool content.",
            Values(heading: 26, instruction: 24, margin: 8, autoFit: true, minimumInstruction: 16, toolbar: 13,
                icon: 24, tabSpacing: 6, tabVertical: 2, detail: 13, footer: 13, zoom: 100, notebookFont: 13,
                notebookZoom: 100, plainNotebook: false, comfortMode: "Off", comfortStrength: 30,
                comfortTint: "#E6C890", next: true, helper: true, clock: true, icons: true, capture: false,
                strip: false, localClock: false, localDate: false, systemStatus: false, emojiPicker: false)),
        Profile("research", "Research", "Readable notes with capture, progress and status visible together.",
            Values(heading: 30, instruction: 28, margin: 16, autoFit: true, minimumInstruction: 18, toolbar: 14,
                icon: 28, tabSpacing: 8, tabVertical: 3, detail: 15, footer: 14, zoom: 100, notebookFont: 16,
                notebookZoom: 115, plainNotebook: true, comfortMode: "Reading tint", comfortStrength: 25,
                comfortTint: "#E6C890", next: true, helper: true, clock: true, icons: true, capture: true,
                strip: true, localClock: true, localDate: true, systemStatus: true, emojiPicker: true)),
        Profile("revision", "Revision", "Clearer title hierarchy, larger notes and visible progress for review.",
            Values(heading: 32, instruction: 30, margin: 16, autoFit: true, minimumInstruction: 19, toolbar: 14,
                icon: 28, tabSpacing: 8, tabVertical: 3, detail: 15, footer: 14, zoom: 100, notebookFont: 15,
                notebookZoom: 110, plainNotebook: true, comfortMode: "Off", comfortStrength: 30,
                comfortTint: "#E6C890", next: true, helper: false, clock: true, icons: true, capture: true,
                strip: true, localClock: true, localDate: true, systemStatus: false, emojiPicker: false))
    };

    /// <summary>Finds one profile by its stable lowercase identity.</summary>
    /// <param name="id">Profile identity.</param>
    /// <returns>Matching profile, or null.</returns>
    internal static WorkspaceProfile? Find(string? id) =>
        All.FirstOrDefault(profile => string.Equals(profile.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>Layers only a profile's presentation keys onto existing preferences.</summary>
    /// <param name="current">Current draft to layer onto.</param>
    /// <param name="profile">Selected presentation preset.</param>
    /// <returns>Draft with profile presentation keys applied; unrelated settings stay unchanged.</returns>
    internal static WorkspacePreferences Apply(WorkspacePreferences current, WorkspaceProfile profile)
    {
        WorkspacePreferences result = current;
        foreach (WorkspaceSettingKey key in ChangedKeys)
            result = WorkspaceSettingValues.Apply(result, key, profile.Values);
        return result;
    }

    /// <summary>Builds an ordered preview of every key a profile would change from the current draft.</summary>
    /// <param name="current">Current draft.</param>
    /// <param name="profile">Selected preset.</param>
    /// <returns>Change rows showing current and proposed values.</returns>
    internal static WorkspaceProfileChange[] Preview(WorkspacePreferences current, WorkspaceProfile profile) =>
        ChangedKeys.Select(key => new WorkspaceProfileChange(key, WorkspaceSettingValues.Label(key),
            WorkspaceSettingValues.Display(current, key), WorkspaceSettingValues.Display(profile.Values, key))).ToArray();

    private static WorkspaceProfile Profile(string id, string name, string description, WorkspacePreferences values) =>
        new(id, name, description, values);

    private static WorkspacePreferences Values(int heading, int instruction, int margin, bool autoFit,
        int minimumInstruction, int toolbar, int icon, int tabSpacing, int tabVertical, int detail, int footer,
        int zoom, int notebookFont, int notebookZoom, bool plainNotebook, string comfortMode, int comfortStrength,
        string comfortTint, bool next, bool helper, bool clock, bool icons, bool capture, bool strip, bool localClock,
        bool localDate, bool systemStatus, bool emojiPicker) => new(heading, margin, next, helper, clock)
    {
        InstructionSize = instruction,
        AutoFitInstructions = autoFit,
        MinimumInstructionSize = minimumInstruction,
        ToolbarTextSize = toolbar,
        IconSize = icon,
        TabSpacing = tabSpacing,
        TabVerticalSpacing = tabVertical,
        DetailSize = detail,
        FooterSize = footer,
        WorkspaceZoom = zoom,
        NotebookFontSize = notebookFont,
        NotebookPreviewZoom = notebookZoom,
        PlainNotebookPreview = plainNotebook,
        ComfortMode = comfortMode,
        ComfortStrength = comfortStrength,
        ComfortTint = comfortTint,
        ShowIcons = icons,
        ShowQuickCapture = capture,
        ShowProgressStrip = strip,
        ShowLocalClock = localClock,
        ShowLocalDate = localDate,
        ShowSystemStatus = systemStatus,
        ShowEmojiPicker = emojiPicker
    };
}

/// <summary>Spacing values for one comfortable, standard or compact density preset.</summary>
/// <param name="Name">Stable reader-facing name.</param>
/// <param name="Description">Scope and boundary explanation.</param>
/// <param name="ContentMarginAdjustment">Offset added to the configured content margin, clamped to 0–32.</param>
/// <param name="FooterTop">Top footer spacing in DIPs.</param>
/// <param name="FooterBottom">Bottom footer spacing in DIPs.</param>
/// <param name="SectionGap">Representative spacing between workspace sections in DIPs.</param>
/// <param name="ButtonPaddingX">Horizontal button padding in DIPs.</param>
/// <param name="ButtonPaddingY">Vertical button padding in DIPs.</param>
/// <param name="MinimumHitTarget">Minimum button height in DIPs, retained for every preset.</param>
/// <param name="TabHorizontalAdjustment">Offset added to horizontal tab padding, clamped to 2–24.</param>
/// <param name="TabVerticalAdjustment">Offset added to vertical tab padding, clamped to 2–12.</param>
internal sealed record WorkspaceDensityProfile(string Name, string Description, int ContentMarginAdjustment,
    int FooterTop, int FooterBottom, int SectionGap, int ButtonPaddingX, int ButtonPaddingY,
    int MinimumHitTarget, int TabHorizontalAdjustment, int TabVerticalAdjustment);

/// <summary>Spacing presets and layout calculations independent of font size and workspace zoom.</summary>
internal static class WorkspaceDensity
{
    /// <summary>Supported visible density labels.</summary>
    internal static readonly string[] Options = { "Comfortable", "Standard", "Compact" };

    /// <summary>Default density that preserves the original workspace spacing.</summary>
    internal const string DefaultName = "Standard";

    /// <summary>All spacing profiles in option order.</summary>
    internal static readonly WorkspaceDensityProfile[] Profiles =
    {
        new("Comfortable", "Roomier spacing around content, footer and controls while keeping every hit target at least 34 DIP high.",
            4, 14, 20, 10, 14, 7, 34, 2, 1),
        new("Standard", "Original workspace spacing with 30 DIP minimum button height.",
            0, 10, 16, 8, 12, 6, 30, 0, 0),
        new("Compact", "Tighter spacing without shrinking text or zoom, retaining at least 28 DIP hit targets.",
            -4, 6, 10, 4, 10, 5, 28, -2, -1)
    };

    /// <summary>True when a preset name is one of the supported choices.</summary>
    /// <param name="name">Candidate preset name.</param>
    internal static bool IsValid(string? name) => !string.IsNullOrWhiteSpace(name) &&
        Options.Contains(name, StringComparer.OrdinalIgnoreCase);

    /// <summary>Resolves a preset name to its canonical profile, falling back to Standard.</summary>
    /// <param name="name">Preset name.</param>
    internal static WorkspaceDensityProfile Resolve(string? name) =>
        Profiles.FirstOrDefault(profile => string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase)) ?? Profiles[1];

    /// <summary>Applies a density adjustment to an accepted content margin without changing font or zoom.</summary>
    /// <param name="contentMargin">Configured content margin in DIPs.</param>
    /// <param name="name">Density preset name.</param>
    internal static int ContentMargin(int contentMargin, string? name) =>
        Math.Clamp(contentMargin + Resolve(name).ContentMarginAdjustment, 0, 32);

    /// <summary>Applies a density adjustment to horizontal tab padding, preserving the minimum hit target spacing.</summary>
    /// <param name="tabSpacing">Configured horizontal tab padding.</param>
    /// <param name="name">Density preset name.</param>
    internal static int TabSpacing(int tabSpacing, string? name) =>
        Math.Clamp(tabSpacing + Resolve(name).TabHorizontalAdjustment, 2, 24);

    /// <summary>Applies a density adjustment to vertical tab padding.</summary>
    /// <param name="tabVerticalSpacing">Configured vertical tab padding.</param>
    /// <param name="name">Density preset name.</param>
    internal static int TabVerticalSpacing(int tabVerticalSpacing, string? name) =>
        Math.Clamp(tabVerticalSpacing + Resolve(name).TabVerticalAdjustment, 2, 12);

    /// <summary>Readable spacing and hit-target summary for previews and status text.</summary>
    /// <param name="name">Density preset name.</param>
    internal static string Summary(string? name)
    {
        WorkspaceDensityProfile profile = Resolve(name);
        return $"{profile.Name} spacing: footer {profile.FooterTop}/{profile.FooterBottom} DIP, sections {profile.SectionGap} DIP, buttons {profile.ButtonPaddingX}×{profile.ButtonPaddingY} padding, minimum hit target {profile.MinimumHitTarget} DIP. Independent of font size and workspace zoom.";
    }
}

/// <summary>Model-only result for one simulated responsive width, zoom and density combination.</summary>
/// <param name="WindowWidth">Simulated workspace width in DIPs.</param>
/// <param name="ZoomPercent">Simulated application UI zoom.</param>
/// <param name="Density">Simulated density preset.</param>
/// <param name="EffectiveWidth">Width available to controls after applying zoom.</param>
/// <param name="EdgePadding">Representative control padding in DIPs.</param>
/// <param name="Gap">Representative control gap in DIPs.</param>
/// <param name="RepresentativeFontSize">Representative control font size in DIPs.</param>
/// <param name="VisibleControls">Controls that fit in the representative strip.</param>
/// <param name="OverflowControls">Controls that would move to overflow.</param>
/// <param name="OverflowMarkers">Explicit overflow marker lines for display.</param>
internal sealed record WorkspaceLayoutPreviewResult(int WindowWidth, int ZoomPercent, string Density,
    double EffectiveWidth, double EdgePadding, double Gap, double RepresentativeFontSize,
    string[] VisibleControls, string[] OverflowControls, string[] OverflowMarkers)
{
    /// <summary>States that this model changes no layout or foreign window.</summary>
    internal bool IsPreviewOnly => true;

    /// <summary>Compact description of the simulated conditions and overflow result.</summary>
    internal string Summary => $"{WindowWidth} DIP window · {ZoomPercent}% zoom · {Density} density · effective {EffectiveWidth:0} DIP · " +
        $"{VisibleControls.Length} visible control(s), {OverflowControls.Length} overflow" +
        (OverflowControls.Length == 0 ? " (no overflow markers)." : " (" + string.Join(", ", OverflowControls) + " move to More).");

    /// <summary>Explicit limitation note for UI and copied text.</summary>
    internal const string ValidationNote = "Preview only: this changes no workspace or foreign window and persists nothing. Actual WPF layout, hit targets and high-contrast behavior must be validated on Windows.";
}

/// <summary>Evaluates representative responsive toolbar layouts without resizing the real workspace.</summary>
internal static class WorkspaceLayoutPreview
{
    /// <summary>Representative control labels in stable toolbar order.</summary>
    internal static readonly string[] Controls =
        { "Configuration", "Task home", "Focus tools", "Notebook", "Break", "Exit review", "Help" };

    /// <summary>Computes representative spacing and overflow markers for one simulated condition set.</summary>
    /// <param name="windowWidth">Simulated workspace width in DIPs; clamped to 320–1600.</param>
    /// <param name="zoomPercent">Simulated application UI zoom; clamped to 75–125.</param>
    /// <param name="density">Comfortable, Standard or Compact density.</param>
    /// <returns>Model-only preview result; never mutates the workspace or a foreign window.</returns>
    internal static WorkspaceLayoutPreviewResult Evaluate(int windowWidth, int zoomPercent, string? density)
    {
        int width = Math.Clamp(windowWidth, 320, 1600);
        int zoom = Math.Clamp(zoomPercent, WorkspacePreferences.MinimumWorkspaceZoom, WorkspacePreferences.MaximumWorkspaceZoom);
        string chosenDensity = WorkspaceDensity.Options.FirstOrDefault(option =>
            string.Equals(option, density, StringComparison.OrdinalIgnoreCase)) ?? "Standard";
        (double padding, double gap, double fontSize) = chosenDensity switch
        {
            "Comfortable" => (12, 8, 14),
            "Compact" => (4, 4, 12),
            _ => (8, 6, 13)
        };
        double effectiveWidth = width * 100.0 / zoom;
        var visible = new List<string>();
        var overflow = new List<string>();
        double used = 0;
        const double reservedForOverflow = 62;
        foreach (string control in Controls)
        {
            double estimated = control.Length * fontSize * 0.62 + padding * 2;
            double next = used == 0 ? estimated : used + gap + estimated;
            if (overflow.Count == 0 && next <= effectiveWidth - reservedForOverflow)
            {
                visible.Add(control);
                used = next;
            }
            else
            {
                overflow.Add(control);
            }
        }
        if (overflow.Count > 0)
            visible.Add("More");
        var markers = new List<string>();
        if (overflow.Count == 0)
            markers.Add("No overflow markers at this condition set.");
        else
            foreach (string item in overflow)
                markers.Add($"Overflow marker: {item} would move to More.");
        return new WorkspaceLayoutPreviewResult(width, zoom, chosenDensity, effectiveWidth, padding, gap, fontSize,
            visible.ToArray(), overflow.ToArray(), markers.ToArray());
    }
}
