using Lockdown_and_Focus.Settings;
using System.Globalization;

namespace Lockdown_and_Focus.Session;

/// <summary>Pure shortcut action definition used by contextual reference and testable helpers.</summary>
/// <param name="Id">Stable action identity.</param>
/// <param name="Name">Readable action name.</param>
/// <param name="Scope">Workspace or Editor scope.</param>
/// <param name="Default">Default chord, or empty when unbound.</param>
internal sealed record ShortcutAction(string Id, string Name, string Scope, string Default);

/// <summary>One saved or default shortcut row for contextual reference and review.</summary>
/// <param name="Scope">Workspace or Editor scope.</param>
/// <param name="Name">Readable action name.</param>
/// <param name="Chord">Current chord, or empty when unbound.</param>
/// <param name="Source">Whether the row uses its default, a custom binding or is unbound.</param>
/// <param name="Conflict">Conflicting action names when the same chord is repeated, otherwise empty.</param>
internal sealed record ShortcutReferenceRow(string Scope, string Name, string Chord, string Source, string Conflict)
{
    /// <summary>Readable list row with scope, chord, source and conflict state.</summary>
    public string Display => Scope + " · " + Name + ": " + (Chord.Length == 0 ? "Unbound" : Chord) + " · " + Source +
        (Conflict.Length == 0 ? "" : " · " + Conflict);
}

/// <summary>Read-only contextual shortcut reference built from saved local bindings.</summary>
internal static class WorkspaceShortcutReference
{
    /// <summary>Explains the fixed native and recovery shortcuts outside local rebinding.</summary>
    internal const string ReservedNote = "Native editing, AltGr, Windows key combinations and emergency or recovery controls stay native and are never intercepted here.";

    /// <summary>Chooses the contextual scope from whether a notebook editor has keyboard focus.</summary>
    /// <param name="editorFocused">Whether focus is inside an editable notebook or Markdown editor.</param>
    /// <returns>Editor when an editor is focused, otherwise Workspace.</returns>
    internal static string DetectScope(bool editorFocused) => editorFocused ? "Editor" : "Workspace";

    /// <summary>Returns a saved-binding problem without replacing the effective fallback bindings.</summary>
    /// <param name="overrides">Saved local overrides.</param>
    /// <param name="actions">Action definitions in stable order.</param>
    /// <param name="validate">Validator for the merged saved bindings.</param>
    /// <returns>Validation message when saved overrides are invalid, otherwise null.</returns>
    internal static string? SavedIssue(Dictionary<string, string>? overrides, IReadOnlyList<ShortcutAction> actions, Func<Dictionary<string, string>, string?> validate)
    {
        if (overrides is null || overrides.Count == 0) return null;
        var merged = actions.ToDictionary(action => action.Id, action => action.Default, StringComparer.Ordinal);
        foreach (var pair in overrides)
            if (merged.ContainsKey(pair.Key)) merged[pair.Key] = pair.Value ?? "";
        return validate(merged);
    }

    /// <summary>Builds contextual shortcut rows from effective saved bindings with conflict and search filtering.</summary>
    /// <param name="effectiveBindings">Effective saved bindings; invalid saved overrides are already rejected by the caller.</param>
    /// <param name="actions">Action definitions in stable order.</param>
    /// <param name="scope">Detected or selected scope.</param>
    /// <param name="query">Whitespace-separated search terms.</param>
    /// <param name="allScopes">Whether rows for every scope are included.</param>
    /// <returns>Matching rows in stable action order.</returns>
    internal static ShortcutReferenceRow[] Rows(IReadOnlyDictionary<string, string>? effectiveBindings, IReadOnlyList<ShortcutAction> actions, string scope, string query, bool allScopes)
    {
        var effective = actions.ToDictionary(action => action.Id, action => action.Default, StringComparer.Ordinal);
        if (effectiveBindings is not null)
            foreach (var action in actions)
                if (effectiveBindings.TryGetValue(action.Id, out string? value)) effective[action.Id] = value ?? "";
        var used = actions
            .Where(action => effective[action.Id].Length > 0)
            .GroupBy(action => effective[action.Id], StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Select(action => action.Name).ToArray(), StringComparer.OrdinalIgnoreCase);
        string[] terms = (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return actions
            .Where(action => allScopes || action.Scope == scope)
            .Select(action =>
            {
                string chord = effective[action.Id];
                string source = chord.Length == 0 ? (action.Default.Length == 0 ? "Default unbound" : "Custom unbound") :
                    chord == action.Default ? "Default" : "Custom";
                string conflict = chord.Length > 0 && used.TryGetValue(chord, out string[]? others) && others.Length > 1
                    ? "Conflict with " + string.Join(", ", others.Where(name => name != action.Name))
                    : "";
                return new ShortcutReferenceRow(action.Scope, action.Name, chord, source, conflict);
            })
            .Where(row => terms.All(term =>
                (row.Scope + " " + row.Name + " " + row.Chord + " " + row.Source + " " + row.Conflict)
                    .Contains(term, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
    }

    /// <summary>Formats visible rows as a plain-text reference suitable for clipboard copy.</summary>
    /// <param name="rows">Rows to include.</param>
    /// <returns>One shortcut per line.</returns>
    internal static string CopyText(IEnumerable<ShortcutReferenceRow> rows) =>
        string.Join(Environment.NewLine, rows.Select(row => row.Scope + " · " + row.Name + ": " +
            (row.Chord.Length == 0 ? "Unbound" : row.Chord) + " · " + row.Source +
            (row.Conflict.Length == 0 ? "" : " · " + row.Conflict)));
}

/// <summary>Settings page that directly exposes one accessibility overview section.</summary>
internal enum AccessibilityTarget
{
    None,
    ThemeSettings,
    TypographySettings,
    SizingSettings,
    VisibilitySettings,
    ComfortSettings,
    ShortcutReference,
    Keybindings
}

/// <summary>One central accessibility index row with current state and an optional settings route.</summary>
/// <param name="Title">Accessibility area.</param>
/// <param name="State">Current local state or honest limitation.</param>
/// <param name="Target">Related dialog or settings page.</param>
internal sealed record AccessibilitySection(string Title, string State, AccessibilityTarget Target)
{
    /// <summary>Readable row text.</summary>
    public string Display => Title + " · " + State;
}

/// <summary>Complete read-only accessibility overview with copyable summary.</summary>
/// <param name="Sections">Ordered sections for the overview list.</param>
/// <param name="Summary">Plain-text summary of all sections and guidance.</param>
internal sealed record AccessibilityOverview(AccessibilitySection[] Sections, string Summary);

/// <summary>Central accessibility index built from accepted settings and honest platform limits.</summary>
internal static class WorkspaceAccessibility
{
    /// <summary>Builds contrast, typography, sizing, motion, shortcut and assistive guidance state.</summary>
    /// <param name="preferences">Current accepted preferences.</param>
    /// <param name="highContrast">Whether Windows high contrast is active.</param>
    /// <param name="actions">Action definitions in stable order.</param>
    /// <param name="effectiveBindings">Effective saved bindings used for shortcut counts.</param>
    /// <param name="savedKeybindingIssue">Optional saved keybinding validation issue.</param>
    /// <returns>Structured overview and copyable summary.</returns>
    internal static AccessibilityOverview Build(WorkspacePreferences preferences, bool highContrast, IReadOnlyList<ShortcutAction> actions, IReadOnlyDictionary<string, string> effectiveBindings, string? savedKeybindingIssue = null)
    {
        double minimum = preferences.MinimumTextContrast;
        string contrast = highContrast
            ? "Windows high contrast is active; system colors take priority over the selected palette."
            : (preferences.PaletteName() ?? "Custom colors") + " · " + preferences.PalettePhase + " · minimum base contrast " +
                minimum.ToString("0.00", CultureInfo.InvariantCulture) + ":1 (4.5:1 required).";
        int personalFonts = new[] { preferences.FontOverrides.Interface, preferences.FontOverrides.Heading,
            preferences.FontOverrides.Source, preferences.FontOverrides.Prose, preferences.FontOverrides.Code }
            .Count(family => !string.IsNullOrWhiteSpace(family));
        string typography = (preferences.UseThemeTypography ? "Theme fonts supply base roles" : "Application default fonts apply") +
            " · " + personalFonts.ToString(CultureInfo.InvariantCulture) + " personal role override(s). Local fallback is used when a family is absent.";
        string sizing = "Workspace zoom " + preferences.WorkspaceZoom.ToString(CultureInfo.InvariantCulture) +
            "% · notebook preview zoom " + preferences.NotebookPreviewZoom.ToString(CultureInfo.InvariantCulture) +
            "% · compact start " + (preferences.StartCompact ? "on" : "off") +
            ". Embedded websites and native applications keep their own zoom.";
        string motion = "No global reduced-motion switch. Optional cabinet presentation has Reduce motion; browser reading has Reduce CSS animations. Windows animation settings remain OS-owned.";
        int bound = actions.Count(action => effectiveBindings.TryGetValue(action.Id, out string? chord) && !string.IsNullOrEmpty(chord));
        int custom = actions.Count(action => !effectiveBindings.TryGetValue(action.Id, out string? chord) ? action.Default.Length > 0 : chord != action.Default);
        int conflicts = actions.Where(action => effectiveBindings.TryGetValue(action.Id, out string? chord) && !string.IsNullOrEmpty(chord))
            .GroupBy(action => effectiveBindings[action.Id], StringComparer.OrdinalIgnoreCase)
            .Count(group => group.Count() > 1);
        string shortcut = bound.ToString(CultureInfo.InvariantCulture) + " bound shortcut(s) · " +
            custom.ToString(CultureInfo.InvariantCulture) + " custom · " +
            conflicts.ToString(CultureInfo.InvariantCulture) + " conflict(s) · " +
            (savedKeybindingIssue ?? "saved bindings are valid") + ". " + WorkspaceShortcutReference.ReservedNote;
        string assistive = "Use native focus, keyboard navigation and Windows high contrast as baseline support. " +
            "Status announcements: " + preferences.StatusAnnouncementLevel + ". " +
            "This overview describes source behavior; it is not an accessibility certification or a screen-reader test result.";
        var sections = new[]
        {
            new AccessibilitySection("Contrast", contrast, AccessibilityTarget.ThemeSettings),
            new AccessibilitySection("Typography", typography, AccessibilityTarget.TypographySettings),
            new AccessibilitySection("Sizing and visibility", sizing, AccessibilityTarget.SizingSettings),
            new AccessibilitySection("Motion and reading comfort", motion, AccessibilityTarget.ComfortSettings),
            new AccessibilitySection("Shortcuts and keyboard", shortcut, AccessibilityTarget.ShortcutReference),
            new AccessibilitySection("Assistive technology guidance", assistive, AccessibilityTarget.None)
        };
        string summary = string.Join(Environment.NewLine, sections.Select(section => section.Title + ": " + section.State));
        return new AccessibilityOverview(sections, summary);
    }
}

/// <summary>One settings dependency indicator explaining an indirect or scoped effect.</summary>
/// <param name="Area">Settings area.</param>
/// <param name="Detail">Current dependency or scope.</param>
internal sealed record SettingsDependency(string Area, string Detail)
{
    /// <summary>Readable indicator line.</summary>
    public string Display => Area + ": " + Detail;
}

/// <summary>Explains visible dependencies between workspace settings without changing their values.</summary>
internal static class WorkspaceSettingsGuidance
{
    /// <summary>Lists current dependencies and scoped effects for a draft or accepted preference set.</summary>
    /// <param name="value">Draft or accepted settings.</param>
    /// <param name="highContrast">Whether Windows high contrast is active.</param>
    /// <returns>Ordered indicators shown beside the settings preview.</returns>
    internal static SettingsDependency[] Dependencies(WorkspacePreferences value, bool highContrast)
    {
        var result = new List<SettingsDependency>();
        int personalFonts = new[] { value.FontOverrides.Interface, value.FontOverrides.Heading,
            value.FontOverrides.Source, value.FontOverrides.Prose, value.FontOverrides.Code }
            .Count(family => !string.IsNullOrWhiteSpace(family));
        result.Add(new SettingsDependency("Typography",
            (value.UseThemeTypography ? "theme fonts supply base roles" : "theme fonts are off; application defaults apply") +
            (personalFonts > 0 ? "; " + personalFonts.ToString(CultureInfo.InvariantCulture) + " personal override(s) take precedence" : "; no personal overrides") + "."));
        result.Add(new SettingsDependency("Instructions",
            value.AutoFitInstructions
                ? "Auto-fit is on: Instruction size is the maximum, and Minimum fitted instruction size limits shrinking."
                : "Auto-fit is off: Instruction size is fixed; Minimum fitted instruction size is dormant."));
        result.Add(new SettingsDependency("Visual comfort",
            (highContrast ? "suspended by Windows high contrast" :
                value.ComfortMode == "Off" ? "off; strength and tint values stay dormant" :
                value.ComfortMode == "Reading tint" ? "Reading tint uses the selected tint color at the effective strength" :
                    "Blue light reduction ignores the reading-tint color") + "."));
        result.Add(new SettingsDependency("Compact presentation",
            "Start compact applies to new sessions; the current compact toggle stays session-local and this draft does not switch it."));
        result.Add(new SettingsDependency("Session behavior",
            "History default and spoken reminders default apply to future sessions; announcement verbosity applies after Save. The current session keeps its explicit choices. Status announcements: " + value.StatusAnnouncementLevel + "."));
        result.Add(new SettingsDependency("Shortcuts",
            (value.ExtendedShortcuts ? "extended workspace shortcut profile is on" : "extended workspace shortcut profile is off") +
            "; Windows-key masking is " + (value.MaskWindowsKey ? "on" : "off") +
            ", stays foreground-scoped and fails open. Local keybindings never intercept native or recovery shortcuts."));
        result.Add(new SettingsDependency("Notebook",
            (value.PlainNotebookPreview ? "plain preview hides rendered Markdown formatting" : "rendered preview shows Markdown formatting") +
            "; Workspace zoom does not scale notebook rendered zoom or embedded content."));
        result.Add(new SettingsDependency("Task themes",
            "Task theme colors and enabled theme fonts override global settings for that task; they do not change this saved draft."));
        return result.ToArray();
    }
}

/// <summary>Real workspace control a replayable walkthrough can point to without changing state.</summary>
internal enum OnboardingTarget
{
    None,
    Configuration,
    Resources,
    ProgressTools,
    Notebook,
    FindActions,
    Break,
    EmergencyExit
}

/// <summary>One replayable walkthrough step tied to an implemented control and keyboard route.</summary>
/// <param name="Number">Stable step number.</param>
/// <param name="Title">Short step title.</param>
/// <param name="Guidance">Plain description of the real control and its scope.</param>
/// <param name="Keyboard">Keyboard equivalent and Escape behavior.</param>
/// <param name="Boundary">What viewing or using the control never does.</param>
/// <param name="Target">Real workspace control to focus when chosen.</param>
internal sealed record OnboardingStep(int Number, string Title, string Guidance, string Keyboard, string Boundary, OnboardingTarget Target)
{
    /// <summary>Readable list label.</summary>
    public string Display => Number.ToString(CultureInfo.InvariantCulture) + ". " + Title;

    /// <summary>Complete copyable step text.</summary>
    public string Detail => Display + Environment.NewLine + Guidance + Environment.NewLine +
        "Keyboard: " + Keyboard + Environment.NewLine + "Boundary: " + Boundary;
}

/// <summary>Read-only, replayable feature walkthroughs using actual workspace controls.</summary>
internal static class WorkspaceOnboarding
{
    /// <summary>Ordered short tours covering the core workspace without requiring any action.</summary>
    internal static OnboardingStep[] Steps { get; } = new[]
    {
        new OnboardingStep(1, "Choose or configure a task",
            "The Configuration button opens task selection and editing. Previewing a task does not start a session or open its tools.",
            "Alt sets keyboard access keys; Enter or Space opens Configuration and Escape closes dialogs.",
            "Browsing or selecting a task never launches resources or changes saved configuration.", OnboardingTarget.Configuration),
        new OnboardingStep(2, "Switch between configured tools",
            "The resource strip holds websites and desktop applications for the current task. Click a tool or use the tab manager to switch, reorder or hide session tabs.",
            "Tab moves through controls; arrow keys move inside the toolbar; Ctrl+Shift+Left/Right reorders a focused tab.",
            "Tooltips and optional purpose labels never launch a tool or force foreground focus.", OnboardingTarget.Resources),
        new OnboardingStep(3, "Record progress and set a break",
            "Focus tools edits the goal, checklist, parking lot, breaks and history consent. Take a break is always voluntary and ends whenever you choose.",
            "Enter activates the focused button; Alt+B reaches Take a break when available; Escape closes Focus tools.",
            "Progress is self-reported. Reminders never gate leaving, breaks or recovery.", OnboardingTarget.ProgressTools),
        new OnboardingStep(4, "Keep notes and capture thoughts",
            "The notebook and parking lot are separate task-local stores. Park thought keeps distractions out of the active tool without changing progress.",
            "Tab reaches notebook controls; Ctrl+Shift+M opens the keyboard navigation map; Escape leaves menus without editing notes.",
            "Opening notes never auto-launches a resource or records keyboard or browsing activity.", OnboardingTarget.Notebook),
        new OnboardingStep(5, "Find any action",
            "Find actions searches commands by name and alias, including accessibility, settings, study tools and guidance. Choosing a result performs only that action.",
            "Ctrl+Shift+F2 opens Find actions while the workspace has focus; type to filter, Up/Down selects and Enter activates.",
            "Searching or previewing a command never applies settings or switches tasks until you activate it.", OnboardingTarget.FindActions),
        new OnboardingStep(6, "Leave or take an optional break",
            "Ordinary exit opens the reflective exit sequence, while Emergency exit remains task-independent. A break pauses working time without ending the session.",
            "Tab reaches footer buttons; Escape cancels ordinary dialogs; Windows recovery stays native.",
            "A tour step is skippable and never changes restrictions, preferences, task state or exit requirements.", OnboardingTarget.EmergencyExit)
    };

    /// <summary>Formats selected steps as plain text for local clipboard copy.</summary>
    /// <param name="steps">Steps to copy.</param>
    /// <returns>Numbered multi-line walkthrough text.</returns>
    internal static string CopyText(IEnumerable<OnboardingStep> steps) =>
        string.Join(Environment.NewLine + Environment.NewLine, steps.Select(step => step.Detail));

    /// <summary>Summarizes how many replayable steps are available and that nothing runs automatically.</summary>
    /// <param name="steps">Available steps.</param>
    /// <returns>Short status text.</returns>
    internal static string Summary(IReadOnlyCollection<OnboardingStep> steps) =>
        steps.Count.ToString(CultureInfo.InvariantCulture) + " replayable walkthrough step(s). Nothing changes until you choose an action.";
}
