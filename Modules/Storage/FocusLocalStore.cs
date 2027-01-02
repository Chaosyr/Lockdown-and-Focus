using Lockdown_and_Focus.Desktop;
using Lockdown_and_Focus.History;
using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Platform;
using Lockdown_and_Focus.Research;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Settings;
using Lockdown_and_Focus.Tasks;
using Lockdown_and_Focus.Web;
using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;

namespace Lockdown_and_Focus.Storage;

/// <summary>Stores retained task content, explicitly saved defaults, handoffs, appearance and opted-in session summaries locally.</summary>
internal sealed partial class FocusLocalStore
{
    /// <summary>Directory dedicated to focus tools.</summary>
    internal string DirectoryPath { get; }

    private readonly object checkpointGate = new();
    private readonly Dictionary<string, CheckpointCache> checkpointCache = new(StringComparer.OrdinalIgnoreCase);
    private sealed record CheckpointCache(FocusTaskCheckpoint? Value, long Length, DateTime Modified);

    /// <summary>Creates a store without writing to disk.</summary>
    /// <param name="directory">Optional isolated storage directory.</param>
    internal FocusLocalStore(string? directory = null) => DirectoryPath = directory ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LockdownAndFocus", "Focus");

    /// <summary>Reads the last confirmed task as a selector preference, not a session to resume.</summary>
    /// <remarks>Older installations without this preference can use their most recently started recorded session.
    /// This does not enable session history or restore progress.</remarks>
    /// <returns>Remembered task name, or null when neither a preference nor history exists.</returns>
    internal string? LoadLastTask()
    {
        string path = Path.Combine(DirectoryPath, "last-task.json");
        if (!File.Exists(path))
            return Read().Records.OrderByDescending(record => record.Started).FirstOrDefault()?.Task;
        string? name = JsonSerializer.Deserialize<string>(File.ReadAllText(path));
        return string.IsNullOrWhiteSpace(name) ? null : name;
    }

    /// <summary>Remembers a confirmed task without storing progress, display name or session history.</summary>
    /// <param name="name">Confirmed configured task name.</param>
    internal void SaveLastTask(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A task name is required.", nameof(name));
        Write(Path.Combine(DirectoryPath, "last-task.json"), name);
    }

    /// <summary>Loads the task's retained tab descriptors without opening any resource.</summary>
    internal RetainedWorkspace? LoadRetainedWorkspace(string task)
    {
        string path = TaskPath(task, "task-workspace");
        if (!File.Exists(path))
            return null;
        var value = JsonSerializer.Deserialize<RetainedWorkspace>(File.ReadAllText(path));
        return value is { IsValid: true } ? value : throw new FormatException("Invalid retained workspace.");
    }

    /// <summary>Writes the accepted task's tab order and restorable descriptors separately from history.</summary>
    internal void SaveRetainedWorkspace(string task, RetainedWorkspace value)
    {
        if (!value.IsValid)
            throw new ArgumentException("Invalid retained workspace.", nameof(value));
        Write(TaskPath(task, "task-workspace"), value);
    }

    /// <summary>Loads local appearance settings or the original defaults.</summary>
    /// <returns>Validated appearance settings.</returns>
    internal WorkspacePreferences LoadWorkspacePreferences()
    {
        string path = Path.Combine(DirectoryPath, "workspace.json");
        if (!File.Exists(path)) return WorkspacePreferences.Default;
        var value = JsonSerializer.Deserialize<WorkspacePreferences>(File.ReadAllText(path));
        return value is { IsValid: true } ? value : throw new FormatException("Invalid workspace settings.");
    }

    /// <summary>Saves validated local appearance settings.</summary>
    /// <param name="value">Chosen presentation settings.</param>
    internal void SaveWorkspacePreferences(WorkspacePreferences value)
    {
        if (!value.IsValid) throw new ArgumentException("Invalid workspace settings.", nameof(value));
        Write(Path.Combine(DirectoryPath, "workspace.json"), value);
    }

    /// <summary>Loads explicit local advertising preferences without retaining request history.</summary>
    internal BrowserAdPreferences LoadBrowserAdPreferences()
    {
        string path = Path.Combine(DirectoryPath, "browser-ad-block.json");
        if (!File.Exists(path)) return BrowserAdPreferences.Default;
        using var stream = File.OpenRead(path);
        var value = JsonSerializer.Deserialize<BrowserAdPreferences>(stream);
        return value is { IsValid: true } ? value : throw new FormatException("Invalid browser ad preferences.");
    }

    /// <summary>Atomically saves explicit advertising preferences only.</summary>
    internal void SaveBrowserAdPreferences(BrowserAdPreferences value)
    {
        if (!value.IsValid) throw new ArgumentException("Invalid browser ad preferences.", nameof(value));
        Write(Path.Combine(DirectoryPath, "browser-ad-block.json"), value);
    }

    /// <summary>Loads only explicitly saved website appearance and reading profiles.</summary>
    internal BrowserSiteProfile[] LoadBrowserSiteProfiles()
    {
        string path = Path.Combine(DirectoryPath, "browser-site-profiles.json");
        if (!File.Exists(path)) return Array.Empty<BrowserSiteProfile>();
        using var stream = File.OpenRead(path);
        var items = JsonSerializer.Deserialize<BrowserSiteProfile[]>(stream) ?? throw new FormatException("Invalid website profiles.");
        if (items.Any(item => item is null || !item.IsValid) ||
            items.Select(item => item.Origin).Distinct(StringComparer.OrdinalIgnoreCase).Count() != items.Length)
            throw new FormatException("Invalid website profiles.");
        return items.Select(item => item with { Appearance = item.Appearance.Normalize(), Reading = item.Reading.Normalize() }).ToArray();
    }

    /// <summary>Atomically saves explicit exact-origin preferences, never visited-page data.</summary>
    internal void SaveBrowserSiteProfiles(BrowserSiteProfile[] items)
    {
        if (items.Any(item => item is null || !item.IsValid) ||
            items.Select(item => item.Origin).Distinct(StringComparer.OrdinalIgnoreCase).Count() != items.Length)
            throw new ArgumentException("Invalid website profiles.", nameof(items));
        Write(Path.Combine(DirectoryPath, "browser-site-profiles.json"), items);
    }

    /// <summary>Loads the global personal notebook lexicon, independently of task contents.</summary>
    internal HashSet<string> LoadNotebookDictionary()
    {
        string path = Path.Combine(DirectoryPath, "notebook-dictionary.json");
        if (!File.Exists(path)) return new(StringComparer.OrdinalIgnoreCase);
        using var stream = File.OpenRead(path);
        var words = JsonSerializer.Deserialize<string[]>(stream) ?? throw new FormatException("Invalid notebook dictionary.");
        if (words.Any(word => !NotebookDictionary.IsWord(word))) throw new FormatException("Invalid personal word.");
        return NotebookDictionary.ReadWords(words, out _);
    }

    /// <summary>Atomically persists validated personal words without altering manuscripts.</summary>
    internal void SaveNotebookDictionary(IEnumerable<string> words)
    {
        var entries = words.ToArray();
        if (entries.Any(word => !NotebookDictionary.IsWord(word))) throw new ArgumentException("Invalid personal word.", nameof(words));
        Write(Path.Combine(DirectoryPath, "notebook-dictionary.json"),
            NotebookDictionary.ReadWords(entries, out _).OrderBy(word => word, StringComparer.OrdinalIgnoreCase).ToArray());
    }

    /// <summary>Loads named theme favorites independently of accepted colors and task settings.</summary>
    internal string[] LoadThemeFavorites()
    {
        string path = Path.Combine(DirectoryPath, "theme-favorites.json");
        if (!File.Exists(path))
            return Array.Empty<string>();
        return (JsonSerializer.Deserialize<string[]>(File.ReadAllText(path)) ?? Array.Empty<string>())
            .Where(name => WorkspacePreferences.Palettes.Any(palette => palette.Name == name)).Distinct().ToArray();
    }

    /// <summary>Stores recognized favorites without changing the accepted workspace palette.</summary>
    internal void SaveThemeFavorites(IEnumerable<string> names) =>
        Write(Path.Combine(DirectoryPath, "theme-favorites.json"), names.Where(name => WorkspacePreferences.Palettes.Any(palette => palette.Name == name)).Distinct().ToArray());

    /// <summary>Loads the independent notebook layout or its default without writing.</summary>
    internal NotebookLayoutPreferences LoadNotebookLayout()
    {
        string path = Path.Combine(DirectoryPath, "notebook-layout.json");
        if (!File.Exists(path))
            return new();
        var value = JsonSerializer.Deserialize<NotebookLayoutPreferences>(File.ReadAllText(path));
        return value is { IsValid: true } ? value : throw new FormatException("Invalid notebook layout.");
    }

    /// <summary>Retains a validated preferred sidebar size, split and scroll preference.</summary>
    internal void SaveNotebookLayout(NotebookLayoutPreferences value)
    {
        if (!value.IsValid)
            throw new ArgumentException("Invalid notebook layout.", nameof(value));
        Write(Path.Combine(DirectoryPath, "notebook-layout.json"), value);
    }

    /// <summary>Loads an explicit task palette independently of global preferences.</summary>
    internal WorkspacePalette? LoadTaskPalette(string task)
    {
        string path = TaskPath(task, "task-palette");
        if (!File.Exists(path))
            return null;
        var value = JsonSerializer.Deserialize<WorkspacePalette>(File.ReadAllText(path));
        return value is { IsValid: true } ? value : throw new FormatException("Invalid task palette.");
    }

    /// <summary>Stores validated theme roles for a task, or removes the override.</summary>
    internal void SaveTaskPalette(string task, WorkspacePalette? value)
    {
        string path = TaskPath(task, "task-palette");
        if (value is null)
            File.Delete(path);
        else
        {
            if (!value.IsValid)
                throw new ArgumentException("Invalid task palette.", nameof(value));
            Write(path, value);
        }
    }

    /// <summary>Loads an explicitly saved presentation preference for an exact executable path.</summary>
    /// <param name="executable">Configured executable, not its display label.</param>
    /// <returns>Saved presentation mode, or native embedding by default.</returns>
    internal ApplicationPresentationMode LoadApplicationPresentation(string executable)
    {
        string path = TaskPath(Path.GetFullPath(executable), "application-presentation");
        if (!File.Exists(path))
            return ApplicationPresentationMode.NativeEmbedding;
        var value = JsonSerializer.Deserialize<ApplicationPresentationMode>(File.ReadAllText(path));
        return Enum.IsDefined(value) ? value : throw new FormatException("Invalid application presentation preference.");
    }

    /// <summary>Explicitly saves an executable-specific presentation preference, not capture consent.</summary>
    /// <param name="executable">Exact configured executable path.</param>
    /// <param name="mode">Chosen presentation backend.</param>
    internal void SaveApplicationPresentation(string executable, ApplicationPresentationMode mode)
    {
        if (!Enum.IsDefined(mode))
            throw new ArgumentOutOfRangeException(nameof(mode));
        Write(TaskPath(Path.GetFullPath(executable), "application-presentation"), mode);
    }

    /// <summary>Atomically writes a summary, with one file per session ID.</summary>
    /// <param name="record">Opted-in session summary.</param>
    internal void Save(FocusSessionRecord record) => Write(Path.Combine(DirectoryPath, "session-" + record.Id.ToString("N") + ".json"), record);

    /// <summary>Deletes an individual session checkpoint.</summary>
    /// <param name="id">Session identifier.</param>
    internal void DeleteSession(Guid id) => File.Delete(Path.Combine(DirectoryPath, "session-" + id.ToString("N") + ".json"));

    /// <summary>Returns the 200 most recent readable summaries and a skipped-file count.</summary>
    /// <returns>History records and invalid file count.</returns>
    internal (FocusSessionRecord[] Records, int Skipped) Read()
    {
        var (records, skipped) = ReadAll();
        return (records.Take(200).ToArray(), skipped);
    }

    /// <summary>Reads all available recorded summaries, without the history viewer's display limit.</summary>
    /// <returns>Readable summaries ordered by last checkpoint and invalid file count.</returns>
    internal (FocusSessionRecord[] Records, int Skipped) ReadAll()
    {
        if (!Directory.Exists(DirectoryPath))
            return (Array.Empty<FocusSessionRecord>(), 0);
        var records = new List<FocusSessionRecord>();
        int skipped = 0;
        foreach (string path in Directory.EnumerateFiles(DirectoryPath, "session-*.json"))
        {
            try
            {
                var record = JsonSerializer.Deserialize<FocusSessionRecord>(File.ReadAllText(path));
                if (record is null || record.Id == Guid.Empty || string.IsNullOrWhiteSpace(record.Task) ||
                    record.ElapsedSeconds < 0 || record.BreakSeconds < 0 || record.BreakSeconds > record.ElapsedSeconds)
                    skipped++;
                else
                    records.Add(record);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                skipped++;
            }
        }
        return (records.OrderByDescending(record => record.Ended).ToArray(), skipped);
    }

    /// <summary>Deletes only session summaries; retained task checkpoints and templates are unaffected.</summary>
    internal void ClearHistory()
    {
        if (!Directory.Exists(DirectoryPath))
            return;
        foreach (string path in Directory.EnumerateFiles(DirectoryPath, "session-*.json"))
            File.Delete(path);
    }

    /// <summary>Reads only the checkpoint's progress and checklist, without populating or clearing the manuscript cache.</summary>
    /// <param name="task">Exact configured task name.</param>
    /// <returns>Saved summary, or empty counters when no checkpoint exists.</returns>
    internal TaskOverviewCheckpoint LoadTaskOverview(string task)
    {
        lock (checkpointGate)
        {
            string path = TaskPath(task, "task-checkpoint");
            try
            {
                using var stream = File.OpenRead(path);
                var summary = JsonSerializer.Deserialize<TaskOverviewCheckpoint>(stream);
                return summary is { IsValid: true } ? summary : throw new FormatException("Invalid saved task summary.");
            }
            catch (FileNotFoundException) { return new(FocusProgress.Empty, Array.Empty<FocusStep>()); }
            catch (DirectoryNotFoundException) { return new(FocusProgress.Empty, Array.Empty<FocusStep>()); }
        }
    }

    /// <summary>Loads accepted task content, or null when only legacy defaults and templates exist.</summary>
    /// <param name="task">Configured task name.</param>
    /// <returns>Retained task checkpoint or null.</returns>
    internal FocusTaskCheckpoint? LoadTaskCheckpoint(string task)
    {
        lock (checkpointGate)
        {
            // Keep only the active task's potentially large manuscript history in the store cache.
            checkpointCache.Clear();
            return ReadCheckpoint(task, refresh: true);
        }
    }

    /// <summary>Inspects the committed file and every linked batch under the writer lock, without touching the live cache.</summary>
    /// <param name="task">Exact task whose checkpoint should be inspected.</param>
    /// <returns>A point-in-time report, omitting page bodies and never promising a successful restore.</returns>
    internal string InspectCheckpoint(string task)
    {
        lock (checkpointGate)
        {
            string path = TaskPath(task, "task-checkpoint");
            try
            {
                using var source = File.OpenRead(path);
                using var document = JsonDocument.Parse(source);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                    return "Invalid checkpoint object. Recovery unverified.";
                if (document.RootElement.EnumerateObject().Any(field =>
                    field.Name.Equals("SchemaVersion", StringComparison.OrdinalIgnoreCase) ||
                    field.Name.Equals("Version", StringComparison.OrdinalIgnoreCase)))
                    return "Unrecognized version field. Recovery unverified. Preserve the original file.";
                var saved = new FocusLocalStore(DirectoryPath).LoadTaskCheckpoint(task)
                    ?? throw new FormatException("Checkpoint disappeared.");
                string format = saved.NotebookRevisionHead is not null ? "linked batches" :
                    saved.Notebook is null ? "combined legacy notes" : "inline history";
                return $"Schema version: unversioned ({format})\n" +
                    $"Checkpoint modified: {File.GetLastWriteTime(path):yyyy-MM-dd HH:mm:ss} local\n" +
                    $"Current pages: {1 + saved.NotebookPages.Length:N0}\n" +
                    $"Readable recovery versions: {saved.NotebookRevisions.Length:N0}\n" +
                    $"Latest retained revision: {saved.NotebookRevisions.FirstOrDefault()?.Label ?? "none"}\n" +
                    "No structural errors found in referenced records. Restore has not been tested.";
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or FormatException)
            {
                return "Checkpoint or recovery data missing or unreadable. Recovery unverified.\n" + error.Message;
            }
        }
    }

    /// <summary>Reads the checkpoint and its committed revision chain without writing on load.</summary>
    private FocusTaskCheckpoint? ReadCheckpoint(string task, bool refresh = false)
    {
        string path = TaskPath(task, "task-checkpoint");
        var info = new FileInfo(path);
        long length = info.Exists ? info.Length : -1;
        DateTime modified = info.Exists ? info.LastWriteTimeUtc : DateTime.MinValue;
        if (!refresh && checkpointCache.TryGetValue(path, out var cached) && cached.Length == length && cached.Modified == modified)
            return cached.Value;
        if (!info.Exists)
        {
            checkpointCache[path] = new CheckpointCache(null, length, modified);
            return null;
        }
        using var stream = File.OpenRead(path);
        var checkpoint = JsonSerializer.Deserialize<FocusTaskCheckpoint>(stream);
        if (checkpoint is not { IsValid: true })
            throw new FormatException("Invalid retained task checkpoint.");
        if (checkpoint.NotebookRevisionHead is Guid head)
        {
            if (checkpoint.NotebookRevisions.Length != 0)
                throw new FormatException("Ambiguous notebook revision storage.");
            var revisions = new List<NotebookRevision>();
            var visited = new HashSet<Guid>();
            Guid? next = head;
            while (next is Guid id)
            {
                if (id == Guid.Empty || !visited.Add(id))
                    throw new FormatException("Invalid notebook revision chain.");
                using var batchStream = File.OpenRead(RevisionBatchPath(task, id));
                var batch = JsonSerializer.Deserialize<NotebookRevisionBatch>(batchStream);
                if (batch is not { IsValid: true })
                    throw new FormatException("Invalid notebook revision batch.");
                revisions.AddRange(batch.Revisions);
                next = batch.Previous;
            }
            checkpoint = checkpoint with { NotebookRevisions = revisions.ToArray() };
        }
        checkpointCache[path] = new CheckpointCache(checkpoint, length, modified);
        return checkpoint;
    }

    /// <summary>Task-isolated revision storage, independent of session history.</summary>
    private string RevisionDirectory(string task) => Path.ChangeExtension(TaskPath(task, "task-notebook-revisions"), null);
    private string RevisionBatchPath(string task, Guid id) => Path.Combine(RevisionDirectory(task), id.ToString("N") + ".json");

    /// <summary>Atomically retains an accepted checkpoint without enabling session history.</summary>
    /// <param name="task">Configured task name.</param>
    /// <param name="checkpoint">Accepted task content.</param>
    /// <param name="clearNotebookRevisions">Explicitly permits removal of retained revisions when the checkpoint has empty revision history.</param>
    /// <returns>A cleanup warning if old recovery files could not be deleted after saving; otherwise null.</returns>
    internal string? SaveTaskCheckpoint(string task, FocusTaskCheckpoint checkpoint, bool clearNotebookRevisions = false)
    {
        if (!checkpoint.IsValid)
            throw new ArgumentException("Invalid retained task checkpoint.", nameof(checkpoint));
        lock (checkpointGate)
        {
            string path = TaskPath(task, "task-checkpoint");
            var previous = ReadCheckpoint(task);
            var oldRevisions = previous?.NotebookRevisions ?? Array.Empty<NotebookRevision>();
            var revisions = checkpoint.NotebookRevisions;
            Guid? head = previous?.NotebookRevisionHead;
            if (revisions.Length == 0)
            {
                if (oldRevisions.Length > 0 && !clearNotebookRevisions)
                    throw new InvalidOperationException("Retained notebook history can only be removed by an explicit clear operation.");
                head = null;
            }
            else
            {
                int prefix = NotebookWorkspace.AddedRevisionCount(oldRevisions, revisions);
                if (prefix < 0)
                    throw new InvalidOperationException("Notebook revision history changed unexpectedly. Reload before saving.");
                if (head is null)
                    prefix = revisions.Length;
                if (prefix > 0)
                {
                    Guid id = Guid.NewGuid();
                    Directory.CreateDirectory(RevisionDirectory(task));
                    Write(RevisionBatchPath(task, id), new NotebookRevisionBatch(head, revisions.Take(prefix).ToArray()));
                    head = id;
                }
            }
            var accepted = checkpoint with { NotebookRevisionHead = head };
            // Existing revision batches are immutable. Commit the new reference only after its batch is written.
            if (previous is null || !NotebookWorkspace.SameCheckpoint(previous, accepted))
            {
                Write(path, accepted with { NotebookRevisions = Array.Empty<NotebookRevision>() });
                var info = new FileInfo(path);
                checkpointCache.Clear();
                checkpointCache[path] = new CheckpointCache(accepted, info.Length, info.LastWriteTimeUtc);
            }
            // Explicitly cleared history is physically removed only after the checkpoint commits.
            if (clearNotebookRevisions && revisions.Length == 0 && Directory.Exists(RevisionDirectory(task)))
            {
                try { Directory.Delete(RevisionDirectory(task), true); }
                catch (Exception exception)
                {
                    // Current content and the empty history reference have committed.
                    // Remaining physical files are unreachable, but explicitly report the cleanup failure.
                    return "Notebook history cleared, but some old recovery files could not be deleted: " + exception.Message;
                }
            }
            return null;
        }
    }

    /// <summary>Loads a previously saved checklist with all steps unchecked.</summary>
    /// <param name="task">Task name.</param>
    /// <returns>Saved steps, or an empty checklist.</returns>
    internal FocusStep[] LoadTemplate(string task)
    {
        string path = TemplatePath(task);
        if (!File.Exists(path))
            return Array.Empty<FocusStep>();
        return FocusCompanion.ParseSteps(string.Join("\n", JsonSerializer.Deserialize<string[]>(File.ReadAllText(path)) ?? Array.Empty<string>()));
    }

    /// <summary>Saves reusable step descriptions, not completion marks.</summary>
    /// <param name="task">Task name.</param>
    /// <param name="steps">Checklist to reuse.</param>
    internal void SaveTemplate(string task, IEnumerable<FocusStep> steps) =>
        Write(TemplatePath(task), steps.Select(step => step.Text).ToArray());

    /// <summary>Reads explicitly saved task-local notebook templates, never treating ordinary pages as templates automatically.</summary>
    /// <param name="task">Existing configured task identity.</param>
    /// <returns>Validated saved snapshots, or an empty catalogue when not yet created.</returns>
    internal NotebookTemplate[] LoadNotebookTemplates(string task)
    {
        string path = TaskPath(task, "notebook-templates-v1");
        if (!File.Exists(path))
            return Array.Empty<NotebookTemplate>();
        NotebookTemplate[]? templates = JsonSerializer.Deserialize<NotebookTemplate[]>(File.ReadAllText(path));
        if (templates is null || !NotebookTemplate.ValidCatalogue(templates) ||
            templates.Any(item => NotebookTemplates.BuiltIn.Any(factory => factory.Id == item.Id)))
            throw new FormatException("Invalid saved notebook templates.");
        return templates;
    }

    /// <summary>Atomically writes a validated task-local catalogue; ordinary notebook content and history are not modified.</summary>
    /// <param name="task">Existing configured task identity.</param>
    /// <param name="templates">Explicitly accepted template snapshots, excluding built-ins.</param>
    internal void SaveNotebookTemplates(string task, NotebookTemplate[] templates)
    {
        if (!NotebookTemplate.ValidCatalogue(templates) ||
            templates.Any(item => NotebookTemplates.BuiltIn.Any(factory => factory.Id == item.Id)))
            throw new ArgumentException("Invalid saved notebook templates.", nameof(templates));
        Write(TaskPath(task, "notebook-templates-v1"), templates);
    }

    /// <summary>Reads independent per-page writing goals for the configured task; old tasks need no migration.</summary>
    /// <param name="task">Existing configured task name.</param>
    /// <returns>Validated stored goals, or an empty collection when none have been saved.</returns>
    internal NotebookWritingTarget[] LoadNotebookWritingTargets(string task)
    {
        string path = TaskPath(task, "notebook-writing-targets-v1");
        if (!File.Exists(path))
            return Array.Empty<NotebookWritingTarget>();
        NotebookWritingTarget[]? goals = JsonSerializer.Deserialize<NotebookWritingTarget[]>(File.ReadAllText(path));
        return goals is not null && NotebookWritingTarget.ValidCatalogue(goals) ? goals :
            throw new FormatException("Invalid notebook writing targets.");
    }

    /// <summary>Atomically stores only explicitly accepted writing goals, independent of progress, source and revision history.</summary>
    /// <param name="task">Existing configured task name.</param>
    /// <param name="goals">Validated goals, including original notes and any recoverable page identities.</param>
    internal void SaveNotebookWritingTargets(string task, NotebookWritingTarget[] goals)
    {
        if (!NotebookWritingTarget.ValidCatalogue(goals))
            throw new ArgumentException("Invalid notebook writing targets.", nameof(goals));
        Write(TaskPath(task, "notebook-writing-targets-v1"), goals);
    }

    /// <summary>Loads validated task defaults, or null when absent.</summary>
    /// <param name="task">Task name.</param>
    /// <returns>Saved defaults.</returns>
    internal FocusPreset? LoadPreset(string task)
    {
        string path = TaskPath(task, "preset");
        if (!File.Exists(path))
            return null;
        var value = JsonSerializer.Deserialize<FocusPreset>(File.ReadAllText(path));
        return value is { IsValid: true } ? value : throw new FormatException("Invalid task preset.");
    }

    /// <summary>Explicitly saves reusable defaults without progress or history consent.</summary>
    /// <param name="task">Task name.</param>
    /// <param name="preset">Validated defaults.</param>
    internal void SavePreset(string task, FocusPreset preset)
    {
        if (!preset.IsValid)
            throw new ArgumentException("Invalid task preset.", nameof(preset));
        Write(TaskPath(task, "preset"), preset);
    }

    /// <summary>Removes the saved defaults for a task.</summary>
    /// <param name="task">Task name.</param>
    internal void DeletePreset(string task) => File.Delete(TaskPath(task, "preset"));

    /// <summary>Reads a deliberately saved resume note.</summary>
    /// <param name="task">Task name.</param>
    /// <returns>Saved note or null.</returns>
    internal FocusHandoff? LoadHandoff(string task)
    {
        string path = TaskPath(task, "handoff");
        if (!File.Exists(path))
            return null;
        var value = JsonSerializer.Deserialize<FocusHandoff>(File.ReadAllText(path));
        return value is not null && !string.IsNullOrWhiteSpace(value.Text) ?
            value : throw new FormatException("Invalid resume note.");
    }

    /// <summary>Stores a deliberately authored resume note, never the parking lot.</summary>
    /// <param name="task">Task name.</param>
    /// <param name="text">Resume note.</param>
    internal void SaveHandoff(string task, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Enter a nonempty resume note.", nameof(text));
        Write(TaskPath(task, "handoff"), new FocusHandoff(text.Trim(), DateTimeOffset.Now));
    }

    /// <summary>Deletes the saved resume note.</summary>
    /// <param name="task">Task name.</param>
    internal void DeleteHandoff(string task) => File.Delete(TaskPath(task, "handoff"));

    /// <summary>Computes a safe, stable filename from the task name.</summary>
    /// <param name="task">Task name.</param>
    /// <returns>Checklist path.</returns>
    private string TemplatePath(string task) => TaskPath(task, "checklist");

    /// <summary>Reads explicitly saved local mixes without starting audio.</summary>
    internal AmbientMix[] LoadAmbientMixes()
    {
        string path = Path.Combine(DirectoryPath, "ambient-mixes.json");
        if (!File.Exists(path)) return Array.Empty<AmbientMix>();
        var mixes = JsonSerializer.Deserialize<AmbientMix[]>(File.ReadAllText(path));
        if (mixes is null || mixes.Any(mix => mix is not { IsValid: true }) ||
            mixes.Select(mix => mix.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != mixes.Length)
            throw new FormatException("Invalid saved soundscapes.");
        return mixes;
    }

    /// <summary>Atomically saves soundscape settings, excluding private local file paths.</summary>
    internal void SaveAmbientMixes(AmbientMix[] mixes)
    {
        if (mixes.Any(mix => mix is not { IsValid: true }) ||
            mixes.Select(mix => mix.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != mixes.Length)
            throw new ArgumentException("Invalid soundscapes.", nameof(mixes));
        Write(Path.Combine(DirectoryPath, "ambient-mixes.json"), mixes);
    }

    /// <summary>Task-local file categories that follow a renamed task identity.</summary>
    private static readonly string[] TaskDataKinds =
    {
        "task-checkpoint", "task-workspace", "task-palette", "notebook-templates-v1",
        "notebook-writing-targets-v1", "preset", "handoff", "checklist", "group-research-v1", "study-plan-v1"
    };

    /// <summary>Checks that a task rename can move all task-local data without overwriting existing files.</summary>
    /// <param name="oldTask">Original configured task name.</param>
    /// <param name="newTask">New configured task name.</param>
    /// <exception cref="ArgumentException">Either name is empty.</exception>
    /// <exception cref="IOException">Data for the new task name already exists in the local store.</exception>
    internal void ValidateTaskDataRename(string oldTask, string newTask)
    {
        string oldName = oldTask.Trim(), newName = newTask.Trim();
        if (oldName.Length == 0 || newName.Length == 0)
            throw new ArgumentException("Both task names are required.");
        if (string.Equals(oldName, newName, StringComparison.Ordinal) ||
            string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase))
            return;
        lock (checkpointGate)
            _ = TaskDataMoves(oldName, newName);
    }

    /// <summary>Moves every task-local record and recovery backup to the renamed task identity and updates the remembered task when it matches.</summary>
    /// <param name="oldTask">Original configured task name.</param>
    /// <param name="newTask">New configured task name.</param>
    /// <remarks>Case-only renames keep the same hash paths and update only the remembered name. Opt-in session history keeps the task name recorded at the time. No destination existing data is overwritten; partial move failures are rolled back.</remarks>
    /// <exception cref="ArgumentException">Either name is empty.</exception>
    /// <exception cref="IOException">Destination data exists, or a move failed after rollback.</exception>
    /// <exception cref="UnauthorizedAccessException">Access to a task-local path was denied.</exception>
    internal void MigrateTaskData(string oldTask, string newTask)
    {
        string oldName = oldTask.Trim(), newName = newTask.Trim();
        if (oldName.Length == 0 || newName.Length == 0)
            throw new ArgumentException("Both task names are required.");
        if (string.Equals(oldName, newName, StringComparison.Ordinal))
            return;
        lock (checkpointGate)
        {
            if (string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase))
            {
                UpdateRememberedTask(oldName, newName);
                return;
            }
            var moves = TaskDataMoves(oldName, newName);
            var completed = new List<(string Source, string Destination, bool IsDirectory)>();
            checkpointCache.Clear();
            try
            {
                foreach (var move in moves)
                {
                    if (move.IsDirectory)
                        Directory.Move(move.Source, move.Destination);
                    else
                        File.Move(move.Source, move.Destination);
                    completed.Add(move);
                }
                UpdateRememberedTask(oldName, newName);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                var rollbackErrors = new List<string>();
                for (int index = completed.Count - 1; index >= 0; index--)
                {
                    var move = completed[index];
                    try
                    {
                        if (move.IsDirectory)
                            Directory.Move(move.Destination, move.Source);
                        else
                            File.Move(move.Destination, move.Source);
                    }
                    catch (Exception rollback) when (rollback is IOException or UnauthorizedAccessException)
                    {
                        rollbackErrors.Add(rollback.Message);
                    }
                }
                if (rollbackErrors.Count > 0)
                    throw new IOException($"Task data migration failed and rollback was incomplete: {exception.Message} Rollback: {string.Join("; ", rollbackErrors)}", exception);
                throw new IOException($"Task data migration failed and was rolled back: {exception.Message}", exception);
            }
            finally { checkpointCache.Clear(); }
        }
    }

    /// <summary>Builds the task-local file and revision-directory moves for one rename after checking destinations.</summary>
    /// <param name="oldName">Original trimmed task name.</param>
    /// <param name="newName">New trimmed task name with a different invariant hash.</param>
    /// <returns>Existing sources paired with their renamed destinations.</returns>
    /// <exception cref="IOException">A destination file, backup or revision directory already exists.</exception>
    private List<(string Source, string Destination, bool IsDirectory)> TaskDataMoves(string oldName, string newName)
    {
        var moves = new List<(string Source, string Destination, bool IsDirectory)>();
        foreach (string kind in TaskDataKinds)
        {
            string oldPath = TaskPath(oldName, kind), newPath = TaskPath(newName, kind);
            EnsureTaskDataDestinationAvailable(newPath);
            EnsureTaskDataDestinationAvailable(newPath + ".bak");
            if (File.Exists(oldPath)) moves.Add((oldPath, newPath, false));
            if (File.Exists(oldPath + ".bak")) moves.Add((oldPath + ".bak", newPath + ".bak", false));
        }
        string oldRevisions = RevisionDirectory(oldName), newRevisions = RevisionDirectory(newName);
        if (Directory.Exists(newRevisions))
            throw new IOException($"Task data for \"{newName}\" already exists. No task data was moved.");
        if (Directory.Exists(oldRevisions)) moves.Add((oldRevisions, newRevisions, true));
        return moves;
    }

    /// <summary>Rejects a rename that would overwrite existing task-local data for the new identity.</summary>
    /// <param name="path">Candidate destination path.</param>
    /// <exception cref="IOException">The destination already exists.</exception>
    private static void EnsureTaskDataDestinationAvailable(string path)
    {
        if (File.Exists(path) || Directory.Exists(path))
            throw new IOException($"Task data for the new name already exists ({Path.GetFileName(path)}). No task data was moved.");
    }

    /// <summary>Updates the remembered task preference when it refers to the renamed task.</summary>
    /// <param name="oldName">Original trimmed task name.</param>
    /// <param name="newName">New trimmed task name.</param>
    private void UpdateRememberedTask(string oldName, string newName)
    {
        string path = Path.Combine(DirectoryPath, "last-task.json");
        if (!File.Exists(path)) return;
        string? stored = JsonSerializer.Deserialize<string>(File.ReadAllText(path));
        if (stored is not null && string.Equals(stored.Trim(), oldName, StringComparison.OrdinalIgnoreCase))
            Write(path, newName);
    }

    /// <summary>Derives an isolated filename without embedding the task name.</summary>
    /// <param name="task">Task name.</param>
    /// <param name="kind">Internal record category.</param>
    /// <returns>Local record path.</returns>
    private string TaskPath(string task, string kind) => Path.Combine(DirectoryPath, kind + "-" +
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(task.Trim().ToUpperInvariant()))) + ".json");

    /// <summary>Reads optional research fields only on explicit request.</summary>
    /// <param name="task">Task identity.</param>
    /// <returns>Validated resource notes for the selected task.</returns>
    internal Dictionary<string, ResearchNote> LoadResearch(string task)
    {
        string path = TaskPath(task, "group-research-v1");
        try
        {
            var notes = JsonSerializer.Deserialize<Dictionary<string, ResearchNote>>(File.ReadAllText(path));
            if (notes is null || notes.Any(pair => pair.Key.Length != 64 || !pair.Key.All(Uri.IsHexDigit) ||
                pair.Value is not { Valid: true })) throw new FormatException("Invalid research notes. Check the backup before editing.");
            return notes;
        }
        catch (FileNotFoundException) { return new(); }
        catch (DirectoryNotFoundException) { return new(); }
    }

    /// <summary>Persists an explicit reorder in one write, preserving other groups and all note fields.</summary>
    /// <param name="task">Owning task.</param>
    /// <param name="ordered">Distinct keys and displayed snapshots in the requested order.</param>
    /// <exception cref="IOException">A resource disappeared or was edited during review.</exception>
    internal void OrderReading(string task, IReadOnlyList<KeyValuePair<string, ResearchNote>> ordered)
    {
        var notes = LoadResearch(task);
        if (ordered.Count < 2 || ordered.Select(pair => pair.Key).Distinct().Count() != ordered.Count ||
            ordered.Any(pair => pair.Value.QueueStage.Length == 0 || pair.Value.Status != ordered[0].Value.Status))
            throw new ArgumentException("Choose distinct resources in one reading stage.", nameof(ordered));
        int index = 0;
        foreach (var pair in ordered)
        {
            if (!notes.TryGetValue(pair.Key, out var saved) || saved != pair.Value)
                throw new IOException("Reading details changed. Reopen Groups.");
            notes[pair.Key] = saved with { ReadingOrder = ++index };
        }
        string path = TaskPath(task, "group-research-v1");
        File.Copy(path, path + ".bak", true);
        Write(path, notes);
    }

    /// <summary>Replaces one explicitly edited note while preserving unrelated records.</summary>
    /// <param name="task">Task identity.</param>
    /// <param name="key">Resource digest.</param>
    /// <param name="original">Fields shown at open.</param>
    /// <param name="draft">Accepted fields or empty to remove.</param>
    internal void SaveResearch(string task, string key, ResearchNote original, ResearchNote draft)
    {
        if (!draft.Valid || key.Length != 64 || !key.All(Uri.IsHexDigit)) throw new FormatException("Invalid research entry.");
        var notes = LoadResearch(task);
        if (notes.GetValueOrDefault(key, ResearchNote.Empty) != original)
            throw new IOException("This entry changed. Reopen Research before editing.");
        if (draft == ResearchNote.Empty) notes.Remove(key);
        else notes[key] = draft;
        string path = TaskPath(task, "group-research-v1");
        if (File.Exists(path)) File.Copy(path, path + ".bak", true);
        Write(path, notes);
    }


    /// <summary>Loads extra counters without touching earlier progress checkpoints.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <returns>Validated plan or an empty plan for a task without a file.</returns>
    internal StudyPlan LoadStudyPlan(string task)
    {
        string path = TaskPath(task, "study-plan-v1");
        try
        {
            var value = JsonSerializer.Deserialize<StudyPlan>(File.ReadAllText(path));
            return value is { Valid: true } ? value : throw new FormatException("Invalid study plan.");
        }
        catch (FileNotFoundException) { return StudyPlan.Empty; }
        catch (DirectoryNotFoundException) { return StudyPlan.Empty; }
    }

    /// <summary>Checks for intervening changes before replacing an accepted plan.</summary>
    /// <param name="task">Configured task identity.</param>
    /// <param name="original">Snapshot when editing started.</param>
    /// <param name="updated">Explicitly accepted draft.</param>
    internal void SaveStudyPlan(string task, StudyPlan original, StudyPlan updated)
    {
        var current = LoadStudyPlan(task);
        if (current.Due != original.Due || current.Time != original.Time ||
            current.EstimatedRemainingMinutes != original.EstimatedRemainingMinutes || !current.Objectives.SequenceEqual(original.Objectives) ||
            current.ReadingLinks.Count != original.ReadingLinks.Count ||
            current.ReadingLinks.Any(pair => !original.ReadingLinks.TryGetValue(pair.Key, out Guid saved) || saved != pair.Value))
            throw new IOException("This plan changed. Reopen it to see the latest version.");
        if (!updated.Valid) throw new FormatException("Invalid study plan.");
        string path = TaskPath(task, "study-plan-v1");
        if (File.Exists(path)) File.Copy(path, path + ".bak", true);
        Write(path, updated);
    }

    /// <summary>Writes JSON using a temporary file in the destination directory.</summary>
    /// <typeparam name="T">Serializable value type.</typeparam>
    /// <param name="path">Destination path.</param>
    /// <param name="value">Value to serialize.</param>
    private void Write<T>(string path, T value)
    {
        Directory.CreateDirectory(DirectoryPath);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = File.Create(temporary))
                JsonSerializer.Serialize(stream, value);
            File.Move(temporary, path, true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }
}
