using Lockdown_and_Focus.Dashboard;
using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Puzzles;
using Lockdown_and_Focus.Research;
using Lockdown_and_Focus.Settings;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Searchable local action with a live guard and explicit invocation.</summary>
    private readonly List<(string Category, string Name)> recentWorkspaceCommands = new();

    /// <summary>Only stable workspace actions can be pinned. No delegates or tab references survive the dialog.</summary>
    private readonly HashSet<(string Category, string Name)> pinnedCommands = new();

    private sealed record WorkspaceCommand(string Name, string Category, string Detail, Action Invoke, Func<bool> Available, string Aliases)
    {
        /// <summary>Visible category, description and current availability.</summary>
        public string Summary => Category + " · " + Detail + (Available() ? "" : " · Currently unavailable");

        /// <summary>Searches supporting terminology without adding visual noise to the result.</summary>
        public int Rank(string query) => FocusDashboardTools.CommandRank(Name, Category + " " + Detail + " " + Aliases, query);
    }

    /// <summary>Opens the workspace command center from its visible action.</summary>
    private void CommandCenter_Click(object sender, RoutedEventArgs e) => ShowCommandCenter();

    /// <summary>Searches existing commands and exact tab identities without running them until accepted.</summary>
    private void ShowCommandCenter()
    {
        if (closing || activeTask is null)
            return;
        Guid captured = focusSessionId;
        var commands = new List<WorkspaceCommand>();
        bool CanStart() => breaks.Started is null && !sprint.IsRunning(session.Elapsed - breaks.TotalAt(session.Elapsed));
        void Add(string name, string category, string detail, Action invoke, Func<bool>? available = null, string aliases = "") =>
            commands.Add(new WorkspaceCommand(name, category, detail, invoke, available ?? (() => true), aliases));
        Add("Task home", "Navigate", "Immediate objective and progress", ShowSessionLanding, aliases: "dashboard homepage start overview");
        Add("All tasks overview", "Navigate", "Review saved goals, checklists and deadlines", ShowAllTasksOverview);
        Add("Task planning page", "Navigate", "Planning and progress tools", () => ShowTaskHomePage(1));
        Add("Research and resources page", "Navigate", "Browse retained task resources", () => ShowTaskHomePage(2));
        Add("Notebook and notes page", "Navigate", "Notes and resume tools", () => ShowTaskHomePage(3));
        Add("Session and settings page", "Navigate", "Timers, history and settings", () => ShowTaskHomePage(4));
        Add("Focus desk", "Navigate", "Quiet timer and progress", () => FocusDesk_Click(this, new RoutedEventArgs()));
        Add("Resume last tool", "Navigate", "Return to last resource", ResumeDashboardTool, () => DashboardResumeTarget() is not null);
        Add("Previous tool", "Navigate", "Previously viewed alternative", () => PreviousTool_Click(this, new RoutedEventArgs()), () => PreviousTool() is not null);
        Add("Manage tabs", "Navigate", "Search, hide, pin and reorder", () => ShowTabManager(), aliases: "organize toolbar windows");
        Add("Keyboard navigation map", "Navigate", "Show focus regions, saved shortcuts and direct focus moves", ShowKeyboardNavigationMap, aliases: "keyboard focus regions map path shortcuts");
        Add("Focus task toolbar", "Navigate", "Move focus to the task toolbar and tabs", () => FocusNavigationRegion("toolbar"), aliases: "toolbar region focus");
        Add("Focus resource content", "Navigate", "Move focus to the active resource content area", () => FocusNavigationRegion("resource"), aliases: "resource content region focus");
        Add("Focus notebook editor", "Navigate", "Move focus to the visible notebook editor", () => FocusNavigationRegion("notebook"), () => NotebookPanel.Visibility == Visibility.Visible && NotebookAvailable(MainContentFrame.Content), aliases: "notebook region focus");
        Add("Focus footer actions", "Navigate", "Move focus to the footer actions", () => FocusNavigationRegion("footer"), aliases: "footer region focus exit");
        Add("Open URL", "Navigate", "Enter a website address", () => PromptWorkspaceUrl(), aliases: "browser web link navigate address");
        Add("Resource groups", "Navigate", "Browse grouped tools", ShowResourceGroups);
        Add("Reopen closed page", "Navigate", "Restore most recent temporary website", ReopenClosedWebsite, () => closedWebsites.Count > 0);
        Add("Recently closed websites", "Navigate", "Choose a session-local closed website", ShowRecentlyClosed, () => closedWebsites.Count > 0);
        Add("Flashcard decks", "Study", "Create, capture, schedule and import/export cards", ShowFlashcardDecks, aliases: "flashcards cards spaced repetition due queue tags import export");
        Add("Study review mode", "Study", "Temporary read-only cards, notes and questions", ShowStudyReviewMode, aliases: "review study flashcards notes questions pause");
        Add("Cloze exercises", "Study", "Hide spans in an exact passage and check answers", ShowClozeExercises, aliases: "cloze fill blank passage exercise study");
        Add("Vocabulary notebook", "Study", "Store words, confirmed meanings and contextual excerpts", ShowVocabularyNotebook, aliases: "vocabulary words glossary meanings context study dictionary");
        Add("Practice test builder", "Study", "Author questions and keys; run untimed review", ShowPracticeTests, aliases: "practice test quiz questions answer key study review");
        Add("Puzzle collection", "Study", "Browse selectable families by category and difficulty, preview an example and practise independently", () => ShowPuzzleStudio(PuzzleStudioTab.Collection), aliases: "puzzle collection browser family catalogue practice independently variants difficulty example");
        Add("Seeded puzzle challenge", "Study", "Copy or replay a versioned seed code with its family, seed and calibration", () => ShowPuzzleStudio(PuzzleStudioTab.Seed), aliases: "seed challenge replay code generator version reproducible");
        Add("Optional boss encounter", "Study", "Try a short previewed cabinet encounter with difficulty choices and immediate skip", () => ShowPuzzleStudio(PuzzleStudioTab.Boss), aliases: "boss encounter cabinet turn preview difficulty skip optional");
        Add("Accessible game rulebook", "Help", "Search family rules, supported sigils, keyboard controls, examples and text boards", () => ShowPuzzleStudio(PuzzleStudioTab.Rulebook), aliases: "rulebook rules sigils coverage keyboard examples accessible text board");
        Add("Puzzle sandbox and fixtures", "Study", "Step through reviewed local expected and actual outcomes and replay counterexamples", () => ShowPuzzleStudio(PuzzleStudioTab.Sandbox), aliases: "sandbox regression fixtures expected actual counterexample model only");
        Add("Puzzle difficulty calibration", "Study", "Set optional per-family difficulty preferences and preview an example before selection", () => ShowPuzzleStudio(PuzzleStudioTab.Calibration), aliases: "difficulty calibration per family preference gentle standard advanced example");
        Add("Evidence cards", "Research", "Expandable claim cards keeping source claims separate from analysis", ShowEvidenceCards, aliases: "research claim evidence counterevidence uncertainty personal analysis");
        Add("Research questions", "Research", "Track open, partial and resolved questions with resource and notebook links", ShowResearchQuestions, aliases: "question tracker open partial resolved resources notebook passages");
        Add("Citation passages", "Research", "Check citation associations and jump to verified notebook excerpts", ShowCitationNavigator, aliases: "citation source passage notebook excerpt metadata missing association");
        Add("Passage comments", "Notes", "Attach private notes to notebook passages, review margin markers and resolve or reopen", ShowPassageComments, aliases: "comments annotation margin review resolve reopen passage private note");
        Add("Source comparison", "Research", "Compare selected excerpts or local documents as exact textual differences in two panes", ShowSourceComparison, aliases: "compare diff documents two pane side by side textual difference local file excerpt");
        Add("Research export bundle", "Research", "Choose notes, metadata, citations and excerpts for a local ZIP with manifest preview", ShowResearchExportBundle, aliases: "export zip bundle manifest share research citations notes excerpts");
        Add("Research capture inbox", "Research", "Stage links or excerpts explicitly in a task-local queue, review exact previews, then merge or dismiss", ShowResearchInbox, aliases: "inbox capture staging queue links excerpts clipboard review merge dismiss");
        Add("Concept relationship board", "Research", "Create user-authored nodes and labeled edges linked to notebook pages with an accessible text alternative", ShowConceptBoard, aliases: "concept map board nodes edges relationships notebook pages graph");
        Add("Search retained notes across tasks", "Notes", "Explicitly search configured tasks' retained notebook pages with filters and bounded snippets", ShowRetainedNoteSearch, aliases: "cross task search retained notes notebooks snippets history");
        Add("Deadline and objectives", "Plan", "Set a due date or additional counters", () => ShowStudyPlan(this), aliases: "goals progress agenda");
        Add("Set next action", "Plan", "Edit immediate objective", () => EditNextAction_Click(this, new RoutedEventArgs()));
        Add("Focus block queue", "Plan", "Plan, order and mark blocks", ShowFocusBlocks);
        Add("Weekly planning board", "Plan", "Plan dated assignments with priorities and explicit order without launching anything", ShowWeeklyPlanningBoard, aliases: "week calendar assignments priorities board dated plan");
        Add("Estimate versus elapsed review", "Plan", "Compare an entered remaining-time estimate with recorded non-break elapsed time", ShowEstimateReview, aliases: "estimate actual elapsed history comparison review");
        Add("End-of-day review", "Plan", "Build a copyable Markdown review from selected local task checkpoints", ShowEndOfDayReview, aliases: "daily review summary end of day copy markdown tasks");
        Add("Pace calculator", "Plan", "Estimate units per hour", ShowFocusPace);
        Add("Reset and checkpoint", "Plan", "Reorient, park distractions and append note", ShowFocusCheckpoint);
        Add("Intention and stopping point", "Plan", "Define satisfactory stopping point", () => OpenFocusTools(FocusToolsPage.Intention));
        Add("Session plan", "Plan", "Review optional session objectives, resources and estimate", ShowSessionPlanDetails, aliases: "objectives resources estimate session planning");
        Add("Numerical goal", "Progress", "Edit recorded units, target and minimum viable progress", () => OpenFocusTools(FocusToolsPage.Progress), aliases: "minimum viable progress smaller stopping point");
        Add("Adjust workload", "Progress", "Revise the full target downward and keep recorded work unchanged", () => OpenFocusTools(FocusToolsPage.Progress), aliases: "reduce target smaller goal revise workload correction");
        Add("Checklist", "Progress", "Edit and check steps", () => OpenFocusTools(FocusToolsPage.Checklist));
        Add("Subtasks and dependencies", "Progress", "Add optional nested steps with prerequisite labels and a compact flat view", () => ShowProgressDetails(ProgressDetailsSection.Subtasks), aliases: "subtasks nested steps dependencies prerequisites checklist");
        Add("Progress correction ledger", "Progress", "Record deliberate target or count corrections with a reason and safe undo", () => ShowProgressDetails(ProgressDetailsSection.Corrections), aliases: "correction ledger target count reason undo progress");
        Add("Milestone notes", "Progress", "Attach an optional annotation and notebook link to a reached milestone", () => ShowProgressDetails(ProgressDetailsSection.Milestones), aliases: "milestone note acknowledgement annotation notebook link progress");
        Add("Complete next checklist step", "Progress", "Explicitly record one step", () => QuickStep_Click(this, new RoutedEventArgs()), () => companion.NextStepIndex >= 0);
        Add("Undo checklist step", "Progress", "Correct last quick completion", () => UndoStep_Click(this, new RoutedEventArgs()), () => undoStepIndex >= 0);
        Add("Take or resume break", "Timers", "Toggle voluntary break", () => Break_Click(this, new RoutedEventArgs()));
        Add("Custom focus interval", "Timers", "Start a voluntary sprint", ShowCustomSprint, CanStart, "pomodoro countdown timer");
        foreach (int duration in new[] { 5, 10, 15, 25, 45, 60 })
            Add($"Start {duration} minute sprint", "Timers", "Pause during recorded breaks", () =>
            {
                if (CanStart() && sprint.TryStart(session.Elapsed - breaks.TotalAt(session.Elapsed), duration))
                {
                    RecordTimeline($"Optional {duration} minute sprint started");
                    RefreshSessionIndicators();
                }
            }, CanStart);
        Add("Cancel or dismiss sprint", "Timers", "Clear optional interval", () => { sprint.Clear(); RefreshSessionIndicators(); }, () => sprint.Deadline is not null);
        Add("Break and check-in settings", "Timers", "Edit reminders", () => OpenFocusTools(FocusToolsPage.BreaksAndHistory));
        if (NotebookAvailable(MainContentFrame.Content))
            Add("Notebook sidebar", "Notes", "Show or hide work notes", () => ParkThought_Click(this, new RoutedEventArgs()));
        Add("Find notebook pages", "Notes", "Search page titles or literal Markdown content", ShowNotebookPageFinder, aliases: "find text document notes search");
        Add("New page from template", "Notes", "Choose an exact Markdown template or reading journal", ShowNotebookTemplates, aliases: "essay study chapter research journal meeting");
        Add("Insert text snippet", "Notes", "Search, manage and insert reusable plain-text snippets at the verified selection", () => ShowNotebookSnippets(secondNotebookTarget, formattedNotebookTarget), () => NotebookPanel.Visibility == Visibility.Visible && NotebookAvailable(MainContentFrame.Content), "snippet snippets citation shell code fence note structure placeholder insert plain text");
        Add("Export formatted document", "Notes", "Export selected pages as Markdown, HTML, PDF or DOCX with profiles and preview", ShowDocumentExport, aliases: "export document markdown html pdf docx print profile margins typography preview");
        Add("Compare documents side by side", "Notes", "Read-only line or word comparison of two notebook pages or chosen local text files", ShowDocumentComparison, aliases: "compare diff side by side documents notebook files word line");
        Add("Merge notebook pages", "Notes", "Create a new page from two or more existing pages without changing originals", ShowNotebookMerge, aliases: "merge combine concatenate join pages notebook");
        Add("Extract notebook heading section", "Notes", "Create a new page from one exact heading section of the active page", ShowNotebookHeadingExtract, aliases: "extract split section heading markdown page notebook");
        Add("Export notebook heading section", "Notes", "Write one exact heading section of the active page to a chosen Markdown file", ShowNotebookSectionExport, aliases: "export save section heading markdown file notebook");
        Add("Copy notebook heading section", "Notes", "Copy one exact heading section of the active page as Markdown", ShowNotebookSectionCopy, aliases: "copy clipboard section heading markdown notebook");
        Add("Append notebook heading section", "Notes", "Append one exact heading section of the active page to a chosen notebook page", ShowNotebookSectionAppend, aliases: "append insert add section heading markdown page notebook");
        Add("Insert notebook heading section", "Notes", "Insert one exact heading section of the active page before or after a chosen heading of a notebook page", ShowNotebookSectionInsert, aliases: "insert place section heading markdown page notebook before after boundary");
        Add("Move notebook heading section", "Notes", "Move one exact heading section of the active page to the end of a different notebook page", ShowNotebookSectionMove, aliases: "move transfer relocate section heading markdown page notebook");
        Add("Swap notebook heading sections", "Notes", "Swap one exact heading section of the active page with one exact heading section of a different notebook page", ShowNotebookSectionSwap, aliases: "swap exchange replace section heading markdown page notebook");
        Add("Reorder notebook heading section", "Notes", "Move one exact heading section before or after another heading on the active notebook page", ShowNotebookSectionReorder, aliases: "reorder arrange move heading section within active page notebook");
        Add("Change notebook heading level", "Notes", "Change the Markdown heading level of one exact heading section of the active page", ShowNotebookSectionLevel, aliases: "heading level promote demote h1 h2 h3 section markdown notebook");
        Add("Rename notebook heading section", "Notes", "Rename one exact heading section of the active page while keeping its level, body and other text", ShowNotebookSectionRename, aliases: "rename retitle heading section title markdown notebook");
        Add("Duplicate notebook heading section", "Notes", "Copy one exact heading section of the active page directly after itself without changing other text", ShowNotebookSectionDuplicate, aliases: "duplicate copy clone repeat heading section markdown notebook");
        Add("Shift notebook heading levels", "Notes", "Promote or demote one heading section and all its nested headings together", ShowNotebookSectionShift, aliases: "shift promote demote heading levels subtree nested section markdown notebook");
        Add("Delete notebook heading section", "Notes", "Remove one exact heading section and all nested headings from the active page", ShowNotebookSectionDelete, aliases: "delete remove heading section nested markdown notebook");
        Add("Save active page as template", "Notes", "Keep a separate reusable snapshot for this task", SaveActiveNotebookTemplate);
        Add("Link reading progress", "Notes", "Show a task counter on the active notebook page", ShowReadingLink, aliases: "journal chapter objective");
        Add("Notebook writing target", "Notes", "Set a whole-page word, paragraph or section target and review net change", ShowNotebookWritingTarget, aliases: "writing goal statistics count");
        Add("Add notebook note", "Notes", "Append to active page", () => CaptureThought(false));
        Add("Copy notebook Markdown", "Notes", "Copy exact active page source", CopyActiveNotebookMarkdown);
        Add("Duplicate notebook page", "Notes", "Create a separate copy of the active page", DuplicateNotebookPage);
        Add("Notebook find and replace", "Notes", "Find literal text or bounded regex in a heading scope with snippet preview and one undoable replacement", ShowNotebookReplace, aliases: "edit text replace regex heading scope preview");
        Add("Notebook reference link review", "Notes", "Check local reference syntax, internal targets and optionally verify external URLs", ShowNotebookReferenceReview, aliases: "link check broken reference url verify");
        Add("Notebook writing readability aids", "Notes", "Open presentation-only sentence and paragraph focus with column, spacing and long-line markers", ShowNotebookWritingAids, aliases: "readability focus long lines column spacing sentence paragraph");
        Add("Notebook document structure", "Notes", "Inspect headings, lists, tables, footnotes and fenced blocks; fold preview", ShowNotebookStructure, aliases: "outline fold tree structure");
        Add("Notebook outline editor", "Notes", "Preview and move heading sections as one undoable edit", ShowNotebookOutlineMove, aliases: "reorder move section headings links");
        Add("Notebook insert internal link", "Notes", "Search pages and headings and insert a stable internal link", ShowNotebookInsertLink, aliases: "backlink reference page heading link target");
        Add("Notebook links and backlinks", "Notes", "Review internal links, backlinks and broken targets", ShowNotebookLinks, aliases: "broken target backlinks unresolved");
        Add("Notebook table editor", "Notes", "Edit a simple Markdown table with row, column and alignment controls", ShowNotebookTableEditor, aliases: "table grid alignment rows columns pipe");
        Add("Notebook footnotes and references", "Notes", "List, insert and explicitly rename footnote definitions and uses", ShowNotebookFootnotes, aliases: "footnote reference missing duplicate unused");
        Add("Notebook bookmarks", "Notes", "Navigate saved notebook positions", ShowNotebookBookmarks);
        Add("Notebook revision history", "Notes", "Review saved page revisions", ShowNotebookRevisions, aliases: "restore recovery versions");
        if (MainContentFrame.Content is Browser currentBrowser)
        {
            bool CurrentBrowser() => ReferenceEquals(MainContentFrame.Content, currentBrowser);
            Add("Cite website page", "Research", "MLA 9 Works Cited draft or direct Markdown link", currentBrowser.ShowWebsiteCitation, CurrentBrowser, "bibliography reference source citation research");
            Add("Website appearance", "Research", "Dark/light rendering and schedule", currentBrowser.ShowAppearanceOptions, CurrentBrowser, "browser dark brightness contrast sepia");
            Add("Website accessibility", "Research", "Reading fonts, spacing and visual aids", currentBrowser.ShowReadingOptions, CurrentBrowser, "browser typography motion text");
            Add("Website profiles", "Research", "Manage saved website preferences", currentBrowser.ShowWebsiteProfiles, CurrentBrowser, "browser site settings");
        }
        Add("Park distraction", "Notes", "Capture a later item", () => CaptureThought(true));
        Add("Parking lot", "Notes", "Review distractions", () => OpenFocusTools(FocusToolsPage.ParkingLot));
        Add("Parking triage", "Notes", "Group, search and copy parked items", ShowParkingTriage, aliases: "parking lot triage idea follow-up future task promote");
        Add("Session scratchpad", "Notes", "Temporary session text", ShowScratchpad);
        Add("Resume note", "Notes", "Prepare future-session handoff", () => OpenFocusTools(FocusToolsPage.ResumeNote));
        Add("Task handoff", "Notes", "Summary, resume note and parked-idea copy", ShowTaskHandoff, aliases: "handoff switch task resume note copy parked");
        Add("Session retrospective", "Review", "Optional progress and reflection summary", ShowSessionRetrospective, aliases: "retrospective reflection obstacles session review");
        Add("Session timeline", "Review", "Explicit session events", ShowSessionTimeline);
        Add("Local history", "Review", "Opted-in session records", () => History_Click(this, new RoutedEventArgs()));
        Add("Soundscape mixer", "Audio", "Mix local ambience", ShowAmbientMixer, aliases: "volume background music noise audio");
        Add("Media controls", "Audio", "Show or hide playback controls", ToggleMediaStrip);
        Add("Spoken reminders", "Audio", "Configure optional speech", ShowReminderSpeech);
        Add("Workspace layout", "Appearance", "Reading, writing, research and coding layouts", ShowLayoutProfiles);
        Add("Workspace snapshots", "Appearance", "Save, preview and selectively restore task-local panel, presentation and tab-group arrangements", ShowWorkspaceSnapshots, aliases: "snapshot workspace layout panel tabs groups restore preview");
        Add("Task theme", "Appearance", "Choose task-only palette", ShowTaskPalette);
        Add("Global theme", "Appearance", "Choose global appearance", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Theme), aliases: "colors colours palette dark light");
        Add("Theme typography", "Appearance", "Choose optional interface and notebook fonts", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Typography), aliases: "font family typeface override");
        Add("Notebook settings", "Notes", "Adjust note sizing, spelling and rendered fonts", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Notebook), aliases: "markdown source preview zoom");
        Add("Keybindings", "Help", "Rebind workspace and Markdown editor shortcuts", ShowKeybindings, aliases: "keyboard shortcuts hotkeys");
        Add("Contextual shortcut reference", "Help", "Show searchable shortcuts for the focused editor or workspace from saved bindings", ShowShortcutReference, aliases: "keyboard keys chords context sheet");
        Add("Accessibility overview", "Help", "Review contrast, typography, motion, shortcuts and assistive guidance with settings links", ShowAccessibilityOverview, aliases: "accessibility contrast high contrast reduced motion help");
        Add("Feature walkthroughs", "Help", "Replay optional short tours of real controls, keyboard routes and safety boundaries", ShowWorkspaceTour, aliases: "onboarding tour walkthrough tutorial guide replay help");
        Add("Keyboard filter status", "Help", "Compare active restrictions and future-session preferences", ShowKeyboardFilterStatus, aliases: "Windows key Start menu shortcut diagnostics");
        Add("Visual comfort", "Appearance", "Adjust optional reading tint", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Comfort));
        Add("Sizing and spacing", "Appearance", "Adjust dimensions", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Sizing));
        Add("Custom command toolbar", "Appearance", "Choose and order optional secondary commands with reset and boundary notes", CustomizeCommandToolbar, aliases: "command toolbar secondary buttons customize compose order reset");
        Add("Reset command toolbar", "Appearance", "Clear optional secondary commands without changing primary controls", ResetCommandToolbar, aliases: "reset command toolbar secondary buttons clear compose");
        Add("Reset dialog sizes and positions", "Appearance", "Return remembered dialog dimensions and locations to centered defaults", ResetRememberedDialogGeometry, aliases: "dialog geometry window size position reset offscreen monitor");
        Add("Visibility settings", "Appearance", "Choose optional workspace elements", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Visibility));
        Add("Workspace settings comparison", "Appearance", "Compare draft, saved and default settings and restore selected rows", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Review), aliases: "settings diff compare default saved");
        Add("Focus profile presets", "Appearance", "Preview and apply reading, writing, coding, research or revision presentation presets", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Review), aliases: "profile preset reading writing coding research revision");
        Add("Responsive layout preview", "Appearance", "Preview representative controls at narrow, standard and wide widths with zoom and density", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Review), aliases: "responsive layout preview width zoom density overflow");
        Add("Local date and time", "Help", "Show Windows local time, date and UTC offset", ShowLocalClockDetails, aliases: "clock real world time timezone");
        Add("Toggle local clock", "Appearance", "Show or hide the real-world header clock", () => SaveClockPreferences(workspacePreferences with { ShowLocalClock = !workspacePreferences.ShowLocalClock }), aliases: "time date clock");
        Add("System status", "Help", "Battery, network, output audio and keyboard language", ShowSystemStatus, aliases: "tray wifi volume power language");
        Add("Workspace diagnostic centre", "Help", "Read-only WebView2, embedding, storage, speech, spelling, offline readiness and performance reports", ShowWorkspaceDiagnostics, aliases: "diagnostic diagnostics health offline readiness webview2 speech spelling storage performance");
        Add("Reading bookmarks and local desk", "Notes", "Save explicit reading positions with notes, read local text beside the notebook and configure the per-site reading ruler", ShowReadingDesk, aliases: "reading bookmark bookmarks position resume local desk pdf text ruler line guide paragraph emphasis");
        Add("Local data safety", "Resources", "Interruption recovery notice, selective backup and restore, storage usage and retained revisions", () => ShowLocalDataSafety(), aliases: "recovery interrupted backup restore export import storage usage revisions saved data");
        Add("Task library and archive", "Resources", "Archive or restore task definitions, define recurring task templates and save reusable resource template sets", ShowTaskLibrary, aliases: "task library archive restore recurring template resource set copy resources checklist defaults");
        Add("Workspace quick settings", "Appearance", "Quick access to system status and local controls", ShowQuickSettings, aliases: "tray control center");
        Add("Calendar", "Help", "Browse and copy local dates or start a voluntary sprint", ShowLocalCalendar, aliases: "date today month");
        Add("Notifications", "Help", "Open or hide the notification drawer", ToggleNotificationDrawer, aliases: "inbox alerts notification center do not disturb");
        Add("Emoji and more", "Notes", "Copy emoji, kaomoji and symbols", ShowEmojiPicker, aliases: "unicode characters emoticons");
        Add("Toggle compact view", "Appearance", "Change workspace density", () => Compact_Click(this, new RoutedEventArgs()));
        foreach (var entry in TabEntries())
        {
            var exact = entry.Button;
            Add(entry.Name, "Resources", entry.Summary + "\n" + entry.Detail + (string.IsNullOrWhiteSpace(entry.Group) ? "" : "\nGroup: " + entry.Group),
                () => exact.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, exact)), () => WhitelistIcons.Children.Contains(exact));
        }

        var dialog = new Window { Title = "Find workspace actions", Width = 760, Height = 620, MinWidth = 360, MinHeight = 320 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = WorkspaceDialog.Heading("Find workspace actions", "Search", "Search actions and resources (for example, browser, timer or colors). Enter or Down moves to results; Enter on a selected result runs it.");
        var results = new ListBox();
        WorkspacePicker.Describe(results, nameof(WorkspaceCommand.Name), nameof(WorkspaceCommand.Summary), nameof(WorkspaceCommand.Detail));
        var search = WorkspacePicker.Search(header, "Search actions and resources", results);
        var category = new ComboBox { ItemsSource = new[] { "All categories" }.Concat(commands.Select(item => item.Category).Distinct()).ToArray(),
            SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6) };
        System.Windows.Automation.AutomationProperties.SetName(category, "Action category");
        var filters = new StackPanel();
        var filterPanel = WorkspaceDialog.Details("Action filters", filters);
        header.Children.Add(filterPanel);
        filters.Children.Add(category);
        var pinned = new CheckBox { Content = "Pinned actions only", Margin = new Thickness(0, 0, 0, 6) };
        var namesOnly = new CheckBox { Content = "Search titles only", Margin = new Thickness(0, 0, 0, 6) };
        filters.Children.Add(pinned);
        filters.Children.Add(namesOnly);
        var available = new CheckBox { Content = "Show available actions only", IsChecked = true, Margin = new Thickness(0, 0, 0, 6) };
        filters.Children.Add(available);
        var recentOnly = new CheckBox { Content = "Recent commands only (this session)", Margin = new Thickness(0, 0, 0, 6) };
        filters.Children.Add(recentOnly);
        var recentFirst = new CheckBox { Content = "Prefer recent actions when ranks match", IsChecked = true, Margin = new Thickness(0, 0, 0, 6) };
        filters.Children.Add(recentFirst);
        var reset = new Button { Content = "Reset filters", Padding = WorkspaceDialog.ButtonPadding, HorizontalAlignment = HorizontalAlignment.Left };
        WorkspaceIcons.SetGlyph(reset, "Refresh");
        filters.Children.Add(reset);
        var count = new TextBlock { TextWrapping = TextWrapping.Wrap };
        header.Children.Add(count);
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var footer = WorkspaceDialog.Actions();
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        var selectedDetail = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        bool refreshing = false;
        WorkspaceCommand[] visible = Array.Empty<WorkspaceCommand>();
        WorkspaceCommand? chosen = null;
        void Accept()
        {
            if (results.SelectedItem is not WorkspaceCommand command || !command.Available())
            {
                feedback.Text = "Choose an available action.";
                return;
            }
            chosen = command;
            dialog.DialogResult = true;
        }
        var run = WorkspacePicker.Action(footer, "Run selected", "Play", Accept);
        WorkspacePicker.Action(footer, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        var footerPanel = new StackPanel();
        footerPanel.Children.Add(new ScrollViewer { Content = selectedDetail, MaxHeight = 100, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        footerPanel.Children.Add(feedback);
        footerPanel.Children.Add(footer);
        root.Children.Add(WorkspaceDialog.Band(footerPanel, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(results, 4));
        var pin = WorkspacePicker.ActionButton(footer, "Pin", "Pin");
        WorkspacePicker.Action(footer, "Review results…", "List", () =>
            WorkspaceDialog.ShowReport(dialog, "Matching actions", string.Join(Environment.NewLine + Environment.NewLine,
                visible.Select(command => command.Name + Environment.NewLine + command.Summary))));
        void UpdateRun()
        {
            var selected = results.SelectedItem as WorkspaceCommand;
            run.IsEnabled = selected?.Available() == true;
            bool canPin = selected is not null && selected.Category != "Resources";
            bool isPinned = selected is not null && pinnedCommands.Contains((selected.Category, selected.Name));
            pin.Content = isPinned ? "Unpin" : "Pin";
            System.Windows.Automation.AutomationProperties.SetName(pin, isPinned ? "Unpin action" : "Pin action for this session");
            pin.IsEnabled = canPin;
            pin.ToolTip = canPin ? "Keep this action near the top for this session." : "Choose a workspace action. Resource tabs are temporary.";
            selectedDetail.Text = selected is null ? "Choose an action to review its details." : selected.Name + "\n" + selected.Summary;
        }
        void Refresh()
        {
            if (refreshing) return;
            var previous = results.SelectedItem as WorkspaceCommand;
            var recentRanks = recentWorkspaceCommands.Select((key, index) => (key, index)).ToDictionary(item => item.key, item => item.index);
            string? group = category.SelectedIndex > 0 ? category.SelectedItem as string : null;
            var matches = commands.Where(command => (group is null || command.Category == group) &&
                (pinned.IsChecked != true || pinnedCommands.Contains((command.Category, command.Name))) &&
                (available.IsChecked != true || command.Available()) &&
                (recentOnly.IsChecked != true || recentWorkspaceCommands.Contains((command.Category, command.Name))))
                .Select(command => (Command: command, Rank: namesOnly.IsChecked == true ? FocusDashboardTools.CommandRank(command.Name, "", search.Text) : command.Rank(search.Text)))
                .Where(item => item.Rank != int.MaxValue).OrderBy(item => item.Rank)
                .ThenByDescending(item => pinnedCommands.Contains((item.Command.Category, item.Command.Name)))
                .ThenBy(item => recentOnly.IsChecked == true || recentFirst.IsChecked == true ? recentRanks.GetValueOrDefault((item.Command.Category, item.Command.Name), int.MaxValue) : 0)
                .Select(item => item.Command).ToArray();
            if (!visible.SequenceEqual(matches))
            {
                refreshing = true;
                try
                {
                    visible = matches;
                    results.ItemsSource = matches;
                    results.SelectedItem = previous is not null && matches.Contains(previous) ? previous : null;
                }
                finally { refreshing = false; }
            }
            count.Text = matches.Length == 0 ? "No matching actions. Change the search or category." : $"{matches.Length} of {commands.Count} actions";
            reset.IsEnabled = pinned.IsChecked == true || namesOnly.IsChecked == true || search.Text.Length > 0 || category.SelectedIndex > 0 || available.IsChecked != true || recentOnly.IsChecked == true || recentFirst.IsChecked != true;
            filterPanel.Header = reset.IsEnabled ? "Action filters · Active" : "Action filters";
            UpdateRun();
        }
        pin.Click += (_, _) =>
        {
            if (results.SelectedItem is not WorkspaceCommand selected || selected.Category == "Resources") return;
            var key = (selected.Category, selected.Name);
            bool added = pinnedCommands.Add(key);
            if (!added) pinnedCommands.Remove(key);
            feedback.Text = (added ? "Pinned for this session · " : "Unpinned · ") + selected.Name;
            Refresh();
        };
        pinned.Click += (_, _) => Refresh();
        namesOnly.Click += (_, _) => Refresh();
        reset.Click += (_, _) =>
        {
            refreshing = true;
            try
            {
                search.Clear();
                category.SelectedIndex = 0;
                pinned.IsChecked = namesOnly.IsChecked = false;
                available.IsChecked = true;
                recentOnly.IsChecked = false;
                recentFirst.IsChecked = true;
            }
            finally { refreshing = false; }
            Refresh();
            search.Focus();
        };
        search.TextChanged += (_, _) => Refresh();
        category.SelectionChanged += (_, _) => Refresh();
        available.Checked += (_, _) => Refresh();
        available.Unchecked += (_, _) => Refresh();
        recentOnly.Checked += (_, _) => Refresh();
        recentOnly.Unchecked += (_, _) => Refresh();
        recentFirst.Checked += (_, _) => Refresh();
        recentFirst.Unchecked += (_, _) => Refresh();
        results.SelectionChanged += (_, _) => { if (!refreshing) UpdateRun(); };
        results.MouseDoubleClick += (_, _) =>
        {
            if (results.SelectedItem is WorkspaceCommand && results.InputHitTest(Mouse.GetPosition(results)) is DependencyObject hit &&
                ItemsControl.ContainerFromElement(results, hit) is ListBoxItem)
                Accept();
        };
        results.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != Key.Enter) return;
            Accept();
            args.Handled = true;
        };
        WorkspacePicker.RowMenu(results, menu =>
        {
            if (results.SelectedItem is not WorkspaceCommand command) return;
            WorkspacePicker.MenuButton(menu, run);
            WorkspacePicker.MenuAction(menu, "Explore this category", () =>
            {
                refreshing = true;
                try
                {
                    search.Clear();
                    category.SelectedItem = command.Category;
                    pinned.IsChecked = recentOnly.IsChecked = false;
                    filterPanel.IsExpanded = true;
                }
                finally { refreshing = false; }
                Refresh();
                search.Focus();
            });
            WorkspacePicker.MenuAction(menu, "Forget this recent action", () =>
            {
                recentWorkspaceCommands.Remove((command.Category, command.Name));
                Refresh();
            }, recentWorkspaceCommands.Contains((command.Category, command.Name)), "Close", "This action is not in recent actions.");
            WorkspacePicker.MenuAction(menu, "Copy action name and description", () =>
                WorkspacePicker.CopyText(command.Name + Environment.NewLine + command.Summary, message => feedback.Text = message), glyph: "Copy");
        });
        WorkspacePicker.EnableActionArrows(root);
        dialog.Content = root;
        dialog.Loaded += (_, _) => search.Focus();
        Refresh();
        if (WorkspaceDialog.Show(dialog, this) == true && !closing && activeTask is not null && captured == focusSessionId && chosen is not null)
        {
            if (chosen.Available())
            {
                if (chosen.Category != "Resources")
                {
                    var key = (chosen.Category, chosen.Name);
                    recentWorkspaceCommands.Remove(key);
                    recentWorkspaceCommands.Insert(0, key);
                }
                chosen.Invoke();
            }
            else Status.Text = "That action is no longer available. Open Find actions to refresh.";
        }
    }
}
