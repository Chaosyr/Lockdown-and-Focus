using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Storage;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus.Tasks;

/// <summary>Explicit draft-based task library for archive/restore, recurring templates and reusable resource template sets.</summary>
internal sealed class TaskLibraryWindow : Window
{
    private readonly string configPath;
    private readonly string? originalCsv;
    private readonly FocusTask[] originalTasks;
    private readonly FocusLocalStore store;
    private readonly string? activeTaskName;
    private readonly TaskLibraryData originalLibrary;
    private readonly List<FocusTask> activeDraft;
    private readonly List<TaskLibraryTemplate> templates;
    private readonly List<TaskLibraryResourceSet> resourceSets;
    private readonly List<TaskArchivedTask> archives;
    private readonly Dictionary<string, string[]> pendingChecklists = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Visible save result for the owner after the dialog closes successfully.</summary>
    internal string CompletionMessage { get; private set; } = "";

    /// <summary>Creates a draft task library without writing configuration, task data or library files.</summary>
    /// <param name="configPath">Legacy four-column task configuration path.</param>
    /// <param name="originalCsv">Exact configuration text loaded at open, or null when absent.</param>
    /// <param name="originalTasks">Valid active task definitions parsed from the original configuration.</param>
    /// <param name="originalLibrary">Explicit saved task library snapshot loaded at open.</param>
    /// <param name="store">Local store for explicit library and checklist-default saves.</param>
    /// <param name="activeTaskName">Currently active task name, if a session is open; protects that definition from archiving.</param>
    internal TaskLibraryWindow(string configPath, string? originalCsv, FocusTask[] originalTasks,
        TaskLibraryData originalLibrary, FocusLocalStore store, string? activeTaskName)
    {
        this.configPath = configPath;
        this.originalCsv = originalCsv;
        this.originalTasks = originalTasks;
        this.originalLibrary = originalLibrary;
        this.store = store;
        this.activeTaskName = activeTaskName;
        activeDraft = originalTasks.ToList();
        templates = originalLibrary.Templates.ToList();
        resourceSets = originalLibrary.ResourceSets.ToList();
        archives = originalLibrary.ArchivedTasks.ToList();

        Title = "Task library";
        Width = 1040;
        Height = 720;
        MinWidth = 560;
        MinHeight = 440;
        MaxHeight = SystemParameters.WorkArea.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        AutomationProperties.SetName(root, "Task library window layout");
        AutomationProperties.SetHelpText(root, "Draft task library with Archive and restore, Recurring templates and Resource template sets tabs. Nothing is saved until Save changes; Cancel discards every pending draft change.");
        var heading = WorkspaceDialog.Heading("Task library and archive", "List",
            "Define recurring task templates, save reusable resource template sets, and hide or restore task definitions. All edits stay in a draft until Save changes. Archiving never copies, shows or deletes task-local notebooks, checkpoints, revisions, checklist defaults or history, and nothing here starts sessions, discovers processes, launches or attaches resources.");
        AutomationProperties.SetName(heading, "Task library heading, scope and shortcuts");
        AutomationProperties.SetHelpText(heading, "Introduces draft-only task library changes and expands keyboard shortcuts and draft boundaries. Viewing or expanding this region changes no files, sessions or task-local data.");
        var headingSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetName(headingSummary, "Task library summary");
        AutomationProperties.SetHelpText(headingSummary, "Shows active, archived, recurring template, resource set and pending checklist counts. Viewing or editing the draft changes no files until Save changes.");
        AutomationProperties.SetLiveSetting(headingSummary, AutomationLiveSetting.Polite);
        heading.Children.Add(headingSummary);
        var shortcutsBody = new StackPanel();
        var shortcutsSummary = new TextBlock
        {
            Text = "Use Tab and arrow keys between tabs and lists. Enter or Space activates the focused button; Escape cancels and discards all draft changes. Save changes writes reviewed changes only when pending, with existing CSV backup and stale checks, library backup and stale checks, and checklist defaults. Archive, restore, template instance, resource-set and remove actions change only the draft until Save changes; no session, resource launch, attach, discovery or task-local notebook, checkpoint, revision, checklist or history deletion happens here.",
            TextWrapping = TextWrapping.Wrap
        };
        AutomationProperties.SetName(shortcutsSummary, "Task library keyboard shortcuts and draft boundaries");
        AutomationProperties.SetHelpText(shortcutsSummary, "Explains keyboard navigation, Save changes/Cancel boundaries and that archive, restore, template and resource-set actions never launch, attach, discover or delete task-local data.");
        shortcutsBody.Children.Add(shortcutsSummary);
        var shortcutsDetails = new Expander
        {
            Header = "Keyboard shortcuts and draft boundaries", Content = shortcutsBody, IsExpanded = false,
            Margin = new Thickness(0, 6, 0, 0), ToolTip = "Expand keyboard guidance and draft, Save changes and Cancel boundaries. Expanding changes nothing."
        };
        AutomationProperties.SetName(shortcutsDetails, "Task library shortcuts and draft boundaries reference");
        AutomationProperties.SetHelpText(shortcutsDetails, "Expands read-only keyboard guidance and explicit boundaries for draft edits, Save changes, Cancel and untouched task-local data. Expanding writes nothing.");
        heading.Children.Add(shortcutsDetails);
        root.Children.Add(WorkspaceDialog.Band(heading, Dock.Top));

        var footer = new StackPanel();
        AutomationProperties.SetName(footer, "Task library feedback and save actions");
        AutomationProperties.SetHelpText(footer, "Shows action feedback and the Copy summary, Save changes and Cancel buttons. Save changes writes only reviewed pending draft changes; Cancel and Escape discard them.");
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(feedback, "Task library action feedback");
        AutomationProperties.SetHelpText(feedback, "Feedback for explicit task archive, restore, template, resource-set and save actions. No unconfirmed action changes files.");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        footer.Children.Add(feedback);
        var actions = WorkspaceDialog.Actions();
        var copySummary = WorkspacePicker.ActionButton(actions, "Copy summary", "Copy");
        AutomationProperties.SetName(copySummary, "Copy task library draft summary");
        AutomationProperties.SetHelpText(copySummary, "Copies draft counts, pending state and selection summaries without task notes, clickable targets or saving. Cancel still discards all pending changes.");
        copySummary.ToolTip = "Copy draft counts and pending state without saving. No session or task-local data changes.";
        var saveChanges = WorkspacePicker.ActionButton(actions, "Save changes", "Save");
        AutomationProperties.SetHelpText(saveChanges, "Save all reviewed archive, restore, recurring template and resource-set changes with backups and stale-change checks. Cancel discards all pending changes and writes nothing.");
        var cancel = WorkspacePicker.Action(actions, "Cancel", "Close", () => DialogResult = false);
        cancel.IsCancel = true;
        AutomationProperties.SetHelpText(cancel, "Close the task library without saving pending archive, template or resource changes. Escape has the same effect. No task, notebook, history or session is changed.");
        footer.Children.Add(actions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));

        var tabs = WorkspaceDesign.Navigation();
        AutomationProperties.SetName(tabs, "Task library sections");
        AutomationProperties.SetHelpText(tabs, "Archive and restore, Recurring templates, and Resource template sets. Use arrow keys between tabs; switching tabs changes nothing.");

        // Archive and restore tab.
        var archivePanel = new StackPanel();
        var archiveIntro = new TextBlock
        {
            Text = "Archive removes a task definition from the active Contexts.csv only when you choose Save changes. Restore appends or replaces an active definition and reports name conflicts before changing the draft. Associated task-local data always remains in its existing task-local storage.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(archiveIntro, "Archive and restore scope introduction");
        AutomationProperties.SetHelpText(archiveIntro, "Explains that archive and restore changes apply to the draft only after Save changes and that associated task-local data always remains untouched.");
        archivePanel.Children.Add(archiveIntro);
        var activeHeader = new TextBlock { Text = "Active task definitions", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 2) };
        AutomationProperties.SetName(activeHeader, "Active task definitions heading");
        AutomationProperties.SetHelpText(activeHeader, "Label for the active configured task definitions list. Selecting a row previews its definition and retained-data summary without changing files.");
        archivePanel.Children.Add(activeHeader);
        var activeList = new ListBox { Height = 88, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(activeList, "Active configured task definitions");
        AutomationProperties.SetHelpText(activeList, "Select a configured task definition to preview or archive. Archiving is blocked for the currently active session task and for the last remaining task definition.");
        AutomationProperties.SetLabeledBy(activeList, activeHeader);
        archivePanel.Children.Add(WorkspaceDialog.Surface(activeList, 0));
        var activeDetails = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 72, MaxHeight = 126,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(activeDetails, "Selected active task definition preview");
        AutomationProperties.SetHelpText(activeDetails, "Read-only task definition preview. It never shows notebook text, happy history content or private notes.");
        archivePanel.Children.Add(activeDetails);
        var activeRetained = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(activeRetained, "Associated task-local data summary");
        AutomationProperties.SetHelpText(activeRetained, "Read-only counts and sizes of task-local storage for the selected active task. Archiving never deletes, copies or moves notebooks, checkpoints, revisions or history.");
        archivePanel.Children.Add(activeRetained);
        var activeButtons = new WrapPanel();
        AutomationProperties.SetName(activeButtons, "Active task archive actions");
        AutomationProperties.SetHelpText(activeButtons, "Archive selected task action for the highlighted active definition. Archiving changes the draft only after confirmation and Save changes; task-local data stays untouched.");
        archivePanel.Children.Add(activeButtons);
        var archiveTaskButton = WorkspacePicker.ActionButton(activeButtons, "Archive selected task…", "History");
        AutomationProperties.SetHelpText(archiveTaskButton, "Hide the selected task definition from the active CSV draft after preview and confirmation. Associated notebooks, checkpoints, revisions, checklist defaults and history remain untouched.");
        archivePanel.Children.Add(new Separator { Margin = new Thickness(0, 8, 0, 6) });
        var archiveSearchHeader = new TextBlock { Text = "Search archived task definitions", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 2) };
        AutomationProperties.SetName(archiveSearchHeader, "Archived task search heading");
        AutomationProperties.SetHelpText(archiveSearchHeader, "Labels the archived task definition search box. Typing filters only the visible archive list and changes no saved data.");
        archivePanel.Children.Add(archiveSearchHeader);
        var archiveSearch = new TextBox { Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(archiveSearch, "Search archived task definitions");
        AutomationProperties.SetHelpText(archiveSearch, "Filter archived definitions by literal words in task name, instructions, resources or archive note. Filtering changes nothing.");
        AutomationProperties.SetLabeledBy(archiveSearch, archiveSearchHeader);
        var clearArchiveSearch = new Button { Content = "Clear", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(6, 0, 0, 4), VerticalAlignment = VerticalAlignment.Top };
        WorkspaceIcons.SetGlyph(clearArchiveSearch, "Close");
        AutomationProperties.SetName(clearArchiveSearch, "Clear archived task search");
        AutomationProperties.SetHelpText(clearArchiveSearch, "Clear the archived task search text and show every archived definition. Filtering changes nothing.");
        var archiveSearchRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        DockPanel.SetDock(clearArchiveSearch, Dock.Right);
        archiveSearchRow.Children.Add(clearArchiveSearch);
        archiveSearchRow.Children.Add(archiveSearch);
        archivePanel.Children.Add(archiveSearchRow);
        clearArchiveSearch.Click += (_, _) => { archiveSearch.Clear(); archiveSearch.Focus(); };
        var archiveSearchSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(archiveSearchSummary, "Archived task search result count");
        AutomationProperties.SetHelpText(archiveSearchSummary, "Reports how many archived task definitions exist and how many match the search text. Filtering changes nothing.");
        AutomationProperties.SetLiveSetting(archiveSearchSummary, AutomationLiveSetting.Polite);
        archivePanel.Children.Add(archiveSearchSummary);
        var archiveList = new ListBox { Height = 92, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(archiveList, "Archived task definitions");
        AutomationProperties.SetHelpText(archiveList, "Select an archived definition to preview retained details and restore options.");
        archivePanel.Children.Add(WorkspaceDialog.Surface(archiveList, 0));
        var archiveDetails = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 108, MaxHeight = 180,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(archiveDetails, "Selected archived task preview");
        AutomationProperties.SetHelpText(archiveDetails, "Read-only preview of the archived task definition and a count/size summary of its untouched task-local storage.");
        archivePanel.Children.Add(archiveDetails);
        var archiveButtons = new WrapPanel();
        AutomationProperties.SetName(archiveButtons, "Archived task actions");
        AutomationProperties.SetHelpText(archiveButtons, "Restore or remove the selected archive entry. Both actions require explicit confirmation and edit only the draft until Save changes; task-local data is never deleted.");
        archivePanel.Children.Add(archiveButtons);
        var restoreButton = WorkspacePicker.ActionButton(archiveButtons, "Restore selected…", "Undo");
        AutomationProperties.SetHelpText(restoreButton, "Restore the selected archived definition to the active task draft. Conflicting active names require an explicit replace or new-name choice. Edit only in the draft until Save changes.");
        var deleteArchivedButton = WorkspacePicker.ActionButton(archiveButtons, "Remove archive entry…", "Delete");
        AutomationProperties.SetHelpText(deleteArchivedButton, "Remove only the selected archive entry after confirmation. Associated notebooks, checkpoints, revisions, checklist defaults and history are never deleted.");
        tabs.Items.Add(WorkspaceDialog.Page("Archive and restore", "History", archivePanel));

        // Recurring templates tab.
        var templatePanel = new StackPanel();
        var templateIntro = new TextBlock
        {
            Text = "Recurring templates store repeatable task setup, resources and unchecked checklist defaults. Creating an instance is always explicit, previews every field, rejects active-name duplicates and records Daily, Weekly or Monthly periods so the same template cannot create two instances in one period. No session starts and no history, completion, notebook or consent is copied.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(templateIntro, "Recurring templates scope introduction");
        AutomationProperties.SetHelpText(templateIntro, "Explains explicit instance creation, duplicate and period checks, and that no session, history, completion, notebook or consent is copied.");
        templatePanel.Children.Add(templateIntro);
        var sourceTaskLabel = new Label { Content = "Configured task to copy" };
        templatePanel.Children.Add(sourceTaskLabel);
        var sourceTaskCombo = new ComboBox { Margin = new Thickness(0, 0, 0, 4), MinWidth = 260, HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetName(sourceTaskCombo, "Configured task to copy into a recurring template");
        AutomationProperties.SetHelpText(sourceTaskCombo, "Choose an active task definition whose instructions, resources and icon will be copied into a new template draft. No task or resource is launched.");
        sourceTaskLabel.Target = sourceTaskCombo;
        AutomationProperties.SetLabeledBy(sourceTaskCombo, sourceTaskLabel);
        templatePanel.Children.Add(sourceTaskCombo);
        var templateActionsTop = new WrapPanel();
        AutomationProperties.SetName(templateActionsTop, "Recurring template creation action");
        AutomationProperties.SetHelpText(templateActionsTop, "Save the selected configured task as a recurring template draft. Opening the form writes nothing and no task or session is created.");
        templatePanel.Children.Add(templateActionsTop);
        var saveTemplateButton = WorkspacePicker.ActionButton(templateActionsTop, "Save selected task as template…", "Save");
        AutomationProperties.SetHelpText(saveTemplateButton, "Open an explicit template form for the selected task definition with name, cadence and checklist defaults. Nothing is saved until Save changes in this window.");
        var templateSearchHeader = new TextBlock { Text = "Search recurring templates", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 2) };
        AutomationProperties.SetName(templateSearchHeader, "Recurring template search heading");
        AutomationProperties.SetHelpText(templateSearchHeader, "Labels the recurring template search box. Typing filters only the visible template list and changes no saved data.");
        templatePanel.Children.Add(templateSearchHeader);
        var templateSearch = new TextBox { Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(templateSearch, "Search recurring task templates");
        AutomationProperties.SetHelpText(templateSearch, "Filter templates by literal words in template name, task name, cadence, instructions or resources. Filtering changes nothing.");
        AutomationProperties.SetLabeledBy(templateSearch, templateSearchHeader);
        var clearTemplateSearch = new Button { Content = "Clear", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(6, 0, 0, 4), VerticalAlignment = VerticalAlignment.Top };
        WorkspaceIcons.SetGlyph(clearTemplateSearch, "Close");
        AutomationProperties.SetName(clearTemplateSearch, "Clear recurring template search");
        AutomationProperties.SetHelpText(clearTemplateSearch, "Clear the recurring template search text and show every template in the draft.");
        var templateSearchRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        DockPanel.SetDock(clearTemplateSearch, Dock.Right);
        templateSearchRow.Children.Add(clearTemplateSearch);
        templateSearchRow.Children.Add(templateSearch);
        templatePanel.Children.Add(templateSearchRow);
        clearTemplateSearch.Click += (_, _) => { templateSearch.Clear(); templateSearch.Focus(); };
        var templateSearchSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(templateSearchSummary, "Recurring template search result count");
        AutomationProperties.SetHelpText(templateSearchSummary, "Reports how many recurring templates exist and how many match the search text. Filtering changes nothing.");
        AutomationProperties.SetLiveSetting(templateSearchSummary, AutomationLiveSetting.Polite);
        templatePanel.Children.Add(templateSearchSummary);
        var templateList = new ListBox { Height = 92, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(templateList, "Recurring task templates");
        AutomationProperties.SetHelpText(templateList, "Select a recurring template to preview its definition, checklist defaults and current-period conflict state.");
        templatePanel.Children.Add(WorkspaceDialog.Surface(templateList, 0));
        var templateDetails = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 132, MaxHeight = 220,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(templateDetails, "Selected recurring template preview");
        AutomationProperties.SetHelpText(templateDetails, "Read-only preview of the selected template, checklist defaults, issued periods and duplicate status for the current period.");
        templatePanel.Children.Add(templateDetails);
        var templateButtons = new WrapPanel();
        AutomationProperties.SetName(templateButtons, "Recurring template actions");
        AutomationProperties.SetHelpText(templateButtons, "Create one explicit task instance or remove the selected template draft. Both require explicit preview or confirmation and edit only the draft until Save changes.");
        templatePanel.Children.Add(templateButtons);
        var createInstanceButton = WorkspacePicker.ActionButton(templateButtons, "Create task instance…", "Add");
        AutomationProperties.SetHelpText(createInstanceButton, "Open an explicit preview form to add one new active task definition from the selected template. Confirming adds a draft only; Save changes keeps it and stores its unchecked checklist defaults.");
        var removeTemplateButton = WorkspacePicker.ActionButton(templateButtons, "Remove template…", "Delete");
        AutomationProperties.SetHelpText(removeTemplateButton, "Remove the selected template draft after confirmation. No existing task, session, notebook or history is changed.");
        tabs.Items.Add(WorkspaceDialog.Page("Recurring templates", "Clock", templatePanel));

        // Resource template sets tab.
        var setPanel = new StackPanel();
        var setIntro = new TextBlock
        {
            Text = "Save a reusable set of configured website or executable resource descriptors and choose which ones to copy into a task definition. Applying a set copies descriptors only into this draft and never launches, attaches, discovers or opens anything.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(setIntro, "Resource template sets scope introduction");
        AutomationProperties.SetHelpText(setIntro, "Explains that resource template sets copy descriptors only into the task library draft and never launch, attach, discover or open anything.");
        setPanel.Children.Add(setIntro);
        var targetTaskLabel = new Label { Content = "Target task definition" };
        setPanel.Children.Add(targetTaskLabel);
        var targetTaskCombo = new ComboBox { Margin = new Thickness(0, 0, 0, 4), MinWidth = 260, HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetName(targetTaskCombo, "Target task for resource template sets");
        AutomationProperties.SetHelpText(targetTaskCombo, "Choose an active task definition to preview or receive selected resource descriptors. Applying changes only this library draft.");
        targetTaskLabel.Target = targetTaskCombo;
        AutomationProperties.SetLabeledBy(targetTaskCombo, targetTaskLabel);
        setPanel.Children.Add(targetTaskCombo);
        var setSearchHeader = new TextBlock { Text = "Search resource template sets", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 2) };
        AutomationProperties.SetName(setSearchHeader, "Resource template set search heading");
        AutomationProperties.SetHelpText(setSearchHeader, "Labels the resource template set search box. Typing filters only the visible set list and changes no saved data.");
        setPanel.Children.Add(setSearchHeader);
        var setSearch = new TextBox { Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(setSearch, "Search resource template sets");
        AutomationProperties.SetHelpText(setSearch, "Filter resource sets by literal words in set name, resource names or targets. Filtering changes nothing.");
        AutomationProperties.SetLabeledBy(setSearch, setSearchHeader);
        var clearSetSearch = new Button { Content = "Clear", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(6, 0, 0, 4), VerticalAlignment = VerticalAlignment.Top };
        WorkspaceIcons.SetGlyph(clearSetSearch, "Close");
        AutomationProperties.SetName(clearSetSearch, "Clear resource template set search");
        AutomationProperties.SetHelpText(clearSetSearch, "Clear the resource template set search text and show every set in the draft.");
        var setSearchRow = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        DockPanel.SetDock(clearSetSearch, Dock.Right);
        setSearchRow.Children.Add(clearSetSearch);
        setSearchRow.Children.Add(setSearch);
        setPanel.Children.Add(setSearchRow);
        clearSetSearch.Click += (_, _) => { setSearch.Clear(); setSearch.Focus(); };
        var setSearchSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(setSearchSummary, "Resource template set search result count");
        AutomationProperties.SetHelpText(setSearchSummary, "Reports how many resource template sets exist and how many match the search text. Filtering changes nothing.");
        AutomationProperties.SetLiveSetting(setSearchSummary, AutomationLiveSetting.Polite);
        setPanel.Children.Add(setSearchSummary);
        var setList = new ListBox { Height = 80, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(setList, "Saved resource template sets");
        AutomationProperties.SetHelpText(setList, "Select a resource template set to choose resources and preview copying them into the target task.");
        setPanel.Children.Add(WorkspaceDialog.Surface(setList, 0));
        var setListButtons = new WrapPanel();
        AutomationProperties.SetName(setListButtons, "Resource template set list actions");
        AutomationProperties.SetHelpText(setListButtons, "Save the target task resources as a new set or remove the selected set draft. Both edit only the draft and confirm before applying, and nothing is launched or saved until Save changes.");
        setPanel.Children.Add(setListButtons);
        var saveSetButton = WorkspacePicker.ActionButton(setListButtons, "Save target task resources as set…", "Save");
        AutomationProperties.SetHelpText(saveSetButton, "Open an explicit form to name a new resource set and choose which of the target task's configured resources to include. Nothing is launched or saved until Save changes.");
        var removeSetButton = WorkspacePicker.ActionButton(setListButtons, "Remove set…", "Delete");
        AutomationProperties.SetHelpText(removeSetButton, "Remove the selected resource set draft after confirmation. Existing tasks and resources are unchanged.");
        var setResourcesHeader = new TextBlock { Text = "Choose resources from the selected set to copy", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 2) };
        AutomationProperties.SetName(setResourcesHeader, "Resource selection heading");
        AutomationProperties.SetHelpText(setResourcesHeader, "Labels the resource rows available from the selected set. Selecting rows updates only the read-only copy preview and never launches or attaches resources.");
        setPanel.Children.Add(setResourcesHeader);
        var setResources = new ListBox { Height = 92, SelectionMode = SelectionMode.Extended, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(setResources, "Resources in the selected resource template set");
        AutomationProperties.SetHelpText(setResources, "Select one or more resource rows to copy into the target task preview. Ctrl and Shift select multiple rows; U shortcuts are not required. Copying never launches or attaches resources.");
        AutomationProperties.SetLabeledBy(setResources, setResourcesHeader);
        setPanel.Children.Add(WorkspaceDialog.Surface(setResources, 0));
        var setPreview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 110, MaxHeight = 170,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(setPreview, "Resource template set and target task preview");
        AutomationProperties.SetHelpText(setPreview, "Read-only preview of the selected set, selected target task and the resulting task resources. Nothing is launched or attached.");
        setPanel.Children.Add(setPreview);
        var applyResourcesButton = WorkspacePicker.ActionButton(setPanel, "Copy selected resources to target task…", "Forward");
        AutomationProperties.SetHelpText(applyResourcesButton, "Confirm copying the selected descriptors into the target task draft. No resource is launched, attached, discovered or opened and the target task's existing resources are preserved.");
        tabs.Items.Add(WorkspaceDialog.Page("Resource template sets", "List", setPanel));

        root.Children.Add(tabs);
        Content = root;

        bool updating = false;
        TaskArchivedTask[] visibleArchives = Array.Empty<TaskArchivedTask>();
        TaskLibraryTemplate[] visibleTemplates = Array.Empty<TaskLibraryTemplate>();
        TaskLibraryResourceSet[] visibleSets = Array.Empty<TaskLibraryResourceSet>();
        string[] resourceLabels = Array.Empty<string>();
        FocusTask? plannedUpdatedTask = null;
        int plannedAdded = 0, plannedSkipped = 0;

        TaskLibraryData CurrentLibrary() => new(templates.ToArray(), resourceSets.ToArray(), archives.ToArray());
        FocusTask CopyTask(FocusTask task) => new(task.TaskName, task.Tools.Select(tool => tool with { }).ToArray(), task.Instructions, task.BrowserIcon);
        FocusTask? SelectedActive() => activeList.SelectedIndex >= 0 && activeList.SelectedIndex < activeDraft.Count ? activeDraft[activeList.SelectedIndex] : null;
        TaskArchivedTask? SelectedArchive() => archiveList.SelectedIndex >= 0 && archiveList.SelectedIndex < visibleArchives.Length ? visibleArchives[archiveList.SelectedIndex] : null;
        TaskLibraryTemplate? SelectedTemplate() => templateList.SelectedIndex >= 0 && templateList.SelectedIndex < visibleTemplates.Length ? visibleTemplates[templateList.SelectedIndex] : null;
        TaskLibraryResourceSet? SelectedSet() => setList.SelectedIndex >= 0 && setList.SelectedIndex < visibleSets.Length ? visibleSets[setList.SelectedIndex] : null;
        FocusTask? SelectedSource() => sourceTaskCombo.SelectedIndex >= 0 && sourceTaskCombo.SelectedIndex < activeDraft.Count ? activeDraft[sourceTaskCombo.SelectedIndex] : null;
        FocusTask? SelectedTarget() => targetTaskCombo.SelectedIndex >= 0 && targetTaskCombo.SelectedIndex < activeDraft.Count ? activeDraft[targetTaskCombo.SelectedIndex] : null;

        bool ActiveTasksEqual() => activeDraft.Count == originalTasks.Length &&
            activeDraft.Zip(originalTasks, TaskLibrary.TaskEquals).All(equal => equal);
        bool HasPendingChecklist() => pendingChecklists.Any(pair => activeDraft.Any(task => string.Equals(task.TaskName, pair.Key, StringComparison.OrdinalIgnoreCase)));
        bool IsDirty()
        {
            var current = CurrentLibrary();
            return !ActiveTasksEqual() || !TaskLibrary.SameDeck(originalLibrary, current) || HasPendingChecklist();
        }

        void UpdateSummary()
        {
            headingSummary.Text = $"{activeDraft.Count:N0} active task definition(s) · {archives.Count:N0} archived · {templates.Count:N0} recurring template(s) · {resourceSets.Count:N0} resource set(s) · {pendingChecklists.Count:N0} pending checklist default(s).";
            bool dirty = IsDirty();
            AutomationProperties.SetItemStatus(headingSummary, headingSummary.Text + (dirty ? " Pending draft changes; Save changes writes them." : " No pending draft changes."));
            AutomationProperties.SetItemStatus(copySummary, headingSummary.Text + (dirty ? " Pending draft summary is available to copy." : " No pending draft changes to copy.") +
                " Copies local draft counts and selection summaries only; nothing is saved or changed.");
            AutomationProperties.SetItemStatus(heading,
                headingSummary.Text + " Draft-only task library; archive, restore, template and resource-set actions never launch, attach, discover or delete task-local data.");
            string shortcutsState = shortcutsDetails.IsExpanded ? "expanded" : "collapsed";
            AutomationProperties.SetItemStatus(shortcutsSummary,
                headingSummary.Text + " Keyboard guidance and draft boundaries are read-only; expanding or reading changes no file, draft or session.");
            AutomationProperties.SetItemStatus(shortcutsDetails,
                $"Keyboard shortcuts and draft boundaries are {shortcutsState}. Read-only reference; expanding or collapsing changes no file, draft or session.");
            string feedbackState = string.IsNullOrWhiteSpace(feedback.Text) ? "No action feedback yet." : "Latest feedback: " + feedback.Text;
            AutomationProperties.SetItemStatus(feedback,
                feedbackState + " Feedback is informational; only Save changes writes reviewed pending draft changes.");
        }

        void UpdateTabStatus()
        {
            string tabName = tabs.SelectedIndex switch
            {
                0 => "Archive and restore",
                1 => "Recurring templates",
                2 => "Resource template sets",
                _ => "Task library"
            };
            AutomationProperties.SetItemStatus(tabs,
                $"Task library section {tabs.SelectedIndex + 1} of {tabs.Items.Count}: {tabName}. Switching sections changes no draft or saved data; Save changes writes reviewed draft changes and Cancel discards them.");
        }

        void UpdateDirtyState()
        {
            bool dirty = IsDirty();
            WorkspacePicker.SetActionState(saveChanges, dirty,
                "Save all reviewed task library changes with a backup and stale-change check. Cancel discards pending changes.",
                "No pending task library changes. Archiving, restoring, templates and resource sets stay in a draft until changed.");
            AutomationProperties.SetItemStatus(saveChanges, dirty ? "Pending draft changes are ready to save." : "No pending draft changes to save.");
            AutomationProperties.SetHelpText(saveChanges, dirty
                ? "Save changes writes reviewed archive, restore, template, resource-set and checklist-default changes with backups and stale checks. Cancel discards every pending change and writes nothing."
                : "No pending changes. Save changes is disabled; archive, restore, template and resource-set actions stay in the draft until changed.");
            AutomationProperties.SetItemStatus(cancel, dirty
                ? "Cancel will close the task library and discard all pending draft changes without writing files."
                : "No pending changes; Cancel closes the task library without writing files.");
            var archiveTarget = SelectedActive();
            bool canArchive = archiveTarget is not null && activeDraft.Count > 1 &&
                !(activeTaskName is not null && string.Equals(activeTaskName, archiveTarget.TaskName, StringComparison.OrdinalIgnoreCase));
            string archiveUnavailable = archiveTarget is null ? "Select an active task definition first." :
                activeTaskName is not null && string.Equals(activeTaskName, archiveTarget.TaskName, StringComparison.OrdinalIgnoreCase)
                    ? "End the active session before archiving its task definition." :
                activeDraft.Count <= 1 ? "Keep at least one active task definition in Contexts.csv. Create or restore another task first." :
                "The selected task cannot be archived right now.";
            WorkspacePicker.SetActionState(archiveTaskButton, canArchive,
                "Preview and archive the selected task definition after confirmation; associated local notebooks and history remain untouched.",
                archiveUnavailable);
            AutomationProperties.SetItemStatus(archiveTaskButton, canArchive
                ? $"Archive action ready for {archiveTarget!.TaskName}. Changes only the draft after preview, confirmation and Save changes; task-local data stays untouched."
                : "Archive action unavailable: " + archiveUnavailable + " Draft-only action; nothing has changed.");
            var sourceTask = SelectedSource();
            var targetTask = SelectedTarget();
            WorkspacePicker.SetActionState(saveTemplateButton, sourceTask is not null,
                "Open the recurring template form for the selected configured task.",
                "Select a configured task to copy first.");
            AutomationProperties.SetItemStatus(saveTemplateButton, sourceTask is null
                ? "Create template action unavailable: select a configured task first. Draft-only form; no session starts."
                : $"Create template action ready for {sourceTask.TaskName} · {sourceTask.Tools.Count:N0} configured resource(s). Opens a preview form and edits only the draft until Save changes.");
            AutomationProperties.SetItemStatus(sourceTaskCombo, sourceTask is null ? "No configured task selected to copy." : $"Selected task {sourceTask.TaskName} · {sourceTask.Tools.Count:N0} configured resource(s). Saving as a recurring template copies descriptors only and starts nothing.");
            AutomationProperties.SetItemStatus(targetTaskCombo, targetTask is null ? "No target task selected." : $"Target task {targetTask.TaskName} · {targetTask.Tools.Count:N0} existing configured resource(s). Resource sets copy descriptors only into the draft; nothing launches or attaches.");
            UpdateSummary();
        }

        copySummary.Click += (_, _) =>
        {
            string selectedTask = SelectedActive()?.TaskName ?? "none";
            string selectedArchive = SelectedArchive()?.Task.TaskName ?? "none";
            string selectedTemplate = SelectedTemplate()?.Name ?? "none";
            string selectedSet = SelectedSet()?.Name ?? "none";
            string summary = "Task library draft summary" + Environment.NewLine + headingSummary.Text + Environment.NewLine +
                $"Pending changes: {(IsDirty() ? "yes" : "no")}" + Environment.NewLine +
                $"Selected active task: {selectedTask} · archived: {selectedArchive} · template: {selectedTemplate} · resource set: {selectedSet}" + Environment.NewLine +
                "This summary contains no notebook text, notes, targets or resources. List changes only edit the draft; Save changes writes when pending and Cancel discards every pending change. No task, session or resource is started or attached and task-local data is never deleted.";
            WorkspacePicker.CopyText(summary, message => feedback.Text = message, "task library draft summary");
        };

        void UpdateActiveDetails()
        {
            var task = SelectedActive();
            if (task is null)
            {
                activeDetails.Text = "No active task definition is available.";
                activeRetained.Text = "";
            }
            else
            {
                activeDetails.Text = TaskLibrary.FormatTask(task);
                activeRetained.Text = store.TaskLocalDataSummary(task.TaskName);
            }
            AutomationProperties.SetItemStatus(activeDetails, task is null ? "No active task selected." : $"Read-only active preview for {task.TaskName}. Editing or archiving changes only the draft; task-local data stays untouched.");
            AutomationProperties.SetItemStatus(activeRetained, task is null ? "No task-local summary." : "Read-only task-local storage counts and sizes; no note content read or deleted.");
            AutomationProperties.SetItemStatus(activeList, task is null ? "No active task definition selected." : $"Active task {activeList.SelectedIndex + 1:N0} of {activeDraft.Count:N0}: {task.TaskName}. Preview shows its definition below; archiving edits the draft only after confirmation and Save changes.");
            AutomationProperties.SetItemStatus(activeHeader,
                activeDraft.Count == 0 ? "Active task definitions heading: no active definitions are available." : $"Active task definitions heading: {activeDraft.Count:N0} active definition(s). Archiving is blocked for the last remaining task and the active session task.");
            UpdateDirtyState();
        }

        void RefreshActiveList(string? keepName = null)
        {
            string? keep = keepName ?? SelectedActive()?.TaskName;
            updating = true;
            try
            {
                activeList.ItemsSource = activeDraft.Select(task => $"{task.TaskName} · {task.Tools.Count} resource(s){(activeTaskName is not null && string.Equals(activeTaskName, task.TaskName, StringComparison.OrdinalIgnoreCase) ? " · active session" : "")}").ToArray();
                int index = keep is null ? -1 : activeDraft.FindIndex(task => string.Equals(task.TaskName, keep, StringComparison.OrdinalIgnoreCase));
                activeList.SelectedIndex = index >= 0 ? index : activeDraft.Count > 0 ? 0 : -1;
            }
            finally { updating = false; }
            UpdateActiveDetails();
        }

        void UpdateArchiveDetails()
        {
            var item = SelectedArchive();
            if (item is null)
            {
                archiveDetails.Text = "No archived task definition matches the current search. Archive a selected active definition to create an entry.";
                WorkspacePicker.SetActionState(restoreButton, false, "Restore the selected archived task definition.", "Select an archived task definition first.");
                WorkspacePicker.SetActionState(deleteArchivedButton, false, "Remove only the selected archive entry.", "Select an archived task definition first.");
                AutomationProperties.SetItemStatus(restoreButton, "Restore action unavailable: select an archived task definition first. Draft-only action; no task-local data is moved.");
                AutomationProperties.SetItemStatus(deleteArchivedButton, "Remove archive action unavailable: select an archived task definition first. Draft-only action; no task-local data is deleted.");
            }
            else
            {
                archiveDetails.Text = TaskLibrary.FormatArchivedTask(item) + "\n" + store.TaskLocalDataSummary(item.Task.TaskName);
                WorkspacePicker.SetActionState(restoreButton, true, "Restore the selected archived definition to the draft with conflict preview.", "");
                WorkspacePicker.SetActionState(deleteArchivedButton, true, "Remove only this archive entry after confirmation; associated task-local data is never deleted.", "");
                AutomationProperties.SetItemStatus(restoreButton, $"Restore action ready for {item.Task.TaskName}. Preview conflicts first and edit only the draft; task-local data stays under its original name.");
                AutomationProperties.SetItemStatus(deleteArchivedButton, $"Remove archive action ready for {item.Task.TaskName}. Requires confirmation and edits only the draft; task-local notebooks and history stay untouched.");
            }
            AutomationProperties.SetItemStatus(archiveDetails, item is null ? "No archived definition selected." : $"Read-only archived preview for {item.Task.TaskName}. Restore or remove edits the archive draft only after confirmation and Save changes.");
            AutomationProperties.SetItemStatus(archiveList, item is null ? (visibleArchives.Length == 0 ? "No archived task definitions shown." : "No archived definition selected.") : $"Archived task {archiveList.SelectedIndex + 1:N0} of {visibleArchives.Length:N0}: {item.Task.TaskName}. Restore or remove edits the draft only; task-local data is never deleted.");
            AutomationProperties.SetItemStatus(archiveButtons, item is null
                ? "Restore and remove actions are unavailable until an archived task definition is selected. Draft-only actions; task-local data stays untouched."
                : $"Restore and remove actions are available for archived task {item.Task.TaskName}. Both require confirmation and edit only the draft; task-local data is never deleted.");
            UpdateDirtyState();
        }

        void RefreshArchiveList(Guid? keepId = null)
        {
            Guid? keep = keepId ?? SelectedArchive()?.Id;
            visibleArchives = TaskLibrary.FilterArchives(archives, archiveSearch.Text);
            WorkspacePicker.SetActionState(clearArchiveSearch, archiveSearch.Text.Length > 0,
                "Clear the archived task search text and show every archived definition.", "Archive search is empty.");
            AutomationProperties.SetItemStatus(clearArchiveSearch, archiveSearch.Text.Length > 0
                ? $"Clear action ready: {archiveSearch.Text.Length:N0} archive search character(s) active; clearing restores the full archived list only."
                : "Clear action unavailable: archive search is empty. No filtered archive rows are hidden.");
            archiveSearchSummary.Text = archives.Count == 0 ? "No archived task definitions yet." :
                visibleArchives.Length == archives.Count ? $"{archives.Count:N0} archived definition(s) shown." :
                $"{visibleArchives.Length:N0} of {archives.Count:N0} archived definition(s) match \"{archiveSearch.Text.Trim()}\".";
            AutomationProperties.SetItemStatus(archiveSearchSummary, archiveSearchSummary.Text);
            string archiveFilter = archiveSearch.Text.Length > 0 ? " Search text filters only the visible archive list." : " No archive search filter is active.";
            AutomationProperties.SetItemStatus(archiveSearch, archiveSearchSummary.Text + archiveFilter);
            AutomationProperties.SetItemStatus(archiveIntro, archives.Count == 0
                ? "Archive and restore scope: no archived task definitions are in the draft. Archiving changes only the draft and never deletes task-local data."
                : $"Archive and restore scope: {archives.Count:N0} archived definition(s) in the draft; {visibleArchives.Length:N0} shown. Archiving and restoring change only the draft after confirmation and Save changes; task-local data is never deleted.");
            string archiveSearchState = archiveSearch.Text.Length > 0 ? "search text is active" : "search is empty";
            AutomationProperties.SetItemStatus(archiveSearchHeader,
                $"Archived task search heading: {visibleArchives.Length:N0} of {archives.Count:N0} archived definition(s) shown; {archiveSearchState}. Typing filters only the visible archive list.");
            updating = true;
            try
            {
                archiveList.ItemsSource = visibleArchives.Select(item => $"{item.Task.TaskName} · archived {item.ArchivedAt.LocalDateTime:g}" +
                    (item.Reason.Length == 0 ? "" : " · " + item.Reason)).ToArray();
                int index = keep is Guid id ? Array.FindIndex(visibleArchives, item => item.Id == id) : -1;
                archiveList.SelectedIndex = index >= 0 ? index : visibleArchives.Length > 0 ? 0 : -1;
            }
            finally { updating = false; }
            UpdateArchiveDetails();
        }

        void UpdateTemplateDetails()
        {
            var template = SelectedTemplate();
            if (template is null)
            {
                templateDetails.Text = "No recurring template matches the current search. Save a configured task as a template to define repeatable setup, resources and checklist defaults.";
                WorkspacePicker.SetActionState(createInstanceButton, false, "Create one explicit task instance from the selected template.", "Select a recurring template first.");
                WorkspacePicker.SetActionState(removeTemplateButton, false, "Remove the selected template draft after confirmation.", "Select a recurring template first.");
                AutomationProperties.SetItemStatus(createInstanceButton, "Create instance action unavailable: select a recurring template first. Draft-only action; no session starts.");
                AutomationProperties.SetItemStatus(removeTemplateButton, "Remove template action unavailable: select a recurring template first. Draft-only action; existing tasks stay unchanged.");
            }
            else
            {
                templateDetails.Text = TaskLibrary.FormatTemplate(template, activeDraft, DateTimeOffset.Now);
                WorkspacePicker.SetActionState(createInstanceButton, true, "Open the instance preview form for the selected template. No session is started automatically.", "");
                WorkspacePicker.SetActionState(removeTemplateButton, true, "Remove the selected template draft after confirmation. Existing tasks are unchanged.", "");
                AutomationProperties.SetItemStatus(createInstanceButton, $"Create instance action ready for {template.Name} · {template.Cadence}. Opens an explicit preview and edits only the draft; no session starts automatically.");
                AutomationProperties.SetItemStatus(removeTemplateButton, $"Remove template action ready for {template.Name}. Requires confirmation and edits only the draft; existing tasks stay unchanged.");
            }
            AutomationProperties.SetItemStatus(templateDetails, template is null ? "No recurring template selected." : $"Read-only recurring template preview for {template.Name}. Instances require explicit preview and Save changes; no session starts automatically.");
            AutomationProperties.SetItemStatus(templateList, template is null ? "No recurring template selected." : $"Recurring template {templateList.SelectedIndex + 1:N0} of {visibleTemplates.Length:N0}: {template.Name} · {template.Cadence}. Creating an instance is explicit and no session starts automatically.");
            AutomationProperties.SetItemStatus(templateButtons, template is null
                ? "Create instance and remove template actions are unavailable until a recurring template is selected. Draft-only actions; no session starts automatically."
                : $"Create instance and remove template actions are available for {template.Name} · {template.Cadence}. Both edit only the draft; creating an instance never starts a session automatically.");
            UpdateDirtyState();
        }

        void RefreshTemplateList(Guid? keepId = null)
        {
            Guid? keep = keepId ?? SelectedTemplate()?.Id;
            visibleTemplates = TaskLibrary.FilterTemplates(templates, templateSearch.Text);
            WorkspacePicker.SetActionState(clearTemplateSearch, templateSearch.Text.Length > 0,
                "Clear the recurring template search text and show every template.", "Template search is empty.");
            AutomationProperties.SetItemStatus(clearTemplateSearch, templateSearch.Text.Length > 0
                ? $"Clear action ready: {templateSearch.Text.Length:N0} template search character(s) active; clearing restores the full template list only."
                : "Clear action unavailable: template search is empty. No filtered template rows are hidden.");
            templateSearchSummary.Text = templates.Count == 0 ? "No recurring templates yet." :
                visibleTemplates.Length == templates.Count ? $"{templates.Count:N0} recurring template(s) shown." :
                $"{visibleTemplates.Length:N0} of {templates.Count:N0} recurring template(s) match \"{templateSearch.Text.Trim()}\".";
            AutomationProperties.SetItemStatus(templateSearchSummary, templateSearchSummary.Text);
            string templateFilter = templateSearch.Text.Length > 0 ? " Search text filters only the visible template list." : " No template search filter is active.";
            AutomationProperties.SetItemStatus(templateSearch, templateSearchSummary.Text + templateFilter);
            AutomationProperties.SetItemStatus(templateIntro, templates.Count == 0
                ? "Recurring templates scope: no recurring templates are in the draft. Creating an instance requires an explicit preview and never starts a session automatically."
                : $"Recurring templates scope: {templates.Count:N0} template(s) in the draft; {visibleTemplates.Length:N0} shown. Daily, Weekly and Monthly templates record explicit issue periods; creating an instance never starts a session automatically.");
            string templateSearchState = templateSearch.Text.Length > 0 ? "search text is active" : "search is empty";
            AutomationProperties.SetItemStatus(templateSearchHeader,
                $"Recurring template search heading: {visibleTemplates.Length:N0} of {templates.Count:N0} template(s) shown; {templateSearchState}. Typing filters only the visible template list.");
            updating = true;
            try
            {
                templateList.ItemsSource = visibleTemplates.Select(item => $"{item.Name} · {item.TaskName} · {item.Cadence} · {item.Tools.Length} resource(s) · {item.ChecklistItems.Length} checklist default(s)").ToArray();
                int index = keep is Guid id ? Array.FindIndex(visibleTemplates, item => item.Id == id) : -1;
                templateList.SelectedIndex = index >= 0 ? index : visibleTemplates.Length > 0 ? 0 : -1;
            }
            finally { updating = false; }
            UpdateTemplateDetails();
        }

        void RefreshTaskChoosers()
        {
            string? sourceKeep = SelectedSource()?.TaskName;
            string? targetKeep = SelectedTarget()?.TaskName;
            string[] names = activeDraft.Select(task => task.TaskName).ToArray();
            updating = true;
            try
            {
                sourceTaskCombo.ItemsSource = names;
                int sourceIndex = sourceKeep is null ? -1 : activeDraft.FindIndex(task => string.Equals(task.TaskName, sourceKeep, StringComparison.OrdinalIgnoreCase));
                sourceTaskCombo.SelectedIndex = sourceIndex >= 0 ? sourceIndex : names.Length > 0 ? 0 : -1;
                targetTaskCombo.ItemsSource = names;
                int targetIndex = targetKeep is null ? -1 : activeDraft.FindIndex(task => string.Equals(task.TaskName, targetKeep, StringComparison.OrdinalIgnoreCase));
                targetTaskCombo.SelectedIndex = targetIndex >= 0 ? targetIndex : names.Length > 0 ? 0 : -1;
            }
            finally { updating = false; }
        }

        void UpdateSetPreview()
        {
            var set = SelectedSet();
            var target = SelectedTarget();
            AutomationProperties.SetItemStatus(setList, set is null ? "No resource template set selected." : $"Resource template set {setList.SelectedIndex + 1:N0} of {visibleSets.Length:N0}: {set.Name} · {set.Tools.Length:N0} configured resource(s). Applying copies descriptors only into the draft.");
            AutomationProperties.SetItemStatus(setResources, resourceLabels.Length == 0 ? "No resource rows available for the selected set." : $"{setResources.SelectedItems.Count:N0} of {resourceLabels.Length:N0} resource row(s) selected. Ctrl and Shift select multiple rows; selecting updates only the read-only preview and never launches or attaches resources.");
            AutomationProperties.SetItemStatus(setResourcesHeader,
                resourceLabels.Length == 0 ? "Resource selection heading: no resource rows are available for the selected set." : $"Resource selection heading: {setResources.SelectedItems.Count:N0} of {resourceLabels.Length:N0} resource row(s) selected. Row selection updates only the read-only preview; nothing launches or attaches.");
            plannedUpdatedTask = null;
            plannedAdded = plannedSkipped = 0;
            if (set is null || target is null)
            {
                setPreview.Text = set is null
                    ? "No resource template set matches the current search. Save target task resources as a set first."
                    : "No target task definition is available.";
                WorkspacePicker.SetActionState(applyResourcesButton, false, "Copy selected resource descriptors into the target task draft.", set is null ? "Select a resource template set first." : "Select a target task first.");
                WorkspacePicker.SetActionState(saveSetButton, target is not null && target.Tools.Count > 0,
                    "Open the resource set form for the selected target task.",
                    target is null ? "Select a target task first." : "The selected target task has no configured resources to save.");
                WorkspacePicker.SetActionState(removeSetButton, set is not null, "Remove the selected resource set draft after confirmation.", "Select a resource template set first.");
                AutomationProperties.SetItemStatus(setPreview, set is null ? "No resource template set selected." : "No target task selected; preview only, nothing launched or saved.");
                AutomationProperties.SetItemStatus(saveSetButton, target is null
                    ? "Save resource set action unavailable: select a target task first. Draft-only form; nothing is launched or saved until Save changes."
                    : $"Save resource set action unavailable for {target.TaskName}: the target task has no configured resources to save. Draft-only action.");
                AutomationProperties.SetItemStatus(removeSetButton, set is null
                    ? "Remove resource set action unavailable: select a resource template set first. Draft-only action; existing tasks and resources stay unchanged."
                    : $"Remove resource set action ready for {set.Name}; requires confirmation and edits only the draft.");
                AutomationProperties.SetItemStatus(applyResourcesButton, set is null
                    ? "Copy selected resources unavailable: select a resource template set first. Nothing is launched, attached or saved."
                    : "Copy selected resources unavailable: select a target task first. Nothing is launched, attached or saved.");
                AutomationProperties.SetItemStatus(setListButtons, set is null
                    ? "Resource set actions unavailable until a set is selected. Saving or removing edits only the draft and launches nothing."
                    : $"Resource set actions are available for selected set {set.Name} and target {target?.TaskName ?? "none"}. Draft-only actions; nothing is launched or attached.");
                UpdateDirtyState();
                return;
            }
            int[] selected = setResources.SelectedItems.Cast<string>().Select(label => Array.IndexOf(resourceLabels, label))
                .Where(index => index >= 0).Distinct().OrderBy(index => index).ToArray();
            string preview = TaskLibrary.FormatResourceSet(set) + "\nTarget task:\n" + TaskLibrary.FormatTask(target);
            if (selected.Length == 0)
            {
                setPreview.Text = preview + "\nSelect one or more resource rows to preview copying them into the target task.";
                WorkspacePicker.SetActionState(applyResourcesButton, false, "Copy selected resource descriptors into the target task draft.", "Select at least one resource from the set first.");
            }
            else
            {
                string? problem = TaskLibrary.ApplyResourceSet(target, set, selected, out FocusTask? updated, out int added, out int skipped);
                if (problem is null && updated is not null)
                {
                    plannedUpdatedTask = updated;
                    plannedAdded = added;
                    plannedSkipped = skipped;
                    setPreview.Text = preview + $"\nPreview after copying: {added} resource(s) added, {skipped} already present.\n" + TaskLibrary.FormatTask(updated);
                    WorkspacePicker.SetActionState(applyResourcesButton, true, "Confirm copying selected descriptors into the target task draft. Nothing is launched or attached.", "");
                }
                else
                {
                    setPreview.Text = preview + "\nPreview: " + problem;
                    WorkspacePicker.SetActionState(applyResourcesButton, false, "Copy selected resource descriptors into the target task draft.", problem ?? "No resource can be copied.");
                }
            }
            WorkspacePicker.SetActionState(saveSetButton, target.Tools.Count > 0,
                "Open the resource set form for the selected target task.",
                "The selected target task has no configured resources to save.");
            WorkspacePicker.SetActionState(removeSetButton, true, "Remove the selected resource set draft after confirmation.", "");
            AutomationProperties.SetItemStatus(setPreview, plannedUpdatedTask is null
                ? $"Read-only resource-set preview for {set.Name} and target {target.TaskName} with a validation message. Copying changes only this draft until Save changes and never launches or attaches resources."
                : $"Read-only resource-set preview for {set.Name} and target {target.TaskName}: {plannedAdded} added, {plannedSkipped} skipped. Copying changes only this draft until Save changes and never launches or attaches resources.");
            AutomationProperties.SetItemStatus(saveSetButton, target.Tools.Count > 0
                ? $"Save resource set action ready for {target.TaskName} · {target.Tools.Count:N0} configured resource(s). Opens a preview form and edits only the draft."
                : $"Save resource set action unavailable for {target.TaskName}: the target task has no configured resources to save. Draft-only action.");
            AutomationProperties.SetItemStatus(removeSetButton, $"Remove resource set action ready for {set.Name}; requires confirmation and edits only the draft. Existing tasks and resources are unchanged.");
            AutomationProperties.SetItemStatus(setListButtons, $"Resource set actions are available for selected set {set.Name} and target {target.TaskName}. Draft-only actions; nothing is launched or attached.");
            AutomationProperties.SetItemStatus(applyResourcesButton, plannedUpdatedTask is null
                ? (selected.Length == 0 ? "Copy selected resources unavailable: select at least one resource row first. Draft-only preview; nothing is launched." : "Copy selected resources unavailable: review the validation message in the preview. Nothing is launched or saved.")
                : $"Copy selected resources ready: {plannedAdded:N0} resource(s) will be added and {plannedSkipped:N0} already present. Confirmation edits only the draft; nothing is launched or attached.");
            UpdateDirtyState();
        }

        void RefreshSetList(Guid? keepId = null)
        {
            Guid? keep = keepId ?? SelectedSet()?.Id;
            visibleSets = TaskLibrary.FilterResourceSets(resourceSets, setSearch.Text);
            WorkspacePicker.SetActionState(clearSetSearch, setSearch.Text.Length > 0,
                "Clear the resource template set search text and show every set.", "Resource set search is empty.");
            AutomationProperties.SetItemStatus(clearSetSearch, setSearch.Text.Length > 0
                ? $"Clear action ready: {setSearch.Text.Length:N0} resource set search character(s) active; clearing restores the full set list only."
                : "Clear action unavailable: resource set search is empty. No filtered set rows are hidden.");
            setSearchSummary.Text = resourceSets.Count == 0 ? "No resource template sets yet." :
                visibleSets.Length == resourceSets.Count ? $"{resourceSets.Count:N0} resource template set(s) shown." :
                $"{visibleSets.Length:N0} of {resourceSets.Count:N0} resource template set(s) match \"{setSearch.Text.Trim()}\".";
            AutomationProperties.SetItemStatus(setSearchSummary, setSearchSummary.Text);
            string setFilter = setSearch.Text.Length > 0 ? " Search text filters only the visible resource set list." : " No resource set search filter is active.";
            AutomationProperties.SetItemStatus(setSearch, setSearchSummary.Text + setFilter);
            AutomationProperties.SetItemStatus(setIntro, resourceSets.Count == 0
                ? "Resource template sets scope: no resource sets are in the draft. Applying a set copies descriptors only into the draft and never launches or attaches anything."
                : $"Resource template sets scope: {resourceSets.Count:N0} set(s) in the draft; {visibleSets.Length:N0} shown. Applying copies selected descriptors only into the draft and never launches, attaches or discovers resources.");
            string setSearchState = setSearch.Text.Length > 0 ? "search text is active" : "search is empty";
            AutomationProperties.SetItemStatus(setSearchHeader,
                $"Resource template set search heading: {visibleSets.Length:N0} of {resourceSets.Count:N0} set(s) shown; {setSearchState}. Typing filters only the visible set list.");
            updating = true;
            try
            {
                setList.ItemsSource = visibleSets.Select(item => $"{item.Name} · {item.Tools.Length} resource(s)").ToArray();
                int index = keep is Guid id ? Array.FindIndex(visibleSets, item => item.Id == id) : -1;
                setList.SelectedIndex = index >= 0 ? index : visibleSets.Length > 0 ? 0 : -1;
                var selectedSet = SelectedSet();
                resourceLabels = selectedSet?.Tools.Select((tool, position) => $"{position + 1}. {tool.Name} — {tool.Target} ({(tool.IsWebsite ? "website" : "desktop")})").ToArray() ?? Array.Empty<string>();
                setResources.ItemsSource = resourceLabels;
                setResources.SelectedItems.Clear();
                foreach (string label in resourceLabels) setResources.SelectedItems.Add(label);
            }
            finally { updating = false; }
            UpdateSetPreview();
        }

        void RefreshAll(Guid? keepArchiveId = null, Guid? keepTemplateId = null, Guid? keepSetId = null, string? keepActiveName = null)
        {
            RefreshActiveList(keepActiveName);
            RefreshArchiveList(keepArchiveId);
            RefreshTaskChoosers();
            RefreshTemplateList(keepTemplateId);
            RefreshSetList(keepSetId);
            UpdateDirtyState();
            UpdateTabStatus();
        }

        activeList.SelectionChanged += (_, _) => { if (!updating) UpdateActiveDetails(); };
        archiveSearch.TextChanged += (_, _) => { if (!updating) RefreshArchiveList(); };
        archiveList.SelectionChanged += (_, _) => { if (!updating) UpdateArchiveDetails(); };
        templateSearch.TextChanged += (_, _) => { if (!updating) RefreshTemplateList(); };
        templateList.SelectionChanged += (_, _) => { if (!updating) UpdateTemplateDetails(); };
        sourceTaskCombo.SelectionChanged += (_, _) => { if (!updating) UpdateDirtyState(); };
        targetTaskCombo.SelectionChanged += (_, _) => { if (!updating) UpdateSetPreview(); };
        tabs.SelectionChanged += (_, _) => { if (!updating) UpdateTabStatus(); };
        void RefreshSetSelection()
        {
            updating = true;
            try
            {
                var selectedSet = SelectedSet();
                resourceLabels = selectedSet?.Tools.Select((tool, position) => $"{position + 1}. {tool.Name} — {tool.Target} ({(tool.IsWebsite ? "website" : "desktop")})").ToArray() ?? Array.Empty<string>();
                setResources.ItemsSource = resourceLabels;
                setResources.SelectedItems.Clear();
                foreach (string label in resourceLabels) setResources.SelectedItems.Add(label);
            }
            finally { updating = false; }
            UpdateSetPreview();
        }

        setSearch.TextChanged += (_, _) => { if (!updating) RefreshSetList(); };
        setList.SelectionChanged += (_, _) => { if (!updating) RefreshSetSelection(); };
        setResources.SelectionChanged += (_, _) => { if (!updating) UpdateSetPreview(); };

        archiveTaskButton.Click += (_, _) =>
        {
            var task = SelectedActive();
            if (task is null) return;
            if (activeTaskName is not null && string.Equals(activeTaskName, task.TaskName, StringComparison.OrdinalIgnoreCase))
            {
                feedback.Text = "End the active session before archiving its task definition.";
                return;
            }
            if (activeDraft.Count <= 1)
            {
                feedback.Text = "Keep at least one active task definition in Contexts.csv. Create or restore another task first.";
                return;
            }
            if (!FocusDialog.Confirm(this, "Archive this task definition from the active Contexts.csv draft?\n\n" + TaskLibrary.FormatTask(task) +
                "\n" + store.TaskLocalDataSummary(task.TaskName) +
                "\n\nNothing is written until Save changes. No notebook, checkpoint, revision, checklist default, history or session is deleted or started.", "Archive task definition"))
                return;
            TaskArchivedTask? archived = TaskLibrary.CreateArchivedTask(Guid.NewGuid(), task, "", DateTimeOffset.Now, out string error);
            if (archived is null)
            {
                feedback.Text = error;
                return;
            }
            activeDraft.RemoveAt(activeList.SelectedIndex);
            pendingChecklists.Remove(task.TaskName);
            archives.Add(archived);
            RefreshAll(archived.Id);
            feedback.Text = "Added the task definition to the archive draft. Its task-local notebooks and history remain untouched. Choose Save changes to keep this.";
        };

        restoreButton.Click += (_, _) =>
        {
            var archived = SelectedArchive();
            if (archived is null) return;
            var conflict = TaskLibrary.RestoreConflict(archived, activeDraft);
            bool replaceExisting = false;
            string replacementName = archived.Task.TaskName;
            if (conflict is null)
            {
                if (!FocusDialog.Confirm(this, "Restore this archived task definition to the active Contexts.csv draft?\n\n" + TaskLibrary.FormatArchivedTask(archived) +
                    "\n\nIt will be appended as a new active definition at the end of the draft. Nothing is written until Save changes and no session starts.", "Restore archived task"))
                    return;
            }
            else
            {
                if (!ShowRestoreConflictForm(this, archived, conflict, TaskLibrary.UniqueTaskName(archived.Task.TaskName, activeDraft), out replaceExisting, out replacementName))
                    return;
                if (!replaceExisting)
                {
                    string candidateName = replacementName.Trim();
                    if (!TaskLibrary.ValidLabel(candidateName) || candidateName.Equals(TaskLibrary.ReservedTaskName, StringComparison.OrdinalIgnoreCase))
                    {
                        feedback.Text = "Enter a nonempty single-line task name that is not the reserved CSV header.";
                        return;
                    }
                    if (activeDraft.Any(task => string.Equals(task.TaskName, candidateName, StringComparison.OrdinalIgnoreCase)))
                    {
                        feedback.Text = "An active task already uses that restored name. Choose another unique name or replace the existing definition.";
                        return;
                    }
                    var renamed = new FocusTask(candidateName, archived.Task.Tools.Select(tool => tool with { }).ToArray(), archived.Task.Instructions, archived.Task.BrowserIcon);
                    if (!TaskLibrary.ValidTaskDefinition(renamed))
                    {
                        feedback.Text = "The renamed task definition cannot round-trip through the legacy CSV format.";
                        return;
                    }
                    activeDraft.Add(renamed);
                    archives.Remove(archived);
                    RefreshAll(keepActiveName: renamed.TaskName);
                    feedback.Text = "Restored the archived definition under the new task name in the draft. Existing task-local notebooks and history stay under the original task name and are not moved. Choose Save changes to keep this.";
                    return;
                }
                int replaceIndex = activeDraft.FindIndex(task => string.Equals(task.TaskName, archived.Task.TaskName, StringComparison.OrdinalIgnoreCase));
                if (replaceIndex < 0)
                {
                    feedback.Text = "The conflicting active task changed. Preview restore again.";
                    return;
                }
                activeDraft[replaceIndex] = CopyTask(archived.Task);
                pendingChecklists.Remove(archived.Task.TaskName);
                archives.Remove(archived);
                RefreshAll(keepActiveName: archived.Task.TaskName);
                feedback.Text = "Replaced the conflicting active task definition in the draft with the archived definition. Its task-local notebooks, history and session state stay unchanged. Choose Save changes to keep this.";
                return;
            }
            activeDraft.Add(CopyTask(archived.Task));
            archives.Remove(archived);
            RefreshAll(keepActiveName: archived.Task.TaskName);
            feedback.Text = "Restored the archived task definition to the draft. Its task-local notebooks, checkpoints, revisions and history were never deleted. Choose Save changes to keep this.";
        };

        deleteArchivedButton.Click += (_, _) =>
        {
            var archived = SelectedArchive();
            if (archived is null) return;
            if (!FocusDialog.Confirm(this, "Remove only this archive entry?\n\n" + archived.Task.TaskName +
                "\n\nThis does not delete associated task-local notebooks, checkpoints, revisions, checklist defaults or history. Choose Save changes to keep the removal.", "Remove archived task entry"))
                return;
            archives.Remove(archived);
            RefreshAll();
            feedback.Text = "Removed the archive entry from the draft. Associated task-local data was not deleted. Choose Save changes to keep this.";
        };

        saveTemplateButton.Click += (_, _) =>
        {
            var task = SelectedSource();
            if (task is null) return;
            TaskLibraryTemplate? created = ShowTemplateForm(this, task, store, templates.Select(item => item.Name));
            if (created is null) return;
            templates.Add(created);
            RefreshAll(keepTemplateId: created.Id);
            feedback.Text = "Added the recurring template to the draft with its resources and checklist defaults. No task or session was created. Choose Save changes to keep this.";
        };

        createInstanceButton.Click += (_, _) =>
        {
            var template = SelectedTemplate();
            if (template is null) return;
            DateTimeOffset now = DateTimeOffset.Now;
            if (!ShowInstanceForm(this, template, activeDraft, now, out TaskLibraryTemplate? updatedTemplate, out FocusTask? createdTask) ||
                updatedTemplate is null || createdTask is null)
                return;
            int index = templates.FindIndex(item => item.Id == template.Id);
            if (index >= 0) templates[index] = updatedTemplate;
            activeDraft.Add(createdTask);
            if (template.ChecklistItems.Length > 0)
                pendingChecklists[createdTask.TaskName] = template.ChecklistItems.Select(item => item).ToArray();
            RefreshAll(keepTemplateId: template.Id, keepActiveName: createdTask.TaskName);
            feedback.Text = "Added one explicit task instance to the draft. No session starts, no history or private notes are copied, and checklist defaults are stored unchecked when you choose Save changes.";
        };

        removeTemplateButton.Click += (_, _) =>
        {
            var template = SelectedTemplate();
            if (template is null) return;
            if (!FocusDialog.Confirm(this, "Remove this recurring template draft?\n\n" + template.Name +
                "\n\nExisting tasks, sessions, notebooks, history and issued task definitions are not changed. Choose Save changes to keep this.", "Remove recurring template"))
                return;
            templates.Remove(template);
            RefreshAll();
            feedback.Text = "Removed the recurring template from the draft. Existing tasks are unchanged. Choose Save changes to keep this.";
        };

        saveSetButton.Click += (_, _) =>
        {
            var target = SelectedTarget();
            if (target is null) return;
            TaskLibraryResourceSet? created = ShowResourceSetForm(this, target, resourceSets.Select(item => item.Name));
            if (created is null) return;
            resourceSets.Add(created);
            RefreshAll(keepSetId: created.Id);
            feedback.Text = "Added the resource template set to the draft. It copied descriptors only and launched or attached nothing. Choose Save changes to keep this.";
        };

        applyResourcesButton.Click += (_, _) =>
        {
            var set = SelectedSet();
            var target = SelectedTarget();
            if (set is null || target is null || plannedUpdatedTask is null) return;
            if (!FocusDialog.Confirm(this, $"Copy {plannedAdded} selected resource(s) into the target task definition draft?\n\n{plannedAdded} added, {plannedSkipped} already present.\n\n" +
                TaskLibrary.FormatTask(plannedUpdatedTask) + "\n\nNothing is launched, attached, discovered or saved until Save changes.", "Copy resource template set"))
                return;
            int index = activeDraft.FindIndex(task => string.Equals(task.TaskName, target.TaskName, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                feedback.Text = "The target task definition changed. Select the target again.";
                return;
            }
            activeDraft[index] = CopyTask(plannedUpdatedTask);
            RefreshAll(keepActiveName: target.TaskName);
            feedback.Text = $"Copied {plannedAdded} resource descriptor(s) into the target task draft; {plannedSkipped} duplicate(s) were skipped. Nothing was launched or attached. Choose Save changes to keep this.";
        };

        removeSetButton.Click += (_, _) =>
        {
            var set = SelectedSet();
            if (set is null) return;
            if (!FocusDialog.Confirm(this, "Remove this resource template set draft?\n\n" + set.Name +
                "\n\nExisting tasks and their resources are not changed. Choose Save changes to keep this.", "Remove resource template set"))
                return;
            resourceSets.Remove(set);
            RefreshAll();
            feedback.Text = "Removed the resource template set from the draft. Existing tasks are unchanged. Choose Save changes to keep this.";
        };

        saveChanges.Click += (_, _) =>
        {
            var updatedLibrary = CurrentLibrary();
            bool taskChanged = !ActiveTasksEqual();
            bool libraryChanged = !TaskLibrary.SameDeck(originalLibrary, updatedLibrary);
            if (!taskChanged && !libraryChanged && pendingChecklists.Count == 0)
            {
                feedback.Text = "No changes to save.";
                return;
            }
            if (activeDraft.Count == 0)
            {
                feedback.Text = "Keep at least one active task definition in Contexts.csv before saving.";
                return;
            }
            if (!updatedLibrary.IsValid)
            {
                feedback.Text = "One or more task library entries are invalid. Review names, resources and notes before saving.";
                return;
            }
            string serialized;
            try
            {
                serialized = FocusTasks.Serialize(activeDraft);
            }
            catch (FormatException exception)
            {
                feedback.Text = "The active task definitions cannot be written to the legacy CSV: " + exception.Message;
                return;
            }
            if (taskChanged)
            {
                string? problem = FocusTasks.SaveConfiguration(configPath, originalCsv, serialized);
                if (problem is not null)
                {
                    feedback.Text = "Could not save task definitions: " + problem;
                    return;
                }
            }
            if (libraryChanged)
            {
                try
                {
                    store.SaveTaskLibrary(originalLibrary, updatedLibrary);
                }
                catch (Exception exception)
                {
                    feedback.Text = (taskChanged ? "Task definitions were saved, but the task library could not be saved: " : "Could not save the task library: ") + exception.Message;
                    return;
                }
            }
            var warnings = new List<string>();
            foreach (var pair in pendingChecklists)
            {
                if (!activeDraft.Any(task => string.Equals(task.TaskName, pair.Key, StringComparison.OrdinalIgnoreCase))) continue;
                try
                {
                    store.SaveTemplate(pair.Key, FocusCompanion.ParseSteps(string.Join("\n", pair.Value)));
                }
                catch (Exception exception)
                {
                    warnings.Add(pair.Key + ": " + exception.Message);
                }
            }
            CompletionMessage = "Saved task library changes. Active tasks: " + activeDraft.Count.ToString("N0", CultureInfo.InvariantCulture) +
                " · archived: " + archives.Count.ToString("N0", CultureInfo.InvariantCulture) +
                " · recurring templates: " + templates.Count.ToString("N0", CultureInfo.InvariantCulture) +
                " · resource sets: " + resourceSets.Count.ToString("N0", CultureInfo.InvariantCulture) + "." +
                (warnings.Count == 0 ? " No session, notebook, history or resource was launched or changed." : " Checklist default warnings: " + string.Join(" | ", warnings));
            DialogResult = true;
        };

        Loaded += (_, _) => activeList.Focus();
        RefreshAll();
    }

    private static void ConfigureForm(Window dialog, string title, string description, out StackPanel panel, double width)
    {
        dialog.Title = title;
        dialog.Width = width;
        dialog.MinWidth = 360;
        dialog.MaxHeight = SystemParameters.WorkArea.Height;
        dialog.SizeToContent = SizeToContent.Height;
        dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        panel = new StackPanel();
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(title, "List", description), panel);
    }

    private static WrapPanel AddFormActions(Window dialog)
    {
        var root = (DockPanel)dialog.Content;
        var actions = WorkspaceDialog.Actions();
        root.Children.Insert(root.Children.Count - 1, WorkspaceDialog.Band(actions, Dock.Bottom));
        return actions;
    }

    private static TaskLibraryTemplate? ShowTemplateForm(Window owner, FocusTask task, FocusLocalStore store, IEnumerable<string> existingNames)
    {
        var dialog = new Window();
        ConfigureForm(dialog, "Save recurring task template",
            "Save an explicit reusable task setup with cadence and checklist defaults. Existing resources and instructions are copied as plain descriptors; no session, history, completion, private notes or consent is included and nothing is launched.",
            out var panel, 660);
        panel.Children.Add(new TextBlock { Text = TaskLibrary.FormatTask(task), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        panel.Children.Add(new Label { Content = "Template name" });
        var nameBox = new TextBox { Text = task.TaskName + " template", Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(nameBox, "Recurring template name");
        AutomationProperties.SetHelpText(nameBox, "Visible name for this recurring setup. It must be unique and single-line.");
        panel.Children.Add(nameBox);
        panel.Children.Add(new Label { Content = "Cadence label (never creates sessions automatically)" });
        var cadenceBox = new ComboBox { ItemsSource = TaskLibrary.Cadences, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 170, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(cadenceBox, "Recurring template cadence");
        AutomationProperties.SetHelpText(cadenceBox, "Manual, Daily, Weekly or Monthly. Daily, Weekly and Monthly record an explicit issue period per created instance to avoid duplicates; nothing is scheduled or started automatically.");
        panel.Children.Add(cadenceBox);
        panel.Children.Add(new Label { Content = "Checklist defaults (one item per line, stored unchecked; optional)" });
        var checklistBox = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 82, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(checklistBox, "Recurring template checklist defaults");
        AutomationProperties.SetHelpText(checklistBox, "Each nonempty line becomes an unchecked reusable checklist item for new instances. Completion marks are never stored.");
        panel.Children.Add(checklistBox);
        string checklistNote = "Checklist defaults are stored unchecked as reusable task checklist defaults when an instance is saved.";
        try
        {
            var existing = store.LoadTemplate(task.TaskName);
            checklistBox.Text = string.Join(Environment.NewLine, existing.Select(step => step.Text));
        }
        catch (Exception exception)
        {
            checklistNote += " Existing task checklist defaults could not be loaded: " + exception.Message;
        }
        panel.Children.Add(new TextBlock { Text = checklistNote, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetName(issue, "Recurring template validation feedback");
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        TaskLibraryTemplate? result = null;
        var actions = AddFormActions(dialog);
        var save = WorkspacePicker.ActionButton(actions, "Add template to draft", "Save");
        AutomationProperties.SetHelpText(save, "Validate and add this template to the task library draft. Nothing is written to disk until Save changes in the task library window.");
        save.Click += (_, _) =>
        {
            string label = nameBox.Text.Trim();
            if (existingNames.Any(name => string.Equals(name, label, StringComparison.OrdinalIgnoreCase)))
            {
                issue.Text = "A recurring template already uses this name. Choose a distinct name.";
                return;
            }
            string[] items = checklistBox.Text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            TaskLibraryTemplate? built = TaskLibrary.CreateTemplate(Guid.NewGuid(), label, task, items,
                cadenceBox.SelectedItem as string, DateTimeOffset.Now, out string error);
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
        dialog.Loaded += (_, _) => nameBox.Focus();
        if (WorkspaceDialog.Show(dialog, owner) != true) return null;
        return result;
    }

    private static bool ShowInstanceForm(Window owner, TaskLibraryTemplate template, IReadOnlyList<FocusTask> existing, DateTimeOffset at,
        out TaskLibraryTemplate? updatedTemplate, out FocusTask? createdTask)
    {
        updatedTemplate = null;
        createdTask = null;
        TaskLibraryTemplate? resultTemplate = null;
        FocusTask? resultTask = null;
        var dialog = new Window();
        ConfigureForm(dialog, "Create task instance from recurring template",
            "Preview one new task definition from this template. No session starts, no history or private notes are copied, and duplicate active names or already-issued recurring periods are rejected. Nothing is written until Save changes in the task library window.",
            out var panel, 680);
        panel.Children.Add(new Label { Content = "Instance task name" });
        var nameBox = new TextBox { Text = template.TaskName, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(nameBox, "New task instance name");
        AutomationProperties.SetHelpText(nameBox, "Task name for this one explicit instance. Defaults to the template task name and must be unique among active tasks.");
        panel.Children.Add(nameBox);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 180, MaxHeight = 260,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 4, 0, 4)
        };
        AutomationProperties.SetName(preview, "Recurring template instance preview");
        AutomationProperties.SetHelpText(preview, "Read-only preview of the instance task name, period key, duplicate checks, instructions, resources and unchecked checklist defaults.");
        panel.Children.Add(preview);
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetName(issue, "Task instance validation feedback");
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        void RefreshPreview()
        {
            string? problem = TaskLibrary.InstanceProblem(template, existing, nameBox.Text, at, out string periodKey);
            string name = string.IsNullOrWhiteSpace(nameBox.Text) ? template.TaskName : nameBox.Text.Trim();
            FocusTask candidate = TaskLibrary.InstanceFromTemplate(template, name);
            preview.Text = $"Template: {template.Name}\nCadence: {template.Cadence}" +
                (periodKey.Length == 0 ? " (manual; no period tracking)" : $" · period {periodKey}") + "\n" +
                TaskLibrary.FormatTask(candidate) +
                $"Checklist defaults ({template.ChecklistItems.Length}):\n" +
                (template.ChecklistItems.Length == 0 ? "  (none)" : string.Join("\n", template.ChecklistItems.Select(item => "  ☐ " + item))) + "\n\n" +
                (problem is null
                    ? "Ready to add one explicit task definition to the draft. Save changes in the task library window to keep it; no session starts and no history, completion, notebook or consent is copied."
                    : "Cannot create instance: " + problem);
            issue.Text = problem ?? "";
            resultTemplate = problem is null ? TaskLibrary.MarkPeriodUsed(template, at) : null;
            resultTask = problem is null ? candidate : null;
        }
        nameBox.TextChanged += (_, _) => RefreshPreview();
        RefreshPreview();
        var actions = AddFormActions(dialog);
        var save = WorkspacePicker.ActionButton(actions, "Add instance to draft", "Add");
        AutomationProperties.SetHelpText(save, "Validate this explicit instance and add it to the task library draft. Nothing is written until Save changes and no session starts.");
        save.Click += (_, _) =>
        {
            RefreshPreview();
            if (resultTask is null || resultTemplate is null)
            {
                if (issue.Text.Length == 0) issue.Text = "This instance cannot be created. Review the task name and period conflict.";
                return;
            }
            dialog.DialogResult = true;
        };
        var cancel = WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false);
        cancel.IsCancel = true;
        dialog.Loaded += (_, _) => nameBox.Focus();
        bool accepted = WorkspaceDialog.Show(dialog, owner) == true && resultTask is not null && resultTemplate is not null;
        if (accepted)
        {
            updatedTemplate = resultTemplate;
            createdTask = resultTask;
        }
        return accepted;
    }

    private static TaskLibraryResourceSet? ShowResourceSetForm(Window owner, FocusTask task, IEnumerable<string> existingNames)
    {
        var dialog = new Window();
        ConfigureForm(dialog, "Save resource template set",
            "Choose a name and the configured resource descriptors to store as a reusable set. Saving and later applying a set copies descriptors only; it never launches, attaches, discovers or opens a resource.",
            out var panel, 640);
        panel.Children.Add(new TextBlock { Text = TaskLibrary.FormatTask(task), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        panel.Children.Add(new Label { Content = "Resource set name" });
        var nameBox = new TextBox { Text = task.TaskName + " resources", Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(nameBox, "Resource template set name");
        AutomationProperties.SetHelpText(nameBox, "Visible unique name for this reusable resource set.");
        panel.Children.Add(nameBox);
        panel.Children.Add(new Label { Content = "Resources to include" });
        var checks = new List<(CheckBox Box, FocusTool Tool)>();
        foreach (var tool in task.Tools)
        {
            var box = new CheckBox
            {
                Content = $"{tool.Name} — {tool.Target} ({(tool.IsWebsite ? "website" : "desktop")})",
                IsChecked = true, Margin = new Thickness(0, 2, 0, 2), HorizontalContentAlignment = HorizontalAlignment.Left,
                ToolTip = "Include this configured resource descriptor in the set. Including it never launches or attaches it."
            };
            AutomationProperties.SetName(box, "Include resource " + tool.Name);
            AutomationProperties.SetHelpText(box, "Include this configured resource descriptor in the reusable set. Applying the set later only copies selected descriptors.");
            panel.Children.Add(box);
            checks.Add((box, tool));
        }
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetName(issue, "Resource template set validation feedback");
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        TaskLibraryResourceSet? result = null;
        var actions = AddFormActions(dialog);
        var save = WorkspacePicker.ActionButton(actions, "Add set to draft", "Save");
        AutomationProperties.SetHelpText(save, "Validate and add this resource set to the task library draft. Nothing is saved until Save changes.");
        save.Click += (_, _) =>
        {
            string label = nameBox.Text.Trim();
            if (existingNames.Any(name => string.Equals(name, label, StringComparison.OrdinalIgnoreCase)))
            {
                issue.Text = "A resource template set already uses this name. Choose a distinct name.";
                return;
            }
            FocusTool[] selected = checks.Where(pair => pair.Box.IsChecked == true).Select(pair => pair.Tool).ToArray();
            TaskLibraryResourceSet? built = TaskLibrary.CreateResourceSet(Guid.NewGuid(), label, selected, DateTimeOffset.Now, out string error);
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
        dialog.Loaded += (_, _) => nameBox.Focus();
        if (WorkspaceDialog.Show(dialog, owner) != true) return null;
        return result;
    }

    private static bool ShowRestoreConflictForm(Window owner, TaskArchivedTask archive, FocusTask conflict, string suggestedName,
        out bool replaceExisting, out string replacementName)
    {
        replaceExisting = false;
        replacementName = suggestedName;
        bool resultReplace = false;
        string resultName = suggestedName;
        var dialog = new Window();
        ConfigureForm(dialog, "Restore archived task with name conflict",
            "An active task already uses the archived task name. Choose either an explicit new name that does not conflict, or replace the active task definition. Task-local notebooks, checkpoints, revisions, checklist defaults and history are never moved or deleted by either choice.",
            out var panel, 680);
        panel.Children.Add(new TextBlock { Text = "Archived definition:\n" + TaskLibrary.FormatArchivedTask(archive), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        panel.Children.Add(new TextBlock { Text = "Conflicting active definition:\n" + TaskLibrary.FormatTask(conflict), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        panel.Children.Add(new Label { Content = "New task name (when restoring as a new definition)" });
        var nameBox = new TextBox { Text = suggestedName, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(nameBox, "New task name for restored archived definition");
        AutomationProperties.SetHelpText(nameBox, "Unique active task name used when restoring the archived definition without replacing the conflicting task. Associated task-local notebooks and history stay under the original name.");
        panel.Children.Add(nameBox);
        var issue = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetName(issue, "Restore conflict validation feedback");
        AutomationProperties.SetLiveSetting(issue, AutomationLiveSetting.Polite);
        panel.Children.Add(issue);
        var actions = AddFormActions(dialog);
        var asNew = WorkspacePicker.ActionButton(actions, "Restore as new task name", "Add");
        AutomationProperties.SetHelpText(asNew, "Restore the archived definition using the new unique task name. This appends a draft task and does not move existing task-local notebooks or history.");
        var replace = WorkspacePicker.ActionButton(actions, "Replace existing definition…", "Edit");
        AutomationProperties.SetHelpText(replace, "Replace the conflicting active task definition draft with the archived definition after confirmation. Its position and task-local data are retained.");
        var cancel = WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false);
        cancel.IsCancel = true;
        asNew.Click += (_, _) =>
        {
            string trimmed = nameBox.Text.Trim();
            if (!TaskLibrary.ValidLabel(trimmed) || trimmed.Equals(TaskLibrary.ReservedTaskName, StringComparison.OrdinalIgnoreCase))
            {
                issue.Text = "Enter a nonempty single-line task name that is not the reserved CSV header.";
                return;
            }
            if (conflict.TaskName.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
            {
                issue.Text = "Choose a different name or use Replace existing definition.";
                return;
            }
            var candidate = new FocusTask(trimmed, archive.Task.Tools.Select(tool => tool with { }).ToArray(), archive.Task.Instructions, archive.Task.BrowserIcon);
            if (!TaskLibrary.ValidTaskDefinition(candidate))
            {
                issue.Text = "This restored task name and definition cannot round-trip through the legacy CSV format.";
                return;
            }
            resultReplace = false;
            resultName = trimmed;
            dialog.DialogResult = true;
        };
        replace.Click += (_, _) =>
        {
            if (!FocusDialog.Confirm(dialog, "Replace the existing active task definition with the archived definition?\n\nExisting task-local notebooks, checkpoints, revisions, checklist defaults and history stay in place and are not deleted or moved. Choose Save changes in the task library window to keep this.", "Replace active task definition"))
                return;
            resultReplace = true;
            resultName = archive.Task.TaskName;
            dialog.DialogResult = true;
        };
        dialog.Loaded += (_, _) => nameBox.Focus();
        bool restored = WorkspaceDialog.Show(dialog, owner) == true;
        if (restored)
        {
            replaceExisting = resultReplace;
            replacementName = resultName;
        }
        return restored;
    }
}
