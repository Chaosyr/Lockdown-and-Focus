using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private readonly DispatcherTimer notebookAnalysisTimer = new(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromMilliseconds(850) };
    private bool splitNotebook;
    private bool synchronizingSecondNotebook;
    private Guid secondNotebookPageId;
    private NotebookBookmark[] notebookBookmarks = Array.Empty<NotebookBookmark>();
    private string scratchpad = "";
    private readonly MediaPlayer?[] ambientPlayers = new MediaPlayer?[3];
    private readonly string[] ambientNames = new string[3];

    /// <summary>Coalesces expensive Markdown analysis without limiting accepted source length.</summary>
    private void QueueNotebookAnalysis()
    {
        notebookAnalysisTimer.Stop();
        notebookAnalysisTimer.Start();
    }

    /// <summary>Discards only session-local auxiliary state and releases local audio.</summary>
    private void ClearWriterTools()
    {
        notebookAnalysisTimer.Stop();
        ClearNotebookEditing();
        notebookBookmarks = Array.Empty<NotebookBookmark>();
        scratchpad = "";
        splitNotebook = false;
        secondNotebookPageId = Guid.Empty;
        synchronizingSecondNotebook = true;
        try
        {
            NotebookSecondList.ItemsSource = null;
            NotebookSecondText.Clear();
            NotebookSecondPanel.Visibility = Visibility.Collapsed;
        }
        finally { synchronizingSecondNotebook = false; }
        for (int i = 0; i < ambientPlayers.Length; i++)
            StopAmbient(i);
    }

    /// <summary>Switches between source/preview and two independently editable Markdown pages.</summary>
    private void ToggleNotebookSplit()
    {
        if (activeTask is null || closing)
            return;
        splitNotebook = !splitNotebook && companion.NotebookPages.Length > 0;
        if (splitNotebook)
            NotebookPreviewMode.IsChecked = false;
        else
            SetNotebookTarget(false, false);
        RefreshSecondaryNotebook();
        ApplyNotebookPaneLayout();
    }

    private void NotebookCloseSplit_Click(object sender, RoutedEventArgs e)
    {
        splitNotebook = false;
        SetNotebookTarget(false, false);
        ApplyNotebookPaneLayout();
    }

    /// <summary>Applies a single lower pane and the remembered proportions.</summary>
    private void ApplyNotebookPaneLayout()
    {
        bool preview = !splitNotebook && NotebookPreviewMode.IsChecked == true;
        bool lower = preview || splitNotebook;
        ApplyNotebookSplitGeometry(lower);
        NotebookPreviewSplitter.Visibility = lower ? Visibility.Visible : Visibility.Collapsed;
        NotebookPreview.Visibility = preview && NotebookRichMode.IsChecked != true ? Visibility.Visible : Visibility.Collapsed;
        NotebookSecondPanel.Visibility = splitNotebook ? Visibility.Visible : Visibility.Collapsed;
        ApplyFormattedLayout(preview);
        if (preview)
            RefreshNotebookPreview();
        RefreshFormattedEditors();
        RefreshNotebookCounts();
    }

    /// <summary>Ensures the second editor never targets the same page as the first.</summary>
    private void RefreshSecondaryNotebook()
    {
        if (!splitNotebook)
            return;
        var choices = NotebookWorkspace.Pages(companion).Where(page => page.Id != notebookPageId).ToArray();
        synchronizingSecondNotebook = true;
        try
        {
            if (choices.Length == 0)
            {
                splitNotebook = false;
                SetNotebookTarget(false, false);
                ApplyNotebookPaneLayout();
                return;
            }
            var selected = choices.FirstOrDefault(page => page.Id == secondNotebookPageId) ?? choices[0];
            secondNotebookPageId = selected.Id;
            NotebookSecondList.ItemsSource = choices;
            NotebookSecondList.SelectedItem = selected;
            if (NotebookSecondText.Text != selected.Text)
                NotebookSecondText.Text = selected.Text;
        }
        finally { synchronizingSecondNotebook = false; }
    }

    private void NotebookSecond_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (synchronizingSecondNotebook || !splitNotebook || closing || activeTask is null ||
            NotebookSecondList.SelectedItem is not NotebookPage page)
            return;
        secondNotebookPageId = page.Id;
        SetNotebookTarget(true, NotebookRichMode.IsChecked == true);
        RefreshSecondaryNotebook();
        RefreshFormattedEditors();
        RefreshNotebookCounts();
        RefreshNotebookSpelling();
    }

    /// <summary>Accepts second-page edits into the same checkpoint without overwriting the primary page.</summary>
    private void NotebookSecondText_Changed(object sender, TextChangedEventArgs e)
    {
        if (synchronizingSecondNotebook || !splitNotebook || closing || activeTask is null ||
            secondNotebookPageId == notebookPageId || NotebookPanel.Visibility != Visibility.Visible)
            return;
        companion = NotebookWorkspace.SetText(companion, secondNotebookPageId, NotebookSecondText.Text);
        MarkNotebookEdited();
        QueueNotebookAnalysis();
        UpdateNotebookStatus();
    }

    /// <summary>Creates a palette-aware dialog with a standard scrolling form and explicit action row.</summary>
    private static Window WriterDialog(string title, string description, out StackPanel panel, double width = 560)
    {
        var dialog = new Window { Title = title, Width = width, MinWidth = 320, MaxHeight = SystemParameters.WorkArea.Height,
            SizeToContent = SizeToContent.Height };
        panel = new StackPanel();
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(title, "Note", description), panel);
        return dialog;
    }

    /// <summary>Adds a fixed action band before the scrolling writer body.</summary>
    private static WrapPanel WriterActions(Window dialog)
    {
        var root = (DockPanel)dialog.Content;
        var actions = WorkspaceDialog.Actions();
        root.Children.Insert(root.Children.Count - 1, WorkspaceDialog.Band(actions, Dock.Bottom));
        return actions;
    }

    /// <summary>Adds a writer action with consistent spacing and an unchanged callback.</summary>
    private static Button WriterAction(Panel panel, string label, Action action)
    {
        var button = new Button { Content = label, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 6, 4) };
        string? glyph = label switch
        {
            "Save" or "Keep for session" => "Save",
            "Copy" or "Copy recording credits" => "Copy",
            "Replace all…" => "Edit",
            "Start" => "Play",
            "Stop" or "Stop all" or "Remove selected" => "Close",
            "Load local track…" => "Search",
            "Append to notebook" or "Add selected passage" => "Add",
            "Jump to selected" => "Forward",
            _ => null
        };
        if (glyph is not null)
            WorkspaceIcons.SetGlyph(button, glyph);
        button.Click += (_, _) => action();
        panel.Children.Add(button);
        return button;
    }

    /// <summary>Previews and applies a literal source replacement as one undoable edit.</summary>
    private void ShowNotebookReplace()
    {
        if (activeTask is null || closing)
            return;
        if (!PrepareActiveSourceSelection()) return;
        var editor = ActiveNotebookSource;
        Guid captured = focusSessionId, page = ActiveNotebookPageId;
        string original = editor.Text;
        var dialog = WriterDialog("Find and replace", "Literal Markdown source replacement in the active page. Review the match count before applying.", out var panel);
        var query = new TextBox { Text = editor.SelectedText, Margin = new Thickness(0, 4, 0, 8) };
        var replacement = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        var matchCase = new CheckBox { Content = "Match case" };
        var whole = new CheckBox { Content = "Whole words" };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        panel.Children.Add(new Label { Content = "Find", Target = query }); panel.Children.Add(query);
        panel.Children.Add(new Label { Content = "Replace with", Target = replacement }); panel.Children.Add(replacement);
        panel.Children.Add(matchCase); panel.Children.Add(whole); panel.Children.Add(status);
        int Count() => NotebookReplace.Matches(original, query.Text, matchCase.IsChecked == true, whole.IsChecked == true).Length;
        void Update() => status.Text = $"{Count():N0} matching occurrence(s)";
        query.TextChanged += (_, _) => Update();
        matchCase.Click += (_, _) => Update(); whole.Click += (_, _) => Update();
        var actions = WriterActions(dialog);
        WriterAction(actions, "Replace all…", () =>
        {
            int count = Count();
            if (count > 0 && FocusDialog.Confirm(dialog, $"Replace {count:N0} matching occurrence(s) on this page?", "Replace all"))
                dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        Update();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || focusSessionId != captured ||
            ActiveNotebookPageId != page || editor.Text != original)
            return;
        string updated = NotebookReplace.ReplaceAll(original, query.Text, replacement.Text, matchCase.IsChecked == true, whole.IsChecked == true);
        editor.SelectAll();
        editor.SelectedText = updated;
        editor.Select(0, 0);
        RestoreNotebookSelection();
    }

    /// <summary>Captures selected text (or a word at the caret) as an explicit stable passage anchor.</summary>
    private void ShowNotebookBookmarks()
    {
        if (closing || activeTask is null)
            return;
        if (!PrepareActiveSourceSelection()) return;
        var editor = ActiveNotebookSource;
        Guid captured = focusSessionId, selectedPage = ActiveNotebookPageId;
        var dialog = WriterDialog("Notebook bookmarks", "Bookmarks use exact source text, with the original position as a hint. Select a passage in the active editor to create one.", out var panel);
        var list = new ListBox { ItemsSource = notebookBookmarks, DisplayMemberPath = "Label", MaxHeight = 230 };
        panel.Children.Add(list);
        var name = new TextBox { Margin = new Thickness(0, 4, 0, 8) };
        panel.Children.Add(new Label { Content = "New bookmark name", Target = name }); panel.Children.Add(name);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        panel.Children.Add(status);
        var draft = notebookBookmarks.ToList();
        NotebookBookmark? jump = null;
        string anchor = editor.SelectedText;
        int offset = editor.SelectionStart;
        void Refresh() => list.ItemsSource = draft.ToArray();
        WriterAction(panel, "Add selected passage", () =>
        {
            if (string.IsNullOrWhiteSpace(name.Text) || anchor.Length == 0)
            {
                status.Text = "Select text in the editor and enter a name.";
                return;
            }
            draft.Add(new NotebookBookmark(selectedPage, name.Text.Trim(), anchor, offset));
            Refresh(); name.Clear();
        });
        WriterAction(panel, "Remove selected", () => { if (list.SelectedItem is NotebookBookmark mark) { draft.Remove(mark); Refresh(); } });
        var actions = WriterActions(dialog);
        WriterAction(actions, "Jump to selected", () =>
        {
            if (list.SelectedItem is NotebookBookmark mark) { jump = mark; dialog.DialogResult = true; }
        });
        WriterAction(actions, "Save", () => dialog.DialogResult = true);
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || captured != focusSessionId)
            return;
        notebookBookmarks = draft.ToArray();
        if (jump is { } target)
        {
            var page = NotebookWorkspace.Pages(companion).FirstOrDefault(item => item.Id == target.PageId);
            if (page is not null)
            {
                if (splitNotebook && page.Id == secondNotebookPageId)
                    SetNotebookTarget(true, false);
                else
                {
                    SetNotebookTarget(false, false);
                    notebookPageId = page.Id;
                }
                SynchronizeNotebook();
                int match = target.Locate(page.Text);
                if (match >= 0)
                {
                    ActiveNotebookSource.Select(match, target.Anchor.Length);
                    RestoreNotebookSelection();
                }
                else
                    Status.Text = "Bookmark passage has changed; the original text could not be found.";
            }
        }
        SaveTaskCheckpoint();
    }

    /// <summary>Exports all pages verbatim in a versioned, streaming local JSON backup.</summary>
    private void ExportNotebookBackup()
    {
        if (activeTask is null || closing)
            return;
        var file = new Microsoft.Win32.SaveFileDialog { Filter = "Notebook backup (*.json)|*.json", FileName = "Notebook.json", OverwritePrompt = true };
        if (file.ShowDialog(this) != true)
            return;
        try
        {
            using var stream = File.Create(file.FileName);
            JsonSerializer.Serialize(stream, new NotebookBackup(1, NotebookWorkspace.Pages(companion)));
            Status.Text = "All notebook pages exported.";
        }
        catch (Exception exception) { Status.Text = "Could not export notebook backup: " + exception.Message; }
    }

    /// <summary>Imports validated copies only, preserving existing pages and identities.</summary>
    private void ImportNotebookBackup()
    {
        if (activeTask is null || closing)
            return;
        Guid captured = focusSessionId;
        var file = new Microsoft.Win32.OpenFileDialog { Filter = "Notebook backup (*.json)|*.json" };
        if (file.ShowDialog(this) != true)
            return;
        try
        {
            using var stream = File.OpenRead(file.FileName);
            var backup = JsonSerializer.Deserialize<NotebookBackup>(stream);
            if (backup is not { IsValid: true })
                throw new FormatException("Invalid notebook backup.");
            if (!FocusDialog.Confirm(this, $"Import {backup.Pages.Length:N0} page copies? Existing pages will not be overwritten.", "Import notebook") ||
                closing || activeTask is null || focusSessionId != captured)
                return;
            var copies = backup.Copies();
            companion = companion with { NotebookPages = companion.NotebookPages.Concat(copies).ToArray() };
            notebookPageId = copies[0].Id;
            SynchronizeNotebook();
            SaveTaskCheckpoint();
        }
        catch (Exception exception) { Status.Text = "Could not import notebook backup: " + exception.Message; }
    }

    /// <summary>Provides explicitly temporary notes without saving them to task or history files.</summary>
    private void ShowScratchpad()
    {
        if (closing || activeTask is null)
            return;
        Guid captured = focusSessionId;
        var dialog = WriterDialog("Session scratchpad", "Temporary text for this session only. Copy it or move it into your notebook before ending the session.", out var panel, 680);
        var input = new TextBox { Text = scratchpad, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 250, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        panel.Children.Add(input);
        bool append = false;
        WriterAction(panel, "Copy", () =>
        {
            try { Clipboard.SetText(input.Text); }
            catch (Exception exception) { Status.Text = "Could not copy scratchpad: " + exception.Message; }
        });
        var actions = WriterActions(dialog);
        WriterAction(actions, "Append to notebook", () => { append = true; dialog.DialogResult = true; });
        WriterAction(actions, "Keep for session", () => dialog.DialogResult = true);
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || captured != focusSessionId)
            return;
        scratchpad = input.Text;
        if (append && scratchpad.Length > 0)
        {
            string old = ActiveNotebookPage().Text;
            companion = NotebookWorkspace.SetText(companion, ActiveNotebookPageId, old.Length == 0 ? scratchpad : old + Environment.NewLine + Environment.NewLine + scratchpad);
            SynchronizeNotebook();
            SaveTaskCheckpoint();
        }
    }

    /// <summary>Starts any voluntary whole-minute interval from one minute through one day.</summary>
    private void ShowCustomSprint()
    {
        if (activeTask is null || closing || breaks.Started is not null)
            return;
        Guid captured = focusSessionId;
        var dialog = WriterDialog("Custom focus interval", "Choose a duration from 1 to 1440 minutes. It pauses during voluntary breaks and never prevents leaving.", out var panel);
        var input = new TextBox { Text = "30", Margin = new Thickness(0, 8, 0, 8) };
        var status = new TextBlock();
        panel.Children.Add(input); panel.Children.Add(status);
        int minutes = 0;
        var actions = WriterActions(dialog);
        WriterAction(actions, "Start", () =>
        {
            if (int.TryParse(input.Text, out minutes) && minutes is >= 1 and <= 1440)
                dialog.DialogResult = true;
            else status.Text = "Enter a whole number between 1 and 1440.";
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        if (WorkspaceDialog.Show(dialog, this) == true && !closing && activeTask is not null && captured == focusSessionId &&
            breaks.Started is null && sprint.TryStart(session.Elapsed - breaks.TotalAt(session.Elapsed), minutes))
        {
            RecordTimeline($"Optional {minutes} minute sprint started");
            RefreshSessionIndicators();
        }
    }

    /// <summary>Applies optional presentation-only layouts without replacing or closing the active tool.</summary>
    private void ShowLayoutProfiles()
    {
        if (closing || activeTask is null)
            return;
        var dialog = WriterDialog("Workspace layout", "Choose a layout for the current workspace. Your notes and task progress are unchanged.", out var panel);
        void Apply(double width, double ratio, bool preview, bool compact)
        {
            compactView = compact;
            splitNotebook = false;
            NotebookPreviewMode.IsChecked = preview;
            PersistNotebookLayout(notebookLayout with { Width = width, PreviewRatio = ratio });
            notebookWidth = width;
            if (NotebookPanel.Visibility != Visibility.Visible)
                ParkThought_Click(this, new RoutedEventArgs());
            ResizeNotebook(width);
            ApplyNotebookPaneLayout();
            ApplyCompactLayout();
            RefreshSessionIndicators();
            dialog.DialogResult = true;
        }
        WriterAction(panel, "Reading · narrow notes", () => Apply(300, .65, true, true));
        WriterAction(panel, "Writing · wide source", () => Apply(640, .25, true, true));
        WriterAction(panel, "Research · balanced", () => Apply(520, .5, true, false));
        WriterAction(panel, "Coding · plain source", () => Apply(480, .5, false, true));
        var actions = WriterActions(dialog);
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Labels exact resource descriptors without moving tabs or changing their open state.</summary>
    private void AssignResourceGroup(Button[] buttons, string name)
    {
        if (closing || activeTask is null)
            return;
        foreach (Button button in buttons)
            if (retainedTabs.TryGetValue(button, out var item))
                retainedTabs[button] = item with { Group = name };
        SaveRetainedTabs();
    }

    /// <summary>Lists retained resource groups and routes chosen entries through existing navigation.</summary>
    private void ShowResourceGroups()
    {
        if (closing || activeTask is null)
            return;
        var dialog = WriterDialog("Resource groups", "Assign groups in Tabs. Choose an existing resource here without reordering tabs.", out var panel, 620);
        Button? chosen = null;
        foreach (var group in WhitelistIcons.Children.OfType<Button>().Where(button => retainedTabs.ContainsKey(button))
            .GroupBy(button => retainedTabs[button].Group, StringComparer.OrdinalIgnoreCase).OrderBy(group => group.Key))
        {
            var entries = new StackPanel();
            foreach (Button button in group)
                WriterAction(entries, retainedTabs[button].Name, () => { chosen = button; dialog.DialogResult = true; });
            panel.Children.Add(new Expander { Header = string.IsNullOrWhiteSpace(group.Key) ? "Ungrouped" : group.Key,
                Content = entries, IsExpanded = !string.IsNullOrWhiteSpace(group.Key), Margin = new Thickness(0, 4, 0, 4) });
        }
        WorkspacePicker.Action(WriterActions(dialog), "Done", "Check", () => dialog.DialogResult = false).IsCancel = true;
        if (WorkspaceDialog.Show(dialog, this) == true && !closing && activeTask is not null && chosen is { } selectedButton && retainedTabs.ContainsKey(selectedButton))
            selectedButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, selectedButton));
    }

    /// <summary>Stops and releases one explicitly loaded local audio channel.</summary>
    private void StopAmbient(int channel)
    {
        try { ambientPlayers[channel]?.Close(); }
        catch (Exception exception) { System.Diagnostics.Debug.WriteLine(exception.Message); }
        ambientPlayers[channel] = null;
        ambientNames[channel] = "";
    }

    /// <summary>Offers three independently looping local audio tracks with volume and stop controls.</summary>
    private void ShowAmbientMixer()
    {
        if (closing || activeTask is null)
            return;
        var dialog = WriterDialog("Ambient audio mixer", "Choose a real field recording or your own audio. Recordings permit commercial use; first use needs an explicit download, then playback is offline. Tracks loop independently and stop when the session ends.", out var panel, 620);
        Guid captured = focusSessionId;
        bool mixerClosed = false;
        dialog.Closed += (_, _) => mixerClosed = true;
        for (int i = 0; i < ambientPlayers.Length; i++)
        {
            int channel = i;
            var row = new StackPanel { Margin = new Thickness(0, 8, 0, 8) };
            var label = new TextBlock { Text = $"Track {i + 1}: " + (ambientPlayers[i] is null ? "Not loaded" : ambientNames[i]), TextWrapping = TextWrapping.Wrap };
            row.Children.Add(label);
            var volume = new Slider { Minimum = 0, Maximum = 1, Value = ambientPlayers[i]?.Volume ?? 0.25, TickFrequency = .1 };
            System.Windows.Automation.AutomationProperties.SetName(volume, $"Track {i + 1} volume");
            volume.ValueChanged += (_, _) => { if (ambientPlayers[channel] is { } player) player.Volume = volume.Value; };
            row.Children.Add(volume);
            var controls = new WrapPanel();
            int generation = 0;
            CancellationTokenSource? acquisition = null;
            dialog.Closed += (_, _) => acquisition?.Cancel();
            void PlayTrack(string path, string name)
            {
                if (mixerClosed || closing || activeTask is null || captured != focusSessionId) return;
                try
                {
                    StopAmbient(channel);
                    var player = new MediaPlayer { Volume = volume.Value };
                    ambientPlayers[channel] = player;
                    ambientNames[channel] = name;
                    player.MediaEnded += (_, _) =>
                    {
                        if (ReferenceEquals(ambientPlayers[channel], player)) { player.Position = TimeSpan.Zero; player.Play(); }
                    };
                    player.MediaFailed += (_, args) =>
                    {
                        if (ReferenceEquals(ambientPlayers[channel], player))
                        {
                            StopAmbient(channel);
                            label.Text = "Could not play track: " + args.ErrorException.Message;
                            Status.Text = label.Text;
                        }
                    };
                    player.Open(new Uri(Path.GetFullPath(path)));
                    player.Play();
                    label.Text = $"Track {channel + 1}: {ambientNames[channel]}";
                }
                catch (Exception exception) { StopAmbient(channel); label.Text = "Could not open audio: " + exception.Message; }
            }
            string directory = Path.Combine(focusStore.DirectoryPath, "ambient-cache");
            var presets = new ComboBox { ItemsSource = AmbientPresets.Recordings, DisplayMemberPath = "Name", SelectedIndex = channel switch { 1 => 5, 2 => 2, _ => 0 }, MinWidth = 170, Margin = new Thickness(0, 4, 6, 4) };
            System.Windows.Automation.AutomationProperties.SetName(presets, $"Track {channel + 1} ambient preset");
            controls.Children.Add(presets);
            var credit = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
            row.Children.Add(credit);
            var play = new Button { Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 6, 4) };
            void RefreshRecording()
            {
                if (presets.SelectedItem is not AmbientRecording recording) return;
                credit.Text = recording.Author + (string.IsNullOrEmpty(recording.Editor) ? "" : " · Edited by " + recording.Editor) +
                    " · " + recording.License + " · Commercial use permitted";
                credit.ToolTip = recording.FullCredit;
                play.Content = AmbientRecordingCache.IsCached(directory, recording) ? "Play recording" : "Download and play";
            }
            presets.SelectionChanged += (_, _) => RefreshRecording();
            RefreshRecording();
            play.Click += async (_, _) =>
            {
                if (presets.SelectedItem is not AmbientRecording recording) return;
                if (!AmbientRecordingCache.IsCached(directory, recording) &&
                    !FocusDialog.Confirm(dialog, "Download this version-pinned recording from Blanket's public GitHub audio collection?\n" + recording.FullCredit,
                        "Download real recording"))
                    return;
                int request = ++generation;
                acquisition?.Cancel();
                using var cancellation = new CancellationTokenSource();
                acquisition = cancellation;
                play.IsEnabled = presets.IsEnabled = false;
                label.Text = "Preparing " + recording.Name + "…";
                try
                {
                    string path = await AmbientRecordingCache.GetOrDownloadAsync(directory, recording, cancellation.Token);
                    if (request == generation && !mixerClosed && captured == focusSessionId)
                        PlayTrack(path, recording.Name);
                }
                catch (OperationCanceledException) { }
                catch (Exception exception)
                {
                    if (request == generation && !mixerClosed) label.Text = "Could not acquire recording: " + exception.Message;
                }
                finally
                {
                    if (ReferenceEquals(acquisition, cancellation)) acquisition = null;
                    if (!mixerClosed) { play.IsEnabled = presets.IsEnabled = true; RefreshRecording(); }
                }
            };
            controls.Children.Add(play);
            WriterAction(controls, "Copy recording credits", () =>
            {
                if (presets.SelectedItem is AmbientRecording recording)
                    try { Clipboard.SetText(recording.FullCredit); }
                    catch (Exception exception) { label.Text = exception.Message; }
            });
            WriterAction(controls, "Load local track…", () =>
            {
                var file = new Microsoft.Win32.OpenFileDialog { Filter = "Audio files (*.wav;*.mp3;*.wma;*.m4a)|*.wav;*.mp3;*.wma;*.m4a" };
                if (file.ShowDialog(dialog) != true || closing || activeTask is null) return;
                generation++;
                acquisition?.Cancel();
                PlayTrack(file.FileName, Path.GetFileName(file.FileName));
            });
            WriterAction(controls, "Stop", () => { generation++; acquisition?.Cancel(); StopAmbient(channel); label.Text = $"Track {channel + 1}: Not loaded"; });
            row.Children.Add(controls);
            var track = WorkspaceDialog.Surface(row, 8);
            track.Margin = new Thickness(0, 0, 0, WorkspaceDialog.Gap);
            panel.Children.Add(track);
        }
        var actions = WriterActions(dialog);
        WriterAction(actions, "Stop all", () => { for (int i = 0; i < ambientPlayers.Length; i++) StopAmbient(i); dialog.DialogResult = true; });
        WorkspacePicker.Action(actions, "Done", "Check", () => dialog.DialogResult = false).IsCancel = true;
        WorkspaceDialog.Show(dialog, this);
    }
}
