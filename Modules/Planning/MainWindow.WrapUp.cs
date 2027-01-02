using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Opens explicit parked-thought grouping, search and copy-to-task actions.</summary>
    private void ShowParkingTriage()
    {
        if (activeTask is null || closing)
            return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        var items = ParkingTriage.Parse(companion.Parked).ToList();
        var selectedIds = new HashSet<string>(StringComparer.Ordinal);
        var destinations = tasks.Where(task => !string.Equals(task.TaskName, taskName, StringComparison.OrdinalIgnoreCase))
            .Select(task => task.TaskName).Distinct(StringComparer.Ordinal).ToArray();
        var dialog = WriterDialog("Parking lot triage",
            "Group parked items as an idea, follow-up, distraction or future task. Search and promotion keep the original text and task identity. Categories are hidden Markdown comments; Save writes only this task's parking lot. Nothing is sent automatically.", out var panel, 720);
        panel.Children.Add(new TextBlock { Text = "Saved parking items", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var searchBox = new TextBox { Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(searchBox, "Search parked items");
        AutomationProperties.SetHelpText(searchBox, "Filter parked items by literal words. Search also matches a chosen category.");
        panel.Children.Add(searchBox);
        var filter = new ComboBox { ItemsSource = ParkingTriage.FilterChoices, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(filter, "Parking group filter");
        AutomationProperties.SetHelpText(filter, "Show all items, one chosen group or unsorted items only.");
        panel.Children.Add(filter);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        var itemsHost = new StackPanel();
        panel.Children.Add(new ScrollViewer { Content = itemsHost, MaxHeight = 270, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        panel.Children.Add(new TextBlock
        {
            Text = "Categories are optional. Select items to copy them to another configured task; source items stay unchanged and each copy has a source link.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 4)
        });
        var destination = new ComboBox
        {
            ItemsSource = destinations, SelectedIndex = destinations.Length > 0 ? 0 : -1,
            IsEnabled = destinations.Length > 0, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(destination, "Destination task for copied parked items");
        AutomationProperties.SetHelpText(destination, destinations.Length > 0
            ? "Choose another configured task. Copy adds selected items to its parking lot only."
            : "No other configured task is available as a destination.");
        panel.Children.Add(destination);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        Action updateActions = () => { };
        string SummaryText()
        {
            var visibleItems = ParkingTriage.Filter(items, searchBox.Text, filter.SelectedItem as string);
            if (items.Count == 0)
                return "Parking lot is empty. Park a thought first.";
            return $"{visibleItems.Length:N0} of {items.Count:N0} parked item(s) shown.";
        }
        void RebuildRows()
        {
            itemsHost.Children.Clear();
            var visibleItems = ParkingTriage.Filter(items, searchBox.Text, filter.SelectedItem as string);
            summary.Text = SummaryText();
            if (visibleItems.Length == 0)
            {
                itemsHost.Children.Add(new TextBlock
                {
                    Text = items.Count == 0 ? "No parked items are saved for this task." : "No parked items match this search or group.",
                    TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6)
                });
                updateActions();
                return;
            }
            foreach (var visible in visibleItems)
            {
                var item = visible;
                var row = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                var header = new DockPanel { LastChildFill = true };
                var select = new CheckBox
                {
                    Content = "Select for copy", IsChecked = selectedIds.Contains(item.Id), Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Top
                };
                AutomationProperties.SetName(select, "Select parked item for copy: " + item.Text);
                AutomationProperties.SetHelpText(select, "Selected items can be copied to the destination task with an explicit source link.");
                select.Checked += (_, _) => { selectedIds.Add(item.Id); updateActions(); };
                select.Unchecked += (_, _) => { selectedIds.Remove(item.Id); updateActions(); };
                DockPanel.SetDock(select, Dock.Left);
                header.Children.Add(select);
                var group = new ComboBox
                {
                    ItemsSource = new[] { "Unsorted" }.Concat(ParkingTriage.Categories).ToArray(),
                    SelectedIndex = Array.IndexOf(ParkingTriage.Categories, item.Category) + 1,
                    Width = 132, HorizontalAlignment = HorizontalAlignment.Right
                };
                AutomationProperties.SetName(group, "Parking group for item " + (items.FindIndex(candidate => candidate.Id == item.Id) + 1));
                AutomationProperties.SetHelpText(group, "Choose Idea, Follow-up, Distraction or Future task. Unsorted keeps the item untagged.");
                var itemLabel = new TextBlock
                {
                    Text = (item.IsCategorized ? "[" + item.Category + "] " : "") + item.Text,
                    TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0)
                };
                group.SelectionChanged += (_, _) =>
                {
                    int index = items.FindIndex(candidate => candidate.Id == item.Id);
                    if (index < 0)
                        return;
                    string category = group.SelectedIndex > 0 ? ParkingTriage.Categories[group.SelectedIndex - 1] : "";
                    items[index] = ParkingTriage.SetCategory(items[index], category);
                    itemLabel.Text = (items[index].IsCategorized ? "[" + items[index].Category + "] " : "") + items[index].Text;
                    summary.Text = SummaryText();
                    if (filter.SelectedIndex > 0)
                        dialog.Dispatcher.BeginInvoke(new Action(RebuildRows), DispatcherPriority.Background);
                    updateActions();
                };
                DockPanel.SetDock(group, Dock.Right);
                header.Children.Add(group);
                row.Children.Add(header);
                row.Children.Add(itemLabel);
                itemsHost.Children.Add(row);
            }
            updateActions();
        }
        var actions = WriterActions(dialog);
        var copySelected = WorkspacePicker.Action(actions, "Copy selected to destination", "Copy", () =>
        {
            if (activeTask?.TaskName != taskName || closing)
                return;
            if (!TaskHandoff.TryResolveDestination(taskName, destination.SelectedItem as string,
                    tasks.Select(task => task.TaskName), out string resolved, out string destinationError))
            {
                status.Text = destinationError;
                return;
            }
            var selected = items.Where(item => selectedIds.Contains(item.Id)).ToArray();
            if (selected.Length == 0)
            {
                status.Text = "Select at least one parked item first.";
                return;
            }
            if (!FocusDialog.Confirm(dialog,
                    $"Copy {selected.Length} parked item(s) from \"{taskName}\" to \"{resolved}\"?\n\nThe source task remains unchanged. Each copy includes a source link and is marked Future task.",
                    "Copy parked ideas"))
                return;
            try
            {
                var existing = focusStore.LoadTaskCheckpoint(resolved);
                string existingParked = existing?.Parked ?? "";
                if (!TaskHandoff.TryCopyParkedItems(existingParked, taskName, selected, out string updatedParked,
                        out int copied, out string copyError))
                {
                    status.Text = copyError;
                    return;
                }
                var updated = existing is null
                    ? new FocusTaskCheckpoint(FocusProgress.Empty, Array.Empty<FocusStep>(), updatedParked) { Notebook = "" }
                    : existing with { Parked = updatedParked };
                string? warning = focusStore.SaveTaskCheckpoint(resolved, updated);
                status.Text = $"Copied {copied} item(s) to \"{resolved}\" parking lot with a source link. Source task \"{taskName}\" stayed unchanged." +
                    (warning is null ? "" : " " + warning);
                RecordTimeline($"Copied {copied} parked item(s) to task \"{resolved}\"");
            }
            catch (Exception error)
            {
                status.Text = "Could not copy parked ideas: " + error.Message;
            }
        });
        var save = WorkspacePicker.Action(actions, "Save parking lot", "Save", () =>
        {
            if (items.Count == 0)
                return;
            dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        updateActions = () =>
        {
            bool hasDestination = destinations.Length > 0 && destination.SelectedIndex >= 0;
            bool hasSelection = items.Any(item => selectedIds.Contains(item.Id));
            WorkspacePicker.SetActionState(copySelected, items.Count > 0 && hasSelection && hasDestination,
                "Copy selected parked ideas to the chosen task. Source items stay unchanged.",
                items.Count == 0 ? "Parking lot is empty." :
                !hasSelection ? "Select at least one parked item first." :
                !hasDestination ? "No other configured task is available as a destination." : "");
            WorkspacePicker.SetActionState(save, items.Count > 0,
                "Save categorized parking items for this task. Original text is kept.",
                "Parking lot is empty; nothing to save.");
        };
        searchBox.TextChanged += (_, _) => RebuildRows();
        filter.SelectionChanged += (_, _) => RebuildRows();
        destination.SelectionChanged += (_, _) => updateActions();
        dialog.Loaded += (_, _) => { RebuildRows(); searchBox.Focus(); };
        if (WorkspaceDialog.Show(dialog, this) != true)
            return;
        if (closing || session != focusSessionId || activeTask?.TaskName != taskName)
            return;
        string updatedParked = ParkingTriage.Serialize(items);
        if (string.Equals(updatedParked, companion.Parked, StringComparison.Ordinal))
            return;
        int parkedCount = ParkingTriage.Parse(updatedParked).Length;
        companion = companion with { Parked = updatedParked };
        RecordTimeline($"Parking lot triaged · {parkedCount} item(s) retained");
        SaveTaskCheckpoint();
        RefreshSessionIndicators();
    }

    /// <summary>Opens task handoff summary, resume-note saving and explicit parked-idea copying.</summary>
    private void ShowTaskHandoff()
    {
        if (activeTask is null || closing)
            return;
        string taskName = activeTask.TaskName;
        string summary = TaskHandoff.BuildTransitionSummary(taskName, progress, companion);
        var parked = ParkingTriage.Parse(companion.Parked);
        var selectedIds = new HashSet<string>(StringComparer.Ordinal);
        var destinations = tasks.Where(task => !string.Equals(task.TaskName, taskName, StringComparison.OrdinalIgnoreCase))
            .Select(task => task.TaskName).Distinct(StringComparer.Ordinal).ToArray();
        string? savedNote = null;
        string loadFeedback = "";
        try
        {
            savedNote = focusStore.LoadHandoff(taskName)?.Text;
        }
        catch (Exception error)
        {
            loadFeedback = "Could not load the saved resume note: " + error.Message;
        }
        var dialog = WriterDialog("Task handoff",
            "Prepare a switch to another task. The summary uses accepted local progress, checklist, plan and note counts. Save a resume note for this task or copy explicitly selected parked ideas to another configured task. Nothing starts automatically and the source task stays unchanged.", out var panel, 720);
        panel.Children.Add(new TextBlock { Text = "Transition summary", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var summaryView = new TextBox
        {
            Text = summary, IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinHeight = 150, MaxHeight = 230, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 10)
        };
        AutomationProperties.SetName(summaryView, "Task handoff transition summary");
        AutomationProperties.SetHelpText(summaryView, "Read-only summary of accepted progress, checklist, next action, plan and saved note counts.");
        panel.Children.Add(summaryView);
        panel.Children.Add(new TextBlock { Text = "Resume note for this task", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var resumeNote = new TextBox
        {
            Text = savedNote ?? "", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinHeight = 84, MaxHeight = 180, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 4)
        };
        AutomationProperties.SetName(resumeNote, "Resume note for task " + taskName);
        AutomationProperties.SetHelpText(resumeNote, "Text to save for a future session. It never includes the parking lot automatically.");
        panel.Children.Add(resumeNote);
        if (loadFeedback.Length > 0)
            panel.Children.Add(new TextBlock { Text = loadFeedback, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
        panel.Children.Add(new TextBlock
        {
            Text = "Copy selected parked ideas (optional)", FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 10, 0, 4)
        });
        if (parked.Length == 0)
        {
            panel.Children.Add(new TextBlock { Text = "No parked items are saved for this task.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        }
        else
        {
            var parkedPanel = new StackPanel();
            foreach (var entry in parked)
            {
                var item = entry;
                var select = new CheckBox
                {
                    IsChecked = false, Margin = new Thickness(0, 0, 0, 6),
                    Content = new TextBlock
                    {
                        Text = (item.IsCategorized ? "[" + item.Category + "] " : "") + item.Text,
                        TextWrapping = TextWrapping.Wrap
                    }
                };
                AutomationProperties.SetName(select, "Select parked item for handoff copy: " + item.Text);
                select.Checked += (_, _) => { selectedIds.Add(item.Id); };
                select.Unchecked += (_, _) => { selectedIds.Remove(item.Id); };
                parkedPanel.Children.Add(select);
            }
            panel.Children.Add(new ScrollViewer
            {
                Content = parkedPanel, MaxHeight = 180, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(0, 0, 0, 6)
            });
        }
        var destination = new ComboBox
        {
            ItemsSource = destinations, SelectedIndex = destinations.Length > 0 ? 0 : -1,
            IsEnabled = destinations.Length > 0, Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(destination, "Destination task for copied parked ideas");
        AutomationProperties.SetHelpText(destination, destinations.Length > 0
            ? "Choose another configured task. Only selected parked ideas are appended; its other checkpoint fields stay unchanged."
            : "No other configured task is available as a destination.");
        panel.Children.Add(destination);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        Action updateActions = () => { };
        var actions = WriterActions(dialog);
        var copy = WorkspacePicker.Action(actions, "Copy selected to destination", "Copy", () =>
        {
            if (closing || activeTask?.TaskName != taskName)
                return;
            if (!TaskHandoff.TryResolveDestination(taskName, destination.SelectedItem as string,
                    tasks.Select(task => task.TaskName), out string resolved, out string destinationError))
            {
                status.Text = destinationError;
                return;
            }
            var selected = parked.Where(item => selectedIds.Contains(item.Id)).ToArray();
            if (selected.Length == 0)
            {
                status.Text = "Select at least one parked idea first.";
                return;
            }
            if (!FocusDialog.Confirm(dialog,
                    $"Copy {selected.Length} parked idea(s) from \"{taskName}\" to \"{resolved}\"?\n\nOnly the destination parking lot changes. Its other checkpoint content is kept and the source task stays unchanged.",
                    "Copy parked ideas during handoff"))
                return;
            try
            {
                var existing = focusStore.LoadTaskCheckpoint(resolved);
                string existingParked = existing?.Parked ?? "";
                if (!TaskHandoff.TryCopyParkedItems(existingParked, taskName, selected, out string updatedParked,
                        out int copied, out string copyError))
                {
                    status.Text = copyError;
                    return;
                }
                var updated = existing is null
                    ? new FocusTaskCheckpoint(FocusProgress.Empty, Array.Empty<FocusStep>(), updatedParked) { Notebook = "" }
                    : existing with { Parked = updatedParked };
                string? warning = focusStore.SaveTaskCheckpoint(resolved, updated);
                status.Text = $"Copied {copied} parked idea(s) to \"{resolved}\" with a source link. Source task \"{taskName}\" stayed unchanged." +
                    (warning is null ? "" : " " + warning);
                RecordTimeline($"Handoff copied {copied} parked idea(s) to task \"{resolved}\"");
            }
            catch (Exception error)
            {
                status.Text = "Could not copy parked ideas: " + error.Message;
            }
        });
        var saveNote = WorkspacePicker.Action(actions, "Save resume note", "Save", () =>
        {
            if (closing || activeTask?.TaskName != taskName)
                return;
            string note = resumeNote.Text.Trim();
            if (note.Length == 0)
            {
                status.Text = "Enter a resume note first.";
                return;
            }
            try
            {
                focusStore.SaveHandoff(taskName, note);
                resumeNote.Text = note;
                status.Text = "Resume note saved for \"" + taskName + "\".";
                RecordTimeline("Resume note saved from task handoff");
            }
            catch (Exception error)
            {
                status.Text = "Could not save resume note: " + error.Message;
            }
        });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        updateActions = () =>
        {
            WorkspacePicker.SetActionState(saveNote, !string.IsNullOrWhiteSpace(resumeNote.Text),
                "Save this text as the resume note for " + taskName + ".",
                "Enter a resume note first.");
            bool hasDestination = destinations.Length > 0 && destination.SelectedIndex >= 0;
            bool hasSelection = parked.Any(item => selectedIds.Contains(item.Id));
            WorkspacePicker.SetActionState(copy, parked.Length > 0 && hasSelection && hasDestination,
                "Copy selected parked ideas to the chosen task. Other destination and source content stays unchanged.",
                parked.Length == 0 ? "No parked items are saved for this task." :
                !hasSelection ? "Select at least one parked idea first." :
                !hasDestination ? "No other configured task is available as a destination." : "");
        };
        resumeNote.TextChanged += (_, _) => updateActions();
        destination.SelectionChanged += (_, _) => updateActions();
        dialog.Loaded += (_, _) => { updateActions(); resumeNote.Focus(); };
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Opens an optional editable retrospective summary with live preview and explicit copy.</summary>
    private void ShowSessionRetrospective()
    {
        if (activeTask is null || closing)
            return;
        string taskName = activeTask.TaskName;
        var progressSnapshot = progress;
        var companionSnapshot = companion;
        var dialog = WriterDialog("Session retrospective",
            "Review accepted progress and add your own obstacles or reflection. This summary uses only saved task data and what you type. It performs no activity or attention tracking and writes no file.", out var panel, 680);
        panel.Children.Add(new TextBlock { Text = "Accepted task summary", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var summary = new TextBox
        {
            Text = SessionRetrospectives.BuildSummary(taskName, progressSnapshot, companionSnapshot),
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinHeight = 120, MaxHeight = 190, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 10)
        };
        AutomationProperties.SetName(summary, "Retrospective accepted task summary");
        panel.Children.Add(summary);
        panel.Children.Add(new TextBlock { Text = "Obstacles or friction (optional)", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var obstacles = new TextBox
        {
            AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 64, MaxHeight = 140,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(obstacles, "Retrospective obstacles or friction");
        AutomationProperties.SetHelpText(obstacles, "Optional notes about barriers or interruptions. Nothing is saved unless you copy the summary.");
        panel.Children.Add(obstacles);
        panel.Children.Add(new TextBlock { Text = "Reflection (optional)", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var reflection = new TextBox
        {
            AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 64, MaxHeight = 140,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(reflection, "Retrospective reflection");
        AutomationProperties.SetHelpText(reflection, "Optional reflection for the copied summary. No file is written.");
        panel.Children.Add(reflection);
        panel.Children.Add(new TextBlock { Text = "Copy preview", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinHeight = 150, MaxHeight = 230, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(preview, "Retrospective copy preview");
        AutomationProperties.SetLiveSetting(preview, AutomationLiveSetting.Polite);
        panel.Children.Add(preview);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        panel.Children.Add(status);
        void RefreshPreview()
        {
            preview.Text = SessionRetrospectives.Create(taskName, progressSnapshot, companionSnapshot,
                obstacles.Text, reflection.Text).Compose();
        }
        obstacles.TextChanged += (_, _) => RefreshPreview();
        reflection.TextChanged += (_, _) => RefreshPreview();
        var actions = WriterActions(dialog);
        WorkspacePicker.Action(actions, "Copy summary", "Copy", () =>
        {
            string text = SessionRetrospectives.Create(taskName, progressSnapshot, companionSnapshot,
                obstacles.Text, reflection.Text).Compose();
            WorkspacePicker.CopyText(text, message => status.Text = message, "retrospective summary");
        });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Loaded += (_, _) => { RefreshPreview(); obstacles.Focus(); };
        WorkspaceDialog.Show(dialog, this);
    }
}
