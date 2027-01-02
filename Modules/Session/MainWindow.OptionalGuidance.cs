using Lockdown_and_Focus.Dashboard;
using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Task-local optional activity suggestions for due break reminders.</summary>
    private BreakSuggestionPreferences breakSuggestionPrefs = BreakSuggestionPreferences.Default;
    /// <summary>Task-local optional purpose labels keyed by exact configured target.</summary>
    private ToolPurposeEntry[] toolPurposes = Array.Empty<ToolPurposeEntry>();
    /// <summary>Session-local index for rotating optional activity suggestions.</summary>
    private int breakSuggestionIndex = -1;
    /// <summary>Whether the current reminder's activity idea was dismissed.</summary>
    private bool breakSuggestionDismissed;
    /// <summary>Whether suggestions were hidden for this session without changing saved preferences.</summary>
    private bool breakSuggestionsHiddenSession;

    /// <summary>Loads optional guidance stores for a newly started task session without changing behavior on errors.</summary>
    /// <param name="taskName">Configured task name.</param>
    /// <param name="problem">Existing status problem text, if any.</param>
    /// <returns>Any load problem appended to the existing status text.</returns>
    private string? LoadOptionalGuidance(string taskName, string? problem)
    {
        breakSuggestionIndex = -1;
        breakSuggestionDismissed = false;
        breakSuggestionsHiddenSession = false;
        breakSuggestionPrefs = BreakSuggestionPreferences.Default;
        toolPurposes = Array.Empty<ToolPurposeEntry>();
        try { breakSuggestionPrefs = focusStore.LoadBreakSuggestions(taskName); }
        catch (Exception exception)
        {
            problem = (problem is null ? "" : problem + " ") + "Could not load break activity suggestions: " + exception.Message;
        }
        try { toolPurposes = focusStore.LoadToolPurposes(taskName); }
        catch (Exception exception)
        {
            problem = (problem is null ? "" : problem + " ") + "Could not load tool purpose labels: " + exception.Message;
        }
        return problem;
    }

    /// <summary>Updates the nonmodal activity suggestion row for the current break reminder state.</summary>
    /// <param name="breakDue">Whether a break cue is due now.</param>
    /// <param name="resume">True when a break has elapsed and work can resume.</param>
    private void RefreshBreakSuggestion(bool breakDue, bool resume)
    {
        BreakSuggestion? suggestion = !breakDue || resume || breakSuggestionsHiddenSession || breakSuggestionDismissed
            ? null
            : BreakSuggestions.Pick(breakSuggestionPrefs, breakSuggestionIndex);
        var visibility = suggestion is null ? Visibility.Collapsed : Visibility.Visible;
        BreakSuggestionText.Visibility = visibility;
        BreakSuggestionDismiss.Visibility = visibility;
        BreakSuggestionHide.Visibility = visibility;
        if (suggestion is not null)
        {
            string line = suggestion.Display;
            if (BreakSuggestionText.Text != line)
                BreakSuggestionText.Text = line;
            BreakSuggestionText.ToolTip = "Optional activity idea, not medical advice. Break reminders and leaving stay unchanged.";
        }
        else
        {
            BreakSuggestionText.Text = "";
        }
    }

    /// <summary>Dismisses only the current optional activity suggestion until the next reminder.</summary>
    private void BreakSuggestionDismiss_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null) return;
        breakSuggestionDismissed = true;
        RefreshSessionIndicators();
    }

    /// <summary>Hides optional activity suggestions for this session only, without saving preferences.</summary>
    private void BreakSuggestionHide_Click(object sender, RoutedEventArgs e)
    {
        if (closing || activeTask is null) return;
        breakSuggestionsHiddenSession = true;
        RefreshSessionIndicators();
    }

    /// <summary>Reloads validated break suggestion preferences after Focus tools saves them.</summary>
    private void ReloadBreakSuggestions()
    {
        if (closing || activeTask is null) return;
        try
        {
            breakSuggestionPrefs = focusStore.LoadBreakSuggestions(activeTask.TaskName);
            breakSuggestionDismissed = false;
        }
        catch (Exception exception)
        {
            Status.Text = "Saved break preferences could not be reloaded; existing values stay in use: " + exception.Message;
        }
    }

    /// <summary>Applies an optional purpose label to an existing tooltip and help text without changing clicks.</summary>
    /// <param name="button">Existing tool button.</param>
    /// <param name="target">Exact configured target.</param>
    /// <param name="defaultDetail">Existing tooltip detail.</param>
    internal void ApplyToolPurpose(Button button, string target, string defaultDetail)
    {
        string purpose = ToolPurposes.LabelFor(toolPurposes, target);
        button.ToolTip = ToolPurposes.Tooltip(toolPurposes, target, defaultDetail);
        AutomationProperties.SetHelpText(button,
            purpose.Length == 0
                ? "Switch to this configured tool."
                : "Purpose: " + purpose + ". Switch to this configured tool; the label changes no behavior.");
    }

    /// <summary>Updates all currently retained tabs that share a configured target.</summary>
    /// <param name="target">Exact configured target whose label changed.</param>
    private void RefreshToolPurposeLabels(string target)
    {
        foreach (var pair in retainedTabs)
        {
            if (string.Equals(pair.Value.Target, target, StringComparison.OrdinalIgnoreCase))
                ApplyToolPurpose(pair.Key, pair.Value.Target, pair.Value.Target);
        }
        refreshLandingResources?.Invoke();
    }

    /// <summary>Edits one optional short purpose label with explicit save, stale check and backup.</summary>
    /// <param name="target">Exact configured tool target.</param>
    /// <param name="name">Visible configured tool name for orientation.</param>
    private void EditToolPurpose(string target, string name)
    {
        if (closing || activeTask is null || string.IsNullOrWhiteSpace(target)) return;
        var original = toolPurposes.ToArray();
        var dialog = new Window { Title = "Optional tool purpose", Width = 560, MinWidth = 320, SizeToContent = SizeToContent.Height, Owner = this };
        var body = new StackPanel();
        body.Children.Add(new TextBlock
        {
            Text = "Optional short purpose label for " + name + ". It appears in previews and the tool tooltip only; it never changes the resource name, target, launch order or navigation.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        });
        var input = new TextBox
        {
            Text = ToolPurposes.LabelFor(original, target), MaxLength = ToolPurposes.MaximumLabelLength,
            Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(input, "Tool purpose label");
        AutomationProperties.SetHelpText(input, "Short label up to 80 characters on one line. Leave blank or choose Clear to remove it.");
        body.Children.Add(new Label { Content = "Purpose label (optional, one line)", Target = input });
        body.Children.Add(input);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        body.Children.Add(status);
        var actions = WorkspaceDialog.Actions();
        bool Save(string? label)
        {
            try
            {
                string normalized = ToolPurposes.Normalize(label);
                var updated = ToolPurposes.Set(original, target, normalized);
                bool changed = !ToolPurposes.Same(original, updated);
                if (changed) focusStore.SaveToolPurposes(activeTask.TaskName, original, updated);
                toolPurposes = updated;
                RefreshToolPurposeLabels(target);
                Status.Text = changed
                    ? (normalized.Length == 0 ? "Tool purpose label cleared." : "Tool purpose label saved.")
                    : "Tool purpose label was unchanged.";
                return true;
            }
            catch (Exception exception)
            {
                status.Text = "Could not save purpose label: " + exception.Message;
                return false;
            }
        }
        WorkspacePicker.Action(actions, "Save purpose", "Save", () =>
        {
            if (Save(input.Text)) dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Clear purpose", "Close", () =>
        {
            input.Text = "";
            if (Save("")) dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Content = WorkspaceDialog.Form(
            WorkspaceDialog.Heading("Optional tool purpose", "Tasks", "Task-local orientation only."), body, actions);
        dialog.Loaded += (_, _) => { input.Focus(); input.SelectAll(); };
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Clears one optional purpose label immediately with backup and stale checks.</summary>
    /// <param name="target">Exact configured tool target.</param>
    private void ClearToolPurpose(string target)
    {
        if (closing || activeTask is null) return;
        var original = toolPurposes.ToArray();
        try
        {
            var updated = ToolPurposes.Set(original, target, "");
            if (ToolPurposes.Same(original, updated)) return;
            focusStore.SaveToolPurposes(activeTask.TaskName, original, updated);
            toolPurposes = updated;
            RefreshToolPurposeLabels(target);
            Status.Text = "Tool purpose label cleared.";
        }
        catch (Exception exception)
        {
            Status.Text = "Could not clear purpose label: " + exception.Message;
        }
    }
}
