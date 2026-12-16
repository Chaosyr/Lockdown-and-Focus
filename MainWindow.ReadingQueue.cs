using System.Windows;
using System.Windows.Controls;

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
