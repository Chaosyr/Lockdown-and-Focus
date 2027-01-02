using System.Globalization;
using System.IO;
using System.Text;

namespace Lockdown_and_Focus.Diagnostics;

/// <summary>One read-only local diagnostic report section with observed state and explicit limits.</summary>
/// <param name="Id">Stable lowercase report identity used by selective copy and export.</param>
/// <param name="Title">Reader-facing section title.</param>
/// <param name="Observed">Concise observed local state.</param>
/// <param name="Lines">Additional observed facts without private content.</param>
/// <param name="Boundary">Explicit statement of what this report does not establish.</param>
internal sealed record WorkspaceDiagnosticReport(string Id, string Title, string Observed, string[] Lines, string Boundary)
{
    /// <summary>Whether the report has stable identity, visible text and an explicit boundary.</summary>
    internal bool IsValid => !string.IsNullOrWhiteSpace(Id) && !string.IsNullOrWhiteSpace(Title) &&
        !string.IsNullOrWhiteSpace(Observed) && Lines is not null && Lines.All(line => line is not null) &&
        !string.IsNullOrWhiteSpace(Boundary);

    /// <summary>Complete local text for this report section.</summary>
    public string Text => $"[{Title}]\nStatus: {Observed}\n" +
        (Lines!.Length == 0 ? "" : string.Join("\n", Lines) + "\n") + "Boundary: " + Boundary;
}

/// <summary>Local observations supplied by the owning workspace without notebook text or secrets.</summary>
internal sealed record WorkspaceDiagnosticSnapshot
{
    /// <summary>Whether the local WebView2 runtime lookup returned a version.</summary>
    public bool WebView2Available { get; init; }
    /// <summary>Observed WebView2 runtime version text, when available.</summary>
    public string WebView2Version { get; init; } = "";
    /// <summary>Configured resources in the active task.</summary>
    public int ConfiguredResources { get; init; }
    /// <summary>Currently open retained toolbar tabs.</summary>
    public int OpenTabs { get; init; }
    /// <summary>Configured local executable resources in the active task.</summary>
    public int LocalExecutableResources { get; init; }
    /// <summary>Configured website resources in the active task.</summary>
    public int WebsiteResources { get; init; }
    /// <summary>Observed session context without resource targets or task text.</summary>
    public string EmbeddingObservation { get; init; } = "";
    /// <summary>Whether the local focus storage directory exists.</summary>
    public bool StorageAvailable { get; init; }
    /// <summary>Local storage directory; redacted before display.</summary>
    public string StorageDirectory { get; init; } = "";
    /// <summary>Total bytes observed under the local focus storage directory.</summary>
    public long StorageBytes { get; init; }
    /// <summary>Number of files observed under the local focus storage directory.</summary>
    public int StorageFiles { get; init; }
    /// <summary>Number of notebook pages in the active session snapshot.</summary>
    public int NotebookPages { get; init; }
    /// <summary>Number of retained notebook recovery revisions in the active session snapshot.</summary>
    public int NotebookRevisions { get; init; }
    /// <summary>Observed checkpoint state without raw error text or paths.</summary>
    public string StorageObservation { get; init; } = "";
    /// <summary>Whether local speech voice lookup succeeded with enabled voices.</summary>
    public bool SpeechAvailable { get; init; }
    /// <summary>Enabled local voices observed, or zero.</summary>
    public int InstalledVoices { get; init; }
    /// <summary>Whether session-only spoken reminders are active.</summary>
    public bool SpokenRemindersSessionEnabled { get; init; }
    /// <summary>Whether future sessions prefer spoken reminders.</summary>
    public bool SpokenRemindersPreferred { get; init; }
    /// <summary>Observed speech lookup scope without voice names or spoken text.</summary>
    public string SpeechObservation { get; init; } = "";
    /// <summary>Whether the notebook spelling preference is enabled.</summary>
    public bool SpellCheckPreferred { get; init; }
    /// <summary>Number of accepted personal dictionary words observed.</summary>
    public int PersonalDictionaryWords { get; init; }
    /// <summary>Observed spelling configuration scope or read failure.</summary>
    public string SpellingObservation { get; init; } = "";
}

/// <summary>Builds read-only local diagnostic reports and redacts private path roots by default.</summary>
internal static class WorkspaceDiagnosticCenter
{
    /// <summary>Stable report identities in display order.</summary>
    internal static readonly string[] ReportIds = { "webview2", "embedding", "storage", "speech", "spelling" };

    /// <summary>Read-only banner included with every copied or exported report selection.</summary>
    internal const string BoundaryNotice = "Read-only local snapshot. Observed state is not a compatibility, security, privacy or health certification. Review the text before sharing it.";

    /// <summary>Builds all five local diagnostic sections from supplied observations without changing state.</summary>
    /// <param name="snapshot">Local observations; null uses an empty snapshot.</param>
    /// <returns>Ordered reports for WebView2, embedding, storage, speech and spelling.</returns>
    internal static WorkspaceDiagnosticReport[] Build(WorkspaceDiagnosticSnapshot? snapshot)
    {
        WorkspaceDiagnosticSnapshot value = snapshot ?? new WorkspaceDiagnosticSnapshot();
        string webViewObserved = value.WebView2Available
            ? (string.IsNullOrWhiteSpace(value.WebView2Version) ? "Runtime lookup returned an available local WebView2 runtime." :
                "Runtime lookup returned version " + value.WebView2Version.Trim() + ".")
            : "No local WebView2 runtime version was observed.";
        string embeddingObserved = $"{Count(value.ConfiguredResources)} configured resource(s) · {Count(value.OpenTabs)} open tab(s) · " +
            $"{Count(value.LocalExecutableResources)} local executable(s) · {Count(value.WebsiteResources)} website(s)";
        string storageObserved = value.StorageAvailable
            ? $"{FormatBytes(value.StorageBytes)} across {Count(value.StorageFiles)} file(s) · {Count(value.NotebookPages)} notebook page(s) · {Count(value.NotebookRevisions)} retained recovery revision(s)"
            : "Local focus storage directory was not observed.";
        string speechObserved = value.SpeechAvailable
            ? $"{Count(value.InstalledVoices)} enabled local voice(s) observed · session speech {(value.SpokenRemindersSessionEnabled ? "On" : "Off")} · future default {(value.SpokenRemindersPreferred ? "On" : "Off")}"
            : $"No enabled local speech voice was observed · session speech {(value.SpokenRemindersSessionEnabled ? "On" : "Off")} · future default {(value.SpokenRemindersPreferred ? "On" : "Off")}";
        string spellingObserved = $"Notebook spelling preference {(value.SpellCheckPreferred ? "On" : "Off")} · {Count(value.PersonalDictionaryWords)} personal dictionary word(s)";
        return new[]
        {
            new WorkspaceDiagnosticReport("webview2", "WebView2 runtime", webViewObserved,
                new[]
                {
                    "Lookup scope: local WebView2 runtime availability API only.",
                    "No page, cookie, profile path or browsing history was read."
                },
                "Availability lookup only. It does not prove WebView2 hosting, navigation, extensions, page rendering or website compatibility."),
            new WorkspaceDiagnosticReport("embedding", "Workspace embedding", embeddingObserved,
                new[]
                {
                    "Tab counts come from the active task configuration and retained toolbar entries.",
                    string.IsNullOrWhiteSpace(value.EmbeddingObservation) ? "Session embedding note: not supplied." :
                        "Session embedding note: " + value.EmbeddingObservation.Trim(),
                    "No HWND, process identifier, window title, capture stream or foreign window geometry is included."
                },
                "Counts describe configured and retained workspace state only. They do not establish native embedding, capture or compatibility behavior."),
            new WorkspaceDiagnosticReport("storage", "Local storage", storageObserved,
                new[]
                {
                    "Storage location: " + RedactPath(value.StorageDirectory),
                    string.IsNullOrWhiteSpace(value.StorageObservation) ? "Checkpoint observation: not supplied." :
                        "Checkpoint observation: " + value.StorageObservation.Trim(),
                    "No task names, notebook text, note titles, dictionary words or file contents are included."
                },
                "Local metadata summary only. A readable directory listing does not prove backup integrity, durability or recovery of unflushed edits."),
            new WorkspaceDiagnosticReport("speech", "Local speech", speechObserved,
                new[]
                {
                    "Lookup scope: installed local voice enumeration and accepted reminder preferences only.",
                    string.IsNullOrWhiteSpace(value.SpeechObservation) ? "Speech note: not supplied." :
                        "Local speech note: " + value.SpeechObservation.Trim(),
                    "No voice audio was played, recorded or sent to a remote service."
                },
                "Local capability and preference observation only. It is not a speech quality, audio output or accessibility certification."),
            new WorkspaceDiagnosticReport("spelling", "Notebook spelling", spellingObserved,
                new[]
                {
                    "Lookup scope: accepted spelling preference and personal dictionary count only.",
                    string.IsNullOrWhiteSpace(value.SpellingObservation) ? "Spelling note: not supplied." :
                        "Spelling note: " + value.SpellingObservation.Trim(),
                    "Personal dictionary words and notebook manuscript text are not included."
                },
                "Configuration count only. It does not certify installed language packs, WPF spelling behavior or English coverage.")
        };
    }

    /// <summary>Selects reports by stable identity while preserving display order and ignoring unknown ids.</summary>
    /// <param name="reports">Available reports.</param>
    /// <param name="selectedIds">Ids chosen for copy or export.</param>
    /// <returns>Matching reports in their original order.</returns>
    internal static WorkspaceDiagnosticReport[] Select(IReadOnlyList<WorkspaceDiagnosticReport>? reports, IEnumerable<string>? selectedIds)
    {
        if (reports is null) return Array.Empty<WorkspaceDiagnosticReport>();
        HashSet<string> chosen = new((selectedIds ?? Array.Empty<string>()).Where(id => !string.IsNullOrWhiteSpace(id)),
            StringComparer.OrdinalIgnoreCase);
        return reports.Where(report => report is { IsValid: true } && chosen.Contains(report.Id)).ToArray();
    }

    /// <summary>Composes selected report sections into portable plain text without changing workspace state.</summary>
    /// <param name="reports">Selected reports in display order.</param>
    /// <returns>Complete copied or exported report text.</returns>
    internal static string Compose(IEnumerable<WorkspaceDiagnosticReport>? reports)
    {
        WorkspaceDiagnosticReport[] selected = (reports ?? Array.Empty<WorkspaceDiagnosticReport>())
            .Where(report => report is { IsValid: true }).ToArray();
        var text = new StringBuilder();
        text.AppendLine("# Workspace diagnostic centre");
        text.AppendLine(BoundaryNotice);
        if (selected.Length == 0)
        {
            text.AppendLine();
            text.AppendLine("No report sections are selected. Select at least one section to copy or export.");
            return text.ToString();
        }
        foreach (WorkspaceDiagnosticReport report in selected)
        {
            text.AppendLine();
            text.AppendLine(report.Text);
        }
        return text.ToString();
    }

    /// <summary>Formats a byte count for local diagnostic display using invariant units.</summary>
    /// <param name="bytes">Observed nonnegative byte count.</param>
    /// <returns>Readable byte count.</returns>
    internal static string FormatBytes(long bytes)
    {
        double value = Math.Max(0, bytes);
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return value.ToString(unit == 0 ? "0" : "0.##", CultureInfo.InvariantCulture) + " " + units[unit];
    }

    /// <summary>Redacts private path roots by default while preserving a useful relative suffix.</summary>
    /// <param name="path">Local path to display.</param>
    /// <param name="privateRoots">Optional explicit roots for deterministic tests; defaults to user profile roots.</param>
    /// <returns>Tokenized path that avoids exposing the user name or private root.</returns>
    internal static string RedactPath(string? path, params string[] privateRoots)
    {
        if (string.IsNullOrWhiteSpace(path)) return "Not available";
        string full = path.Trim();
        if (!Path.IsPathFullyQualified(full)) return "Relative path omitted";
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        (string Root, string Token)[] candidates = privateRoots is { Length: > 0 }
            ? privateRoots.Where(root => !string.IsNullOrWhiteSpace(root)).Select(root => (root.Trim(), "%LOCALROOT%")).ToArray()
            : new[] { (profile, "%USERPROFILE%"), (local, "%LOCALAPPDATA%") };
        foreach ((string root, string token) in candidates.OrderByDescending(item => item.Root.Length))
        {
            string normalized = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (normalized.Length == 0) continue;
            if (!full.StartsWith(normalized, StringComparison.OrdinalIgnoreCase)) continue;
            if (full.Length > normalized.Length && full[normalized.Length] != Path.DirectorySeparatorChar && full[normalized.Length] != Path.AltDirectorySeparatorChar) continue;
            string suffix = full[normalized.Length..].TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return token + (suffix.Length == 0 ? "" : "\\" + suffix);
        }
        string leaf = Path.GetFileName(full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        return string.IsNullOrWhiteSpace(leaf) ? "Redacted local path" : "…\\" + leaf;
    }

    private static string Count(int value) => Math.Max(0, value).ToString("N0", CultureInfo.InvariantCulture);
}

/// <summary>One on-demand local performance measurement with its exact conditions.</summary>
/// <param name="Metric">Stable measured operation label.</param>
/// <param name="Milliseconds">Observed elapsed milliseconds for the single local sample.</param>
/// <param name="Conditions">Content size and execution conditions for reproducing the sample.</param>
internal sealed record WorkspacePerformanceSample(string Metric, double Milliseconds, string Conditions)
{
    /// <summary>Allowed on-demand metric labels; no background or estimated metrics are accepted.</summary>
    internal static readonly string[] Metrics =
    {
        "Notebook save preparation", "Notebook preview parse", "Notebook preview render"
    };

    /// <summary>Whether the sample uses a supported metric, finite elapsed time and nonempty conditions.</summary>
    internal bool IsValid => Metrics.Contains(Metric, StringComparer.Ordinal) && double.IsFinite(Milliseconds) &&
        Milliseconds is >= 0 and <= 600000 && !string.IsNullOrWhiteSpace(Conditions);

    /// <summary>Readable sample line for display and copying.</summary>
    public string Display => $"{Metric}: {Milliseconds.ToString("0.###", CultureInfo.InvariantCulture)} ms · {Conditions.Trim()}";
}

/// <summary>Formats one deliberate performance sample without tracing, schedules or universal speed claims.</summary>
internal static class WorkspacePerformanceHealth
{
    /// <summary>Fixed disclosure for every performance sample.</summary>
    internal const string Boundary = "One deliberate in-memory sample on this device with the displayed content. Conditions include page size, mode and runtime state; it is not a universal speed claim. No background activity tracking runs.";

    /// <summary>Creates a bounded on-demand sample with finite nonnegative elapsed time.</summary>
    /// <param name="metric">Supported metric label.</param>
    /// <param name="milliseconds">Raw elapsed milliseconds from one local operation.</param>
    /// <param name="conditions">Reproducible content and mode conditions.</param>
    /// <returns>Normalized sample record.</returns>
    internal static WorkspacePerformanceSample Create(string metric, double milliseconds, string conditions) =>
        new(metric, Math.Round(double.IsFinite(milliseconds) ? Math.Max(0, milliseconds) : 0, 4),
            conditions?.Trim() ?? "");

    /// <summary>Formats the last on-demand samples and their conditions without storing them.</summary>
    /// <param name="samples">Last measured samples, possibly empty.</param>
    /// <returns>Readable performance health text.</returns>
    internal static string Compose(IEnumerable<WorkspacePerformanceSample>? samples)
    {
        WorkspacePerformanceSample[] valid = (samples ?? Array.Empty<WorkspacePerformanceSample>())
            .Where(sample => sample is { IsValid: true }).ToArray();
        var text = new StringBuilder();
        text.AppendLine("# Performance health");
        text.AppendLine("On-demand local measurements only. Nothing is measured until Measure now is chosen, and the last sample stays in this window only.");
        text.AppendLine();
        if (valid.Length == 0)
        {
            text.AppendLine("No on-demand sample has been measured in this window yet.");
            text.AppendLine();
            text.AppendLine("Measure now runs one local preparation, preview parse and preview render operation on the current notebook snapshot.");
        }
        else
        {
            text.AppendLine("Last sample:");
            foreach (WorkspacePerformanceSample sample in valid) text.AppendLine("- " + sample.Display);
            text.AppendLine();
            text.AppendLine(Boundary);
        }
        return text.ToString();
    }

    /// <summary>Returns a concise status line for the current sample or its absence.</summary>
    /// <param name="samples">Last measured samples.</param>
    /// <returns>Reader-facing status.</returns>
    internal static string Summary(IEnumerable<WorkspacePerformanceSample>? samples)
    {
        WorkspacePerformanceSample[] valid = (samples ?? Array.Empty<WorkspacePerformanceSample>())
            .Where(sample => sample is { IsValid: true }).ToArray();
        if (valid.Length == 0) return "No on-demand performance sample yet.";
        return $"{valid.Length} on-demand metric(s) measured in the last sample; conditions are shown with each value.";
    }
}

/// <summary>One explicitly selected local resource, icon or soundscape readiness observation.</summary>
/// <param name="Kind">Local resource, Icon or Soundscape.</param>
/// <param name="Label">Reader-facing item name or generic type label.</param>
/// <param name="Reference">Redacted local location or cache identity; never a website URL with query data.</param>
/// <param name="Available">Whether the local file or cache was observed available offline.</param>
/// <param name="Detail">Observed detail and next-step guidance without fetching anything.</param>
internal sealed record WorkspaceOfflineItem(string Kind, string Label, string Reference, bool Available, string Detail)
{
    /// <summary>Supported readiness kinds.</summary>
    internal static readonly string[] Kinds = { "Local resource", "Icon", "Soundscape" };

    /// <summary>Whether the row has a supported kind, readable identity and explicit detail.</summary>
    internal bool IsValid => Kinds.Contains(Kind, StringComparer.Ordinal) && !string.IsNullOrWhiteSpace(Label) &&
        !string.IsNullOrWhiteSpace(Reference) && !string.IsNullOrWhiteSpace(Detail);

    /// <summary>Readable availability status.</summary>
    public string Status => Available ? "Available offline" : "Needs attention";

    /// <summary>One complete readiness line for display and copy.</summary>
    public string Display => $"{Status} · {Kind} · {Label} · {Reference} — {Detail.Trim()}";
}

/// <summary>Read-only readiness result for explicitly selected local items only.</summary>
/// <param name="Items">Evaluated local items in supplied order.</param>
internal sealed record WorkspaceOfflineReadinessReport(WorkspaceOfflineItem[] Items)
{
    /// <summary>Whether every row is structurally valid.</summary>
    internal bool IsValid => Items is not null && Items.All(item => item is { IsValid: true });

    /// <summary>Number of observed locally available items.</summary>
    public int AvailableCount => Items?.Count(item => item.Available) ?? 0;

    /// <summary>Number of items that need local attention before offline use.</summary>
    public int UnavailableCount => Items?.Count(item => !item.Available) ?? 0;

    /// <summary>Whether every supplied item is available offline.</summary>
    public bool AllAvailable => Items is not null && Items.Length > 0 && UnavailableCount == 0;

    /// <summary>Concise availability summary and no-prefetch boundary.</summary>
    public string Summary => Items is null || Items.Length == 0
        ? "No explicitly selected local resources, icons or soundscapes were found to check. Nothing was downloaded or scanned."
        : $"{AvailableCount:N0} of {Items.Length:N0} explicit local item(s) available offline · {UnavailableCount:N0} need attention. Retry rechecks local files only; no website is probed or prefetched.";

    /// <summary>Complete plain-text readiness report for display and copying.</summary>
    public string Text
    {
        get
        {
            var text = new StringBuilder();
            text.AppendLine("# Local offline readiness");
            text.AppendLine(Summary);
            text.AppendLine("Boundary: only explicitly selected local resources, cached icons and selected soundscapes are checked. No website is fetched, no restriction is bypassed, and this check never delays puzzle skipping or recovery.");
            text.AppendLine();
            if (Items is null || Items.Length == 0)
                text.AppendLine("No local items to show.");
            else
                foreach (WorkspaceOfflineItem item in Items) text.AppendLine("- " + item.Display);
            return text.ToString();
        }
    }
}

/// <summary>Evaluates explicit local offline readiness without network access or implicit scanning.</summary>
internal static class WorkspaceOfflineReadiness
{
    /// <summary>Creates a local-path readiness item with its path redacted for display.</summary>
    /// <param name="kind">One supported readiness kind.</param>
    /// <param name="label">Visible item label.</param>
    /// <param name="path">Explicit local path; redacted before storage in the item.</param>
    /// <param name="available">Observed local availability.</param>
    /// <param name="detail">Read-only guidance for available or missing state.</param>
    /// <returns>Readiness item that does not retain a raw private path.</returns>
    internal static WorkspaceOfflineItem CreateLocal(string kind, string label, string? path, bool available, string detail) =>
        new(kind, label?.Trim() ?? "", WorkspaceDiagnosticCenter.RedactPath(path), available, detail?.Trim() ?? "");

    /// <summary>Creates a readiness item with an explicit non-path reference such as a cached recording.</summary>
    /// <param name="kind">One supported readiness kind.</param>
    /// <param name="label">Visible item label.</param>
    /// <param name="reference">Redacted or generic cache reference.</param>
    /// <param name="available">Observed local availability.</param>
    /// <param name="detail">Read-only guidance for available or missing state.</param>
    /// <returns>Readiness item.</returns>
    internal static WorkspaceOfflineItem Create(string kind, string label, string reference, bool available, string detail) =>
        new(kind, label?.Trim() ?? "", reference?.Trim() ?? "", available, detail?.Trim() ?? "");

    /// <summary>Builds a deterministic report in supplied order without probing or changing resources.</summary>
    /// <param name="items">Explicit local readiness observations.</param>
    /// <returns>Read-only readiness report.</returns>
    internal static WorkspaceOfflineReadinessReport Evaluate(IEnumerable<WorkspaceOfflineItem>? items)
    {
        if (items is null) return new WorkspaceOfflineReadinessReport(Array.Empty<WorkspaceOfflineItem>());
        WorkspaceOfflineItem[] ordered = items.Where(item => item is { IsValid: true }).ToArray();
        return new WorkspaceOfflineReadinessReport(ordered);
    }
}
