using Lockdown_and_Focus.Diagnostics;
using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Platform;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Web;
using System.Diagnostics;
using System.IO;
using System.Speech.Synthesis;
using System.Text.Json;
using System.Windows;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Opens the read-only local diagnostic centre without changing workspace state.</summary>
    private void ShowWorkspaceDiagnostics()
    {
        if (closing) return;
        var dialog = new WorkspaceDiagnosticsWindow(CaptureDiagnosticSnapshot, CaptureOfflineReadiness, MeasureWorkspacePerformance)
        {
            Owner = this
        };
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Collects metadata-only local diagnostic observations; never reads note text into reports.</summary>
    private WorkspaceDiagnosticSnapshot CaptureDiagnosticSnapshot()
    {
        bool webViewAvailable;
        string webVersion = "";
        try
        {
            webVersion = Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString() ?? "";
            webViewAvailable = webVersion.Length > 0;
        }
        catch (Exception exception)
        {
            Debug.WriteLine("WebView2 runtime lookup unavailable: " + exception.Message);
            webViewAvailable = false;
        }

        var pages = NotebookWorkspace.Pages(companion);
        bool storageAvailable = Directory.Exists(focusStore.DirectoryPath);
        long storageBytes = 0;
        int storageFiles = 0;
        if (storageAvailable)
        {
            try
            {
                foreach (string path in Directory.EnumerateFiles(focusStore.DirectoryPath, "*", SearchOption.AllDirectories))
                {
                    storageFiles++;
                    storageBytes += new FileInfo(path).Length;
                }
            }
            catch (Exception exception)
            {
                Debug.WriteLine("Storage diagnostic scan incomplete: " + exception.Message);
            }
        }

        bool speechAvailable;
        int installedVoices = 0;
        try
        {
            using var synth = new SpeechSynthesizer();
            installedVoices = synth.GetInstalledVoices().Count(voice => voice.Enabled);
            speechAvailable = installedVoices > 0;
        }
        catch (Exception exception)
        {
            Debug.WriteLine("Speech diagnostic lookup unavailable: " + exception.Message);
            speechAvailable = false;
        }

        int personalWords = 0;
        try { personalWords = focusStore.LoadNotebookDictionary().Count; }
        catch (Exception exception) { Debug.WriteLine("Personal dictionary diagnostic count unavailable: " + exception.Message); }

        int configured = activeTask?.Tools.Count ?? 0;
        int localExecutables = activeTask?.Tools.Count(tool => !tool.IsWebsite) ?? 0;
        int websites = activeTask?.Tools.Count(tool => tool.IsWebsite) ?? 0;
        int openTabs = retainedTabs.Values.Count(tab => tab.Open);
        return new WorkspaceDiagnosticSnapshot
        {
            WebView2Available = webViewAvailable,
            WebView2Version = webVersion,
            ConfiguredResources = configured,
            OpenTabs = openTabs,
            LocalExecutableResources = localExecutables,
            WebsiteResources = websites,
            EmbeddingObservation = $"Active task resources: {configured:N0}; retained configured tabs: {retainedTabs.Values.Count(tab => tab.Configured):N0}; open tabs: {openTabs:N0}. Presentation modes remain explicit per executable and are not probed.",
            StorageAvailable = storageAvailable,
            StorageDirectory = focusStore.DirectoryPath,
            StorageBytes = storageBytes,
            StorageFiles = storageFiles,
            NotebookPages = pages.Length,
            NotebookRevisions = notebookRevisions.Length,
            StorageObservation = taskCheckpointError is not null ? "Last checkpoint reported a local error; raw error text and paths are omitted." :
                taskCheckpointPending ? "Accepted changes are pending their next local save." : "No pending checkpoint error is shown in this session.",
            SpeechAvailable = speechAvailable,
            InstalledVoices = installedVoices,
            SpokenRemindersSessionEnabled = spokenReminders,
            SpokenRemindersPreferred = workspacePreferences.SpokenRemindersByDefault,
            SpeechObservation = "Voice lookup and preference state only; no preview was spoken and no voice name is shown.",
            SpellCheckPreferred = workspacePreferences.NotebookSpellCheck,
            PersonalDictionaryWords = personalWords,
            SpellingObservation = workspacePreferences.NotebookSpellCheck
                ? "Notebook spell checking is preferred; the read-only report did not start a spelling worker."
                : "Notebook spell checking is currently off; personal words remain stored unchanged."
        };
    }

    /// <summary>Rechecks only explicitly selected local resources, cached icons and selected soundscapes.</summary>
    private WorkspaceOfflineReadinessReport CaptureOfflineReadiness()
    {
        var items = new List<WorkspaceOfflineItem>();
        var seenResources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (RetainedWorkspaceTab tab in retainedTabs.Values.Where(tab => tab.Configured))
        {
            if (RetainedWorkspaceTab.RestorableAddress(tab.Target) && tab.Target != "about:blank")
            {
                if (!seenResources.Add("icon|" + tab.Target)) continue;
                bool cached = WebsiteIconCache.HasCached(tab.Target);
                items.Add(WorkspaceOfflineReadiness.Create("Icon", tab.VisibleName, "Cached site icon", cached,
                    cached ? "Cached icon is available locally without opening the website." :
                        "No cached icon was observed; a fallback icon may appear. No network request is made."));
                continue;
            }
            if (!Path.IsPathFullyQualified(tab.Target) || !Path.GetExtension(tab.Target).Equals(".exe", StringComparison.OrdinalIgnoreCase))
                continue;
            if (!seenResources.Add("resource|" + tab.Target)) continue;
            bool exists = File.Exists(tab.Target);
            items.Add(WorkspaceOfflineReadiness.CreateLocal("Local resource", tab.VisibleName, tab.Target, exists,
                exists ? "Executable file exists locally; this check did not launch it." :
                    "Executable file was not found at the selected location. Restore or attach it explicitly."));
        }

        string directory = Path.Combine(focusStore.DirectoryPath, "ambient-cache");
        string vinylPath = Path.Combine(directory, "vinyl-bigsoundbank-2547.mp3");
        var seenSounds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string id in ambientSelections.Where(id => !string.IsNullOrWhiteSpace(id)))
        {
            if (!seenSounds.Add(id)) continue;
            if (id == AmbientMix.VinylId)
            {
                bool imported = File.Exists(vinylPath);
                items.Add(WorkspaceOfflineReadiness.CreateLocal("Soundscape", "Vinyl crackle", vinylPath, imported,
                    imported ? "Imported local MP3 is available; this check did not play audio." :
                        "Vinyl MP3 has not been imported. Import it explicitly if offline vinyl playback is needed."));
                continue;
            }
            AmbientRecording? recording = AmbientPresets.Recordings.FirstOrDefault(item => item.Id == id);
            if (recording is null) continue;
            bool cached = AmbientRecordingCache.IsCached(directory, recording);
            items.Add(WorkspaceOfflineReadiness.Create("Soundscape", recording.Name, "Cached PCM recording", cached,
                cached ? "Cached PCM recording is available offline; no download is needed." :
                    "Recording is not cached yet. Playback may explicitly download it after consent; readiness check downloads nothing."));
        }
        return WorkspaceOfflineReadiness.Evaluate(items);
    }

    /// <summary>Runs one deliberate local in-memory notebook sample with explicit conditions, never writing data.</summary>
    private WorkspacePerformanceSample[] MeasureWorkspacePerformance()
    {
        NotebookPage[] pages = NotebookWorkspace.Pages(companion);
        string active = ActiveNotebookSource.Text;
        long characters = pages.Sum(page => (long)page.Text.Length);
        string conditions = $"{pages.Length:N0} page(s), {characters:N0} stored character(s), active source {active.Length:N0} character(s), in-memory only";
        var watch = Stopwatch.StartNew();
        string serialized = JsonSerializer.Serialize(pages);
        watch.Stop();
        var saveSample = WorkspacePerformanceHealth.Create("Notebook save preparation", watch.Elapsed.TotalMilliseconds,
            conditions + $", serialized {serialized.Length:N0} character(s), no disk flush");

        watch.Restart();
        var parsed = NotebookMarkdownParser.Parse(active);
        watch.Stop();
        var parseSample = WorkspacePerformanceHealth.Create("Notebook preview parse", watch.Elapsed.TotalMilliseconds,
            conditions + $", parsed {parsed.Document.Count:N0} top-level block(s)");

        watch.Restart();
        var rendered = NotebookMarkdown.Render(active, workspacePreferences.EffectiveTypography);
        watch.Stop();
        var renderSample = WorkspacePerformanceHealth.Create("Notebook preview render", watch.Elapsed.TotalMilliseconds,
            conditions + $", created {rendered.Blocks.Count:N0} rendered block(s)");

        return new[] { saveSample, parseSample, renderSample };
    }
}
