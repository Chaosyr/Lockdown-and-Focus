using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Storage;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus.Research;

/// <summary>Task-local reading position desk with saved browser positions, explicit local text reading and a read-only notebook side panel.</summary>
internal sealed class ReadingDeskWindow : Window
{
    private sealed record BookmarkRow(ReadingDeskBookmark Bookmark, string Label);

    private readonly string taskName;
    private readonly ReadingDeskBookmark[] original;
    private readonly FocusLocalStore store;
    private readonly Browser? activeBrowser;
    private readonly NotebookPage[] notebookPages;
    private readonly List<ReadingDeskBookmark> draft;
    private LocalReadingDocument? localDocument;
    private string? currentPdfPath;

    /// <summary>Creates the reading desk without reading local files, saving positions or changing the workspace.</summary>
    /// <param name="taskName">Task whose local reading positions are reviewed.</param>
    /// <param name="original">Explicit saved positions loaded when the desk opened.</param>
    /// <param name="notebookPages">Read-only notebook page snapshot for the side panel.</param>
    /// <param name="activePageId">Active notebook page identity.</param>
    /// <param name="activeNotebookText">Current accepted active-page source snapshot.</param>
    /// <param name="activeBrowser">Active browser tab, if one exists, for explicit web capture and resume.</param>
    /// <param name="store">Task-local store for explicit bookmark saving.</param>
    internal ReadingDeskWindow(string taskName, ReadingDeskBookmark[] original, NotebookPage[] notebookPages,
        Guid activePageId, string activeNotebookText, Browser? activeBrowser, FocusLocalStore store)
    {
        this.taskName = taskName;
        this.original = original;
        this.store = store;
        this.activeBrowser = activeBrowser;
        this.draft = original.ToList();
        this.notebookPages = notebookPages.Select(page => page.Id == activePageId ? page with { Text = activeNotebookText } : page).ToArray();
        Title = "Reading bookmarks and local desk";
        Width = 1080;
        Height = 720;
        MinWidth = 520;
        MinHeight = 420;
        MaxHeight = SystemParameters.WorkArea.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        AutomationProperties.SetName(root, "Reading desk window layout");
        AutomationProperties.SetHelpText(root, "Task-local reading bookmarks and read-only local reading desk. Nothing is saved, fetched, scanned or launched automatically; explicit actions and Save bookmarks control changes.");
        var heading = WorkspaceDialog.Heading("Reading bookmarks and local desk", "Note",
            "Save explicit reading positions with notes, open an explicitly chosen local text document beside a read-only notebook snapshot, or store a manual PDF page locator. Nothing here saves positions automatically, fetches pages, edits notebook text, scans folders or launches a resource except a PDF you explicitly open or resume.");
        AutomationProperties.SetName(heading, "Reading desk heading and scope");
        AutomationProperties.SetHelpText(heading, "Introduces the task-local reading desk, summary and read-only notebook snapshot. Viewing or closing it never saves positions, edits notebook text or opens files without an explicit action.");
        var headingSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetName(headingSummary, "Reading desk summary");
        AutomationProperties.SetLiveSetting(headingSummary, AutomationLiveSetting.Polite);
        heading.Children.Add(headingSummary);
        root.Children.Add(WorkspaceDialog.Band(heading, Dock.Top));

        var footer = new StackPanel();
        AutomationProperties.SetName(footer, "Reading desk save and close actions");
        AutomationProperties.SetHelpText(footer, "Contains action feedback, Save bookmarks and Cancel. Save bookmarks persists reviewed changes with backup and stale checks; Cancel or Escape discards unsaved draft changes.");
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Reading desk action feedback");
        AutomationProperties.SetHelpText(feedback, "Feedback for local opening, resume, copy, remove and explicit bookmark saving. No unconfirmed action changes saved data.");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        footer.Children.Add(feedback);
        var actions = WorkspaceDialog.Actions();
        var saveBookmarks = WorkspacePicker.ActionButton(actions, "Save bookmarks", "Save");
        AutomationProperties.SetHelpText(saveBookmarks, "Save all explicit reading position changes for this task with a backup and stale-change check. Cancel discards unsaved bookmark changes.");
        var cancel = WorkspacePicker.Action(actions, "Cancel", "Close", () => DialogResult = false);
        cancel.IsCancel = true;
        AutomationProperties.SetHelpText(cancel, "Close the reading desk without saving unsaved bookmark changes. Escape has the same effect. Local files and notebook text are never modified.");
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));

        var tabs = WorkspaceDesign.Navigation();
        AutomationProperties.SetName(tabs, "Reading desk sections");
        AutomationProperties.SetHelpText(tabs, "Saved positions and Local reading desk. Use arrow keys between tabs; switching tabs changes nothing and opens no file.");

        // Saved positions tab.
        var bookmarksPanel = new StackPanel();
        AutomationProperties.SetName(bookmarksPanel, "Saved reading positions section");
        AutomationProperties.SetHelpText(bookmarksPanel, "Search, filter, inspect, resume, copy and remove explicit task-local reading positions. Changes stay in this draft until Save bookmarks is chosen.");
        var bookmarkIntro = new TextBlock
        {
            Text = "Saved positions are explicit task-local notes with a web address or local document reference, a heading/text/line/page locator or bounded scroll fallback, and a required note. Resume validates the current page or file and offers a fallback when the saved target changed.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(bookmarkIntro, "Saved reading position rules and resume boundary");
        AutomationProperties.SetHelpText(bookmarkIntro, "Explains explicit task-local positions, required notes, locator fallback and resume validation. Reading this text changes nothing and opens no file.");
        bookmarksPanel.Children.Add(bookmarkIntro);
        var search = new TextBox { Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(search, "Search saved reading positions");
        AutomationProperties.SetHelpText(search, "Filter saved positions by literal words in the title, reference, locator or note. Filtering changes nothing.");
        bookmarksPanel.Children.Add(new Label { Content = "Search saved positions", Target = search });
        bookmarksPanel.Children.Add(search);
        var kindFilter = new ComboBox
        {
            ItemsSource = new[] { "All", "Web", "Text", "PDF" },
            SelectedIndex = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            MinWidth = 130,
            Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(kindFilter, "Reading position source filter");
        AutomationProperties.SetHelpText(kindFilter, "Filter saved positions by Web, local Text or PDF source. Filtering changes nothing and never opens a file.");
        bookmarksPanel.Children.Add(new Label { Content = "Source filter", Target = kindFilter });
        bookmarksPanel.Children.Add(kindFilter);
        var bookmarkSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(bookmarkSummary, "Saved reading position summary");
        AutomationProperties.SetLiveSetting(bookmarkSummary, AutomationLiveSetting.Polite);
        bookmarksPanel.Children.Add(bookmarkSummary);
        var list = new ListBox { MinHeight = 110, MaxHeight = 180, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(list, "Saved reading positions");
        AutomationProperties.SetHelpText(list, "Select a saved reading position to inspect its details, resume reading, open a saved web address or remove it from the draft.");
        bookmarksPanel.Children.Add(WorkspaceDialog.Surface(list, 0));
        var detail = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 112, MaxHeight = 190,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(detail, "Selected reading position details");
        AutomationProperties.SetHelpText(detail, "Read-only details of the selected saved position, including its reference, locator, fallback percentage, required note and explicit save time.");
        bookmarksPanel.Children.Add(detail);
        var bookmarkActions = new WrapPanel { Margin = new Thickness(0, 2, 0, 4) };
        AutomationProperties.SetName(bookmarkActions, "Saved reading position actions");
        AutomationProperties.SetHelpText(bookmarkActions, "Actions for the selected position: save current page bookmark, resume reading, open saved address, copy details and remove selected. Disabled actions explain their prerequisite; nothing is persisted until Save bookmarks.");
        bookmarksPanel.Children.Add(bookmarkActions);
        var saveCurrent = WorkspacePicker.ActionButton(bookmarkActions, "Save current page bookmark…", "Add");
        var resume = WorkspacePicker.ActionButton(bookmarkActions, "Resume reading", "Forward");
        var openAddress = WorkspacePicker.ActionButton(bookmarkActions, "Open saved address", "Web");
        var copyDetails = WorkspacePicker.ActionButton(bookmarkActions, "Copy details", "Copy");
        var remove = WorkspacePicker.ActionButton(bookmarkActions, "Remove selected", "Delete");
        AutomationProperties.SetHelpText(saveCurrent, "Capture the current page title, URL and bounded scroll fallback, then choose a locator and required note. Nothing is saved until Save bookmarks is chosen.");
        AutomationProperties.SetHelpText(resume, "Resume the selected web page position on the matching page, open the selected local text file and restore its line, or explicitly open the selected PDF in the compatible Windows viewer. Fallbacks are shown when the page or file changed.");
        AutomationProperties.SetHelpText(openAddress, "Open the selected bookmark's saved HTTP(S) address explicitly in the active browser tab after a page mismatch. This does not save or alter any bookmark.");
        AutomationProperties.SetHelpText(copyDetails, "Copy the selected position details to the local clipboard for review or notes.");
        AutomationProperties.SetHelpText(remove, "Remove the selected position from the draft after confirmation. Choose Save bookmarks to keep the removal; Cancel keeps the saved positions unchanged.");
        var bookmarkStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2) };
        AutomationProperties.SetName(bookmarkStatus, "Reading position action feedback");
        AutomationProperties.SetHelpText(bookmarkStatus, "Reports explicit bookmark capture, resume, address opening, copy, removal and validation feedback. Messages never save positions or change pages automatically.");
        AutomationProperties.SetLiveSetting(bookmarkStatus, AutomationLiveSetting.Polite);
        bookmarksPanel.Children.Add(bookmarkStatus);
        tabs.Items.Add(WorkspaceDialog.Page("Saved positions", "Note", bookmarksPanel));

        // Local reading desk tab.
        var localPanel = new DockPanel();
        AutomationProperties.SetName(localPanel, "Local reading desk section");
        AutomationProperties.SetHelpText(localPanel, "Explicit local text reading beside a read-only notebook snapshot. Opening or choosing local files is explicit; no folder scanning, editing or automatic position saving occurs.");
        localPanel.Children.Add(new TextBlock
        {
            Text = "Open an explicitly chosen local text or Markdown file for read-only reading beside a read-only snapshot of the task notebook. Saving a local position stores an explicit line or manual PDF page/section locator and note. PDFs open only in the compatible Windows viewer; this desk does not render PDF pages, read arbitrary folders or detect page numbers.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6)
        }.WithDock(Dock.Top));
        var localToolbar = new WrapPanel { Margin = new Thickness(0, 2, 0, 4) };
        AutomationProperties.SetName(localToolbar, "Local reading document actions");
        AutomationProperties.SetHelpText(localToolbar, "Explicit actions to open local text, open a local PDF in the Windows viewer, or add a text or PDF position to the draft. Opening a file never writes to it and saving a position never launches a PDF.");
        localPanel.Children.Add(localToolbar.WithDock(Dock.Top));
        var openText = WorkspacePicker.ActionButton(localToolbar, "Open local text…", "Search");
        var openPdf = WorkspacePicker.ActionButton(localToolbar, "Open local PDF in viewer…", "External");
        var saveTextPosition = WorkspacePicker.ActionButton(localToolbar, "Save text position…", "Save");
        var savePdfPosition = WorkspacePicker.ActionButton(localToolbar, "Save PDF position…", "Save");
        AutomationProperties.SetHelpText(openText, "Choose an explicit local plain text, Markdown or structured text file. The file is read into this desk read-only; nothing is edited, copied to the notebook or written to disk.");
        AutomationProperties.SetHelpText(openPdf, "Choose an explicit local PDF and open it in the compatible Windows viewer. This desk stores only a manual page or section locator and note, not page content.");
        AutomationProperties.SetHelpText(saveTextPosition, "Add the current local text line as an explicit saved position in the draft with a required note. Nothing is persisted until Save bookmarks is chosen.");
        AutomationProperties.SetHelpText(savePdfPosition, "Add a manual page or section locator and required note for the chosen PDF to the draft. Nothing is persisted until Save bookmarks is chosen, and the PDF is not launched by saving.");
        var localPathLabel = new TextBlock { Text = "No local document is open. Choose Open local text or Open local PDF in viewer.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(localPathLabel, "Local reading document summary");
        AutomationProperties.SetHelpText(localPathLabel, "Names the explicitly opened local text file or chosen PDF and its read-only boundary. No local document means no file has been opened or read.");
        AutomationProperties.SetLiveSetting(localPathLabel, AutomationLiveSetting.Polite);
        localPanel.Children.Add(localPathLabel.WithDock(Dock.Top));
        var localStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(localStatus, "Local reading desk feedback");
        AutomationProperties.SetHelpText(localStatus, "Reports explicit local file opening, heading jumps, position capture and PDF viewer feedback. Reading these messages never opens a file or saves a position.");
        AutomationProperties.SetLiveSetting(localStatus, AutomationLiveSetting.Polite);
        localPanel.Children.Add(localStatus.WithDock(Dock.Top));

        var deskGrid = new Grid();
        AutomationProperties.SetName(deskGrid, "Local reading desk split layout");
        AutomationProperties.SetHelpText(deskGrid, "Read-only local document on the left with an adjustable splitter and a read-only side notebook snapshot on the right. Resizing changes only this view.");
        deskGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 220 });
        deskGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5) });
        deskGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(.72, GridUnitType.Star), MinWidth = 160 });
        var localDocumentPanel = new DockPanel();
        AutomationProperties.SetName(localDocumentPanel, "Local document reading panel");
        AutomationProperties.SetHelpText(localDocumentPanel, "Read-only local document headings and exact source. Selecting a heading moves the read-only caret; the original file and saved positions stay unchanged.");
        var outlineLabel = new TextBlock { Text = "Document headings", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 2) };
        AutomationProperties.SetName(outlineLabel, "Local document headings label");
        AutomationProperties.SetHelpText(outlineLabel, "Labels the parsed Markdown heading list for the opened local document.");
        localDocumentPanel.Children.Add(outlineLabel.WithDock(Dock.Top));
        var outlineList = new ListBox { Height = 92, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(outlineList, "Local document headings");
        AutomationProperties.SetHelpText(outlineList, "Select a parsed Markdown heading to jump to its line in the read-only local document. Plain text documents may have no headings. Selecting changes nothing.");
        AutomationProperties.SetLabeledBy(outlineList, outlineLabel);
        localDocumentPanel.Children.Add(outlineList.WithDock(Dock.Top));
        var localText = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalContentAlignment = VerticalAlignment.Top, Padding = new Thickness(6)
        };
        AutomationProperties.SetName(localText, "Local document read-only text");
        AutomationProperties.SetHelpText(localText, "Read-only exact source of the explicitly opened local text document. Select text to copy. The original file is never modified and no position is saved automatically.");
        localDocumentPanel.Children.Add(WorkspaceDialog.Surface(localText, 0));
        Grid.SetColumn(localDocumentPanel, 0);
        deskGrid.Children.Add(localDocumentPanel);
        var splitter = new GridSplitter { Width = 5, HorizontalAlignment = HorizontalAlignment.Stretch, ResizeDirection = GridResizeDirection.Columns, ResizeBehavior = GridResizeBehavior.PreviousAndNext };
        AutomationProperties.SetName(splitter, "Resize local document and notebook panels");
        AutomationProperties.SetHelpText(splitter, "Drag or use arrow keys to resize the read-only local document panel and the read-only side notebook panel. This changes only the current window layout.");
        Grid.SetColumn(splitter, 1);
        deskGrid.Children.Add(splitter);
        var notebookPanel = new DockPanel { Margin = new Thickness(6, 0, 0, 0) };
        AutomationProperties.SetName(notebookPanel, "Read-only side notebook panel");
        AutomationProperties.SetHelpText(notebookPanel, "Choose and copy a read-only snapshot of a notebook page. This panel never edits the notebook or activates pages.");
        var notebookTitle = new TextBlock { Text = "Side notebook · read-only snapshot", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 2) };
        AutomationProperties.SetName(notebookTitle, "Side notebook panel label");
        AutomationProperties.SetHelpText(notebookTitle, "Labels the read-only side notebook snapshot and page picker.");
        notebookPanel.Children.Add(notebookTitle.WithDock(Dock.Top));
        var notebookChoice = new ComboBox { Margin = new Thickness(0, 0, 0, 4), MinWidth = 120 };
        AutomationProperties.SetName(notebookChoice, "Notebook page for the side reading panel");
        AutomationProperties.SetHelpText(notebookChoice, "Choose a notebook page to inspect read-only beside the local document. The notebook snapshot was captured when this desk opened and is never edited here.");
        AutomationProperties.SetLabeledBy(notebookChoice, notebookTitle);
        notebookPanel.Children.Add(notebookChoice.WithDock(Dock.Top));
        var notebookCopy = WorkspacePicker.ActionButton(notebookPanel, "Copy notebook page", "Copy");
        AutomationProperties.SetHelpText(notebookCopy, "Copy the selected read-only notebook page snapshot to the local clipboard. Unsaved notebook edits in the main editor are not included.");
        notebookPanel.Children.Add(notebookCopy.WithDock(Dock.Bottom));
        var notebookText = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalContentAlignment = VerticalAlignment.Top, Padding = new Thickness(6)
        };
        AutomationProperties.SetName(notebookText, "Read-only notebook side panel");
        AutomationProperties.SetHelpText(notebookText, "Read-only snapshot of the chosen notebook page. Editing here is disabled; the notebook is not changed and no page is opened or activated.");
        notebookPanel.Children.Add(WorkspaceDialog.Surface(notebookText, 0));
        Grid.SetColumn(notebookPanel, 2);
        deskGrid.Children.Add(notebookPanel);
        localPanel.Children.Add(deskGrid);
        tabs.Items.Add(WorkspaceDialog.Page("Local reading desk", "Code", localPanel));

        root.Children.Add(tabs);
        Content = root;

        BookmarkRow[] visibleRows = Array.Empty<BookmarkRow>();
        ReadingOutlineEntry[] localOutline = Array.Empty<ReadingOutlineEntry>();
        ReadingDeskBookmark? SelectedBookmark() => list.SelectedIndex >= 0 && list.SelectedIndex < visibleRows.Length ? visibleRows[list.SelectedIndex].Bookmark : null;

        void UpdateSummary()
        {
            string summary = ReadingDesk.Summary(draft.ToArray());
            headingSummary.Text = summary;
            bookmarkSummary.Text = visibleRows.Length == draft.Count
                ? summary
                : $"Showing {visibleRows.Length} of {draft.Count} saved reading position(s) from the current literal search and source filter.";
        }

        void UpdateBookmarkActions()
        {
            var selected = SelectedBookmark();
            bool hasSelection = selected is not null;
            WorkspacePicker.SetActionState(saveCurrent, activeBrowser is not null,
                "Capture the current page title, URL and bounded fallback scroll percentage, then enter an explicit locator and required note.",
                activeBrowser is null ? "Open a browser tab first; no page position is captured or saved automatically." : "");
            WorkspacePicker.SetActionState(resume, hasSelection,
                "Resume the selected position on the matching page or explicit local file; changed targets show a fallback.",
                "Select a saved reading position first.");
            WorkspacePicker.SetActionState(openAddress, hasSelection && selected!.Kind == ReadingDesk.WebKind && activeBrowser is not null,
                "Open the saved HTTP(S) address explicitly in the active browser tab, then choose Resume reading again after the page loads.",
                !hasSelection ? "Select a saved reading position first." :
                selected!.Kind != ReadingDesk.WebKind ? "Only saved web positions have a browser address to open." :
                "Open a browser tab first; no address is opened automatically.");
            WorkspacePicker.SetActionState(copyDetails, hasSelection, "Copy the selected saved position details to the local clipboard.", "Select a saved reading position first.");
            WorkspacePicker.SetActionState(remove, hasSelection, "Remove the selected position from the draft after confirmation, then choose Save bookmarks.", "Select a saved reading position first.");
            detail.Text = selected is null
                ? draft.Count == 0
                    ? "No saved reading positions for this task. Use Save current page bookmark in a browser tab or open a local document and save a position."
                    : "Select a saved reading position to inspect its reference, locator, fallback, note and saved time."
                : ReadingDesk.FormatDetails(selected);
            WorkspacePicker.SetActionState(saveBookmarks, !ReadingDesk.SameDeck(original, draft.ToArray()),
                "Save all explicit reading position changes for this task with a backup and stale-change check.",
                "No unsaved reading position changes.");
        }

        void RefreshBookmarks(Guid? keepId)
        {
            var rows = ReadingDesk.Filter(draft.ToArray(), search.Text, kindFilter.SelectedItem as string)
                .Select(item => new BookmarkRow(item, item.ListLabel)).ToArray();
            visibleRows = rows;
            list.ItemsSource = rows.Select(row => row.Label).ToArray();
            int selectedIndex = keepId is Guid id ? Array.FindIndex(rows, row => row.Bookmark.Id == id) : -1;
            list.SelectedIndex = selectedIndex >= 0 ? selectedIndex : rows.Length > 0 ? 0 : -1;
            UpdateSummary();
            UpdateBookmarkActions();
        }

        list.SelectionChanged += (_, _) => UpdateBookmarkActions();
        search.TextChanged += (_, _) => RefreshBookmarks(SelectedBookmark()?.Id);
        kindFilter.SelectionChanged += (_, _) => RefreshBookmarks(SelectedBookmark()?.Id);

        saveCurrent.Click += async (_, _) =>
        {
            if (activeBrowser is null)
            {
                bookmarkStatus.Text = "Open a browser tab first. No page position is captured automatically.";
                return;
            }
            var capture = await activeBrowser.CaptureReadingStateAsync();
            if (capture is null)
            {
                bookmarkStatus.Text = "No supported HTTP or HTTPS page is available to save.";
                return;
            }
            if (closingWindow) return;
            ReadingDeskBookmark? created = ShowWebBookmarkForm(this, capture.Value.Address, capture.Value.Title, capture.Value.Percent, out string failure);
            if (created is null)
            {
                if (failure.Length > 0) bookmarkStatus.Text = failure;
                return;
            }
            draft.Add(created);
            bookmarkStatus.Text = "Added the web reading position to the draft. Choose Save bookmarks to keep it.";
            RefreshBookmarks(created.Id);
        };

        async Task ResumeSelectedAsync()
        {
            var selected = SelectedBookmark();
            if (selected is null) return;
            if (selected.Kind == ReadingDesk.WebKind)
            {
                if (activeBrowser is null)
                {
                    bookmarkStatus.Text = "Open a browser tab first to resume a saved web position. The saved bookmark was not changed.";
                    return;
                }
                resume.IsEnabled = false;
                try
                {
                    ReadingResumeResult result = await activeBrowser.ResumeReadingAsync(selected);
                    if (closingWindow) return;
                    bookmarkStatus.Text = result.Message;
                    feedback.Text = result.Message;
                }
                finally { if (!closingWindow) UpdateBookmarkActions(); }
                return;
            }
            if (selected.Kind == ReadingDesk.PdfKind)
            {
                if (!File.Exists(selected.Reference))
                {
                    string message = "The saved PDF could not be found. It may have moved or been removed; choose another local PDF explicitly. The saved bookmark was not changed.";
                    bookmarkStatus.Text = message;
                    feedback.Text = message;
                    return;
                }
                if (!FocusDialog.Confirm(this, "Open this saved PDF in the compatible Windows viewer?\n\n" + selected.Reference +
                    "\n\nManual locator: " + selected.Locator + "\nNote: " + selected.Note, "Resume PDF reading position"))
                    return;
                if (OpenWithDefaultViewer(selected.Reference, out string openError))
                {
                    string message = "Opened the saved PDF in the compatible Windows viewer at the manually saved locator: " + selected.Locator + ". The desk does not detect or claim the viewer's actual page.";
                    bookmarkStatus.Text = message;
                    feedback.Text = message;
                }
                else
                {
                    bookmarkStatus.Text = "Could not open the saved PDF: " + openError;
                    feedback.Text = bookmarkStatus.Text;
                }
                return;
            }
            string path = selected.Reference;
            if (!int.TryParse(selected.Locator, NumberStyles.None, CultureInfo.InvariantCulture, out int savedLine))
                savedLine = 1;
            LocalReadingDocument? document = ReadingDesk.OpenText(path, out string loadError);
            if (document is null)
            {
                string message = "The saved local text position could not be opened: " + loadError + " The saved bookmark was not changed.";
                bookmarkStatus.Text = message;
                feedback.Text = message;
                return;
            }
            SetLocalDocument(document, path, null);
            tabs.SelectedIndex = 1;
            ReadingDesk.ResolveLine(savedLine, selected.PositionPercent, document.LineCount, out int line, out bool fallback);
            JumpToLocalLine(document, line);
            string resumeMessage = fallback
                ? $"Saved line {savedLine} is outside the changed document ({document.LineCount} line(s)). Used fallback line {line} ({ReadingDesk.PercentForLine(line, document.LineCount):0.#}%). Note: {selected.Note}"
                : $"Resumed local text at line {line} of {document.LineCount}. Note: {selected.Note}";
            localStatus.Text = resumeMessage;
            bookmarkStatus.Text = resumeMessage;
            feedback.Text = resumeMessage;
        }

        resume.Click += async (_, _) => await ResumeSelectedAsync();
        openAddress.Click += (_, _) =>
        {
            var selected = SelectedBookmark();
            if (selected is null || activeBrowser is null || selected.Kind != ReadingDesk.WebKind) return;
            activeBrowser.OpenReadingAddress(selected.Reference);
            bookmarkStatus.Text = "Requested the saved address in the active browser tab. Choose Resume reading again after the page loads to restore its saved position; no position was saved.";
        };
        copyDetails.Click += (_, _) =>
        {
            var selected = SelectedBookmark();
            if (selected is null) return;
            WorkspacePicker.CopyText(ReadingDesk.FormatDetails(selected), message =>
            {
                bookmarkStatus.Text = message;
                feedback.Text = message;
            });
        };
        remove.Click += (_, _) =>
        {
            var selected = SelectedBookmark();
            if (selected is null) return;
            if (!FocusDialog.Confirm(this, "Remove this saved reading position from the draft?\n\n" + selected.ListLabel +
                "\n\nChoose Save bookmarks to keep the removal. Cancel keeps the saved positions unchanged.", "Remove reading position"))
                return;
            draft.RemoveAll(item => item.Id == selected.Id);
            bookmarkStatus.Text = "Removed the reading position from the draft. Choose Save bookmarks to keep the change.";
            RefreshBookmarks(null);
        };

        // Local reading desk behavior.
        void UpdateLocalActions()
        {
            WorkspacePicker.SetActionState(saveTextPosition, localDocument is not null,
                "Add the current local text line and a required note to the draft. Choose Save bookmarks to keep it.",
                "Open a local text document first.");
            WorkspacePicker.SetActionState(savePdfPosition, currentPdfPath is not null,
                "Add a manual PDF page or section locator and required note to the draft. Choose Save bookmarks to keep it and no launch occurs.",
                "Choose a local PDF first.");
            WorkspacePicker.SetActionState(notebookCopy, notebookChoice.SelectedIndex >= 0 && notebookChoice.SelectedIndex < notebookPages.Length,
                "Copy the selected read-only notebook page snapshot to the local clipboard.",
                "No notebook page is available in this snapshot.");
        }

        void JumpToLocalLine(LocalReadingDocument document, int line)
        {
            int count = Math.Max(1, localText.LineCount);
            int target = Math.Clamp(line - 1, 0, count - 1);
            localText.UpdateLayout();
            int index = localText.GetCharacterIndexFromLineIndex(target);
            localText.Select(Math.Max(0, index), 0);
            localText.ScrollToLine(target);
            localText.Focus();
        }

        void SetLocalDocument(LocalReadingDocument? document, string? pdfPath, string? openMessage)
        {
            localDocument = document;
            currentPdfPath = pdfPath;
            if (document is not null)
            {
                localText.Text = document.Text;
                localOutline = document.Outline;
                outlineList.ItemsSource = localOutline.Select(entry => entry.ListLabel).ToArray();
                localPathLabel.Text = $"Local text: {document.Title} · {document.Path} · {document.LineCount:N0} line(s) · {localOutline.Length:N0} parsed heading(s). Read-only; the file is not modified.";
                localStatus.Text = openMessage ?? $"Opened the local text document read-only. No position was saved automatically.";
            }
            else if (pdfPath is not null)
            {
                localText.Text = "";
                localOutline = Array.Empty<ReadingOutlineEntry>();
                outlineList.ItemsSource = Array.Empty<string>();
                localPathLabel.Text = $"Local PDF: {Path.GetFileName(pdfPath)} · {pdfPath} · PDFs open in the compatible Windows viewer. This desk stores only a manual page/section locator and note; it does not render the PDF or detect its page.";
                localStatus.Text = openMessage ?? "Chosen an explicit local PDF. Save PDF position stores only your manual locator and note; no page content was read.";
            }
            else
            {
                localText.Text = "";
                localOutline = Array.Empty<ReadingOutlineEntry>();
                outlineList.ItemsSource = Array.Empty<string>();
                localPathLabel.Text = "No local document is open. Choose Open local text or Open local PDF in viewer.";
            }
            UpdateLocalActions();
        }

        outlineList.SelectionChanged += (_, _) =>
        {
            if (localDocument is null || outlineList.SelectedIndex < 0 || outlineList.SelectedIndex >= localOutline.Length) return;
            ReadingOutlineEntry entry = localOutline[outlineList.SelectedIndex];
            JumpToLocalLine(localDocument, entry.Line);
            localStatus.Text = $"Moved to document heading line {entry.Line}: {entry.Title}. The local file and any saved positions are unchanged.";
        };

        openText.Click += (_, _) =>
        {
            var picker = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Open local text document",
                Filter = ReadingDesk.TextPickerPattern + "|All files|*.*",
                CheckFileExists = true,
                Multiselect = false
            };
            if (picker.ShowDialog(this) != true) return;
            LocalReadingDocument? document = ReadingDesk.OpenText(picker.FileName, out string error);
            if (document is null)
            {
                localStatus.Text = error;
                feedback.Text = error;
                return;
            }
            SetLocalDocument(document, null, null);
            localStatus.Text = "Opened the local text document read-only. No position was saved automatically.";
        };

        openPdf.Click += (_, _) =>
        {
            var picker = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Open local PDF in the compatible viewer",
                Filter = "PDF documents (*.pdf)|*.pdf",
                CheckFileExists = true,
                Multiselect = false
            };
            if (picker.ShowDialog(this) != true) return;
            string fullPath = Path.GetFullPath(picker.FileName);
            if (!ReadingDesk.TryLocalKind(fullPath, out string kind, out string kindError) || kind != ReadingDesk.PdfKind)
            {
                localStatus.Text = kindError.Length > 0 ? kindError : "Choose an explicit local PDF document.";
                return;
            }
            SetLocalDocument(null, fullPath, "Chosen an explicit local PDF. No page content was read; the desk stores only a manual locator and note.");
            if (OpenWithDefaultViewer(fullPath, out string openError))
            {
                localStatus.Text = "Opened the chosen PDF in the compatible Windows viewer. The desk does not read page content or detect the viewer's actual page.";
                feedback.Text = localStatus.Text;
            }
            else
            {
                localStatus.Text = "Could not open the chosen PDF: " + openError;
                feedback.Text = localStatus.Text;
            }
        };

        saveTextPosition.Click += (_, _) =>
        {
            if (localDocument is not { } document) return;
            localText.UpdateLayout();
            int line = localText.GetLineIndexFromCharacterIndex(Math.Clamp(localText.CaretIndex, 0, document.Text.Length)) + 1;
            if (line < 1 || line > document.LineCount) line = 1;
            ReadingDeskBookmark? created = ShowLocalTextPositionForm(this, document, line, out string failure);
            if (created is null)
            {
                if (failure.Length > 0) localStatus.Text = failure;
                return;
            }
            draft.Add(created);
            localStatus.Text = "Added the local text position to the draft. Choose Save bookmarks to keep it.";
            bookmarkStatus.Text = localStatus.Text;
            RefreshBookmarks(created.Id);
            UpdateSummary();
            UpdateBookmarkActions();
        };

        savePdfPosition.Click += (_, _) =>
        {
            if (currentPdfPath is not { } path) return;
            ReadingDeskBookmark? created = ShowPdfPositionForm(this, path, out string failure);
            if (created is null)
            {
                if (failure.Length > 0) localStatus.Text = failure;
                return;
            }
            draft.Add(created);
            localStatus.Text = "Added the manual PDF reading position to the draft. Choose Save bookmarks to keep it; the PDF was not launched.";
            bookmarkStatus.Text = localStatus.Text;
            RefreshBookmarks(created.Id);
            UpdateSummary();
            UpdateBookmarkActions();
        };

        notebookChoice.ItemsSource = notebookPages.Select(page => page.Title).ToArray();
        notebookChoice.SelectedIndex = notebookPages.Length > 0 ? 0 : -1;
        notebookChoice.SelectionChanged += (_, _) =>
        {
            int index = notebookChoice.SelectedIndex;
            notebookText.Text = index >= 0 && index < notebookPages.Length ? notebookPages[index].Text : "";
            UpdateLocalActions();
        };
        notebookChoice.SelectedIndex = notebookPages.Length > 0 ? 0 : -1;
        notebookText.Text = notebookPages.Length > 0 ? notebookPages[0].Text : "";
        notebookCopy.Click += (_, _) =>
        {
            if (notebookChoice.SelectedIndex < 0 || notebookChoice.SelectedIndex >= notebookPages.Length) return;
            int index = notebookChoice.SelectedIndex;
            WorkspacePicker.CopyText(notebookPages[index].Text, message =>
            {
                localStatus.Text = message + " The notebook snapshot and page text are unchanged.";
                feedback.Text = message;
            }, "notebook page snapshot");
        };

        saveBookmarks.Click += (_, _) =>
        {
            try
            {
                var updated = draft.ToArray();
                if (!ReadingDesk.ValidDeck(updated))
                {
                    feedback.Text = "One or more reading positions are invalid. Review the locator, reference and required note before saving.";
                    return;
                }
                if (ReadingDesk.SameDeck(original, updated))
                {
                    feedback.Text = "No reading position changes to save.";
                    return;
                }
                store.SaveReadingBookmarks(taskName, original, updated);
                CompletionMessage = "Saved explicit reading positions for this task. Browsing, local opening and notebook text were not changed.";
                DialogResult = true;
            }
            catch (Exception exception)
            {
                feedback.Text = "Could not save reading positions: " + exception.Message;
                bookmarkStatus.Text = feedback.Text;
            }
        };

        cancel.Click += (_, _) => closingWindow = true;
        Closing += (_, _) => closingWindow = true;

        SetLocalDocument(null, null, null);
        RefreshBookmarks(null);
        Loaded += (_, _) => search.Focus();
    }

    private bool closingWindow;

    /// <summary>Visible save result for the owner after the window closes successfully.</summary>
    internal string CompletionMessage { get; private set; } = "";

    private static void ConfigureForm(Window dialog, string title, string description, out StackPanel panel, double width)
    {
        dialog.Title = title;
        dialog.Width = width;
        dialog.MinWidth = 340;
        dialog.MaxHeight = SystemParameters.WorkArea.Height;
        dialog.SizeToContent = SizeToContent.Height;
        dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        panel = new StackPanel();
        AutomationProperties.SetName(panel, title + " form fields");
        AutomationProperties.SetHelpText(panel, "Explicit local reading position fields for " + title + ". Nothing is saved or opened until the dialog save action is confirmed.");
        var formHeading = WorkspaceDialog.Heading(title, "Note", description);
        AutomationProperties.SetName(formHeading, title + " heading and scope");
        AutomationProperties.SetHelpText(formHeading, description + " Cancel leaves the desk draft and saved positions unchanged.");
        var form = WorkspaceDialog.Form(formHeading, panel);
        AutomationProperties.SetName(form, title + " dialog layout");
        AutomationProperties.SetHelpText(form, "Modal form for " + title + ". Validate and save adds only to the reading desk draft; cancel or Escape changes nothing.");
        dialog.Content = form;
    }

    private static WrapPanel AddFormActions(Window dialog)
    {
        var root = (DockPanel)dialog.Content;
        var actions = WorkspaceDialog.Actions();
        AutomationProperties.SetName(actions, dialog.Title + " save and cancel actions");
        AutomationProperties.SetHelpText(actions, "Contains the explicit save action and Cancel. Save validates fields and adds to the draft; Cancel or Escape leaves saved data and files unchanged.");
        root.Children.Insert(root.Children.Count - 1, WorkspaceDialog.Band(actions, Dock.Bottom));
        return actions;
    }

    /// <summary>Prompts for an explicit locator and required note for a captured top-level web page.</summary>
    /// <param name="owner">Dialog owner.</param>
    /// <param name="address">Captured supported page address.</param>
    /// <param name="title">Captured page title.</param>
    /// <param name="scrollPercent">Captured bounded fallback percentage.</param>
    /// <param name="failure">Visible validation failure, or empty when canceled.</param>
    /// <returns>Validated web bookmark ready for an explicit save, or null when canceled or invalid.</returns>
    internal static ReadingDeskBookmark? ShowWebBookmarkForm(Window owner, string address, string title, double scrollPercent, out string failure)
    {
        failure = "";
        var dialog = new Window();
        ConfigureForm(dialog, "Save reading bookmark",
            "Save this page position only when you choose Save bookmark. The URL, title, bounded fallback percentage and your note are stored in the task-local reading desk; the browser never records positions automatically.",
            out var panel, 620);
        panel.Children.Add(new TextBlock { Text = "Page: " + title, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = "Address: " + address, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2) });
        panel.Children.Add(new TextBlock { Text = $"Fallback scroll position: {Math.Clamp(scrollPercent, 0, 100):0.#}% of the top-level page. A heading or text locator can be used first when the page still matches.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        var kind = new ComboBox
        {
            ItemsSource = new[] { "Scroll position only", "Heading locator", "Visible text locator" },
            SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 190
        };
        AutomationProperties.SetName(kind, "Save reading bookmark locator type");
        AutomationProperties.SetHelpText(kind, "Scroll position uses only the bounded fallback percentage. Heading or visible text locator tries to locate exact visible text on the matching page and falls back to the percentage when missing.");
        panel.Children.Add(new Label { Content = "Locator type", Target = kind });
        panel.Children.Add(kind);
        var locator = new TextBox { Margin = new Thickness(0, 4, 0, 4), IsEnabled = false };
        AutomationProperties.SetName(locator, "Save reading bookmark heading or text locator");
        AutomationProperties.SetHelpText(locator, "Enter an exact visible heading or literal visible text snippet to try first when resuming. When the page changes, the saved percentage remains the fallback.");
        panel.Children.Add(new Label { Content = "Heading or visible text locator", Target = locator });
        panel.Children.Add(locator);
        var note = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 84, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        AutomationProperties.SetName(note, "Required reading bookmark note");
        AutomationProperties.SetHelpText(note, "Required note describing what you want to return to. The note is stored only in this task's local reading desk.");
        panel.Children.Add(new Label { Content = "Note (required)", Target = note });
        panel.Children.Add(note);
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetName(issue, "Reading bookmark validation feedback");
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        kind.SelectionChanged += (_, _) =>
        {
            locator.IsEnabled = kind.SelectedIndex != 0;
            AutomationProperties.SetHelpText(locator, kind.SelectedIndex == 0
                ? "Scroll position only uses the bounded fallback percentage; no text locator is used."
                : "Enter an exact visible heading or literal text snippet to try first when the page still matches. The saved percentage remains the fallback.");
            issue.Text = "";
        };
        ReadingDeskBookmark? result = null;
        var actions = AddFormActions(dialog);
        var save = WorkspacePicker.ActionButton(actions, "Save bookmark", "Save");
        AutomationProperties.SetHelpText(save, "Validate and add this explicit reading position to the reading desk draft. Nothing is written until Save bookmarks is chosen in the desk.");
        save.Click += (_, _) =>
        {
            string locatorKind = kind.SelectedIndex == 1 ? ReadingDesk.HeadingLocator : kind.SelectedIndex == 2 ? ReadingDesk.TextLocator : ReadingDesk.ScrollLocator;
            ReadingDeskBookmark? built = ReadingDesk.CreateWeb(Guid.NewGuid(), address, title, locatorKind, locator.Text,
                scrollPercent, note.Text, DateTimeOffset.Now, out string error);
            if (built is null)
            {
                issue.Text = error;
                return;
            }
            result = built;
            dialog.DialogResult = true;
        };
        var cancel = WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false);
        cancel.IsCancel = true;
        dialog.Loaded += (_, _) => note.Focus();
        if (WorkspaceDialog.Show(dialog, owner) != true) return null;
        if (result is null) failure = "The reading position could not be created. Check the locator and required note.";
        return result;
    }

    private static ReadingDeskBookmark? ShowLocalTextPositionForm(Window owner, LocalReadingDocument document, int defaultLine, out string failure)
    {
        failure = "";
        var dialog = new Window();
        ConfigureForm(dialog, "Save local text position",
            "Store an explicit line and required note for this local text document. Position is manual; reading the document never saves or edits anything.",
            out var panel, 600);
        panel.Children.Add(new TextBlock { Text = "Document: " + document.Title, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = "Reference: " + document.Path, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2) });
        panel.Children.Add(new TextBlock { Text = $"Current document: {document.LineCount:N0} line(s). The line number is prefilled from the current read-only caret or scroll position and can be adjusted.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        var percentLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 4) };
        AutomationProperties.SetName(percentLabel, "Local reading position fallback percentage preview");
        AutomationProperties.SetHelpText(percentLabel, "Shows the approximate fallback percentage calculated from the entered line and current line count. It updates live and saves nothing.");
        AutomationProperties.SetLiveSetting(percentLabel, AutomationLiveSetting.Polite);
        var line = new TextBox { Text = defaultLine.ToString(CultureInfo.InvariantCulture), Width = 120, HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetName(line, "Local text line number");
        AutomationProperties.SetHelpText(line, "Enter a whole one-based line number in this local text document. The approximate percentage is calculated from the current line count as a fallback for changed text.");
        panel.Children.Add(new Label { Content = "Line number (one-based)", Target = line });
        panel.Children.Add(line);
        panel.Children.Add(percentLabel);
        var note = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 84, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        AutomationProperties.SetName(note, "Required local reading position note");
        AutomationProperties.SetHelpText(note, "Required note describing what to return to in this local document. Stored only in this task's local reading desk.");
        panel.Children.Add(new Label { Content = "Note (required)", Target = note });
        panel.Children.Add(note);
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetName(issue, "Local reading position validation feedback");
        AutomationProperties.SetHelpText(issue, "Explains missing or invalid local text position fields. Fix the line or required note before saving; nothing is written from this message alone.");
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        void UpdatePercent()
        {
            if (int.TryParse(line.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int entered) && entered >= 1 && entered <= document.LineCount)
                percentLabel.Text = $"Approximate fallback position: {ReadingDesk.PercentForLine(entered, document.LineCount):0.#}%.";
            else
                percentLabel.Text = $"Enter a line from 1 to {document.LineCount:N0}; if that line is later missing, the percentage is used as fallback.";
            issue.Text = "";
        }
        line.TextChanged += (_, _) => UpdatePercent();
        UpdatePercent();
        ReadingDeskBookmark? result = null;
        var actions = AddFormActions(dialog);
        var save = WorkspacePicker.ActionButton(actions, "Save position", "Save");
        AutomationProperties.SetHelpText(save, "Validate and add this explicit local text position to the draft. Save bookmarks in the desk is required to keep it.");
        save.Click += (_, _) =>
        {
            string lineText = line.Text.Trim();
            if (!int.TryParse(lineText, NumberStyles.None, CultureInfo.InvariantCulture, out int entered) || entered < 1 || entered > document.LineCount)
            {
                issue.Text = $"Enter a whole line number from 1 to {document.LineCount:N0}.";
                return;
            }
            ReadingDeskBookmark? built = ReadingDesk.CreateLocal(Guid.NewGuid(), document.Path, document.Title,
                ReadingDesk.LineLocator, lineText, ReadingDesk.PercentForLine(entered, document.LineCount), note.Text, DateTimeOffset.Now, out string error);
            if (built is null)
            {
                issue.Text = error;
                return;
            }
            result = built;
            dialog.DialogResult = true;
        };
        var cancel = WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false);
        cancel.IsCancel = true;
        dialog.Loaded += (_, _) => note.Focus();
        if (WorkspaceDialog.Show(dialog, owner) != true) return null;
        if (result is null) failure = "The local text position could not be created. Check the line number and required note.";
        return result;
    }

    private static ReadingDeskBookmark? ShowPdfPositionForm(Window owner, string path, out string failure)
    {
        failure = "";
        var dialog = new Window();
        ConfigureForm(dialog, "Save PDF reading position",
            "PDFs open in the compatible Windows viewer. This desk stores only the manual page or section locator and note you enter; it never reads page content, guesses pages or launches the PDF when saving.",
            out var panel, 600);
        panel.Children.Add(new TextBlock { Text = "PDF: " + Path.GetFileName(path), TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = "Reference: " + path, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6) });
        var locator = new TextBox { Margin = new Thickness(0, 2, 0, 4) };
        AutomationProperties.SetName(locator, "Manual PDF page or section locator");
        AutomationProperties.SetHelpText(locator, "Enter the page, chapter or printed locator you want to remember, such as p. 12 or Chapter 3. The desk cannot verify or detect the viewer's actual page.");
        panel.Children.Add(new Label { Content = "Manual page or section locator (required)", Target = locator });
        panel.Children.Add(locator);
        var note = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 84, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        AutomationProperties.SetName(note, "Required PDF reading position note");
        AutomationProperties.SetHelpText(note, "Required note describing what to return to in this PDF. Stored only in this task's local reading desk.");
        panel.Children.Add(new Label { Content = "Note (required)", Target = note });
        panel.Children.Add(note);
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetName(issue, "PDF reading position validation feedback");
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        ReadingDeskBookmark? result = null;
        var actions = AddFormActions(dialog);
        var save = WorkspacePicker.ActionButton(actions, "Save position", "Save");
        AutomationProperties.SetHelpText(save, "Validate and add this manual PDF position to the draft. Save bookmarks in the desk is required to keep it.");
        save.Click += (_, _) =>
        {
            ReadingDeskBookmark? built = ReadingDesk.CreateLocal(Guid.NewGuid(), path, Path.GetFileName(path),
                ReadingDesk.PageLocator, locator.Text, 0, note.Text, DateTimeOffset.Now, out string error);
            if (built is null)
            {
                issue.Text = error;
                return;
            }
            result = built;
            dialog.DialogResult = true;
        };
        var cancel = WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false);
        cancel.IsCancel = true;
        dialog.Loaded += (_, _) => locator.Focus();
        if (WorkspaceDialog.Show(dialog, owner) != true) return null;
        if (result is null) failure = "The manual PDF position could not be created. Check the locator and required note.";
        return result;
    }

    private static bool OpenWithDefaultViewer(string path, out string error)
    {
        error = "";
        try
        {
            if (!File.Exists(path))
            {
                error = "The file was not found. It may have moved or been removed.";
                return false;
            }
            using (Process? process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })) { }
            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            return false;
        }
    }
}

internal static class ReadingDeskUiExtensions
{
    internal static T WithDock<T>(this T element, Dock dock) where T : UIElement
    {
        DockPanel.SetDock(element, dock);
        return element;
    }
}
