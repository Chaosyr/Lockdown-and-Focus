using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using Lockdown_and_Focus.Session;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Projects existing tabs without opening resources or changing tab order.</summary>
    private sealed record ResearchRow(Button Button, RetainedWorkspaceTab Tab, string? Key, ResearchNote Note)
    {
        /// <summary>User-visible tab name.</summary>
        public string Resource => Tab.VisibleName;
        /// <summary>Entered classification or a visible missing marker.</summary>
        public string Category => string.IsNullOrWhiteSpace(Note.Category) ? "—" : Note.Category;
        /// <summary>Manual reading state.</summary>
        public string Reading => Note.Status == "" ? "—" : Note.Status;
        /// <summary>Citation completeness or unavailable identity.</summary>
        public string Citation => Key is null ? "Unavailable" : Note.Completeness;
    }

    /// <summary>Shows an explicitly requested research view inside Groups.</summary>
    /// <param name="owner">Open Groups dialog.</param>
    private void ShowResearch(Window owner)
    {
        if (closing || activeTask is null) return;
        string task = activeTask.TaskName;
        Guid session = focusSessionId;
        Dictionary<string, ResearchNote> notes;
        try { notes = focusStore.LoadResearch(task); }
        catch (Exception error) { WorkspaceDialog.ShowReport(owner, "Cannot read research notes", error.Message); return; }
        var buttons = WhitelistIcons.Children.OfType<Button>().Where(retainedTabs.ContainsKey).ToArray();
        var groups = buttons.Select(button => retainedTabs[button].Group).Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name).ToArray();
        var dialog = WriterDialog("Research", "Choose a group and sort by column heading. A dash means unset. Temporary application windows and blank tabs lack a stable source.", out var body, 800);
        var group = new ComboBox { ItemsSource = groups.Select(name => name.Length == 0 ? "Ungrouped" : "Group · " + name).ToArray(),
            SelectedIndex = groups.Length == 0 ? -1 : 0 };
        body.Children.Add(new Label { Content = "Resource group", Target = group });
        body.Children.Add(group);
        var grid = new DataGrid { AutoGenerateColumns = false, IsReadOnly = true, CanUserAddRows = false,
            CanUserDeleteRows = false, SelectionMode = DataGridSelectionMode.Single, HeadersVisibility = DataGridHeadersVisibility.Column,
            Height = 230, Margin = new Thickness(0, 8, 0, 8), MinColumnWidth = 100 };
        foreach (string field in new[] { nameof(ResearchRow.Resource), nameof(ResearchRow.Category), nameof(ResearchRow.Reading), nameof(ResearchRow.Citation) })
            grid.Columns.Add(new DataGridTextColumn { Header = field, Binding = new Binding(field), SortMemberPath = field,
                Width = new DataGridLength(field == nameof(ResearchRow.Resource) ? 2 : 1, DataGridLengthUnitType.Star) });
        System.Windows.Automation.AutomationProperties.SetName(grid, "Group research details");
        body.Children.Add(grid);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(summary);
        body.Children.Add(detail);
        var actions = WriterActions(dialog);
        ResearchRow[] rows = Array.Empty<ResearchRow>();
        bool Current(ResearchRow row) => !closing && focusSessionId == session && activeTask?.TaskName == task &&
            retainedTabs.TryGetValue(row.Button, out var tab) && tab.Group == row.Tab.Group && ResearchNote.Key(tab) == row.Key;
        var edit = WorkspacePicker.ActionButton(actions, "Edit details…", "Edit");
        var compare = WorkspacePicker.ActionButton(actions, "Compare matches…", "Search");
        var export = WorkspacePicker.ActionButton(actions, "Bibliography…", "Save");
        edit.Click += (_, _) =>
        {
            if (grid.SelectedItem is not ResearchRow { Key: { } key } row || !Current(row)) return;
            if (EditResearch(dialog, task, key, row, () => Current(row)) is not { } saved) return;
            notes[key] = saved;
            Refresh(row.Button);
        };
        (ResearchRow Row, string Reason)[] Candidates(ResearchRow target)
        {
            var matches = new List<(ResearchRow, string)>();
            foreach (var button in buttons)
            {
                if (button == target.Button || !retainedTabs.TryGetValue(button, out var tab) || ResearchNote.Key(tab) is not string key) continue;
                var other = new ResearchRow(button, tab, key, notes.GetValueOrDefault(key, ResearchNote.Empty));
                string reason = SourceFields.Similarity(target.Tab.Target, tab.Target,
                    target.Note.Source.Title.Length == 0 ? target.Resource : target.Note.Source.Title,
                    other.Note.Source.Title.Length == 0 ? other.Resource : other.Note.Source.Title);
                if (reason.Length > 0) matches.Add((other, reason));
            }
            return matches.ToArray();
        }
        compare.Click += (_, _) =>
        {
            if (grid.SelectedItem is not ResearchRow { Key: { } key } row || !Current(row)) return;
            var matches = Candidates(row);
            if (matches.Length == 0 || CompareSources(dialog, row, matches) is not { } choice) return;
            try
            {
                if (!Current(row) || !Current(choice.Donor) || choice.Donor.Key is not string donorKey ||
                    focusStore.LoadResearch(task).GetValueOrDefault(donorKey, ResearchNote.Empty) != choice.Donor.Note)
                { summary.Text = "Comparison changed. Reopen Groups."; return; }
                focusStore.SaveResearch(task, key, row.Note, choice.Draft);
                notes[key] = choice.Draft;
                Refresh(row.Button);
                summary.Text = "Filled missing fields. Review the citation before export.";
            }
            catch (Exception error) { summary.Text = "Cannot merge. " + error.Message; }
        };
        bool SnapshotCurrent()
        {
            if (!rows.All(Current)) return false;
            try
            {
                var latest = focusStore.LoadResearch(task);
                return rows.All(row => row.Key is null || latest.GetValueOrDefault(row.Key, ResearchNote.Empty) == row.Note);
            }
            catch (Exception) { return false; }
        }
        export.Click += (_, _) =>
        {
            if (!SnapshotCurrent()) { summary.Text = "Sources changed or unavailable. Reopen Groups."; return; }
            string text = ResearchNote.Bibliography(rows.Where(row => row.Key is not null)
                .Select(row => KeyValuePair.Create(row.Key!, row.Note)));
            PreviewBibliography(dialog, group.SelectedItem?.ToString() ?? "", text, SnapshotCurrent);
        };
        WorkspacePicker.Action(actions, "Done", "Check", () => dialog.DialogResult = false).IsCancel = true;
        void Select()
        {
            var row = grid.SelectedItem as ResearchRow;
            edit.IsEnabled = row?.Key is not null;
            int count = row?.Key is null ? 0 : Candidates(row).Length;
            compare.IsEnabled = count > 0;
            detail.Text = row is null ? "No selection." : row.Key is null ? "No stable identity for this tab." :
                $"{row.Tab.Kind} · Original target · {row.Tab.Target}\n{count} possible matches across groups. Identical keys share details.";
        }
        void Refresh(Button? selected)
        {
            rows = buttons.Where(button => group.SelectedIndex >= 0 && retainedTabs.TryGetValue(button, out var tab) &&
                string.Equals(tab.Group, groups[group.SelectedIndex], StringComparison.OrdinalIgnoreCase)).Select(button =>
            {
                var tab = retainedTabs[button];
                string? key = ResearchNote.Key(tab);
                return new ResearchRow(button, tab, key, key is null ? ResearchNote.Empty : notes.GetValueOrDefault(key, ResearchNote.Empty));
            }).ToArray();
            grid.ItemsSource = rows;
            grid.SelectedItem = rows.FirstOrDefault(row => row.Button == selected) ?? rows.FirstOrDefault();
            Select();
            var unique = rows.Where(row => row.Key is not null).DistinctBy(row => row.Key).ToArray();
            int ready = unique.Count(row => row.Note.Reviewed);
            summary.Text = $"{rows.Length} tabs · {ready} reviewed citations · {unique.Length - ready} draft or missing entries excluded";
            export.IsEnabled = ready > 0;
        }
        grid.SelectionChanged += (_, _) => Select();
        group.SelectionChanged += (_, _) => Refresh(null);
        Refresh(null);
        WorkspaceDialog.Show(dialog, owner);
    }

    /// <summary>Edits a private draft and preserves unresolved page identities.</summary>
    /// <param name="owner">Table window.</param>
    /// <param name="task">Captured task.</param>
    /// <param name="key">Stable resource key.</param>
    /// <param name="row">Selected entry.</param>
    /// <param name="current">Checks the active task and resource.</param>
    /// <returns>Persisted note or null on cancellation.</returns>
    private ResearchNote? EditResearch(Window owner, string task, string key, ResearchRow row, Func<bool> current)
    {
        var original = row.Note;
        var dialog = WriterDialog("Research details", row.Resource + " · Local to this task. Review covers the citation and entered locator. Both appear in exports.", out var body);
        void Field(string title, Control input)
        {
            body.Children.Add(new Label { Content = title, Target = input });
            body.Children.Add(input);
        }
        var metadata = original.Source;
        var category = new TextBox { Text = original.Category };
        Field("Source category", category);
        var status = new ComboBox { ItemsSource = ResearchNote.States.Select(value => value == "" ? "Unspecified" : value).ToArray(),
            SelectedIndex = Array.IndexOf(ResearchNote.States, original.Status) };
        Field("Reading status", status);
        var pages = NotebookWorkspace.Pages(companion);
        var ids = pages.Select(page => (Guid?)page.Id).Prepend(null).ToList();
        var titles = pages.Select(page => page.Title).Prepend("No association").ToList();
        if (!ids.Contains(original.Page)) { ids.Add(original.Page); titles.Add("Missing page · keep reference"); }
        var pageChoice = new ComboBox { ItemsSource = titles, SelectedIndex = ids.IndexOf(original.Page) };
        Field("Notebook page", pageChoice);
        var annotation = new TextBox { Text = original.Annotation, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinLines = 3, MaxLines = 8, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Field("Private annotation", annotation);
        var citation = new TextBox { Text = original.Citation, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinLines = 3, MaxLines = 8, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Field("Citation draft", citation);
        var locator = new TextBox { Text = original.Locator };
        Field("Entered locator · chapter, page, section, timestamp or anchor", locator);
        var reviewed = new CheckBox { Content = "Reviewed for bibliography", IsChecked = original.Reviewed,
            IsEnabled = !string.IsNullOrWhiteSpace(citation.Text), Margin = new Thickness(0, 8, 0, 4) };
        citation.TextChanged += (_, _) => { reviewed.IsChecked = false; reviewed.IsEnabled = !string.IsNullOrWhiteSpace(citation.Text); };
        body.Children.Add(reviewed);
        var message = new TextBlock { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(message);
        var actions = WriterActions(dialog);
        ResearchNote? saved = null;
        var metadataActions = new WrapPanel();
        body.Children.Add(metadataActions);
        WorkspacePicker.Action(metadataActions, "Source, version and citation…", "Edit", () =>
        {
            if (SourceEditor(row, metadata, citation.Text, dialog) is not { } update) return;
            if (metadata != update.Fields || update.Citation is not null) reviewed.IsChecked = false;
            metadata = update.Fields;
            if (update.Citation is string replacement) citation.Text = replacement;
            message.Text = "Draft updated. Check the citation and save details to keep changes.";
        });
        var copyLocator = WorkspacePicker.Action(actions, "Copy locator", "Copy", () =>
            WorkspacePicker.CopyText(locator.Text.Trim(), value => message.Text = value));
        copyLocator.IsEnabled = !string.IsNullOrWhiteSpace(locator.Text);
        locator.TextChanged += (_, _) =>
        {
            reviewed.IsChecked = false;
            copyLocator.IsEnabled = !string.IsNullOrWhiteSpace(locator.Text);
        };
        void Save(ResearchNote draft)
        {
            if (!current() || (draft.Page is Guid id && draft.Page != original.Page && !NotebookWorkspace.Pages(companion).Any(page => page.Id == id)))
            { message.Text = "Resource or notebook changed. Reopen Groups."; return; }
            try { focusStore.SaveResearch(task, key, original, draft); }
            catch (Exception error) { message.Text = "Could not save. " + error.Message; return; }
            saved = draft;
            dialog.DialogResult = true;
        }
        WorkspacePicker.Action(actions, "Save", "Save", () =>
        {
            if (status.SelectedIndex >= 0 && pageChoice.SelectedIndex >= 0)
                Save(new ResearchNote(category.Text.Trim(), ResearchNote.States[status.SelectedIndex], annotation.Text,
                    citation.Text, reviewed.IsChecked == true, ids[pageChoice.SelectedIndex]) { Source = metadata, Locator = locator.Text.Trim(),
                        ReadingOrder = original.Status == ResearchNote.States[status.SelectedIndex] ? original.ReadingOrder : 0 });
        });
        WorkspacePicker.Action(actions, "Remove details…", "Delete", () =>
        {
            if (FocusDialog.Confirm(dialog, "Remove all saved details for this resource across this task’s groups?", "Remove research details"))
                Save(ResearchNote.Empty);
        }).IsEnabled = original != ResearchNote.Empty;
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        WorkspaceDialog.Show(dialog, owner);
        return saved;
    }

    /// <summary>Previews the exact user-reviewed text before an explicit copy or new file.</summary>
    /// <param name="owner">Research table.</param>
    /// <param name="group">Displayed group label.</param>
    /// <param name="text">Plain bibliography.</param>
    /// <param name="current">Checks the task and selected resources.</param>
    private static void PreviewBibliography(Window owner, string group, string text, Func<bool> current)
    {
        var dialog = WriterDialog("Bibliography", group + " · Reviewed entries only. Numbered IEEE lists use reference order. Other lists sort alphabetically. Check numbering before copying.", out var body);
        var preview = new TextBox { Text = text, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, MaxHeight = 300,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        System.Windows.Automation.AutomationProperties.SetName(preview, "Bibliography preview");
        body.Children.Add(preview);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(feedback);
        var actions = WriterActions(dialog);
        WorkspacePicker.Action(actions, "Copy", "Copy", () =>
        {
            if (current()) WorkspacePicker.CopyText(text, message => feedback.Text = message);
            else feedback.Text = "Sources changed or unavailable. Reopen Groups.";
        });
        WorkspacePicker.Action(actions, "Save new text file…", "Save", () =>
        {
            try
            {
                var picker = new Microsoft.Win32.SaveFileDialog { FileName = "Bibliography.txt", Filter = "Text files|*.txt", OverwritePrompt = false };
                if (picker.ShowDialog(dialog) != true) return;
                if (!current()) { feedback.Text = "Sources changed or unavailable. Reopen Groups."; return; }
                using (var writer = new StreamWriter(new FileStream(picker.FileName, FileMode.CreateNew, FileAccess.Write)))
                    writer.Write(text);
                feedback.Text = "Saved " + picker.FileName;
            }
            catch (Exception error) { feedback.Text = "Choose a new writable filename. " + error.Message; }
        });
        WorkspacePicker.Action(actions, "Done", "Check", () => dialog.DialogResult = false).IsCancel = true;
        WorkspaceDialog.Show(dialog, owner);
    }
}
