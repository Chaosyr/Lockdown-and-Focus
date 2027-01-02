using Lockdown_and_Focus.Tasks;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Lockdown_and_Focus.Storage;

/// <summary>Marker written for an active session and cleared on explicit end, close or Windows session ending.</summary>
/// <param name="SessionId">Session identity used only to correlate the marker.</param>
/// <param name="TaskName">Configured task name that owned the interrupted session.</param>
/// <param name="StartedAt">Explicit time the session started.</param>
internal sealed record InterruptedSessionMarker(Guid SessionId, string TaskName, DateTimeOffset StartedAt)
{
    /// <summary>Whether the marker identifies a real session and a valid configured task name.</summary>
    internal bool IsValid => SessionId != Guid.Empty && TaskLibrary.ValidLabel(TaskName) && StartedAt != default;
}

/// <summary>Explicit categories and selected tasks for one local backup or restore.</summary>
/// <param name="TaskDefinitions">Whether selected task definitions are included from the legacy CSV configuration.</param>
/// <param name="NotebookData">Whether selected task-local notebook, checkpoint, revision and tool data are included.</param>
/// <param name="WorkspaceSettings">Whether workspace-level settings files are included.</param>
/// <param name="Palettes">Whether theme favorites and selected task palettes are included.</param>
/// <param name="Tasks">Selected configured task names in display order.</param>
internal sealed record LocalDataBackupSelection(bool TaskDefinitions, bool NotebookData, bool WorkspaceSettings, bool Palettes, string[] Tasks)
{
    /// <summary>Whether the task list is valid, distinct and bounded to single-line task labels.</summary>
    internal bool IsValid => Tasks is not null && Tasks.Length <= 500 && Tasks.All(TaskLibrary.ValidLabel) &&
        Tasks.Distinct(StringComparer.OrdinalIgnoreCase).Count() == Tasks.Length;
}

/// <summary>One validated payload entry described by a local data backup manifest.</summary>
/// <param name="ArchivePath">Fixed safe archive path under payload/.</param>
/// <param name="Kind">Backup category: task-definitions, notebook, settings or palette.</param>
/// <param name="Task">Owning task name, or empty for workspace-level entries.</param>
/// <param name="Target">Validated local target name or safe relative task-local target.</param>
/// <param name="Bytes">Exact payload size in bytes.</param>
/// <param name="Sha256">Lowercase hexadecimal SHA-256 hash of the payload bytes.</param>
internal sealed record LocalDataBackupEntry(string ArchivePath, string Kind, string Task, string Target, long Bytes, string Sha256)
{
    /// <summary>Whether every manifest field is safe, bounded and valid for its category.</summary>
    internal bool IsValid => LocalDataSafety.ValidArchivePath(ArchivePath) && LocalDataSafety.BackupKinds.Contains(Kind, StringComparer.Ordinal) &&
        (Task.Length == 0 || TaskLibrary.ValidLabel(Task)) && LocalDataSafety.IsValidTarget(Kind, Target) &&
        Bytes >= 0 && Bytes <= LocalDataSafety.MaxEntryBytes && LocalDataSafety.ValidSha256(Sha256);
}

/// <summary>Versioned manifest stored inside an explicit local backup archive.</summary>
/// <param name="SchemaVersion">Manifest schema version; only version 1 is supported.</param>
/// <param name="Format">Stable format identifier.</param>
/// <param name="CreatedAt">Explicit export time.</param>
/// <param name="Tasks">Tasks selected for the backup.</param>
/// <param name="Entries">Validated payload entries in archive order.</param>
internal sealed record LocalDataBackupManifest(int SchemaVersion, string Format, DateTimeOffset CreatedAt, string[] Tasks, LocalDataBackupEntry[] Entries)
{
    /// <summary>Whether the manifest, its allowlisted entries, unique targets and total sizes are all valid.</summary>
    internal bool IsValid
    {
        get
        {
            if (SchemaVersion != 1 || Format != LocalDataSafety.BackupFormat || CreatedAt == default) return false;
            if (Tasks is null || Tasks.Length > 500 || Tasks.Any(task => !TaskLibrary.ValidLabel(task)) ||
                Tasks.Distinct(StringComparer.OrdinalIgnoreCase).Count() != Tasks.Length) return false;
            if (Entries is null || Entries.Length > LocalDataSafety.MaxEntries || Entries.Any(entry => entry is null || !entry.IsValid)) return false;
            long total = 0;
            foreach (var entry in Entries)
            {
                total += entry.Bytes;
                if (total > LocalDataSafety.MaxTotalBytes) return false;
                if (entry.Kind == "task-definitions" && entry.Task.Length != 0) return false;
                if ((entry.Kind == "settings" || entry.Kind == "task-definitions") && entry.Task.Length != 0) return false;
                bool taskTarget = LocalDataSafety.IsKnownTaskTarget(entry.Target, out _, out _);
                if (taskTarget)
                {
                    if (entry.Task.Length == 0 || !LocalDataSafety.TaskTargetMatches(entry.Target, entry.Task)) return false;
                }
                else if (entry.Task.Length != 0 && !Tasks.Contains(entry.Task, StringComparer.OrdinalIgnoreCase)) return false;
            }
            return Entries.Select(entry => entry.ArchivePath).Distinct(StringComparer.Ordinal).Count() == Entries.Length &&
                Entries.Select(entry => entry.Target).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Entries.Length &&
                Entries.Count(entry => entry.Kind == "task-definitions") <= 1;
        }
    }
}

/// <summary>Restore comparison state for one package entry or task definition.</summary>
internal enum LocalRestoreState
{
    /// <summary>The local target is missing.</summary>
    New,
    /// <summary>The local target is already identical to the package data.</summary>
    Same,
    /// <summary>The local target exists with different content.</summary>
    Different
}

/// <summary>One reviewed restore row produced from manifest and current local data.</summary>
/// <param name="Description">Readable category, task and target label.</param>
/// <param name="State">Comparison state against current local data.</param>
/// <param name="Kind">Backup category.</param>
/// <param name="Task">Incoming task name for a task-definition row or owning task for task-local data.</param>
/// <param name="Bytes">Incoming payload size.</param>
internal sealed record LocalRestoreItem(string Description, LocalRestoreState State, string Kind, string Task, long Bytes);

/// <summary>Validated restore preview; never applies changes by itself.</summary>
/// <param name="Manifest">Validated manifest snapshot.</param>
/// <param name="Items">Reviewed entries or task-definition rows.</param>
/// <param name="Error">Visible validation error or empty when the preview is usable.</param>
internal sealed record LocalDataRestorePreview(LocalDataBackupManifest? Manifest, LocalRestoreItem[] Items, string Error)
{
    /// <summary>Whether the preview completed validation.</summary>
    internal bool IsValid => Error.Length == 0 && Manifest is { IsValid: true } && Items is not null;

    /// <summary>Number of incoming rows that differ from current local data.</summary>
    internal int ConflictCount => Items?.Count(item => item.State == LocalRestoreState.Different) ?? 0;

    /// <summary>Whether at least one incoming row would be written.</summary>
    internal bool HasChanges => Items?.Any(item => item.State != LocalRestoreState.Same) ?? false;
}

/// <summary>Result of an explicitly confirmed restore operation.</summary>
/// <param name="Added">Number of new files or task definitions added.</param>
/// <param name="Replaced">Number of existing files or task definitions replaced with backup copies retained.</param>
/// <param name="Unchanged">Number of reviewed entries already identical.</param>
internal sealed record LocalDataRestoreResult(int Added, int Replaced, int Unchanged)
{
    /// <summary>Readable summary of the explicit restore result.</summary>
    internal string Summary => $"Restore finished: {Added:N0} added, {Replaced:N0} replaced with backup copies retained, {Unchanged:N0} already identical. No other local files were deleted.";
}

/// <summary>Metadata-only storage totals for one configured task.</summary>
/// <param name="TaskName">Configured task name.</param>
/// <param name="FileCount">Known task-local files plus revision batch files present.</param>
/// <param name="TotalBytes">Total bytes across those files.</param>
/// <param name="RevisionCount">Readable retained notebook revisions, or zero when none/unreadable.</param>
/// <param name="RevisionFiles">Revision batch files found in the task's revision directory.</param>
/// <param name="RevisionBytes">Bytes occupied by revision batch files.</param>
/// <param name="CheckpointModified">Last write time of the task checkpoint, when present.</param>
/// <param name="Readable">Whether the task checkpoint and revision chain loaded without error.</param>
internal sealed record TaskStorageSummary(string TaskName, int FileCount, long TotalBytes, int RevisionCount, int RevisionFiles,
    long RevisionBytes, DateTimeOffset? CheckpointModified, bool Readable)
{
    /// <summary>Readable storage row for the storage list.</summary>
    internal string ListLabel => $"{TaskName} · {LocalDataSafety.FormatBytes(TotalBytes)} · {RevisionCount:N0} retained revision(s)" +
        (Readable ? "" : " · checkpoint unreadable");

    /// <summary>Readable detailed impact and metadata preview for one task.</summary>
    internal string Details => $"Task: {TaskName}\nKnown local files: {FileCount:N0} ({LocalDataSafety.FormatBytes(TotalBytes)})\n" +
        $"Retained notebook revisions: {RevisionCount:N0} across {RevisionFiles:N0} batch file(s) ({LocalDataSafety.FormatBytes(RevisionBytes)})\n" +
        $"Last checkpoint modified: {(CheckpointModified is { } time ? time.LocalDateTime.ToString("g", CultureInfo.CurrentCulture) : "none")}\n" +
        (Readable ? "Checkpoint metadata and revision chain loaded." : "Checkpoint or revision data could not be read; current accepted text is not changed by viewing this row.");
}

/// <summary>Inventory across all configured tasks known to the workspace.</summary>
/// <param name="Tasks">Per-task summaries in configured order.</param>
internal sealed record LocalStorageInventory(TaskStorageSummary[] Tasks)
{
    /// <summary>Total known files across tasks.</summary>
    internal int TotalFiles => Tasks.Sum(task => task.FileCount);

    /// <summary>Total bytes across tasks.</summary>
    internal long TotalBytes => Tasks.Sum(task => task.TotalBytes);

    /// <summary>Total readable retained revisions across tasks.</summary>
    internal int TotalRevisions => Tasks.Sum(task => task.RevisionCount);

    /// <summary>Total revision batch bytes.</summary>
    internal long RevisionBytes => Tasks.Sum(task => task.RevisionBytes);

    /// <summary>Readable overall storage summary.</summary>
    internal string Summary => $"{Tasks.Length:N0} configured task(s) · {TotalFiles:N0} known file(s) · {LocalDataSafety.FormatBytes(TotalBytes)} · " +
        $"{TotalRevisions:N0} retained revision(s), {LocalDataSafety.FormatBytes(RevisionBytes)} in revision batches. No automatic eviction or size ceiling is applied.";
}

/// <summary>Recovery metadata read from one task checkpoint without starting a session.</summary>
/// <param name="TaskName">Configured task name.</param>
/// <param name="HasCheckpoint">Whether a task checkpoint file exists.</param>
/// <param name="CheckpointModified">Last write time of the checkpoint file, when present.</param>
/// <param name="NotebookPages">Current notebook page count when the checkpoint loaded.</param>
/// <param name="RevisionCount">Retained notebook revision count when the checkpoint loaded.</param>
/// <param name="Inspection">Output from the existing read-only checkpoint inspector.</param>
internal sealed record TaskRecoveryDetails(string TaskName, bool HasCheckpoint, DateTimeOffset? CheckpointModified, int NotebookPages,
    int RevisionCount, string Inspection);

/// <summary>Pure validation, manifest, restore-preview, recovery-report and storage-formatting rules for local data safety.</summary>
internal static class LocalDataSafety
{
    /// <summary>Backup format identifier stored in the manifest.</summary>
    internal const string BackupFormat = "lockdown-focus-local-backup";

    /// <summary>Manifest schema version currently accepted.</summary>
    internal const int BackupSchemaVersion = 1;

    /// <summary>Maximum number of manifest entries accepted in one backup.</summary>
    internal const int MaxEntries = 5000;

    /// <summary>Maximum byte size of one backup payload entry.</summary>
    internal const long MaxEntryBytes = 64L * 1024 * 1024;

    /// <summary>Maximum combined byte size of all backup payload entries.</summary>
    internal const long MaxTotalBytes = 256L * 1024 * 1024;

    /// <summary>Manifest entry kinds accepted by explicit backup and restore.</summary>
    internal static readonly string[] BackupKinds = { "task-definitions", "notebook", "settings", "palette" };

    /// <summary>Explicit workspace settings and favorites files that may be included; browser caches, history and secrets are excluded.</summary>
    internal static readonly string[] SettingsFiles = { "workspace.json", "notebook-layout.json", "notebook-dictionary.json", "browser-ad-block.json", "browser-site-profiles.json", "ambient-mixes.json", "command-toolbar-v1.json", "dialog-geometry-v1.json", "document-export-profiles-v1.json" };

    /// <summary>Explicit palette files that may be included.</summary>
    internal static readonly string[] PaletteWorkspaceFiles = { "theme-favorites.json" };

    /// <summary>Explicit task-local record categories eligible for notebook/task data backup, storage accounting and removal previews.</summary>
    internal static readonly string[] TaskFileKinds =
    {
        "task-checkpoint", "checklist", "notebook-templates-v1", "notebook-writing-targets-v1", "handoff", "preset",
        "task-workspace", "task-palette", "study-plan-v1", "group-research-v1", "reading-bookmarks-v1", "study-cards-v1",
        "study-tools-v1", "cloze-exercises-v1", "vocabulary-notebook-v1", "practice-tests-v1", "progress-details-v1",
        "evidence-cards-v1", "research-questions-v1", "citation-passages-v1", "reading-planning-v1", "passage-comments-v1",
        "research-inbox-v1", "concept-board-v1", "puzzle-calibration-v1", "break-suggestions-v1", "tool-purposes-v1",
        "workspace-snapshots-v1"
    };

    /// <summary>Checks whether a backup selection is valid and requests at least one includable category.</summary>
    /// <param name="selection">Candidate selection.</param>
    /// <returns>Visible problem message, or null when ready to export.</returns>
    internal static string? SelectionProblem(LocalDataBackupSelection? selection)
    {
        if (selection is null || !selection.IsValid) return "Choose valid configured task names for this backup.";
        if (!selection.TaskDefinitions && !selection.NotebookData && !selection.WorkspaceSettings && !selection.Palettes)
            return "Choose at least one category to include: task definitions, notebook and task data, workspace settings or palettes.";
        if ((selection.TaskDefinitions || selection.NotebookData) && selection.Tasks.Length == 0)
            return "Select at least one configured task for task definitions or notebook and task data.";
        return null;
    }

    /// <summary>Validates a fixed archive payload path without path traversal or arbitrary names.</summary>
    /// <param name="path">Candidate archive entry name.</param>
    /// <returns>True for a safe payload/0000-kind.bin path.</returns>
    internal static bool ValidArchivePath(string? path)
    {
        if (path is null || !path.StartsWith("payload/", StringComparison.Ordinal) || path.Length < 15 || path.Length > 90) return false;
        string name = path["payload/".Length..];
        if (name.Contains('/') || name.Contains('\\') || name.Contains("..", StringComparison.Ordinal) || !name.EndsWith(".bin", StringComparison.Ordinal)) return false;
        int dash = name.IndexOf('-');
        if (dash < 4 || !name[..dash].All(char.IsDigit)) return false;
        string tail = name[(dash + 1)..^4];
        return tail.Length > 0 && tail.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
    }

    /// <summary>Validates an SHA-256 hexadecimal string.</summary>
    /// <param name="hash">Candidate lowercase or uppercase hex value.</param>
    /// <returns>True for exactly 64 hexadecimal characters.</returns>
    internal static bool ValidSha256(string? hash) => hash is { Length: 64 } && hash.All(Uri.IsHexDigit);

    /// <summary>Computes the lowercase hexadecimal SHA-256 of bytes.</summary>
    /// <param name="bytes">Payload bytes.</param>
    /// <returns>Lowercase hexadecimal digest.</returns>
    internal static string Sha256(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>Checks whether a task-local target is a known allowlisted relative name.</summary>
    /// <param name="target">Candidate target relative to the local store.</param>
    /// <param name="fileKind">Detected task-local record kind, when single-file.</param>
    /// <param name="revision">Whether the target is a revision batch relative path.</param>
    /// <returns>True when the path is one of the explicit known target shapes.</returns>
    internal static bool IsKnownTaskTarget(string target, out string? fileKind, out bool revision)
    {
        fileKind = null;
        revision = false;
        if (target.Contains('/') || target.Contains('\\'))
        {
            string[] parts = target.Split('/');
            if (parts.Length != 2 || !parts[0].StartsWith("task-notebook-revisions-", StringComparison.Ordinal) ||
                !IsUpperHex(parts[0]["task-notebook-revisions-".Length..], 64) ||
                !parts[1].EndsWith(".json", StringComparison.Ordinal) ||
                !IsLowerHex(parts[1][..^5], 32)) return false;
            revision = true;
            return true;
        }
        foreach (string kind in TaskFileKinds)
        {
            string prefix = kind + "-";
            if (!target.StartsWith(prefix, StringComparison.Ordinal) || !target.EndsWith(".json", StringComparison.Ordinal)) continue;
            string hash = target[prefix.Length..^5];
            if (!IsUpperHex(hash, 64)) continue;
            fileKind = kind;
            return true;
        }
        return false;
    }

    /// <summary>Checks whether a manifest target is valid for its category.</summary>
    /// <param name="kind">Manifest category.</param>
    /// <param name="target">Candidate target.</param>
    /// <returns>True when the category and allowlisted target agree.</returns>
    internal static bool IsValidTarget(string kind, string target)
    {
        if (string.IsNullOrWhiteSpace(target) || target.Length > 160) return false;
        if (kind == "task-definitions") return target == "contexts.csv";
        if (kind == "settings") return SettingsFiles.Contains(target, StringComparer.Ordinal);
        if (kind == "palette")
        {
            if (PaletteWorkspaceFiles.Contains(target, StringComparer.Ordinal)) return true;
            return IsKnownTaskTarget(target, out string? taskKind, out bool revision) && taskKind == "task-palette" && !revision;
        }
        if (kind == "notebook") return IsKnownTaskTarget(target, out string? notebookKind, out _) && notebookKind != "task-palette";
        return false;
    }

    /// <summary>Computes the uppercase task-local filename hash used by task-local record paths.</summary>
    /// <param name="task">Configured task name.</param>
    /// <returns>Uppercase hexadecimal SHA-256 of the trimmed uppercase task name.</returns>
    internal static string TaskHash(string task) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(task.Trim().ToUpperInvariant())));

    /// <summary>Checks that a task-local target filename belongs to the supplied task name.</summary>
    /// <param name="target">Validated task-local target.</param>
    /// <param name="task">Task name from the manifest.</param>
    /// <returns>True when the embedded filename hash matches the task name.</returns>
    internal static bool TaskTargetMatches(string target, string task)
    {
        if (!TaskLibrary.ValidLabel(task) || !IsKnownTaskTarget(target, out string? kind, out bool revision)) return false;
        string hash = TaskHash(task);
        if (revision)
        {
            string first = target.Split('/')[0];
            return first.StartsWith("task-notebook-revisions-", StringComparison.Ordinal) &&
                string.Equals(first["task-notebook-revisions-".Length..], hash, StringComparison.OrdinalIgnoreCase);
        }
        return kind is not null && target.StartsWith(kind + "-", StringComparison.Ordinal) &&
            string.Equals(target[(kind.Length + 1)..^5], hash, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Checks whether a target is a task palette entry for the selected task category.</summary>
    /// <param name="target">Candidate target.</param>
    /// <returns>True for a task-palette single file.</returns>
    internal static bool IsTaskPaletteTarget(string target) =>
        IsKnownTaskTarget(target, out string? kind, out bool revision) && kind == "task-palette" && !revision;

    /// <summary>Determines the restore state for one payload entry against current local bytes.</summary>
    /// <param name="entry">Validated manifest entry.</param>
    /// <param name="packageBytes">Payload bytes read from the archive, or null when missing or invalid.</param>
    /// <param name="localBytes">Current local file bytes, or null when absent.</param>
    /// <returns>Comparison state; invalid package payload returns Different to block automatic restore.</returns>
    internal static LocalRestoreState CompareEntry(LocalDataBackupEntry entry, byte[]? packageBytes, byte[]? localBytes)
    {
        if (packageBytes is null || packageBytes.Length != entry.Bytes || !string.Equals(Sha256(packageBytes), entry.Sha256, StringComparison.OrdinalIgnoreCase))
            return LocalRestoreState.Different;
        if (localBytes is null) return LocalRestoreState.New;
        return string.Equals(Sha256(localBytes), entry.Sha256, StringComparison.OrdinalIgnoreCase) ? LocalRestoreState.Same : LocalRestoreState.Different;
    }

    /// <summary>Determines the preview state for an incoming task definition against the current configuration.</summary>
    /// <param name="incoming">Task definition from the backup.</param>
    /// <param name="current">Current definition with the same name, or null when absent.</param>
    /// <returns>New when absent, Same when identical and Different when the definition changed.</returns>
    internal static LocalRestoreState CompareTaskDefinition(FocusTask incoming, FocusTask? current) =>
        current is null ? LocalRestoreState.New : TaskLibrary.TaskEquals(current, incoming) ? LocalRestoreState.Same : LocalRestoreState.Different;

    /// <summary>Merges incoming selected task definitions into the complete current active task list without dropping unrelated tasks.</summary>
    /// <param name="current">Current active task definitions in configured order.</param>
    /// <param name="incoming">Backup task definitions to add or replace.</param>
    /// <param name="overwriteDifferent">Whether explicitly reviewed differing definitions may replace current ones.</param>
    /// <returns>Merged tasks, or an error message when a conflict is not approved or the result is invalid.</returns>
    internal static (FocusTask[] Tasks, string? Error) MergeTaskDefinitions(IReadOnlyList<FocusTask> current, IReadOnlyList<FocusTask> incoming, bool overwriteDifferent)
    {
        var tasks = current.ToList();
        foreach (var candidate in incoming)
        {
            if (!TaskLibrary.ValidTaskDefinition(candidate))
                return (Array.Empty<FocusTask>(), "The backup contains an invalid task definition: " + (candidate?.TaskName ?? "(missing)"));
            int index = tasks.FindIndex(task => string.Equals(task.TaskName, candidate.TaskName, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                tasks.Add(candidate with { Tools = candidate.Tools.Select(tool => tool with { }).ToArray() });
                continue;
            }
            if (TaskLibrary.TaskEquals(tasks[index], candidate)) continue;
            if (!overwriteDifferent)
                return (Array.Empty<FocusTask>(), "A task definition differs from the backup: " + candidate.TaskName + ". Review the conflict and explicitly allow replacing different entries.");
            tasks[index] = candidate with { Tools = candidate.Tools.Select(tool => tool with { }).ToArray() };
        }
        if (tasks.Count == 0) return (Array.Empty<FocusTask>(), "The restored configuration must contain at least one active task.");
        try
        {
            string csv = FocusTasks.Serialize(tasks);
            var parsed = FocusTasks.Parse(csv);
            if (parsed.Problems.Count > 0) return (Array.Empty<FocusTask>(), string.Join(" ", parsed.Problems));
        }
        catch (FormatException exception) { return (Array.Empty<FocusTask>(), exception.Message); }
        return (tasks.ToArray(), null);
    }

    /// <summary>Builds the complete manifest validation message or null when valid.</summary>
    /// <param name="manifest">Candidate manifest.</param>
    /// <returns>Visible validation message or null.</returns>
    internal static string? ManifestProblem(LocalDataBackupManifest? manifest)
    {
        if (manifest is null) return "The backup manifest is missing or unreadable.";
        if (manifest.SchemaVersion != BackupSchemaVersion || manifest.Format != BackupFormat)
            return "Unsupported backup format or schema version. This backup was not restored.";
        if (!manifest.IsValid) return "The backup manifest failed path, category, uniqueness, hash or size validation. This backup was not restored.";
        return null;
    }

    /// <summary>Creates a readable restore preview summary without applying changes.</summary>
    /// <param name="preview">Validated preview.</param>
    /// <returns>Readable preview lines.</returns>
    internal static string FormatRestorePreview(LocalDataRestorePreview preview)
    {
        if (!preview.IsValid) return "Restore preview unavailable: " + (preview.Error.Length == 0 ? "The backup failed validation." : preview.Error);
        var builder = new StringBuilder();
        builder.AppendLine($"Backup exported {preview.Manifest!.CreatedAt.LocalDateTime:g}. Reviewed entries: {preview.Items.Length:N0}; differing: {preview.ConflictCount:N0}.");
        builder.AppendLine("Only the entries below are written. Existing replaced files keep .bak copies; no other local files are deleted.");
        foreach (var item in preview.Items)
        {
            string state = item.State switch { LocalRestoreState.New => "New", LocalRestoreState.Same => "Same", _ => "Different" };
            builder.AppendLine($"{state,-9} · {item.Description} · {FormatBytes(item.Bytes)}");
        }
        if (preview.ConflictCount > 0)
            builder.AppendLine("Different entries require explicit approval; without it no restore is performed.");
        return builder.ToString().TrimEnd();
    }

    /// <summary>Formats a byte count with binary units.</summary>
    /// <param name="bytes">Nonnegative byte count.</param>
    /// <returns>Readable size text.</returns>
    internal static string FormatBytes(long bytes)
    {
        if (bytes < 0) bytes = 0;
        if (bytes < 1024) return bytes.ToString("N0", CultureInfo.InvariantCulture) + " B";
        double value = bytes;
        string[] units = { "KB", "MB", "GB", "TB" };
        int unit = -1;
        do { value /= 1024; unit++; } while (value >= 1024 && unit < units.Length - 1);
        return value.ToString("0.##", CultureInfo.InvariantCulture) + " " + units[unit];
    }

    /// <summary>Builds an honest recovery report from the interruption marker and successful checkpoint metadata.</summary>
    /// <param name="marker">Interrupted session marker.</param>
    /// <param name="details">Disk metadata read for the marker's task.</param>
    /// <returns>Recovery report that never claims unflushed edits were recovered.</returns>
    internal static string FormatRecoveryReport(InterruptedSessionMarker marker, TaskRecoveryDetails details)
    {
        string checkpoint = details.HasCheckpoint
            ? $"Available since {(details.CheckpointModified is { } modified ? modified.LocalDateTime.ToString("g", CultureInfo.CurrentCulture) : "unknown time")} · {details.NotebookPages:N0} current notebook page(s)"
            : "No saved checkpoint was found for this task.";
        string revisions = details.HasCheckpoint
            ? $"{details.RevisionCount:N0} retained notebook revision(s) are available through task history."
            : "No retained revision chain could be loaded for this checkpoint.";
        return $"An earlier session did not finish its normal close sequence.\n" +
            $"Task: {marker.TaskName}\n" +
            $"Session started: {marker.StartedAt.LocalDateTime:g}\n\n" +
            $"Last successful checkpoint: {checkpoint}\n" +
            $"Revision recovery: {revisions}\n\n" +
            "Pending-save limitation: edits after the last successful checkpoint were never flushed to disk and cannot be recovered by this notice. The application cannot recover unsaved text or claim that pending edits were saved.\n" +
            "Nothing was restarted automatically: no task session, hosted application, browser resource or restriction was started. Open the task explicitly from Choose A Task to load its retained checkpoint, or open task history to inspect, compare and explicitly restore a retained revision.\n\n" +
            details.Inspection;
    }

    private static bool IsUpperHex(string value, int length) => value.Length == length && value.All(character => character is (>= '0' and <= '9') or (>= 'A' and <= 'F'));

    private static bool IsLowerHex(string value, int length) => value.Length == length && value.All(character => character is (>= '0' and <= '9') or (>= 'a' and <= 'f'));
}
