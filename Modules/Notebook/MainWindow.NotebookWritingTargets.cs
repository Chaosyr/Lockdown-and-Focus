using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Accepted task-local page goals, loaded once per session and updated only after explicit persistence.</summary>
    private NotebookWritingTarget[] notebookWritingTargets = Array.Empty<NotebookWritingTarget>();
    /// <summary>Immutable source references from session entry or an explicitly reset page baseline.</summary>
    private readonly Dictionary<Guid, string> writingBaselineSources = new();
    /// <summary>Counts calculated lazily for each baseline and unit, avoiding repeated parsing on caret moves.</summary>
    private readonly Dictionary<(Guid Page, NotebookWritingUnit Unit), int> writingBaselineCounts = new();
    /// <summary>Last whole-source heading count, used only when a section goal is enabled.</summary>
    private string? writingSectionSource;
    private int writingSectionCount;

    /// <summary>Restores the task's optional goals and snapshots starting Markdown without recording activity history.</summary>
    /// <param name="task">Accepted task identity.</param>
    /// <param name="pages">Exact accepted notebook contents at session entry.</param>
    /// <returns>Nonfatal load error when the optional goals cannot be read, otherwise null.</returns>
    private string? InitializeNotebookWritingTargets(string task, NotebookPage[] pages)
    {
        ClearNotebookWritingTargets();
        foreach (NotebookPage page in pages)
            writingBaselineSources[page.Id] = page.Text;
        try
        {
            notebookWritingTargets = focusStore.LoadNotebookWritingTargets(task);
            return null;
        }
        catch (Exception exception)
        {
            return "Could not load writing targets: " + exception.Message;
        }
    }

    /// <summary>Releases task-local goals and baseline source references when leaving the task.</summary>
    private void ClearNotebookWritingTargets()
    {
        notebookWritingTargets = Array.Empty<NotebookWritingTarget>();
        writingBaselineSources.Clear();
        writingBaselineCounts.Clear();
        writingSectionSource = null;
        writingSectionCount = 0;
        if (NotebookWritingTargetStatus is not null)
            NotebookWritingTargetStatus.Visibility = Visibility.Collapsed;
    }

    /// <summary>Computes or retrieves the baseline for a goal unit; pages created this session start at zero.</summary>
    /// <param name="page">Stable notebook page identity.</param>
    /// <param name="unit">Requested writing metric.</param>
    /// <returns>The starting count for this page and unit.</returns>
    private int WritingBaseline(Guid page, NotebookWritingUnit unit)
    {
        if (!writingBaselineCounts.TryGetValue((page, unit), out int count))
        {
            count = NotebookWritingTarget.Measure(writingBaselineSources.GetValueOrDefault(page, ""), unit);
            writingBaselineCounts[(page, unit)] = count;
        }
        return count;
    }

    /// <summary>Updates the optional active-page statistic independently of selection, completion or checkpoint state.</summary>
    /// <param name="source">Whole authoritative editor source.</param>
    /// <param name="counts">Existing statistics for that complete source.</param>
    private void RefreshNotebookWritingTarget(string source, NotebookMarkup.TextCounts counts)
    {
        if (NotebookWritingTargetStatus is null)
            return;
        NotebookWritingTarget? goal = activeTask is null ? null :
            notebookWritingTargets.FirstOrDefault(item => item.PageId == ActiveNotebookPageId);
        if (goal is null)
        {
            NotebookWritingTargetStatus.Visibility = Visibility.Collapsed;
            return;
        }
        int current;
        if (goal.Unit == NotebookWritingUnit.Sections)
        {
            if (!string.Equals(writingSectionSource, source, StringComparison.Ordinal))
            {
                writingSectionCount = NotebookWritingTarget.Measure(source, goal.Unit);
                writingSectionSource = source;
            }
            current = writingSectionCount;
        }
        else
        {
            current = NotebookWritingTarget.Measure(source, goal.Unit, counts);
        }
        int change = current - WritingBaseline(goal.PageId, goal.Unit);
        string unit = goal.Unit.ToString().ToLowerInvariant();
        string delta = change.ToString("+0;-0;0", CultureInfo.CurrentCulture);
        NotebookWritingTargetStatus.Text = $"Writing: {current:N0} / {goal.Target:N0} {unit} · net {delta} this session" +
            (current >= goal.Target ? " · target reached" : $" · {goal.Target - current:N0} remaining");
        NotebookWritingTargetStatus.ToolTip = "Whole-page count, not selected text. Net change is measured against session entry or your explicit reset, including any template content on pages created during the session. This goal is optional.";
        System.Windows.Automation.AutomationProperties.SetName(NotebookWritingTargetStatus, NotebookWritingTargetStatus.Text);
        NotebookWritingTargetStatus.Visibility = Visibility.Visible;
    }

    /// <summary>Edits a single page's optional writing goal and optionally resets its session-only net-change baseline.</summary>
    private void ShowNotebookWritingTarget()
    {
        if (closing || activeTask is null)
            return;
        Guid captured = focusSessionId;
        string task = activeTask.TaskName;
        NotebookPage page = ActiveNotebookPage();
        NotebookWritingTarget[] saved;
        try
        {
            saved = focusStore.LoadNotebookWritingTargets(task);
        }
        catch (Exception exception)
        {
            Status.Text = "Could not load writing targets: " + exception.Message;
            return;
        }
        NotebookWritingTarget? existing = saved.FirstOrDefault(goal => goal.PageId == page.Id);
        Window dialog = new() { Title = "Page writing target", Width = 510, MinWidth = 340 };
        StackPanel body = new();
        ComboBox units = new() { ItemsSource = Enum.GetValues<NotebookWritingUnit>(), SelectedItem = existing?.Unit ?? NotebookWritingUnit.Words };
        TextBox target = new() { Text = (existing?.Target ?? 0).ToString(CultureInfo.InvariantCulture) };
        CheckBox reset = new() { Content = "Reset net-change baseline to current page on Save", Margin = new Thickness(0, 8, 0, 8) };
        TextBlock summary = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6) };
        TextBlock feedback = new() { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(new Label { Content = "Count unit", Target = units });
        body.Children.Add(units);
        body.Children.Add(new Label { Content = "Whole-page target (0 = none)", Target = target });
        body.Children.Add(target);
        body.Children.Add(reset);
        body.Children.Add(summary);
        body.Children.Add(feedback);
        var actions = WorkspaceDialog.Actions();
        Button save = WorkspacePicker.Action(actions, "Save target", "Save", Save);
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        NotebookMarkup.TextCounts wholeCounts = NotebookMarkup.CountText(page.Text);
        int? sections = null;
        void Preview()
        {
            NotebookWritingUnit unit = (NotebookWritingUnit)(units.SelectedItem ?? NotebookWritingUnit.Words);
            int current;
            if (unit == NotebookWritingUnit.Sections)
            {
                sections ??= NotebookWritingTarget.Measure(page.Text, unit);
                current = sections.Value;
            }
            else
            {
                current = NotebookWritingTarget.Measure(page.Text, unit, wholeCounts);
            }
            int baseline = reset.IsChecked == true ? current : WritingBaseline(page.Id, unit);
            bool valid = int.TryParse(target.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out int count) && count >= 0;
            save.IsEnabled = valid;
            summary.Text = valid ? $"Current: {current:N0} · Net change: {current - baseline:+0;-0;0}" +
                (count > 0 ? $" · Target: {count:N0}" : " · No numerical goal") : "Enter a nonnegative whole number.";
        }
        void Save()
        {
            if (closing || activeTask is null || captured != focusSessionId ||
                !int.TryParse(target.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out int count) || count < 0)
                return;
            NotebookPage? currentPage = NotebookWorkspace.Pages(companion).FirstOrDefault(item => item.Id == page.Id);
            if (currentPage is null || currentPage.Text != page.Text)
            {
                feedback.Text = "The page changed. Close and reopen the target editor.";
                return;
            }
            try
            {
                NotebookWritingTarget[] latest = focusStore.LoadNotebookWritingTargets(task);
                if (latest.FirstOrDefault(goal => goal.PageId == page.Id) != existing)
                    throw new InvalidOperationException("The saved target changed. Close and reopen the editor.");
                NotebookWritingUnit unit = (NotebookWritingUnit)(units.SelectedItem ?? NotebookWritingUnit.Words);
                NotebookWritingTarget[] next = NotebookWritingTarget.Set(latest, page.Id,
                    count == 0 ? null : new NotebookWritingTarget(page.Id, unit, count));
                focusStore.SaveNotebookWritingTargets(task, next);
                notebookWritingTargets = next;
                if (reset.IsChecked == true)
                {
                    writingBaselineSources[page.Id] = page.Text;
                    foreach (var key in writingBaselineCounts.Keys.Where(key => key.Page == page.Id).ToArray())
                        writingBaselineCounts.Remove(key);
                }
                dialog.DialogResult = true;
            }
            catch (Exception exception)
            {
                feedback.Text = "Could not save writing target: " + exception.Message;
            }
        }
        units.SelectionChanged += (_, _) => Preview();
        target.TextChanged += (_, _) => Preview();
        reset.Checked += (_, _) => Preview();
        reset.Unchecked += (_, _) => Preview();
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(dialog.Title, "Focus",
            page.Title + " · Words and paragraphs use notebook statistics; sections count parsed outline headings. Nothing gates exit."), body, actions);
        dialog.Loaded += (_, _) => { target.Focus(); target.SelectAll(); };
        Preview();
        if (WorkspaceDialog.Show(dialog, this) == true && !closing && captured == focusSessionId)
        {
            RefreshNotebookCounts();
            Status.Text = "Page writing target saved.";
        }
    }
}
