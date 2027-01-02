using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Tasks;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace Lockdown_and_Focus.Storage;

internal sealed partial class FocusLocalStore
{
    private const string InterruptedSessionFile = "interrupted-session-v1.json";
    private const string BackupManifestEntry = "manifest.json";

    /// <summary>Reads the prior interrupted-session marker without creating files or starting any session.</summary>
    /// <returns>Validated marker, or null when no marker exists.</returns>
    internal InterruptedSessionMarker? LoadInterruptedSession()
    {
        string path = Path.Combine(DirectoryPath, InterruptedSessionFile);
        try
        {
            var marker = JsonSerializer.Deserialize<InterruptedSessionMarker>(File.ReadAllText(path));
            if (marker is not { IsValid: true })
                throw new FormatException("Invalid interrupted-session marker. The marker was ignored and no session was started.");
            return marker;
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
        catch (JsonException exception)
        {
            throw new FormatException("Invalid interrupted-session marker JSON. The marker was ignored and no session was started.", exception);
        }
    }

    /// <summary>Writes an explicit active-session marker without changing checkpoints or session behavior.</summary>
    /// <param name="task">Configured task name.</param>
    /// <param name="sessionId">Active session identity.</param>
    /// <param name="startedAt">Explicit session start time.</param>
    internal void SaveInterruptedSession(string task, Guid sessionId, DateTimeOffset startedAt)
    {
        var marker = new InterruptedSessionMarker(sessionId, task, startedAt);
        if (!marker.IsValid) throw new ArgumentException("Invalid interrupted-session marker data.");
        Write(Path.Combine(DirectoryPath, InterruptedSessionFile), marker);
    }

    /// <summary>Removes only the interrupted-session marker; task data and history are unchanged.</summary>
    internal void ClearInterruptedSession()
    {
        string path = Path.Combine(DirectoryPath, InterruptedSessionFile);
        if (File.Exists(path)) File.Delete(path);
    }

    /// <summary>Reads recovery metadata and the existing checkpoint inspection without restoring or starting anything.</summary>
    /// <param name="task">Configured task name.</param>
    /// <returns>Checkpoint timestamp, pages, revision count and inspection text.</returns>
    internal TaskRecoveryDetails InspectRecovery(string task)
    {
        if (!TaskLibrary.ValidLabel(task)) throw new ArgumentException("A valid configured task name is required.", nameof(task));
        string checkpointPath = TaskPath(task, "task-checkpoint");
        bool hasCheckpoint = File.Exists(checkpointPath);
        DateTimeOffset? modified = hasCheckpoint ? new DateTimeOffset(File.GetLastWriteTime(checkpointPath)) : null;
        int pages = 0;
        int revisions = 0;
        try
        {
            var checkpoint = LoadTaskCheckpoint(task);
            if (checkpoint is not null)
            {
                pages = 1 + checkpoint.NotebookPages.Length;
                revisions = checkpoint.NotebookRevisions.Length;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or FormatException)
        {
            // The existing inspector below reports the unreadable checkpoint honestly.
        }
        return new TaskRecoveryDetails(task, hasCheckpoint, modified, pages, revisions, InspectCheckpoint(task));
    }

    /// <summary>Scans only known task-local record files and revision batches for metadata totals; no contents are modified.</summary>
    /// <param name="taskNames">Configured task names in display order.</param>
    /// <returns>Per-task storage rows and aggregate boundaries.</returns>
    internal LocalStorageInventory ScanTaskStorage(IEnumerable<string> taskNames)
    {
        string[] names = taskNames.Where(TaskLibrary.ValidLabel).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var rows = new List<TaskStorageSummary>();
        foreach (string task in names)
        {
            int files = 0;
            long bytes = 0;
            foreach (string kind in LocalDataSafety.TaskFileKinds)
            {
                var info = new FileInfo(TaskPath(task, kind));
                if (!info.Exists) continue;
                files++;
                bytes += info.Length;
            }
            int revisionFiles = 0;
            long revisionBytes = 0;
            string revisionDirectory = RevisionDirectory(task);
            if (Directory.Exists(revisionDirectory))
            {
                string directoryName = Path.GetFileName(revisionDirectory);
                try
                {
                    foreach (string file in Directory.EnumerateFiles(revisionDirectory, "*.json", SearchOption.TopDirectoryOnly))
                    {
                        string target = directoryName + "/" + Path.GetFileName(file);
                        if (!LocalDataSafety.IsKnownTaskTarget(target, out _, out bool revision) || !revision) continue;
                        revisionFiles++;
                        revisionBytes += new FileInfo(file).Length;
                    }
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    // Leave observed totals honest when a directory cannot be enumerated.
                }
            }
            files += revisionFiles;
            bytes += revisionBytes;
            int revisions = 0;
            bool readable = true;
            DateTimeOffset? checkpointModified = null;
            var checkpointInfo = new FileInfo(TaskPath(task, "task-checkpoint"));
            if (checkpointInfo.Exists) checkpointModified = new DateTimeOffset(checkpointInfo.LastWriteTime);
            if (checkpointInfo.Exists)
            {
                try { revisions = LoadTaskCheckpoint(task)?.NotebookRevisions.Length ?? 0; }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or FormatException)
                {
                    readable = false;
                }
            }
            rows.Add(new TaskStorageSummary(task, files, bytes, revisions, revisionFiles, revisionBytes, checkpointModified, readable));
        }
        return new LocalStorageInventory(rows.ToArray());
    }

    /// <summary>Exports only explicitly selected, allowlisted local data into a made zip archive with a validated manifest.</summary>
    /// <param name="archivePath">Destination zip path chosen by the user.</param>
    /// <param name="configPath">Legacy task configuration path for selected task definitions.</param>
    /// <param name="selection">Selected categories and configured task names.</param>
    /// <param name="activeTasks">Current parsed active task definitions.</param>
    /// <returns>Validated manifest written into the archive.</returns>
    internal LocalDataBackupManifest ExportLocalBackup(string archivePath, string configPath, LocalDataBackupSelection selection, IEnumerable<FocusTask> activeTasks)
    {
        string? selectionProblem = LocalDataSafety.SelectionProblem(selection);
        if (selectionProblem is not null) throw new ArgumentException(selectionProblem, nameof(selection));
        if (string.IsNullOrWhiteSpace(archivePath)) throw new ArgumentException("Choose a backup file path.", nameof(archivePath));
        var configured = activeTasks.ToArray();
        var selectedDefinitions = new List<FocusTask>();
        foreach (string taskName in selection.Tasks)
        {
            var found = configured.FirstOrDefault(task => string.Equals(task.TaskName, taskName, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("Selected task is not in the current configuration: " + taskName);
            selectedDefinitions.Add(found);
        }
        var payloads = new List<(LocalDataBackupEntry Entry, byte[] Bytes)>();
        long total = 0;
        void AddPayload(string kind, string task, string target, byte[] bytes)
        {
            if (bytes.Length > LocalDataSafety.MaxEntryBytes)
                throw new InvalidOperationException("One local item is too large for a local backup entry: " + target);
            total += bytes.Length;
            if (total > LocalDataSafety.MaxTotalBytes) throw new InvalidOperationException("The selected local data exceeds the local backup size limit.");
            string archiveEntry = $"payload/{payloads.Count + 1:D4}-{kind}.bin";
            var entry = new LocalDataBackupEntry(archiveEntry, kind, task, target, bytes.Length, LocalDataSafety.Sha256(bytes));
            if (!entry.IsValid) throw new InvalidOperationException("A selected local data item failed allowlist validation: " + target);
            payloads.Add((entry, bytes));
        }
        if (selection.TaskDefinitions)
        {
            string csv = FocusTasks.Serialize(selectedDefinitions);
            AddPayload("task-definitions", "", "contexts.csv", Encoding.UTF8.GetBytes(csv));
        }
        if (selection.NotebookData)
        {
            foreach (var task in selectedDefinitions)
            {
                foreach (string kind in LocalDataSafety.TaskFileKinds)
                {
                    if (kind == "task-palette") continue;
                    string path = TaskPath(task.TaskName, kind);
                    if (!File.Exists(path)) continue;
                    string target = Path.GetFileName(path);
                    if (!LocalDataSafety.IsValidTarget("notebook", target)) continue;
                    AddPayload("notebook", task.TaskName, target, File.ReadAllBytes(path));
                }
                string revisionDirectory = RevisionDirectory(task.TaskName);
                if (!Directory.Exists(revisionDirectory)) continue;
                string directoryName = Path.GetFileName(revisionDirectory);
                string[] files = Directory.EnumerateFiles(revisionDirectory, "*.json", SearchOption.TopDirectoryOnly).OrderBy(file => file, StringComparer.Ordinal).ToArray();
                foreach (string file in files)
                {
                    string target = directoryName + "/" + Path.GetFileName(file);
                    if (!LocalDataSafety.IsValidTarget("notebook", target)) continue;
                    AddPayload("notebook", task.TaskName, target, File.ReadAllBytes(file));
                }
            }
        }
        if (selection.WorkspaceSettings)
        {
            foreach (string name in LocalDataSafety.SettingsFiles)
            {
                string path = Path.Combine(DirectoryPath, name);
                if (!File.Exists(path)) continue;
                AddPayload("settings", "", name, File.ReadAllBytes(path));
            }
        }
        if (selection.Palettes)
        {
            foreach (string name in LocalDataSafety.PaletteWorkspaceFiles)
            {
                string path = Path.Combine(DirectoryPath, name);
                if (!File.Exists(path)) continue;
                AddPayload("palette", "", name, File.ReadAllBytes(path));
            }
            foreach (var task in selectedDefinitions)
            {
                string path = TaskPath(task.TaskName, "task-palette");
                if (!File.Exists(path)) continue;
                string target = Path.GetFileName(path);
                if (!LocalDataSafety.IsTaskPaletteTarget(target)) continue;
                AddPayload("palette", task.TaskName, target, File.ReadAllBytes(path));
            }
        }
        if (payloads.Count == 0) throw new InvalidOperationException("No local files matched the selected backup categories.");
        if (payloads.Count > LocalDataSafety.MaxEntries) throw new InvalidOperationException("The selected local data contains too many entries for one local backup.");
        var manifest = new LocalDataBackupManifest(LocalDataSafety.BackupSchemaVersion, LocalDataSafety.BackupFormat, DateTimeOffset.Now,
            selection.Tasks.ToArray(), payloads.Select(payload => payload.Entry).ToArray());
        string? manifestProblem = LocalDataSafety.ManifestProblem(manifest);
        if (manifestProblem is not null) throw new InvalidOperationException(manifestProblem);
        string fullArchive = Path.GetFullPath(archivePath);
        string directory = Path.GetDirectoryName(fullArchive) ?? throw new ArgumentException("The backup path needs a parent directory.", nameof(archivePath));
        Directory.CreateDirectory(directory);
        string temporary = fullArchive + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                WriteArchiveEntry(archive, BackupManifestEntry, JsonSerializer.SerializeToUtf8Bytes(manifest));
                foreach (var payload in payloads) WriteArchiveEntry(archive, payload.Entry.ArchivePath, payload.Bytes);
            }
            File.Move(temporary, fullArchive, true);
        }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return manifest;
    }

    /// <summary>Validates an archive manifest and payloads and compares each reviewed item with current local data.</summary>
    /// <param name="archivePath">Selected backup zip path.</param>
    /// <param name="configPath">Current legacy task configuration path.</param>
    /// <returns>Preview that applies nothing.</returns>
    internal LocalDataRestorePreview PreviewLocalRestore(string archivePath, string configPath)
    {
        var package = ReadLocalBackupPackage(archivePath);
        if (package.Error.Length > 0 || package.Manifest is null)
            return new LocalDataRestorePreview(package.Manifest, Array.Empty<LocalRestoreItem>(), package.Error);
        var items = new List<LocalRestoreItem>();
        foreach (var entry in package.Manifest.Entries)
        {
            if (entry.Kind == "task-definitions")
            {
                var backupTasks = FocusTasks.Parse(Encoding.UTF8.GetString(package.Payloads[entry.ArchivePath]));
                if (backupTasks.Problems.Count > 0 || backupTasks.Tasks.Count == 0)
                    return new LocalDataRestorePreview(package.Manifest, Array.Empty<LocalRestoreItem>(),
                        "The backup task definitions are malformed or empty. Nothing was restored.");
                string? currentRaw = File.Exists(configPath) ? File.ReadAllText(configPath) : null;
                var currentTasks = FocusTasks.Parse(currentRaw ?? "");
                if (currentTasks.Problems.Count > 0)
                    return new LocalDataRestorePreview(package.Manifest, Array.Empty<LocalRestoreItem>(),
                        "Current Contexts.csv contains malformed rows. Fix them before restoring task definitions; no malformed rows are discarded.");
                foreach (var incoming in backupTasks.Tasks)
                {
                    var current = currentTasks.Tasks.FirstOrDefault(task => string.Equals(task.TaskName, incoming.TaskName, StringComparison.OrdinalIgnoreCase));
                    var state = LocalDataSafety.CompareTaskDefinition(incoming, current);
                    long rowBytes = Encoding.UTF8.GetByteCount(FocusTasks.Serialize(new[] { incoming }));
                    items.Add(new LocalRestoreItem("Task definition · " + incoming.TaskName, state, "task-definitions", incoming.TaskName, rowBytes));
                }
                continue;
            }
            string? targetError = ResolveKnownTarget(entry.Kind, entry.Target, out string? localPath);
            if (targetError is not null)
                return new LocalDataRestorePreview(package.Manifest, Array.Empty<LocalRestoreItem>(), targetError);
            byte[]? localBytes = localPath is not null && File.Exists(localPath) ? File.ReadAllBytes(localPath) : null;
            var entryState = LocalDataSafety.CompareEntry(entry, package.Payloads[entry.ArchivePath], localBytes);
            string description = entry.Kind switch
            {
                "notebook" => "Notebook/task data · " + entry.Task + " · " + entry.Target,
                "settings" => "Workspace setting · " + entry.Target,
                "palette" => (entry.Task.Length == 0 ? "Palette data · " : "Task palette · " + entry.Task + " · ") + entry.Target,
                _ => entry.Kind + " · " + entry.Target
            };
            items.Add(new LocalRestoreItem(description, entryState, entry.Kind, entry.Task, entry.Bytes));
        }
        return new LocalDataRestorePreview(package.Manifest, items.ToArray(), "");
    }

    /// <summary>Applies only reviewed entries from a validated backup, retaining backup copies and never deleting unlisted local files.</summary>
    /// <param name="archivePath">Selected backup zip path.</param>
    /// <param name="configPath">Current legacy task configuration path.</param>
    /// <param name="overwriteDifferent">Whether explicitly approved differing entries may be replaced with .bak copies retained.</param>
    /// <returns>Counts of added, replaced and unchanged reviewed items.</returns>
    internal LocalDataRestoreResult ApplyLocalRestore(string archivePath, string configPath, bool overwriteDifferent)
    {
        var preview = PreviewLocalRestore(archivePath, configPath);
        if (!preview.IsValid || preview.Manifest is null)
            throw new InvalidOperationException(preview.Error.Length == 0 ? "The backup failed validation." : preview.Error);
        if (preview.ConflictCount > 0 && !overwriteDifferent)
            throw new IOException("The backup contains entries that differ from current local data. Review them and explicitly confirm replacement first.");
        var package = ReadLocalBackupPackage(archivePath);
        if (package.Error.Length > 0 || package.Manifest is null)
            throw new InvalidOperationException(package.Error);
        int added = 0, replaced = 0, unchanged = 0;
        foreach (var entry in package.Manifest.Entries)
        {
            if (entry.Kind == "task-definitions")
            {
                var backupTasks = FocusTasks.Parse(Encoding.UTF8.GetString(package.Payloads[entry.ArchivePath]));
                string? currentRaw = File.Exists(configPath) ? File.ReadAllText(configPath) : null;
                var currentTasks = FocusTasks.Parse(currentRaw ?? "");
                if (currentTasks.Problems.Count > 0)
                    throw new InvalidOperationException("Current Contexts.csv contains malformed rows. Fix them before restoring task definitions; no malformed rows are discarded.");
                foreach (var incoming in backupTasks.Tasks)
                {
                    var current = currentTasks.Tasks.FirstOrDefault(task => string.Equals(task.TaskName, incoming.TaskName, StringComparison.OrdinalIgnoreCase));
                    var state = LocalDataSafety.CompareTaskDefinition(incoming, current);
                    if (state == LocalRestoreState.New) added++;
                    else if (state == LocalRestoreState.Same) unchanged++;
                    else replaced++;
                }
                var merged = LocalDataSafety.MergeTaskDefinitions(currentTasks.Tasks, backupTasks.Tasks, overwriteDifferent);
                if (merged.Error is not null) throw new InvalidOperationException(merged.Error);
                string csv = FocusTasks.Serialize(merged.Tasks);
                string? saveProblem = FocusTasks.SaveConfiguration(configPath, currentRaw, csv);
                if (saveProblem is not null) throw new IOException(saveProblem);
                continue;
            }
            string? targetError = ResolveKnownTarget(entry.Kind, entry.Target, out string? localPath);
            if (targetError is not null || localPath is null) throw new InvalidOperationException(targetError ?? "Invalid local restore target.");
            byte[]? localBytes = File.Exists(localPath) ? File.ReadAllBytes(localPath) : null;
            var entryState = LocalDataSafety.CompareEntry(entry, package.Payloads[entry.ArchivePath], localBytes);
            if (entryState == LocalRestoreState.Same)
            {
                unchanged++;
                continue;
            }
            if (entryState == LocalRestoreState.Different && !overwriteDifferent)
                throw new IOException("A local file changed during restore review: " + entry.Target + ". Reopen the restore preview before retrying.");
            if (entryState == LocalRestoreState.Different)
            {
                File.Copy(localPath, localPath + ".bak", true);
                replaced++;
            }
            else
            {
                added++;
            }
            string? parent = Path.GetDirectoryName(localPath);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
            WriteLocalBackupBytes(localPath, package.Payloads[entry.ArchivePath]);
        }
        return new LocalDataRestoreResult(added, replaced, unchanged);
    }

    /// <summary>Explicitly removes retained notebook revisions while preserving current accepted checkpoint pages, progress and notes.</summary>
    /// <param name="task">Configured task name.</param>
    /// <returns>Cleanup warning, or null on complete success or when no retained revisions exist.</returns>
    internal string? ClearTaskRevisions(string task)
    {
        if (!TaskLibrary.ValidLabel(task)) throw new ArgumentException("A valid configured task name is required.", nameof(task));
        string revisionDirectory = RevisionDirectory(task);
        var checkpoint = LoadTaskCheckpoint(task);
        if (checkpoint is null)
        {
            if (Directory.Exists(revisionDirectory))
            {
                Directory.Delete(revisionDirectory, true);
                return "Removed unreferenced revision files. No task checkpoint existed and no current accepted text was changed.";
            }
            throw new InvalidOperationException("No task checkpoint exists for this task.");
        }
        if (checkpoint.NotebookRevisions.Length == 0 && !Directory.Exists(revisionDirectory)) return null;
        var cleared = checkpoint with { NotebookRevisions = Array.Empty<NotebookRevision>(), NotebookRevisionHead = null };
        return SaveTaskCheckpoint(task, cleared, clearNotebookRevisions: true);
    }

    private sealed record LocalBackupPackage(LocalDataBackupManifest? Manifest, Dictionary<string, byte[]> Payloads, string Error);

    private static void WriteArchiveEntry(ZipArchive archive, string name, byte[] bytes)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using var stream = entry.Open();
        stream.Write(bytes, 0, bytes.Length);
    }

    private LocalBackupPackage ReadLocalBackupPackage(string archivePath)
    {
        if (string.IsNullOrWhiteSpace(archivePath) || !File.Exists(archivePath))
            return new LocalBackupPackage(null, new Dictionary<string, byte[]>(StringComparer.Ordinal), "The selected backup file could not be found.");
        try
        {
            using var archive = ZipFile.OpenRead(archivePath);
            if (archive.Entries.Count > LocalDataSafety.MaxEntries + 1)
                return new LocalBackupPackage(null, new Dictionary<string, byte[]>(StringComparer.Ordinal), "The backup archive contains too many entries.");
            var manifestEntries = archive.Entries.Where(entry => entry.FullName == BackupManifestEntry).ToArray();
            if (manifestEntries.Length != 1)
                return new LocalBackupPackage(null, new Dictionary<string, byte[]>(StringComparer.Ordinal), "The backup manifest is missing or duplicated.");
            if (manifestEntries[0].Length > 1_000_000)
                return new LocalBackupPackage(null, new Dictionary<string, byte[]>(StringComparer.Ordinal), "The backup manifest is too large.");
            byte[] manifestBytes = ReadArchiveEntry(manifestEntries[0], 1_000_000);
            LocalDataBackupManifest? manifest;
            try { manifest = JsonSerializer.Deserialize<LocalDataBackupManifest>(manifestBytes); }
            catch (JsonException) { return new LocalBackupPackage(null, new Dictionary<string, byte[]>(StringComparer.Ordinal), "The backup manifest JSON is invalid."); }
            string? problem = LocalDataSafety.ManifestProblem(manifest);
            if (problem is not null || manifest is null)
                return new LocalBackupPackage(manifest, new Dictionary<string, byte[]>(StringComparer.Ordinal), problem ?? "The backup manifest is invalid.");
            var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
            foreach (var archiveEntry in archive.Entries)
            {
                if (archiveEntry.FullName == BackupManifestEntry) continue;
                if (!entries.TryAdd(archiveEntry.FullName, archiveEntry))
                    return new LocalBackupPackage(null, new Dictionary<string, byte[]>(StringComparer.Ordinal), "The backup archive contains duplicate entry names.");
            }
            if (entries.Count != manifest.Entries.Length)
                return new LocalBackupPackage(null, new Dictionary<string, byte[]>(StringComparer.Ordinal), "The backup archive entries do not match its validated manifest.");
            var payloads = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (var entry in manifest.Entries)
            {
                if (!entries.TryGetValue(entry.ArchivePath, out var archiveEntry))
                    return new LocalBackupPackage(null, new Dictionary<string, byte[]>(StringComparer.Ordinal), "A manifest entry is missing from the backup archive.");
                if (archiveEntry.Length != entry.Bytes || archiveEntry.Length > LocalDataSafety.MaxEntryBytes)
                    return new LocalBackupPackage(null, new Dictionary<string, byte[]>(StringComparer.Ordinal), "A backup payload size does not match the manifest or exceeds the limit.");
                byte[] bytes = ReadArchiveEntry(archiveEntry, (int)Math.Min(entry.Bytes, LocalDataSafety.MaxEntryBytes));
                if (bytes.Length != entry.Bytes || !string.Equals(LocalDataSafety.Sha256(bytes), entry.Sha256, StringComparison.OrdinalIgnoreCase))
                    return new LocalBackupPackage(null, new Dictionary<string, byte[]>(StringComparer.Ordinal), "A backup payload failed integrity validation.");
                payloads[entry.ArchivePath] = bytes;
            }
            return new LocalBackupPackage(manifest, payloads, "");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or FormatException)
        {
            return new LocalBackupPackage(null, new Dictionary<string, byte[]>(StringComparer.Ordinal), "The backup archive could not be read: " + exception.Message);
        }
    }

    private static byte[] ReadArchiveEntry(ZipArchiveEntry entry, long maxBytes)
    {
        using var stream = entry.Open();
        using var memory = new MemoryStream();
        byte[] buffer = new byte[81920];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (memory.Length + read > maxBytes) throw new InvalidDataException("A backup archive entry exceeds the permitted size.");
            memory.Write(buffer, 0, read);
        }
        return memory.ToArray();
    }

    /// <summary>Validates a manifest target for its category and resolves it only inside the local store.</summary>
    private string? ResolveKnownTarget(string kind, string target, out string? localPath)
    {
        localPath = null;
        if (target == "contexts.csv") return "Task definitions are resolved through the explicit configuration path.";
        if (!LocalDataSafety.IsValidTarget(kind, target))
            return "The backup target is not valid for its local data category: " + target;
        string root = Path.GetFullPath(DirectoryPath);
        string candidate = Path.GetFullPath(Path.Combine(root, target.Replace('/', Path.DirectorySeparatorChar)));
        if (!candidate.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return "The backup target escapes the local data directory: " + target;
        localPath = candidate;
        return null;
    }

    private static void WriteLocalBackupBytes(string path, byte[] bytes)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temporary, bytes);
            File.Move(temporary, path, true);
        }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
