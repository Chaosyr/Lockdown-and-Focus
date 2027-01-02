using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Settings;
using Lockdown_and_Focus.Tasks;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Page selection and version baselines belong to the current task only.</summary>
    private Guid notebookPageId;
    private NotebookPage[] lastSavedNotebookPages = Array.Empty<NotebookPage>();
    private NotebookRevision[] notebookRevisions = Array.Empty<NotebookRevision>();
    private NotebookLayoutPreferences notebookLayout = new();
    private bool syncingNotebookScroll;
    private WorkspacePalette? taskPalette;
    private readonly List<(string Name, Uri Address)> closedWebsites = new();
    private readonly List<string> sessionTimeline = new();

    /// <summary>Restores presentation preferences and subscribes only to local scroll events.</summary>
    private void InitializeNotebookWorkspace()
    {
        var pageMenu = new ContextMenu();
        pageMenu.Items.Add(new MenuItem { Header = "Notebook page actions", IsEnabled = false });
        NotebookPageList.ContextMenu = pageMenu;
        pageMenu.Opened += (_, _) =>
        {
            pageMenu.Items.Clear();
            bool available = !closing && activeTask is not null;
            WorkspacePicker.MenuAction(pageMenu, "Find notebook pages…", ShowNotebookPageFinder, available, "Search");
            WorkspacePicker.MenuAction(pageMenu, "New page…", () => EditNotebookPageName(false), available, "Add");
            WorkspacePicker.MenuAction(pageMenu, "New page from template…", ShowNotebookTemplates, available, "Note");
            WorkspacePicker.MenuAction(pageMenu, "Save active page as template…", SaveActiveNotebookTemplate, available, "Save");
            WorkspacePicker.MenuAction(pageMenu, "Link reading progress…", ShowReadingLink, available, "Tasks");
            WorkspacePicker.MenuAction(pageMenu, "Writing target…", ShowNotebookWritingTarget, available, "Focus");
            WorkspacePicker.MenuAction(pageMenu, "Copy active page Markdown", CopyActiveNotebookMarkdown, available, "Copy");
            WorkspacePicker.MenuAction(pageMenu, "Document structure…", () => ShowNotebookStructure(), available, "List");
            WorkspacePicker.MenuAction(pageMenu, "Outline editor…", ShowNotebookOutlineMove, available, "Edit");
            WorkspacePicker.MenuAction(pageMenu, "Insert internal link…", ShowNotebookInsertLink, available, "List");
            WorkspacePicker.MenuAction(pageMenu, "Text snippets…", () => ShowNotebookSnippets(secondNotebookTarget, formattedNotebookTarget), available, "Note");
            WorkspacePicker.MenuAction(pageMenu, "Export formatted document…", ShowDocumentExport, available, "Save");
            WorkspacePicker.MenuAction(pageMenu, "Links and backlinks…", ShowNotebookLinks, available, "List");
            WorkspacePicker.MenuAction(pageMenu, "Table editor…", ShowNotebookTableEditor, available, "Edit");
            WorkspacePicker.MenuAction(pageMenu, "Footnotes and references…", ShowNotebookFootnotes, available, "Note");
            WorkspacePicker.MenuAction(pageMenu, "Review reference links…", ShowNotebookReferenceReview, available, "Check");
            WorkspacePicker.MenuAction(pageMenu, "Writing aids…", ShowNotebookWritingAids, available, "Note");
            WorkspacePicker.MenuAction(pageMenu, "Passage comments…", ShowPassageComments, available, "Note");
            WorkspacePicker.MenuAction(pageMenu, "Source comparison…", ShowSourceComparison, available, "List");
            WorkspacePicker.MenuAction(pageMenu, "Compare documents side by side…", ShowDocumentComparison, available, "List");
            WorkspacePicker.MenuAction(pageMenu, "Merge notebook pages…", ShowNotebookMerge, available, "Add");
            WorkspacePicker.MenuAction(pageMenu, "Extract heading section…", ShowNotebookHeadingExtract, available, "Add");
            WorkspacePicker.MenuAction(pageMenu, "Export heading section…", ShowNotebookSectionExport, available, "Save");
            WorkspacePicker.MenuAction(pageMenu, "Copy heading section…", ShowNotebookSectionCopy, available, "Copy");
            WorkspacePicker.MenuAction(pageMenu, "Append heading section…", ShowNotebookSectionAppend, available, "Add");
            WorkspacePicker.MenuAction(pageMenu, "Insert heading section…", ShowNotebookSectionInsert, available, "Add");
            WorkspacePicker.MenuAction(pageMenu, "Move heading section…", ShowNotebookSectionMove, available, "Forward");
            WorkspacePicker.MenuAction(pageMenu, "Swap heading sections…", ShowNotebookSectionSwap, available, "Refresh");
            WorkspacePicker.MenuAction(pageMenu, "Reorder heading section…", ShowNotebookSectionReorder, available, "Forward");
            WorkspacePicker.MenuAction(pageMenu, "Change heading level…", ShowNotebookSectionLevel, available, "Edit");
            WorkspacePicker.MenuAction(pageMenu, "Rename heading section…", ShowNotebookSectionRename, available, "Edit");
            WorkspacePicker.MenuAction(pageMenu, "Duplicate heading section…", ShowNotebookSectionDuplicate, available, "Copy");
            WorkspacePicker.MenuAction(pageMenu, "Shift heading levels…", ShowNotebookSectionShift, available, "Edit");
            WorkspacePicker.MenuAction(pageMenu, "Delete heading section…", ShowNotebookSectionDelete, available, "Delete");
            WorkspacePicker.MenuAction(pageMenu, "Research capture inbox…", ShowResearchInbox, available, "Note");
            WorkspacePicker.MenuAction(pageMenu, "Concept relationship board…", ShowConceptBoard, available, "List");
            WorkspacePicker.MenuAction(pageMenu, "Search retained notes across tasks…", ShowRetainedNoteSearch, available, "Search");
            WorkspacePicker.MenuAction(pageMenu, "Duplicate active page…", DuplicateNotebookPage, available, "Add");
            WorkspacePicker.MenuAction(pageMenu, "Rename active page…", () => EditNotebookPageName(true), available && ActiveNotebookPageId != Guid.Empty, "Edit");
            pageMenu.Items.Add(new Separator());
            WorkspacePicker.MenuAction(pageMenu, "Revision history…", ShowNotebookRevisions, available, "History");
            WorkspacePicker.MenuAction(pageMenu, "Export this page…", ExportNotebookPage, available, "Save");
        };
        try { notebookLayout = focusStore.LoadNotebookLayout(); }
        catch (Exception exception) { Status.Text = "Could not load notebook layout: " + exception.Message; }
        notebookWidth = notebookLayout.Width;
        NotebookSyncToggle.IsChecked = notebookLayout.SyncScroll;
        ApplyNotebookDock();
        InitializeNotebookEditing();
        notebookAnalysisTimer.Tick += (_, _) =>
        {
            notebookAnalysisTimer.Stop();
            if (closing || activeTask is null || NotebookPanel.Visibility != Visibility.Visible)
                return;
            RefreshNotebookCounts();
            RefreshNotebookPreview();
            RefreshFormattedEditors();
            RefreshNotebookSpelling();
            RefreshNotebookMinimap();
            RefreshPassageCommentMargin();
        };
        NotebookText.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, args) =>
        {
            if (args.VerticalChange != 0)
            {
                SyncNotebookScroll(NotebookText, NotebookRichMode.IsChecked == true ? NotebookRichPrimary : NotebookPreview);
                UpdateNotebookMinimapViewport();
            }
        }));
        NotebookPreview.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, args) =>
        {
            if (args.VerticalChange != 0 && NotebookPreview.IsVisible)
            {
                SyncNotebookScroll(NotebookPreview, NotebookText);
                UpdateNotebookMinimapViewport();
            }
        }));
        NotebookRichPrimary.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, args) =>
        {
            if (args.VerticalChange != 0 && NotebookRichPrimary.IsVisible && NotebookText.IsVisible)
            {
                SyncNotebookScroll(NotebookRichPrimary, NotebookText);
                UpdateNotebookMinimapViewport();
            }
        }));
    }

    /// <summary>Resets task-local notebook navigation, versions, timeline and reopening history.</summary>
    private void ClearNotebookWorkspace()
    {
        writingBack.Clear();
        writingForward.Clear();
        notebookPageId = Guid.Empty;
        notebookAcknowledgment = null;
        notebookEditGeneration = 0;
        previewSource = null;
        previewTypography = null;
        lastSavedNotebookPages = Array.Empty<NotebookPage>();
        notebookRevisions = Array.Empty<NotebookRevision>();
        ClearNotebookWritingTargets();
        taskPalette = null;
        closedWebsites.Clear();
        sessionTimeline.Clear();
        ClearWriterTools();
        ResetNotebookMinimap();
        ResetNotebookStructureState();
        ResetNotebookReferenceState();
        ResetReadingSourcesState();
        StopReminderSpeech();
        synchronizingNotebook = true;
        try { NotebookPageList.ItemsSource = null; }
        finally { synchronizingNotebook = false; }
    }

    /// <summary>Returns the active page, falling back to the original notes.</summary>
    private NotebookPage CurrentNotebookPage()
    {
        var pages = NotebookWorkspace.Pages(companion);
        return pages.FirstOrDefault(page => page.Id == notebookPageId) ?? pages[0];
    }

    /// <summary>Updates the page picker while the caller suppresses editor change events.</summary>
    private void RefreshNotebookPageList()
    {
        var pages = NotebookWorkspace.Pages(companion);
        NotebookPageList.ItemsSource = pages;
        NotebookPageList.SelectedItem = pages.FirstOrDefault(page => page.Id == notebookPageId) ?? pages[0];
    }

    /// <summary>Switches to a page without changing the resource view or copying another page's text.</summary>
    private void NotebookPage_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (synchronizingNotebook || closing || activeTask is null || NotebookPageList.SelectedItem is not NotebookPage page || page.Id == notebookPageId)
            return;
        RememberWritingPlace();
        notebookPageId = page.Id;
        SetNotebookTarget(false, NotebookRichMode.IsChecked == true && NotebookPreviewMode.IsChecked != true);
        CollapseNotebookStructurePanel();
        NotebookSearchPanel.Visibility = NotebookOutlinePanel.Visibility = Visibility.Collapsed;
        NotebookOutlineList.ItemsSource = null;
        SynchronizeNotebook();
        SaveTaskCheckpoint();
    }

    /// <summary>Offers page management and recovery without consuming a permanent toolbar row.</summary>
    private void NotebookPageOptions_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is null || closing || sender is not Button button)
            return;
        var menu = new ContextMenu { PlacementTarget = button };
        Guid captured = focusSessionId;
        ItemsControl group = menu;
        void Group(string title, string glyph) => group = WorkspacePicker.MenuGroup(menu, title, glyph);
        void Add(string title, Action action, bool enabled = true) =>
            WorkspacePicker.MenuAction(group, title, () => { if (!closing && activeTask is not null && captured == focusSessionId) action(); }, enabled);
        Add("Find notebook pages…", ShowNotebookPageFinder);
        Add("Document review…", ShowDocumentReview);
        Add("Document structure…", ShowNotebookStructure);
        Add("Outline editor…", ShowNotebookOutlineMove);
        Group("Links, tables and footnotes", "Note");
        Add("Insert internal link…", ShowNotebookInsertLink);
        Add("Links and backlinks…", ShowNotebookLinks);
        Add("Table editor…", ShowNotebookTableEditor);
        Add("Footnotes and references…", ShowNotebookFootnotes);
        Group("Writing and navigation", "Edit");
        Add("Text snippets…", () => ShowNotebookSnippets(secondNotebookTarget, formattedNotebookTarget));
        Add("Writing mode · centred", () => SetWritingMode(true, true));
        Add("Writing mode · wide", () => SetWritingMode(true));
        Add("Back · " + (writingBack.TryPeek(out var prior) ? prior.Label : "no earlier location"), () => TravelWritingHistory(true), writingBack.Count > 0);
        Add("Forward · " + (writingForward.TryPeek(out var later) ? later.Label : "no later location"), () => TravelWritingHistory(false), writingForward.Count > 0);
        group = menu;
        Add("New page…", () => EditNotebookPageName(false));
        Add("New page from template…", ShowNotebookTemplates);
        Add("Save active page as template…", SaveActiveNotebookTemplate);
        Add("Link reading progress…", ShowReadingLink);
        Add("Writing target…", ShowNotebookWritingTarget);
        Add("Copy active page Markdown", CopyActiveNotebookMarkdown);
        Add("Find and replace…", ShowNotebookReplace);
        Add("Review reference links…", ShowNotebookReferenceReview);
        Add("Writing aids…", ShowNotebookWritingAids);
        menu.Items.Add(new Separator());
        Group("Manage page", "Note");
        Add("Duplicate active page…", DuplicateNotebookPage);
        Add("Merge notebook pages…", ShowNotebookMerge);
        Add("Extract heading section…", ShowNotebookHeadingExtract);
        Add("Export heading section…", ShowNotebookSectionExport);
        Add("Copy heading section…", ShowNotebookSectionCopy);
        Add("Append heading section…", ShowNotebookSectionAppend);
        Add("Insert heading section…", ShowNotebookSectionInsert);
        Add("Move heading section…", ShowNotebookSectionMove);
        Add("Swap heading sections…", ShowNotebookSectionSwap);
        Add("Reorder heading section…", ShowNotebookSectionReorder);
        Add("Change heading level…", ShowNotebookSectionLevel);
        Add("Rename heading section…", ShowNotebookSectionRename);
        Add("Duplicate heading section…", ShowNotebookSectionDuplicate);
        Add("Shift heading levels…", ShowNotebookSectionShift);
        Add("Delete heading section…", ShowNotebookSectionDelete);
        Add("Rename active page…", () => EditNotebookPageName(true), ActiveNotebookPageId != Guid.Empty);
        Add("Delete active page…", DeleteNotebookPage, ActiveNotebookPageId != Guid.Empty);
        Group("Reference", "Edit");
        Add("Bookmarks…", ShowNotebookBookmarks);
        Add("Passage comments…", ShowPassageComments);
        Add("Source comparison…", ShowSourceComparison);
        Add("Research capture inbox…", ShowResearchInbox);
        Add("Concept relationship board…", ShowConceptBoard);
        Add("Search retained notes across tasks…", ShowRetainedNoteSearch);
        Add("Review reference links…", ShowNotebookReferenceReview);
        Add("Writing aids…", ShowNotebookWritingAids);
        Add("Personal dictionary…", ShowPersonalDictionary);
        Group("Pane layout", "Expand");
        Add(notebookLayout.SideBySide ? "Stack editor panes" : "Side-by-side editor panes", ToggleNotebookOrientation);
        Add(notebookLayout.DockLeft ? "Dock notebook right" : "Dock notebook left", ToggleNotebookDock);
        Add(splitNotebook ? "Close second page" : "Split notebook pages", ToggleNotebookSplit, splitNotebook || companion.NotebookPages.Length > 0);
        group.Items.Add(new Separator());
        Add("Reset sidebar dimensions", ResetDimensions);
        Group("Backup, export and history", "Save");
        Add("Export formatted document…", ShowDocumentExport);
        Add("Export this page (.md)…", ExportNotebookPage);
        Add("Backup all notebook pages…", ExportNotebookBackup);
        Add("Research export bundle…", ShowResearchExportBundle);
        Add("Import notebook backup…", ImportNotebookBackup);
        Add("Revision history…", ShowNotebookRevisions);
        Add("Inspect checkpoint…", InspectNotebookCheckpoint);
        void ResetDimensions()
        {
            PersistNotebookLayout(new NotebookLayoutPreferences(SyncScroll: notebookLayout.SyncScroll) { DockLeft = notebookLayout.DockLeft, SideBySide = notebookLayout.SideBySide });
            notebookWidth = notebookLayout.Width;
            ResizeNotebook(notebookWidth);
            NotebookMode_Click(this, new RoutedEventArgs());
        }
        menu.IsOpen = true;
    }

    /// <summary>Copies the exact source of the active page, including the secondary editor when targeted.</summary>
    private void CopyActiveNotebookMarkdown()
    {
        if (closing || activeTask is null) return;
        try
        {
            Clipboard.SetText(ActiveNotebookPage().Text);
            Status.Text = "Active notebook Markdown copied.";
        }
        catch (Exception exception) { Status.Text = "Could not copy notebook Markdown: " + exception.Message; }
    }

    /// <summary>Copies the active page to a new identity without copying its bookmarks or revisions.</summary>
    private void DuplicateNotebookPage()
    {
        if (closing || activeTask is null) return;
        NotebookPage source = ActiveNotebookPage();
        Guid captured = focusSessionId;
        var dialog = new Window { Title = "Duplicate notebook page", Width = 480, MinWidth = 320 };
        var body = new StackPanel();
        var name = new TextBox { Text = source.Title + " (copy)", Margin = new Thickness(0, 4, 0, 4) };
        body.Children.Add(new Label { Content = "Name for the copy", Target = name });
        body.Children.Add(name);
        var actions = WorkspaceDialog.Actions();
        var copy = WorkspacePicker.Action(actions, "Create copy", "Copy", () => dialog.DialogResult = true);
        name.TextChanged += (_, _) => copy.IsEnabled = !string.IsNullOrWhiteSpace(name.Text);
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(dialog.Title, "Copy", "Original content, bookmarks and revisions remain unchanged."), body, actions);
        dialog.Loaded += (_, _) => { name.Focus(); name.SelectAll(); };
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || captured != focusSessionId || string.IsNullOrWhiteSpace(name.Text)) return;
        SetNotebookTarget(false, false);
        notebookPageId = Guid.NewGuid();
        companion = companion with { NotebookPages = companion.NotebookPages.Append(new NotebookPage(notebookPageId, name.Text.Trim(), source.Text)).ToArray() };
        SynchronizeNotebook();
        SaveTaskCheckpoint();
    }

    /// <summary>Creates or renames an additional page through an explicit local dialog.</summary>
    private void EditNotebookPageName(bool rename)
    {
        if (activeTask is null || closing || (rename && ActiveNotebookPageId == Guid.Empty))
            return;
        Guid captured = focusSessionId, pageId = ActiveNotebookPageId;
        var dialog = new Window { Title = rename ? "Rename page" : "New notebook page", Width = 440, SizeToContent = SizeToContent.Height };
        var panel = new StackPanel();
        var input = new TextBox { Text = rename ? ActiveNotebookPage().Title : "", Margin = new Thickness(0, 8, 0, 8) };
        panel.Children.Add(new Label { Content = "Page name", Target = input });
        panel.Children.Add(input);
        var save = new Button { Content = "Save", IsDefault = true, Padding = WorkspaceDialog.ButtonPadding };
        var nameHint = new TextBlock { TextWrapping = TextWrapping.Wrap };
        panel.Children.Add(nameHint);
        void ValidateName()
        {
            string proposed = input.Text.Trim();
            save.IsEnabled = proposed.Length > 0;
            bool duplicate = NotebookWorkspace.Pages(companion).Any(page => (!rename || page.Id != pageId) && string.Equals(page.Title, proposed, StringComparison.OrdinalIgnoreCase));
            nameHint.Text = !save.IsEnabled ? "Enter a page name." : duplicate ? "A page with this name already exists. Pages remain separate, but distinct names are easier to find." : "Page name ready.";
        }
        input.TextChanged += (_, _) => ValidateName();
        ValidateName();
        save.Click += (_, _) => { if (save.IsEnabled) dialog.DialogResult = true; };
        var actions = WorkspaceDialog.Actions();
        WorkspaceIcons.SetGlyph(save, "Save");
        save.Margin = new Thickness(0, 4, 6, 4);
        actions.Children.Add(save);
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.MinWidth = 320;
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(dialog.Title, "Note", "Choose a name for this notebook page."), panel, actions);
        dialog.Loaded += (_, _) => { input.Focus(); input.SelectAll(); };
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || focusSessionId != captured)
            return;
        string title = input.Text.Trim();
        if (rename)
            companion = companion with { NotebookPages = companion.NotebookPages.Select(page => page.Id == pageId ? page with { Title = title } : page).ToArray() };
        else
        {
            SetNotebookTarget(false, false);
            notebookPageId = Guid.NewGuid();
            companion = companion with { NotebookPages = companion.NotebookPages.Append(new NotebookPage(notebookPageId, title, "")).ToArray() };
        }
        SynchronizeNotebook();
        SaveTaskCheckpoint();
    }

    /// <summary>Deletes an extra page only after its current content has been saved for recovery.</summary>
    private void DeleteNotebookPage()
    {
        if (activeTask is null || closing || ActiveNotebookPageId == Guid.Empty ||
            !FocusDialog.Confirm(this, $"Delete page '{ActiveNotebookPage().Title}'? Its previous saved content will be available in revision history.", "Delete page"))
            return;
        Guid deleted = ActiveNotebookPageId;
        SaveTaskCheckpoint();
        if (taskCheckpointPending)
            return;
        companion = companion with { NotebookPages = companion.NotebookPages.Where(page => page.Id != deleted).ToArray() };
        notebookBookmarks = notebookBookmarks.Where(mark => mark.PageId != deleted).ToArray();
        if (notebookPageId == deleted)
            notebookPageId = Guid.Empty;
        SetNotebookTarget(false, false);
        SynchronizeNotebook();
        SaveTaskCheckpoint();
    }

    /// <summary>Exports the exact current page Markdown to an explicitly chosen local file.</summary>
    private void ExportNotebookPage()
    {
        if (activeTask is null || closing)
            return;
        var page = ActiveNotebookPage();
        string name = string.Concat(page.Title.Select(character => Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));
        var file = new Microsoft.Win32.SaveFileDialog { Filter = "Markdown (*.md)|*.md", DefaultExt = ".md", FileName = name + ".md", OverwritePrompt = true };
        if (file.ShowDialog(this) != true)
            return;
        try { File.WriteAllText(file.FileName, page.Text); Status.Text = "Notebook page exported."; }
        catch (Exception exception) { Status.Text = "Could not export page: " + exception.Message; }
    }

    /// <summary>Shows retained previous saved page content and offers explicit restore or clear.</summary>
    private void ShowNotebookRevisions()
    {
        if (activeTask is null || closing)
            return;
        if (taskCheckpointPending)
            SaveTaskCheckpoint();
        Guid captured = focusSessionId;
        var baseline = NotebookWorkspace.Pages(companion);
        var dialog = new Window { Title = "Notebook revision history", Width = 780, Height = 580, MinWidth = 360, MinHeight = 340 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var heading = WorkspaceDialog.Heading("Notebook revision history", "History",
            "All previous saved versions across this task's pages are retained until you clear them. Local recovery copies are separate from session history. Restoring replaces the selected page; clearing removes recovery copies only.");
        root.Children.Add(WorkspaceDialog.Band(heading, Dock.Top));
        var list = new ListBox { ItemsSource = notebookRevisions, MaxHeight = 165 };
        System.Windows.Automation.AutomationProperties.SetName(list, "Saved notebook revisions");
        WorkspaceDialog.WrapList(list, "Label");
        DockPanel.SetDock(list, Dock.Top);
        root.Children.Add(list);
        var preview = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var actions = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        var restore = new Button { Content = "Restore version…", IsEnabled = false, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
        var clear = new Button { Content = "Clear recovery copies…", IsEnabled = notebookRevisions.Length > 0, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
        var done = new Button { Content = "Done", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(restore, "Undo");
        WorkspaceIcons.SetGlyph(clear, "Delete");
        WorkspaceIcons.SetGlyph(done, "Check");
        System.Windows.Automation.AutomationProperties.SetName(preview, "Selected revision Markdown");
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        var copyRevision = WorkspacePicker.Action(actions, "Copy selected Markdown", "Copy", () =>
        {
            if (list.SelectedItem is NotebookRevision item)
                WorkspacePicker.CopyText(item.Page.Text, message => feedback.Text = message);
        });
        copyRevision.IsEnabled = false;
        var compare = WorkspacePicker.Action(actions, "Compare…", "History", () =>
        {
            if (list.SelectedItem is NotebookRevision selected)
                PreviewNotebookChange(dialog, selected, baseline, false);
        });
        compare.IsEnabled = false;
        NotebookRevision? chosen = null;
        bool clearAll = false;
        list.SelectionChanged += (_, _) =>
        {
            var item = list.SelectedItem as NotebookRevision;
            preview.Text = item?.Page.Text ?? "";
            compare.IsEnabled = restore.IsEnabled = copyRevision.IsEnabled = item is not null;
        };
        restore.Click += (_, _) =>
        {
            if (list.SelectedItem is NotebookRevision item && PreviewNotebookChange(dialog, item, baseline, true) &&
                FocusDialog.Confirm(dialog, "Restore the previewed page? The previous saved page stays in recovery history.", "Restore notebook page"))
            {
                chosen = item;
                dialog.DialogResult = true;
            }
        };
        clear.Click += (_, _) =>
        {
            if (FocusDialog.Confirm(dialog, "Permanently clear this task's notebook recovery copies? Current pages are not changed.", "Clear recovery copies"))
            {
                clearAll = true;
                dialog.DialogResult = true;
            }
        };
        actions.Children.Add(restore);
        actions.Children.Add(clear);
        actions.Children.Add(done);
        var footer = new StackPanel();
        footer.Children.Add(feedback);
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(preview);
        WorkspacePicker.RowMenu(list, menu => WorkspacePicker.MenuButton(menu, copyRevision));
        dialog.Loaded += (_, _) => list.Focus();
        dialog.Content = root;
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || captured != focusSessionId)
            return;
        if (!baseline.SequenceEqual(NotebookWorkspace.Pages(companion)))
        {
            Status.Text = "Pages changed. Reopen revision history to review the new text.";
            return;
        }
        SaveTaskCheckpoint();
        if (taskCheckpointPending)
            return;
        if (clearAll)
        {
            SaveTaskCheckpoint(clearRevisions: true);
            return;
        }
        if (chosen is not { } revision)
            return;
        if (revision.Page.Id == Guid.Empty)
            companion = companion with { Notebook = revision.Page.Text };
        else
        {
            var pages = companion.NotebookPages;
            companion = companion with { NotebookPages = pages.Any(page => page.Id == revision.Page.Id)
                ? pages.Select(page => page.Id == revision.Page.Id ? revision.Page : page).ToArray()
                : pages.Append(revision.Page).ToArray() };
        }
        SetNotebookTarget(false, false);
        notebookPageId = revision.Page.Id;
        SynchronizeNotebook();
        SaveTaskCheckpoint();
    }

    /// <summary>Persists layout preferences separately from task content.</summary>
    private void PersistNotebookLayout(NotebookLayoutPreferences value)
    {
        notebookLayout = value;
        try { focusStore.SaveNotebookLayout(value); }
        catch (Exception exception) { Status.Text = "Could not save notebook layout: " + exception.Message; }
    }

    /// <summary>Remembers the preview proportion after WPF has completed layout.</summary>
    private void NotebookPreviewResize_Completed(object sender, DragCompletedEventArgs e)
    {
        if (e.Canceled || closing)
            return;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (closing || (NotebookPreviewMode.IsChecked != true && !splitNotebook))
                return;
            double primary = notebookLayout.SideBySide ? NotebookEditorColumn.ActualWidth : NotebookEditorRow.ActualHeight;
            double secondary = notebookLayout.SideBySide ? NotebookPreviewColumn.ActualWidth : NotebookPreviewRow.ActualHeight;
            if (primary + secondary > 0)
            {
                double ratio = Math.Clamp(secondary / (primary + secondary), 0.15, 0.85);
                PersistNotebookLayout(notebookLayout.SideBySide ? notebookLayout with { HorizontalRatio = ratio } : notebookLayout with { PreviewRatio = ratio });
            }
        }), DispatcherPriority.Loaded);
    }

    /// <summary>Enables optional proportional source and preview scrolling.</summary>
    private void NotebookSync_Click(object sender, RoutedEventArgs e)
    {
        PersistNotebookLayout(notebookLayout with { SyncScroll = NotebookSyncToggle.IsChecked == true });
        SyncNotebookScroll(NotebookText, NotebookRichMode.IsChecked == true ? NotebookRichPrimary : NotebookPreview);
    }

    /// <summary>Finds the internal scroll surface of an editor or preview control.</summary>
    private static ScrollViewer? NotebookScrollSurface(DependencyObject element)
    {
        if (element is ScrollViewer viewer)
            return viewer;
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(element); index++)
            if (NotebookScrollSurface(VisualTreeHelper.GetChild(element, index)) is { } found)
                return found;
        return null;
    }

    /// <summary>Synchronizes relative vertical position without scroll event feedback loops.</summary>
    private void SyncNotebookScroll(DependencyObject source, DependencyObject target)
    {
        if (closing || syncingNotebookScroll || synchronizingNotebook || refreshingFormatted || restoringNotebookViewport ||
            splitNotebook || !notebookLayout.SyncScroll || NotebookPreviewMode.IsChecked != true ||
            NotebookPanel.Visibility != Visibility.Visible || source is not UIElement { IsVisible: true } ||
            target is not UIElement { IsVisible: true })
            return;
        var from = NotebookScrollSurface(source);
        var to = NotebookScrollSurface(target);
        if (from is null || to is null || from.ScrollableHeight <= 0)
            return;
        syncingNotebookScroll = true;
        try { to.ScrollToVerticalOffset(NotebookLayoutPreferences.MapScroll(from.VerticalOffset, from.ScrollableHeight, to.ScrollableHeight)); }
        finally { Dispatcher.BeginInvoke(new Action(() => syncingNotebookScroll = false), DispatcherPriority.ContextIdle); }
    }

    /// <summary>Stores a bounded in-memory list of explicitly closed temporary web addresses.</summary>
    private void RememberClosedWebsite(string address, string name)
    {
        if (!FocusTasks.TryWorkspaceWebUri(address, out Uri? uri) || uri is null)
            return;
        closedWebsites.Insert(0, (string.IsNullOrWhiteSpace(name) ? uri.Host : name, uri));
    }

    /// <summary>Reopens the most recently closed temporary website through the ordinary browser lifecycle.</summary>
    private void ReopenClosedWebsite()
    {
        if (closing || activeTask is null || closedWebsites.Count == 0)
            return;
        try
        {
            OpenWorkspaceLink(closedWebsites[0].Address);
            closedWebsites.RemoveAt(0);
        }
        catch (Exception exception) { Status.Text = "Could not reopen page: " + exception.Message; }
    }

    /// <summary>Records only explicit progress and break events during the current session.</summary>
    private void RecordTimeline(string description)
    {
        if (activeTask is null || closing)
            return;
        sessionTimeline.Add($"{ClockText(session.Elapsed)} · {description}");
    }

    /// <summary>Displays the optional in-memory session timeline without enabling history recording.</summary>
    private void ShowSessionTimeline()
    {
        if (activeTask is null || closing)
            return;
        var dialog = new Window { Title = "Session timeline", Width = 680, Height = 520, MinWidth = 320, MinHeight = 300 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = WorkspaceDialog.Heading("Session timeline", "History",
            "Explicit progress and break events in this session, not observed activity. Cleared when the session ends.");
        var list = new ListBox { SelectionMode = SelectionMode.Extended };
        WorkspaceDialog.WrapList(list);
        var search = WorkspacePicker.Search(header, "Search events", list);
        var newest = new CheckBox { Content = "Newest first", Margin = new Thickness(0, 0, 0, 8) };
        header.Children.Add(newest);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        header.Children.Add(status);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        header.Children.Add(feedback);
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var actions = WorkspaceDialog.Actions();
        void CopyEvents(IEnumerable<string> events)
        {
            string text = string.Join(Environment.NewLine, events);
            if (text.Length == 0) return;
            WorkspacePicker.CopyText(text, message => feedback.Text = message);
        }
        var copySelected = WorkspacePicker.Action(actions, "Copy selected", "Copy", () => CopyEvents(list.Items.Cast<string>().Where(item => list.SelectedItems.Contains(item))));
        var copyShown = WorkspacePicker.Action(actions, "Copy shown", "Copy", () => CopyEvents(list.Items.Cast<string>()));
        var selectShown = WorkspacePicker.Action(actions, "Select shown", "Check", () => list.SelectAll());
        var clearSelection = WorkspacePicker.Action(actions, "Clear selection", "Close", () => list.UnselectAll());
        WorkspacePicker.Action(actions, "Done", "Check", () => dialog.DialogResult = false).IsCancel = true;
        root.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        VirtualizingPanel.SetIsVirtualizing(list, true);
        VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);
        ScrollViewer.SetCanContentScroll(list, true);
        string[] displayed = Array.Empty<string>();
        void Refresh()
        {
            IEnumerable<string> events = sessionTimeline.Where(item => FocusCompanion.ResourceSearchMatches(item, search.Text));
            if (newest.IsChecked == true) events = events.Reverse();
            var visible = events.ToArray();
            if (!displayed.SequenceEqual(visible)) { displayed = visible; list.ItemsSource = visible; }
            status.Text = visible.Length == 0 ? "No matching explicit events." : $"{visible.Length} of {sessionTimeline.Count} events";
            copyShown.IsEnabled = selectShown.IsEnabled = visible.Length > 0;
            copySelected.IsEnabled = clearSelection.IsEnabled = list.SelectedItems.Count > 0;
        }
        list.SelectionChanged += (_, _) => copySelected.IsEnabled = clearSelection.IsEnabled = list.SelectedItems.Count > 0;
        search.TextChanged += (_, _) => Refresh();
        newest.Checked += (_, _) => Refresh();
        newest.Unchecked += (_, _) => Refresh();
        WorkspacePicker.RowMenu(list, menu => { WorkspacePicker.MenuButton(menu, copySelected); WorkspacePicker.MenuButton(menu, copyShown); });
        WorkspacePicker.EnableActionArrows(root);
        dialog.Loaded += (_, _) => search.Focus();
        dialog.Content = root;
        Refresh();
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Chooses a task-only theme or removes the override without changing global preferences.</summary>
    private void ShowTaskPalette()
    {
        if (activeTask is null || closing)
            return;
        Guid captured = focusSessionId;
        var dialog = new Window { Title = "Task theme", Width = 880, Height = 720, MinWidth = 380, MinHeight = 380 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        root.Children.Add(WorkspaceDialog.Band(WorkspaceDialog.Heading("Task theme", "Appearance",
            "Choose colors and typography for this task only, or return to the global workspace theme. Sizes and other appearance settings remain shared."), Dock.Top));
        var picker = new WorkspacePalettePicker();
        WorkspacePalette? draft = taskPalette;
        // Retain the original role values when toggling inheritance, including old color-only files.
        WorkspaceTypography candidateFonts = draft?.Apply(workspacePreferences).Typography ?? workspacePreferences.Typography;
        var roles = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        CheckBox Role(string label, bool enabled)
        {
            var check = new CheckBox { Content = label, IsChecked = enabled, Margin = new Thickness(0, 0, 8, 4) };
            roles.Children.Add(check);
            return check;
        }
        var ui = Role("Interface", draft is null || draft.Typography?.Interface is not null);
        var heading = Role("Headings", draft is null || draft.Typography?.Heading is not null);
        var source = Role("Markdown source", draft is null || draft.Typography?.Source is not null);
        var prose = Role("Rendered prose", draft is null || draft.Typography?.Prose is not null);
        var code = Role("Code", draft is null || draft.Typography?.Code is not null);
        var allRoles = new[] { ui, heading, source, prose, code };
        var rolePanel = new StackPanel();
        rolePanel.Children.Add(new TextBlock { Text = "Task font roles: uncheck a role to inherit the global font. Personal overrides always take precedence.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
        rolePanel.Children.Add(roles);
        var inheritFonts = new Button { Content = "Inherit all global fonts", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
        var applyFonts = new Button { Content = "Use all task theme fonts", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
        WorkspaceIcons.SetGlyph(inheritFonts, "Undo");
        WorkspaceIcons.SetGlyph(applyFonts, "Check");
        var fontActions = new WrapPanel();
        fontActions.Children.Add(inheritFonts);
        fontActions.Children.Add(applyFonts);
        rolePanel.Children.Add(fontActions);
        var galleryBody = new StackPanel();
        var fontExpander = new Expander { Header = "Task font roles", Content = WorkspaceDialog.Surface(rolePanel, 8),
            IsExpanded = false, Margin = new Thickness(0, 0, 0, 8) };
        galleryBody.Children.Add(fontExpander);
        galleryBody.Children.Add(picker);
        var draftSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        galleryBody.Children.Insert(0, draftSummary);
        void RefreshDraft()
        {
            roles.IsEnabled = fontActions.IsEnabled = draft is not null;
            draftSummary.Text = draft is null ? "Using global theme · Select a palette to create a task override." :
                "Task override draft · Save to apply; Cancel keeps the current theme.";
            if (draft is not null)
            {
                var selected = WorkspaceFontOverrides.From(candidateFonts).Select(ui.IsChecked == true, heading.IsChecked == true,
                    source.IsChecked == true, prose.IsChecked == true, code.IsChecked == true);
                draft = draft with { Typography = selected == WorkspaceFontOverrides.Empty ? null : selected };
            }
            picker.Synchronize(draft?.Apply(workspacePreferences) ?? workspacePreferences);
        }
        foreach (var role in allRoles)
        {
            role.Checked += (_, _) => RefreshDraft();
            role.Unchecked += (_, _) => RefreshDraft();
        }
        inheritFonts.Click += (_, _) => { foreach (var role in allRoles) role.IsChecked = false; };
        applyFonts.Click += (_, _) => { foreach (var role in allRoles) role.IsChecked = true; };
        RefreshDraft();
        picker.PaletteChosen += value =>
        {
            candidateFonts = value.Typography;
            draft = WorkspacePalette.From(value);
            RefreshDraft();
        };
        var actions = new WrapPanel();
        var global = new Button { Content = "Use global theme", Margin = new Thickness(0, 0, 8, 4), Padding = WorkspaceDialog.ButtonPadding };
        global.Click += (_, _) =>
        {
            draft = null;
            candidateFonts = workspacePreferences.Typography;
            foreach (var role in allRoles) role.IsChecked = true;
            RefreshDraft();
        };
        WorkspaceIcons.SetGlyph(global, "Undo");
        var save = new Button { Content = "Save", IsDefault = true, Margin = new Thickness(0, 0, 8, 4), Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(save, "Save");
        save.Click += (_, _) => dialog.DialogResult = true;
        actions.Children.Add(global);
        actions.Children.Add(save);
        var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(cancel, "Close");
        actions.Children.Add(cancel);
        root.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
        root.Children.Add(new ScrollViewer { Content = galleryBody, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        dialog.Content = root;
        if (WorkspaceDialog.Show(dialog, this) != true || activeTask is null || closing || captured != focusSessionId)
            return;
        try { focusStore.SaveTaskPalette(activeTask.TaskName, draft); taskPalette = draft; RefreshWorkspacePalette(); }
        catch (Exception exception) { Status.Text = "Could not save task theme: " + exception.Message; }
    }

    /// <summary>Consolidates secondary footer actions on narrow layouts, preserving direct recovery controls.</summary>
    private void ApplyResponsiveFooter()
    {
        if (MoreFocusButton is null)
            return;
        bool active = activeTask is not null;
        bool dashboard = ReferenceEquals(MainContentFrame.Content, sessionLanding) || ReferenceEquals(MainContentFrame.Content, focusDesk);
        // Keep the direct break, notebook, progress and recovery actions. Secondary tools share the menu at every width.
        PreviousToolButton.Visibility = Visibility.Collapsed;
        ParkDistractionButton.Visibility = Visibility.Collapsed;
        QuickDecrementButton.Visibility = Visibility.Collapsed;
        CommandCenterButton.Visibility = Visibility.Collapsed;
        MoreFocusButton.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        RefocusButton.Visibility = Visibility.Collapsed;
        AudioConsoleButton.Visibility = Visibility.Collapsed;
        ComfortButton.Visibility = active ? Visibility.Collapsed : Visibility.Visible;
        QuickSprintButton.Visibility = Visibility.Collapsed;
        PlanButton.Visibility = Visibility.Collapsed;
        if (active && historyError is null) HistoryButton.Visibility = Visibility.Collapsed;
        if (dashboard) ProgressButton.Visibility = Visibility.Collapsed;
        else ProgressButton.Visibility = Visibility.Visible;
    }

    /// <summary>Exposes secondary actions and session utilities without hiding emergency exit or changing restrictions.</summary>
    private void MoreFocus_Click(object sender, RoutedEventArgs e)
    {
        if (activeTask is null || closing)
            return;
        var menu = new ContextMenu { PlacementTarget = MoreFocusButton };
        Guid captured = focusSessionId;
        ItemsControl section = menu;
        void Group(string title, string glyph) => section = WorkspacePicker.MenuGroup(menu, title, glyph);
        void Add(string title, Action action, bool enabled = true) =>
            WorkspacePicker.MenuAction(section, title, () => { if (!closing && activeTask is not null && captured == focusSessionId) action(); }, enabled);
        Add("Find actions… (Ctrl+Shift+F2)", ShowCommandCenter);
        Add("Find notebook pages…", ShowNotebookPageFinder);
        Add("Previous tool", () => PreviousTool_Click(this, new RoutedEventArgs()), PreviousTool() is not null);
        Add("Park distraction…", () => ParkDistraction_Click(this, new RoutedEventArgs()), workspacePreferences.ShowQuickCapture);
        menu.Items.Add(new Separator());
        Group("Task pages", "Tasks");
        Add("Task home · overview", ShowSessionLanding);
        Add("Planning", () => ShowTaskHomePage(1));
        Add("Research & resources", () => ShowTaskHomePage(2));
        Add("Notebook & notes", () => ShowTaskHomePage(3));
        Add("Session & settings", () => ShowTaskHomePage(4));
        Add("All tasks overview…", ShowAllTasksOverview);
        Group("Focus interval", "Clock");
        Add("Refocus…", () => Refocus_Click(this, new RoutedEventArgs()));
        Add(QuickSprintButton.Content?.ToString() ?? "2 min sprint", () => QuickSprint_Click(this, new RoutedEventArgs()), QuickSprintButton.IsEnabled);
        Add("Custom focus interval…", ShowCustomSprint, breaks.Started is null);
        foreach (int minutes in new[] { 5, 15, 25, 45, 60 })
        {
            int duration = minutes;
            Add($"Start {duration}-minute focus interval", () =>
            {
                if (breaks.Started is null && sprint.TryStart(session.Elapsed - breaks.TotalAt(session.Elapsed), duration))
                    RefreshSessionIndicators();
            }, breaks.Started is null && sprint.Deadline is null);
        }
        Group("Planning and progress", "Focus");
        Add("Set next action…", () => EditNextAction_Click(this, new RoutedEventArgs()));
        Add("Edit goal…", () => OpenFocusTools(FocusToolsPage.Progress));
        Add("Deadline & objectives…", () => ShowStudyPlan(this));
        Add("Checklist…", () => OpenFocusTools(FocusToolsPage.Checklist));
        Add("Subtasks & dependencies…", () => ShowProgressDetails(ProgressDetailsSection.Subtasks));
        Add("Correction ledger…", () => ShowProgressDetails(ProgressDetailsSection.Corrections));
        Add("Milestone notes…", () => ShowProgressDetails(ProgressDetailsSection.Milestones));
        Add("Correct progress (−1)", () => AdjustQuickProgress(-1), progress.Target > 0 && progress.Completed > 0);
        var planningMenu = section;
        section = WorkspacePicker.MenuGroup(planningMenu, "Schedule & pace", "Calendar");
        Add("Focus block queue…", ShowFocusBlocks);
        Add("Weekly planning board…", ShowWeeklyPlanningBoard);
        Add("Estimate vs elapsed review…", ShowEstimateReview);
        Add("End-of-day review…", ShowEndOfDayReview);
        Add("Pace calculator…", ShowFocusPace);
        Add("Reset & checkpoint…", ShowFocusCheckpoint);
        section = WorkspacePicker.MenuGroup(planningMenu, "Study & practice", "Note");
        Add("Flashcard decks…", ShowFlashcardDecks);
        Add("Study review mode…", ShowStudyReviewMode);
        Add("Cloze exercises…", ShowClozeExercises);
        Add("Vocabulary notebook…", ShowVocabularyNotebook);
        Add("Practice test builder…", ShowPracticeTests);
        section = WorkspacePicker.MenuGroup(planningMenu, "Research & citations", "List");
        Add("Evidence cards…", ShowEvidenceCards);
        Add("Research questions…", ShowResearchQuestions);
        Add("Citation passages…", ShowCitationNavigator);
        Group("Sound & reminders", "Volume");
        Add("Break and check-in settings…", () => OpenFocusTools(FocusToolsPage.BreaksAndHistory));
        Add("Audio console…", () => AudioConsole_Click(this, new RoutedEventArgs()));
        Add("Soundscape mixer…", ShowAmbientMixer);
        Add("Show / hide media controls", ToggleMediaStrip);
        Add("Spoken focus reminders…", ShowReminderSpeech);
        Group("Notes & session", "Note");
        Add("Parking lot…", () => OpenFocusTools(FocusToolsPage.ParkingLot));
        Add("Resume note…", () => OpenFocusTools(FocusToolsPage.ResumeNote));
        Add("Session timeline…", ShowSessionTimeline);
        Add("Local history…", () => History_Click(this, new RoutedEventArgs()));
        Add("Session scratchpad…", ShowScratchpad);
        Group("Tabs and resources", "List");
        Add("Manage tabs…", () => ShowTabManager());
        Add("Reopen closed page", ReopenClosedWebsite, closedWebsites.Count > 0);
        Add("Recently closed websites…", ShowRecentlyClosed, closedWebsites.Count > 0);
        Add("Resource groups…", ShowResourceGroups);
        Group("Workspace appearance", "Appearance");
        Add("Workspace layout…", ShowLayoutProfiles);
        Add("Visual comfort…", () => Comfort_Click(this, new RoutedEventArgs()));
        Add("Task theme…", ShowTaskPalette);
        Add("Typography…", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Typography));
        Add("Notebook settings…", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Notebook));
        Add("Visibility settings…", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Visibility));
        Add("Settings comparison, profiles and layout preview…", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Review));
        Group("Desktop utilities", "Settings");
        Add("Workspace diagnostics…", ShowWorkspaceDiagnostics);
        Add("Reading bookmarks and local desk…", ShowReadingDesk);
        Add("Quick settings…", ShowQuickSettings);
        Add("Calendar…", ShowLocalCalendar);
        Add("Notifications", ToggleNotificationDrawer);
        Add("Emoji and more…", ShowEmojiPicker);
        menu.IsOpen = true;
    }
}
