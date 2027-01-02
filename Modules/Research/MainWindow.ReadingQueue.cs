using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using Lockdown_and_Focus.Session;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Displays task-local reading metadata for retained resources without activating them.</summary>
    /// <param name="owner">Groups dialog that routes a confirmed resume through its usual tab action.</param>
    /// <returns>The explicitly chosen existing tab, or null when dismissed.</returns>
    private Button? ShowReadingQueue(Window owner)
    {
        if (activeTask is null || closing) return null;
        var session = focusSessionId;
        string task = activeTask.TaskName;
        var entries = WhitelistIcons.Children.OfType<Button>().Where(retainedTabs.ContainsKey)
            .Select(button => (Button: button, Tab: retainedTabs[button], Key: ResearchNote.Key(retainedTabs[button])))
            .Where(item => item.Key is not null).ToArray();
        if (entries.Length == 0)
        {
            WorkspaceDialog.ShowReport(owner, "Reading queue", "Add a saved website or configured resource first. Temporary tabs cannot keep reading details.");
            return null;
        }
        var dialog = WriterDialog("Reading queue", "Reading states and order are shared by matching resources in this task. Reviewed means finished reading. Citation approval is separate.", out var body, 690);
        var names = entries.Select(item => item.Tab.Group).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(name => name).ToArray();
        var group = new ComboBox { ItemsSource = names.Select(name => name == "" ? "Ungrouped" : "Group · " + name).ToArray(), SelectedIndex = 0 };
        body.Children.Add(new Label { Content = "Resource group", Target = group });
        body.Children.Add(group);
        var list = new ListBox { MinHeight = 100, MaxHeight = 240 };
        body.Children.Add(new Label { Content = "Next, Reading, Reviewed and other resources", Target = list });
        body.Children.Add(list);
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(detail);
        var groupSummary = new TextBlock { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(groupSummary);
        var reviewBody = new StackPanel();
        var search = new TextBox();
        reviewBody.Children.Add(new Label { Content = "Find by resource name or target (does not filter reading order)", Target = search });
        reviewBody.Children.Add(search);
        var reviewActions = new WrapPanel();
        reviewBody.Children.Add(reviewActions);
        body.Children.Add(new Expander { Header = "Find & review queue", Content = reviewBody });
        var controls = new WrapPanel();
        body.Children.Add(controls);
        body.Children.Add(new TextBlock { Text = "Changes save immediately. Move within a stage. Clearing the reading state keeps other details.",
            TextWrapping = TextWrapping.Wrap });
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        body.Children.Add(feedback);
        var actions = WriterActions(dialog);
        ResearchRow[] rows = Array.Empty<ResearchRow>();
        Button? selected = null;
        bool Current() => !closing && session == focusSessionId && activeTask?.TaskName == task &&
            entries.All(item => retainedTabs.TryGetValue(item.Button, out var tab) && tab.Group == item.Tab.Group &&
                ResearchNote.Key(tab) == item.Key);
        void Change(string status)
        {
            if (list.SelectedIndex < 0) return;
            var row = rows[list.SelectedIndex];
            if (!Current() || row.Key is not string key) { feedback.Text = "Resources changed. Reopen Groups."; return; }
            try
            {
                focusStore.SaveResearch(task, key, row.Note, row.Note with { Status = status, ReadingOrder = 0 });
                Refresh(key, "Saved reading state.");
            }
            catch (Exception error) { feedback.Text = "Could not change reading state. " + error.Message; }
        }
        void Move(int step)
        {
            int index = list.SelectedIndex;
            if (index < 0 || !Current()) { feedback.Text = "Reopen Groups to refresh."; return; }
            var row = rows[index];
            var stage = rows.Where(item => item.Note.Status == row.Note.Status).ToArray();
            int from = Array.IndexOf(stage, row);
            int to = from + step;
            if (to < 0 || to >= stage.Length || row.Note.QueueStage == "") return;
            (stage[from], stage[to]) = (stage[to], stage[from]);
            try
            {
                focusStore.OrderReading(task, stage.Select(item => KeyValuePair.Create(item.Key!, item.Note)).ToArray());
                Refresh(row.Key, "Saved reading order.");
            }
            catch (Exception error) { feedback.Text = "Could not reorder. " + error.Message; }
        }
        var next = WorkspacePicker.ActionButton(controls, "Next", "Forward");
        var reading = WorkspacePicker.ActionButton(controls, "Reading", "Note");
        var reviewed = WorkspacePicker.ActionButton(controls, "Mark reviewed", "Check");
        var remove = WorkspacePicker.ActionButton(controls, "Clear reading state", "Delete");
        var up = WorkspacePicker.ActionButton(controls, "Move up", "Previous");
        var down = WorkspacePicker.ActionButton(controls, "Move down", "Next");
        var resume = WorkspacePicker.ActionButton(actions, "Resume selected", "Play");

        // Change and Move both refresh the whole row, including all seven controls.
        next.Click += (_, _) => Change("To read");
        reading.Click += (_, _) => Change("Reading");
        reviewed.Click += (_, _) => Change("Read");
        remove.Click += (_, _) => Change("");
        up.Click += (_, _) => Move(-1);
        down.Click += (_, _) => Move(1);
        resume.Click += (_, _) =>
        {
            if (list.SelectedIndex < 0 || !Current()) { feedback.Text = "Resources changed. Reopen Groups."; return; }
            selected = rows[list.SelectedIndex].Button;
            dialog.DialogResult = true;
        };
        WorkspacePicker.Action(actions, "Done", "Close", () => dialog.DialogResult = false).IsCancel = true;
        void SelectIndex(int index)
        {
            if (index < 0 || index >= rows.Length) { feedback.Text = "No matching resource in this group."; return; }
            list.SelectedIndex = index;
            if (list.SelectedItem is { } item) list.ScrollIntoView(item);
            list.Focus();
        }
        void FindNext(bool reverse)
        {
            if (string.IsNullOrWhiteSpace(search.Text)) { feedback.Text = "Enter a resource name or target."; search.Focus(); return; }
            if (rows.Length == 0) { feedback.Text = "No resources in this group."; return; }
            int origin = list.SelectedIndex >= 0 ? list.SelectedIndex : reverse ? 0 : -1;
            for (int step = 1; step <= rows.Length; step++)
            {
                int index = (origin + (reverse ? -step : step) + rows.Length) % rows.Length;
                if (!FocusCompanion.ResourceSearchMatches(rows[index].Resource + " " + rows[index].Tab.Target, search.Text)) continue;
                SelectIndex(index);
                feedback.Text = $"Match at position {index + 1} of {rows.Length}.";
                return;
            }
            feedback.Text = "No matching resource in this group.";
        }
        WorkspacePicker.Action(reviewActions, "Find next", "Search", () => FindNext(false));
        WorkspacePicker.Action(reviewActions, "Find previous", "Search", () => FindNext(true));
        search.KeyDown += (_, args) =>
        {
            if (args.Key != Key.Enter) return;
            FindNext(Keyboard.Modifiers == ModifierKeys.Shift);
            args.Handled = true;
        };
        void Copy(string value) => WorkspacePicker.CopyText(value, message => feedback.Text = message);
        WorkspacePicker.RowMenu(list, menu =>
        {
            if (list.SelectedIndex < 0 || list.SelectedIndex >= rows.Length) return;
            var row = rows[list.SelectedIndex];
            WorkspacePicker.MenuAction(menu, "Copy selected target", () => Copy(row.Tab.Target.ToString() ?? ""), glyph: "Copy");
            WorkspacePicker.MenuAction(menu, "Copy queue summary", () =>
                Copy(groupSummary.Text + Environment.NewLine + string.Join(Environment.NewLine,
                    rows.Select(item => (item.Note.QueueStage.Length == 0 ? "Outside queue" : item.Note.QueueStage) + " · " + item.Resource))), glyph: "Copy");
            WorkspacePicker.MenuAction(menu, "Locate first Next resource", () =>
                SelectIndex(Array.FindIndex(rows, item => item.Note.QueueStage == "Next")),
                rows.Any(item => item.Note.QueueStage == "Next"), "Search");
            WorkspacePicker.MenuAction(menu, "Locate first Reading resource", () =>
                SelectIndex(Array.FindIndex(rows, item => item.Note.QueueStage == "Reading")),
                rows.Any(item => item.Note.QueueStage == "Reading"), "Search");
            WorkspacePicker.MenuButton(menu, resume);
        });
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None && resume.IsEnabled)
            {
                resume.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, resume));
                args.Handled = true;
            }
        };
        void Describe()
        {
            int index = list.SelectedIndex;
            var row = index >= 0 ? rows[index] : null;
            detail.Text = row is null ? "No selection." : row.Tab.Target + " · Resume opens this tab without changing its state.";
            next.IsEnabled = row is not null && row.Note.Status != "To read";
            reading.IsEnabled = row is not null && row.Note.Status != "Reading";
            reviewed.IsEnabled = row is not null && row.Note.Status != "Read";
            remove.IsEnabled = row is not null && row.Note.Status != "";
            resume.IsEnabled = row is not null;
            bool movable = row is not null && row.Note.QueueStage != "";
            up.IsEnabled = movable && index > 0 && rows[index - 1].Note.Status == row?.Note.Status;
            down.IsEnabled = movable && index + 1 < rows.Length && rows[index + 1].Note.Status == row?.Note.Status;
        }
        void Refresh(string? key, string message)
        {
            list.ItemsSource = null;
            rows = Array.Empty<ResearchRow>();
            groupSummary.Text = "";
            Describe();
            if (!Current() || group.SelectedIndex < 0) { feedback.Text = "Resources changed. Reopen Groups."; return; }
            try
            {
                var notes = focusStore.LoadResearch(task);
                rows = entries.Where(item => string.Equals(item.Tab.Group, names[group.SelectedIndex], StringComparison.OrdinalIgnoreCase))
                    .DistinctBy(item => item.Key)
                    .Select(item => new ResearchRow(item.Button, item.Tab, item.Key, notes.GetValueOrDefault(item.Key!, ResearchNote.Empty)))
                    .OrderBy(row => row.Note.QueueStage switch { "Next" => 0, "Reading" => 1, "Reviewed" => 2, _ => 3 })
                    .ThenBy(row => row.Note.ReadingOrder == 0 ? int.MaxValue : row.Note.ReadingOrder).ToArray();
                list.ItemsSource = rows.Select((row, position) => $"{position + 1}. " + (row.Note.QueueStage == "" ? "Outside queue · " + row.Reading : row.Note.QueueStage) + " · " + row.Resource).ToArray();
                int index = key is null ? Array.FindIndex(rows, row => row.Note.QueueStage == "Reading") : Array.FindIndex(rows, row => row.Key == key);
                list.SelectedIndex = Math.Max(0, index);
                if (list.SelectedItem is { } value) list.ScrollIntoView(value);
                groupSummary.Text = $"{rows.Length} resources · {rows.Count(row => row.Note.QueueStage == "Next")} next · " +
                    $"{rows.Count(row => row.Note.QueueStage == "Reading")} reading · {rows.Count(row => row.Note.QueueStage == "Reviewed")} reviewed · " +
                    $"{rows.Count(row => row.Note.QueueStage == "")} outside queue";
                feedback.Text = message;
            }
            catch (Exception error) { feedback.Text = "Cannot reload reading details. Reopen Groups. " + error.Message; }
        }
        WorkspacePicker.EnableActionArrows(controls);
        list.SelectionChanged += (_, _) => Describe();
        group.SelectionChanged += (_, _) => Refresh(null, "");
        Refresh(null, "");
        return WorkspaceDialog.Show(dialog, owner) == true && Current() ? selected : null;
    }
}
