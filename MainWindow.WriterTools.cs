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
    private readonly string[] ambientIds = new string[3];
    private readonly string[] ambientSelections = { "rain", "stream", "fireplace" };
    private readonly double[] ambientLevels = { .25, .25, .25 };
    private readonly bool[] ambientMuted = new bool[3];
    private readonly bool[] ambientSolo = new bool[3];
    private readonly bool[] ambientPaused = new bool[3];
    private double ambientMaster = .7;
    private bool ambientMasterMuted;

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
        {
            StopAmbient(i);
            ambientMuted[i] = ambientSolo[i] = false;
            ambientLevels[i] = .25;
            ambientSelections[i] = i switch { 1 => "stream", 2 => "fireplace", _ => "rain" };
        }
        ambientMaster = .7;
        ambientMasterMuted = false;
        HideMediaStrip();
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
        if (notebookFoldViewVisible) RefreshNotebookFoldView();
        else ApplyNotebookFoldPresentation();
        if (preview)
            RefreshNotebookPreview();
        RefreshFormattedEditors();
        RefreshNotebookCounts();
        ScheduleNotebookMinimapRefresh();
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
        RememberWritingPlace();
        secondNotebookPageId = page.Id;
        SetNotebookTarget(true, NotebookRichMode.IsChecked == true);
        RefreshSecondaryNotebook();
        RefreshFormattedEditors();
        RefreshNotebookCounts();
        RefreshNotebookSpelling();
        if (notebookFoldViewVisible) RefreshNotebookFoldView();
    }

    /// <summary>Accepts second-page edits into the same checkpoint without overwriting the primary page.</summary>
    private void NotebookSecondText_Changed(object sender, TextChangedEventArgs e)
    {
        if (synchronizingSecondNotebook || !splitNotebook || closing || activeTask is null ||
            secondNotebookPageId == notebookPageId || NotebookPanel.Visibility != Visibility.Visible)
            return;
        CollapseNotebookStructurePanel();
        if (secondNotebookTarget)
        {
            NotebookOutlinePanel.Visibility = Visibility.Collapsed;
            NotebookOutlineList.ItemsSource = null;
        }
        companion = NotebookWorkspace.SetText(companion, secondNotebookPageId, NotebookSecondText.Text);
        MarkNotebookEdited();
        QueueNotebookAnalysis();
        UpdateNotebookStatus();
        if (notebookFoldViewVisible) RefreshNotebookFoldView();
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
        WorkspaceIcons.SetGlyph(button, glyph ?? WorkspaceIcons.ForLabel(label));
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
        RefreshNotebookMinimap(true);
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

    /// <summary>Creates an isolated Markdown draft using current notebook typography and local vocabulary.</summary>
    private WorkspaceMarkdownEditor CreateDraftEditor(string text, string name) => new(text, name, workspacePreferences, EffectiveTypography,
        () => (personalWords, ignoredSessionWords), AddPersonalWord, IgnoreSessionWord, InsertDraftCharacter);

    /// <summary>Inserts a selected character into an isolated draft without using the clipboard.</summary>
    private void InsertDraftCharacter(TextBox source)
    {
        if (closing || source.IsReadOnly || Window.GetWindow(source) is not { } owner) return;
        Guid session = focusSessionId;
        string expected = source.Text;
        int start = source.SelectionStart, length = source.SelectionLength;
        ShowEmojiPicker(owner, value =>
        {
            if (closing || session != focusSessionId || !source.IsLoaded || !source.IsVisible || source.Text != expected) return false;
            source.Select(start, length);
            source.SelectedText = value;
            source.Select(start + value.Length, 0);
            source.Focus();
            return true;
        });
    }

    /// <summary>Provides explicitly temporary notes without saving them to task or history files.</summary>
    private void ShowScratchpad()
    {
        if (closing || activeTask is null)
            return;
        Guid captured = focusSessionId;
        var dialog = new Window { Title = "Session scratchpad", Width = 760, Height = 520, MinWidth = 320, MinHeight = 280 };
        var editor = CreateDraftEditor(scratchpad, "Session scratchpad Markdown");
        var input = editor.Source;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        root.Children.Add(WorkspaceDialog.Band(WorkspaceDialog.Heading(dialog.Title, "Note", "Temporary until the session ends. Copy or append to your notebook explicitly."), Dock.Top));
        bool append = false;
        var actions = WorkspaceDialog.Actions();
        root.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(editor, 6));
        dialog.Content = root;
        dialog.Loaded += (_, _) => input.Focus();
        WriterAction(actions, "Append to notebook", () => { append = true; dialog.DialogResult = true; });
        WriterAction(actions, "Keep for session", () => dialog.DialogResult = true);
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || captured != focusSessionId)
            return;
        scratchpad = input.Text;
        if (append && scratchpad.Length > 0)
        {
            string old = ActiveNotebookPage().Text;
            companion = NotebookWorkspace.SetText(companion, ActiveNotebookPageId, NotebookMarkup.AppendDraft(old, scratchpad));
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
            {
                retainedTabs[button] = item with { Group = name };
                RefreshToolGroup(button);
            }
        SaveRetainedTabs();
        refreshLandingResources?.Invoke();
    }

    /// <summary>Lists retained resource groups and routes chosen entries through existing navigation.</summary>
    private void ShowResourceGroups()
    {
        if (closing || activeTask is null)
            return;
        var dialog = WriterDialog("Resource groups", "Assign groups in Tabs. Choose an existing resource here without reordering tabs.", out var panel, 620);
        WriterAction(panel, "Research table and bibliography…", () => ShowResearch(dialog));
        Button? chosen = null;
        WriterAction(panel, "Reading queue…", () =>
        {
            if (ShowReadingQueue(dialog) is not { } resource) return;
            chosen = resource;
            dialog.DialogResult = true;
        });
        foreach (var group in WhitelistIcons.Children.OfType<Button>().Where(button => retainedTabs.ContainsKey(button))
            .GroupBy(button => retainedTabs[button].Group, StringComparer.OrdinalIgnoreCase).OrderBy(group => group.Key))
        {
            var entries = new StackPanel();
            foreach (Button button in group)
                WriterAction(entries, retainedTabs[button].VisibleName, () => { chosen = button; dialog.DialogResult = true; });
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
        ambientIds[channel] = "";
        ambientPaused[channel] = false;
        RefreshAudioButton();
    }

    /// <summary>Applies independent master and channel controls without replacing audio.</summary>
    private void RefreshAmbientGain()
    {
        bool solo = ambientSolo.Any(value => value);
        for (int i = 0; i < ambientPlayers.Length; i++)
            if (ambientPlayers[i] is { } player)
                player.Volume = AmbientMix.Gain(ambientMaster, ambientLevels[i], ambientMasterMuted, ambientMuted[i], solo, ambientSolo[i]);
        RefreshAudioButton();
    }

    /// <summary>Reports current ambience without storing listening history.</summary>
    private void RefreshAudioButton()
    {
        if (AudioConsoleButton is null) return;
        int count = ambientPlayers.Where((player, index) => player is not null && !ambientPaused[index]).Count();
        int loaded = ambientPlayers.Count(player => player is not null);
        AudioConsoleButton.Content = ambientMasterMuted && loaded > 0 ? "Audio · muted…" :
            count > 0 ? $"Audio ({count})…" : loaded > 0 ? "Audio · paused…" : "Audio…";
        AudioConsoleButton.ToolTip = $"Soundscape mixer and Windows media controls · {count} playing / {loaded} loaded · Master {Math.Round(ambientMaster * 100)}%" +
            (ambientMasterMuted ? " · Muted" : "");
    }

    private void AudioConsole_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null) return;
        var menu = new ContextMenu { PlacementTarget = AudioConsoleButton };
        void Add(string title, Action action)
        {
            var item = new MenuItem { Header = title };
            item.Click += (_, _) => { if (!closing && activeTask is not null) action(); };
            menu.Items.Add(item);
        }
        Add("Soundscape mixer…", ShowAmbientMixer);
        Add(MediaStrip.Visibility == Visibility.Visible ? "Hide media controls" : "Show media controls", ToggleMediaStrip);
        Add(ambientMasterMuted ? "Unmute ambience" : "Mute ambience", () => { ambientMasterMuted = !ambientMasterMuted; RefreshAmbientGain(); });
        var volumeMenu = new MenuItem { Header = $"Ambience volume ({Math.Round(ambientMaster * 100)}%)" };
        foreach (int percent in new[] { 10, 20, 35, 50, 70, 100 })
        {
            int level = percent;
            var volumeItem = new MenuItem { Header = level + "%", IsCheckable = true,
                IsChecked = Math.Abs(ambientMaster - level / 100.0) < .001 };
            volumeItem.Click += (_, _) =>
            {
                if (closing || activeTask is null) return;
                ambientMaster = level / 100.0;
                RefreshAmbientGain();
            };
            volumeMenu.Items.Add(volumeItem);
        }
        menu.Items.Add(volumeMenu);
        if (ambientPlayers.Any(player => player is not null))
        {
            Add("Pause ambience", () => SetAmbientPaused(true));
            Add("Resume ambience", () => SetAmbientPaused(false));
            Add("Stop ambience", () => { for (int i = 0; i < ambientPlayers.Length; i++) StopAmbient(i); });
        }
        menu.IsOpen = true;
    }

    /// <summary>Pauses or resumes only already loaded ambient players. Never starts a download or external player.</summary>
    private void SetAmbientPaused(bool paused)
    {
        for (int i = 0; i < ambientPlayers.Length; i++)
        {
            if (ambientPlayers[i] is not { } player || ambientPaused[i] == paused) continue;
            try
            {
                if (paused) player.Pause(); else player.Play();
                ambientPaused[i] = paused;
            }
            catch (Exception exception) { Status.Text = "Could not change ambience playback: " + exception.Message; }
        }
        RefreshAudioButton();
    }

    /// <summary>Configures three channels with reusable presets and explicitly acquired recordings.</summary>
    private void ShowAmbientMixer()
    {
        if (closing || activeTask is null) return;
        var dialog = WriterDialog("Soundscape mixer", "Layer recorded ambience or local audio. Load a preset, then play explicitly. Faders, mute and solo affect loaded tracks immediately; Done leaves them playing.", out var panel, 820);
        Guid captured = focusSessionId;
        bool closed = false;
        bool Current() => !closed && !closing && activeTask is not null && captured == focusSessionId;
        dialog.Closed += (_, _) => closed = true;
        string directory = Path.Combine(focusStore.DirectoryPath, "ambient-cache");
        string vinylPath = Path.Combine(directory, "vinyl-bigsoundbank-2547.mp3");
        var choices = new[] { ("", "Silence"), (AmbientMix.VinylId, "Vinyl crackle (import)") }
            .Concat(AmbientPresets.Recordings.Select(recording => (recording.Id, recording.Name))).ToArray();
        var selected = new ComboBox[3];
        var faders = new Slider[3];
        var load = new Func<bool, Task>[3];
        var stops = new Action[3];
        var updates = new Action[3];
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var mixPanel = new StackPanel();
        mixPanel.Children.Add(WorkspaceDialog.Heading("Soundscapes", "Appearance"));
        var mixes = new ComboBox { DisplayMemberPath = "Name" };
        AmbientMix[] custom = Array.Empty<AmbientMix>();
        bool canSave = true;
        try { custom = focusStore.LoadAmbientMixes(); }
        catch (Exception exception) { status.Text = exception.Message; canSave = false; }
        void RefreshMixes() => mixes.ItemsSource = AmbientMix.BuiltIns.Concat(custom).ToArray();
        RefreshMixes();
        mixPanel.Children.Add(new Label { Content = "Factory or saved soundscape", Target = mixes });
        mixPanel.Children.Add(mixes);
        var name = new TextBox { TextWrapping = TextWrapping.Wrap, MaxHeight = 120, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var mixActions = new WrapPanel();
        mixPanel.Children.Add(mixActions);
        var customPanel = new StackPanel();
        customPanel.Children.Add(new Label { Content = "Custom mix name", Target = name });
        customPanel.Children.Add(name);
        var customActions = new WrapPanel();
        customPanel.Children.Add(customActions);
        mixPanel.Children.Add(new Expander { Header = "Save or manage custom mixes", Content = customPanel, IsExpanded = false,
            Margin = new Thickness(0, 4, 0, 4) });
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        panel.Children.Add(WorkspaceDialog.Surface(mixPanel, 8));
        var masterPanel = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        var masterLabel = new TextBlock { FontWeight = FontWeights.SemiBold };
        var master = new Slider { Minimum = 0, Maximum = 100, Value = ambientMaster * 100, TickFrequency = 1, IsSnapToTickEnabled = true };
        System.Windows.Automation.AutomationProperties.SetName(master, "Master ambience volume");
        var masterMute = new CheckBox { Content = "Mute ambience", IsChecked = ambientMasterMuted };
        masterPanel.Children.Add(masterLabel); masterPanel.Children.Add(master); masterPanel.Children.Add(masterMute);
        panel.Children.Add(WorkspaceDialog.Surface(masterPanel, 8));
        var solos = new CheckBox[3];
        var originalLevels = ambientLevels.ToArray();
        double originalMaster = master.Value;
        var monitor = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var shortcuts = new WrapPanel();
        masterPanel.Children.Add(monitor);
        masterPanel.Children.Add(shortcuts);
        void MonitorLevels()
        {
            bool anySolo = ambientSolo.Any(value => value);
            monitor.Text = "Channel gain settings · " + string.Join("   ", Enumerable.Range(0, 3).Select(index =>
            {
                double gain = AmbientMix.Gain(ambientMaster, ambientLevels[index], ambientMasterMuted, ambientMuted[index], anySolo, ambientSolo[index]);
                string reason = ambientMasterMuted ? "master muted" : ambientMuted[index] ? "muted" :
                    anySolo && !ambientSolo[index] ? "outside solo" : gain == 0 ? "zero level" : gain.ToString("P1");
                return $"{index + 1} · {reason}";
            }));
        }
        WorkspacePicker.Action(shortcuts, "Halve master", "Minus", () => master.Value = Math.Floor(master.Value / 2));
        WorkspacePicker.Action(shortcuts, "Clear solos", "Refresh", () =>
        {
            foreach (var field in solos) field.IsChecked = false;
        });
        WorkspacePicker.Action(shortcuts, "Restore opening levels", "Refresh", () =>
        {
            master.Value = originalMaster;
            for (int index = 0; index < faders.Length; index++) faders[index].Value = originalLevels[index] * 100;
        }).ToolTip = "Restore master and channel faders only. Track choices, mute and solo stay as set.";
        WorkspacePicker.Action(shortcuts, "Copy levels", "Copy", () => WorkspacePicker.CopyText(
            masterLabel.Text + Environment.NewLine + string.Join(Environment.NewLine, Enumerable.Range(0, 3).Select(index =>
                $"Channel {index + 1} · {ambientLevels[index]:P0} · Mute {ambientMuted[index]} · Solo {ambientSolo[index]}")),
            message => status.Text = message));
        void MasterChanged()
        {
            masterLabel.Text = "Master ambience · " + (int)master.Value + "%" + (masterMute.IsChecked == true ? " · Muted" : "");
            ambientMaster = master.Value / 100;
            ambientMasterMuted = masterMute.IsChecked == true;
            RefreshAmbientGain(); MonitorLevels();
        }
        master.ValueChanged += (_, _) => MasterChanged();
        masterMute.Checked += (_, _) => MasterChanged(); masterMute.Unchecked += (_, _) => MasterChanged();
        MasterChanged();
        for (int i = 0; i < ambientPlayers.Length; i++)
        {
            int channel = i;
            var row = new StackPanel();
            row.Children.Add(new TextBlock { Text = $"Channel {i + 1}", FontWeight = FontWeights.SemiBold });
            var label = new TextBlock { TextWrapping = TextWrapping.Wrap };
            row.Children.Add(label);
            var presets = new ComboBox { ItemsSource = choices.Select(choice => choice.Item2).ToArray(), Margin = new Thickness(0, 4, 0, 4) };
            string initial = ambientSelections[channel];
            presets.SelectedIndex = Math.Max(0, Array.FindIndex(choices, choice => choice.Item1 == initial));
            selected[channel] = presets;
            System.Windows.Automation.AutomationProperties.SetName(presets, $"Channel {channel + 1} sound");
            row.Children.Add(presets);
            var volumeLabel = new TextBlock();
            var volume = new Slider { Minimum = 0, Maximum = 100, Value = ambientLevels[channel] * 100, TickFrequency = 1, IsSnapToTickEnabled = true };
            faders[channel] = volume;
            System.Windows.Automation.AutomationProperties.SetName(volume, $"Channel {channel + 1} volume");
            row.Children.Add(volumeLabel); row.Children.Add(volume);
            var actions = new WrapPanel();
            var mute = new CheckBox { Content = "Mute", IsChecked = ambientMuted[channel], Margin = new Thickness(0, 4, 10, 4) };
            var solo = new CheckBox { Content = "Solo", IsChecked = ambientSolo[channel], Margin = new Thickness(0, 4, 10, 4) };
            actions.Children.Add(mute); actions.Children.Add(solo);
            solos[channel] = solo;
            System.Windows.Automation.AutomationProperties.SetName(mute, $"Mute channel {channel + 1}");
            System.Windows.Automation.AutomationProperties.SetName(solo, $"Solo channel {channel + 1}");
            void UpdateFader()
            {
                volumeLabel.Text = "Level · " + (int)volume.Value + "%";
                ambientLevels[channel] = volume.Value / 100;
                ambientMuted[channel] = mute.IsChecked == true;
                ambientSolo[channel] = solo.IsChecked == true;
                RefreshAmbientGain(); MonitorLevels();
            }
            volume.ValueChanged += (_, _) => UpdateFader();
            mute.Checked += (_, _) => UpdateFader(); mute.Unchecked += (_, _) => UpdateFader();
            solo.Checked += (_, _) => UpdateFader(); solo.Unchecked += (_, _) => UpdateFader();
            UpdateFader();
            var credit = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
            int generation = 0;
            CancellationTokenSource? pending = null;
            dialog.Closed += (_, _) => pending?.Cancel();
            string Id() => presets.SelectedIndex >= 0 ? choices[presets.SelectedIndex].Item1 : "";
            AmbientRecording? Recording() => AmbientPresets.Recordings.FirstOrDefault(recording => recording.Id == Id());
            var play = new Button { Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 6, 4) };
            var pause = new Button { Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 6, 4) };
            var extras = new WrapPanel();
            var source = WriterAction(extras, "Copy vinyl source link", () =>
            {
                try { Clipboard.SetText(AmbientMix.VinylSource); label.Text = "Source copied. Download the original MP3 without an account, then import it."; }
                catch (Exception exception) { label.Text = exception.Message; }
            });
            var import = WriterAction(extras, "Import vinyl MP3…", () =>
            {
                var file = new Microsoft.Win32.OpenFileDialog { Filter = "MP3 recording (*.mp3)|*.mp3" };
                if (file.ShowDialog(dialog) != true || !Current()) return;
                if (!FocusDialog.Confirm(dialog, "Import the CC0 BigSoundBank Vinyl Disc recording (2547) from the listed account-free source? Use Load local track for other audio.", "Import vinyl")) return;
                string temporary = vinylPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    Directory.CreateDirectory(directory);
                    File.Copy(file.FileName, temporary);
                    File.Move(temporary, vinylPath, true);
                    File.WriteAllText(vinylPath + ".txt", AmbientMix.VinylCredit + Environment.NewLine + AmbientMix.VinylSource + Environment.NewLine + "User-supplied file; identity not independently verified.");
                    foreach (var update in updates) update?.Invoke();
                }
                catch (Exception exception) { label.Text = exception.Message; }
                finally { try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
            });
            void Update()
            {
                label.Text = ambientPlayers[channel] is null ? "Not playing" : (ambientPaused[channel] ? "Paused: " : "Playing: ") + ambientNames[channel];
                if (ambientPlayers[channel] is not null && ambientIds[channel] != Id())
                    label.Text += " · Different sound selected";
                pause.Content = ambientPaused[channel] ? "Resume" : "Pause";
                WorkspaceIcons.SetGlyph(pause, ambientPaused[channel] ? "Play" : "Pause");
                WorkspaceIcons.SetGlyph(play, Id() == "" ? "Close" : "Play");
                pause.IsEnabled = ambientPlayers[channel] is not null;
                var recording = Recording();
                bool vinyl = Id() == AmbientMix.VinylId;
                credit.Text = vinyl ? AmbientMix.VinylCredit + (File.Exists(vinylPath) ? " · Imported" : " · Import the source MP3 once") :
                    recording is null ? "Silent channel" : recording.Author + (string.IsNullOrEmpty(recording.Editor) ? "" : " · Edited by " + recording.Editor) + " · " + recording.License;
                credit.ToolTip = vinyl ? AmbientMix.VinylSource : recording?.FullCredit;
                source.Visibility = import.Visibility = vinyl ? Visibility.Visible : Visibility.Collapsed;
                play.Content = Id() == "" ? "Silence" : vinyl ? "Play vinyl" : recording is not null && AmbientRecordingCache.IsCached(directory, recording) ? "Play cached" : "Download and play";
                play.IsEnabled = pending is null && (!vinyl || File.Exists(vinylPath));
                play.ToolTip = pending is not null ? "Preparing recording. Stop cancels the request." : vinyl && !File.Exists(vinylPath) ? "Import the vinyl recording first." : "Apply this channel selection explicitly.";
                ToolTipService.SetShowOnDisabled(play, true);
                presets.IsEnabled = pending is null;
                RefreshAudioButton();
            }
            updates[channel] = Update;
            void StopChannel()
            {
                generation++;
                pending?.Cancel();
                StopAmbient(channel);
                Update();
            }
            stops[channel] = StopChannel;
            void PlayTrack(string path, string trackName, string id)
            {
                if (!Current()) return;
                try
                {
                    StopAmbient(channel);
                    var player = new MediaPlayer();
                    ambientPlayers[channel] = player;
                    ambientNames[channel] = trackName;
                    ambientIds[channel] = id;
                    player.MediaEnded += (_, _) =>
                    {
                        if (ReferenceEquals(ambientPlayers[channel], player) && !ambientPaused[channel]) { player.Position = TimeSpan.Zero; player.Play(); }
                    };
                    player.MediaFailed += (_, args) =>
                    {
                        if (!ReferenceEquals(ambientPlayers[channel], player)) return;
                        StopAmbient(channel);
                        if (Current()) { Update(); label.Text = "Could not play: " + args.ErrorException.Message; }
                        Status.Text = "Ambient playback failed: " + args.ErrorException.Message;
                    };
                    player.Open(new Uri(Path.GetFullPath(path)));
                    RefreshAmbientGain();
                    player.Play();
                    Update();
                }
                catch (Exception exception) { StopAmbient(channel); Update(); label.Text = exception.Message; }
            }
            async Task PlaySelected(bool consent)
            {
                if (!Current() || pending is not null) return;
                string id = Id();
                if (id == "") { StopChannel(); return; }
                if (id == AmbientMix.VinylId)
                {
                    if (File.Exists(vinylPath)) PlayTrack(vinylPath, "Vinyl crackle", id);
                    else label.Text = "Import the vinyl recording first.";
                    return;
                }
                var recording = Recording();
                if (recording is null) return;
                if (!consent && !AmbientRecordingCache.IsCached(directory, recording) &&
                    !FocusDialog.Confirm(dialog, "Download this recording?\n" + recording.FullCredit, "Download real recording")) return;
                int request = ++generation;
                using var cancellation = new CancellationTokenSource();
                pending = cancellation;
                Update();
                label.Text = "Preparing " + recording.Name + "…";
                string? error = null;
                try
                {
                    string path = await AmbientRecordingCache.GetOrDownloadAsync(directory, recording, cancellation.Token);
                    if (request == generation && Current()) PlayTrack(path, recording.Name, id);
                }
                catch (OperationCanceledException) { }
                catch (Exception exception) { error = exception.Message; }
                finally
                {
                    if (ReferenceEquals(pending, cancellation)) pending = null;
                    if (Current()) { Update(); if (request == generation && error is not null) label.Text = "Could not acquire recording: " + error; }
                }
            }
            load[channel] = PlaySelected;
            presets.SelectionChanged += (_, _) => { ambientSelections[channel] = Id(); Update(); };
            play.Click += async (_, _) => await PlaySelected(false);
            pause.Click += (_, _) =>
            {
                if (ambientPlayers[channel] is not { } player) return;
                try { if (ambientPaused[channel]) player.Play(); else player.Pause(); ambientPaused[channel] = !ambientPaused[channel]; Update(); }
                catch (Exception exception) { label.Text = exception.Message; }
            };
            actions.Children.Add(play); actions.Children.Add(pause);
            WriterAction(actions, "Stop", StopChannel);
            row.Children.Add(actions); row.Children.Add(credit);
            WriterAction(extras, "Copy recording credits", () =>
            {
                try { Clipboard.SetText(Id() == AmbientMix.VinylId ? AmbientMix.VinylCredit + Environment.NewLine + AmbientMix.VinylSource : Recording()?.FullCredit ?? "No selected recording."); }
                catch (Exception exception) { label.Text = exception.Message; }
            });
            WriterAction(extras, "Load local track…", () =>
            {
                var file = new Microsoft.Win32.OpenFileDialog { Filter = "Audio files (*.wav;*.mp3;*.wma;*.m4a)|*.wav;*.mp3;*.wma;*.m4a" };
                if (file.ShowDialog(dialog) != true || !Current()) return;
                generation++;
                pending?.Cancel();
                PlayTrack(file.FileName, Path.GetFileName(file.FileName), "");
            });
            row.Children.Add(extras);
            Update();
            var track = WorkspaceDialog.Surface(row, 8);
            track.Margin = new Thickness(0, 8, 0, 0);
            panel.Children.Add(track);
        }
        WriterAction(mixActions, "Load preset", () =>
        {
            if (mixes.SelectedItem is not AmbientMix mix || !mix.IsValid || selected.Any(field => !field.IsEnabled))
            {
                status.Text = "Choose a soundscape and finish or cancel pending downloads.";
                return;
            }
            master.Value = mix.Master;
            for (int i = 0; i < selected.Length; i++)
            {
                selected[i].SelectedIndex = Array.FindIndex(choices, choice => choice.Item1 == mix.Ids[i]);
                faders[i].Value = mix.Levels[i];
            }
            status.Text = "Preset loaded. Existing tracks stay open; fader changes apply live. Play mix to change recordings.";
        });
        var save = WriterAction(customActions, "Save custom mix", () =>
        {
            if (selected.Any(field => field.SelectedIndex < 0)) return;
            var mix = new AmbientMix(name.Text.Trim(), selected.Select(field => choices[field.SelectedIndex].Item1).ToArray(),
                faders.Select(field => (int)field.Value).ToArray(), (int)master.Value);
            if (!mix.IsValid || AmbientMix.BuiltIns.Any(item => string.Equals(item.Name, mix.Name, StringComparison.OrdinalIgnoreCase)))
            { status.Text = "Choose a unique custom mix name."; return; }
            if (custom.Any(item => string.Equals(item.Name, mix.Name, StringComparison.OrdinalIgnoreCase)) &&
                !FocusDialog.Confirm(dialog, "Replace this saved mix?", "Save soundscape")) return;
            try
            {
                var updated = custom.Where(item => !string.Equals(item.Name, mix.Name, StringComparison.OrdinalIgnoreCase)).Append(mix).ToArray();
                focusStore.SaveAmbientMixes(updated); custom = updated; RefreshMixes(); mixes.SelectedItem = mix;
                status.Text = "Saved curated selections and faders, not private local audio paths.";
            }
            catch (Exception exception) { status.Text = exception.Message; }
        });
        var delete = WriterAction(customActions, "Delete custom mix", () =>
        {
            if (mixes.SelectedItem is not AmbientMix mix || !custom.Contains(mix) ||
                !FocusDialog.Confirm(dialog, "Delete this saved mix?", "Delete soundscape")) return;
            try { var updated = custom.Where(item => item != mix).ToArray(); focusStore.SaveAmbientMixes(updated); custom = updated; RefreshMixes(); }
            catch (Exception exception) { status.Text = exception.Message; }
        });
        save.IsEnabled = canSave;
        delete.IsEnabled = false;
        mixes.SelectionChanged += (_, _) =>
        {
            if (mixes.SelectedItem is AmbientMix mix)
            {
                name.Text = custom.Contains(mix) ? mix.Name : "";
                delete.IsEnabled = canSave && custom.Contains(mix);
            }
            else delete.IsEnabled = false;
        };
        if (mixes.Items.Count > 0) mixes.SelectedIndex = 0;
        var root = (DockPanel)dialog.Content;
        var footerPanel = new StackPanel();
        footerPanel.Children.Add(status);
        var footer = WorkspaceDialog.Actions();
        footerPanel.Children.Add(footer);
        root.Children.Insert(root.Children.Count - 1, WorkspaceDialog.Band(footerPanel, Dock.Bottom));
        var playMix = new Button { Content = "Play mix", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 6, 4) };
        WorkspaceIcons.SetGlyph(playMix, "Play");
        footer.Children.Add(playMix);
        playMix.Click += async (_, _) =>
        {
            if (!Current()) return;
            if (selected.Any(field => !field.IsEnabled || field.SelectedIndex < 0))
            { status.Text = "Finish or stop pending channel preparations before playing the mix."; return; }
            string[] ids = selected.Select(field => choices[field.SelectedIndex].Item1).ToArray();
            if (ids.Contains(AmbientMix.VinylId) && !File.Exists(vinylPath))
            { status.Text = "Import vinyl first, or choose another sound."; return; }
            var missing = AmbientPresets.Recordings.Where(recording => ids.Contains(recording.Id) && !AmbientRecordingCache.IsCached(directory, recording)).ToArray();
            if (missing.Length > 0 && !FocusDialog.Confirm(dialog, "Download these recordings?\n" + string.Join("\n\n", missing.Select(recording => recording.FullCredit)), "Play soundscape")) return;
            playMix.IsEnabled = false;
            try { await Task.WhenAll(load.Select(action => action(true))); }
            finally { if (Current()) playMix.IsEnabled = true; }
        };
        WriterAction(footer, "Pause all", () => { SetAmbientPaused(true); foreach (var update in updates) update(); });
        WriterAction(footer, "Resume all", () => { SetAmbientPaused(false); foreach (var update in updates) update(); });
        WriterAction(footer, "Stop all", () => { foreach (var stop in stops) stop(); status.Text = "Ambience stopped and pending channel preparations canceled."; });
        WorkspacePicker.Action(footer, "Done", "Check", () => dialog.DialogResult = false).IsCancel = true;
        WorkspaceDialog.Show(dialog, this);
        RefreshAudioButton();
    }
}
