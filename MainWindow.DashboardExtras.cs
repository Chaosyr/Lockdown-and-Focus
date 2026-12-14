using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Builds optional, non-persistent dashboard controls using the existing session clocks and navigation.</summary>
    /// <param name="column">Dashboard column receiving the controls.</param>
    /// <param name="home">Whether to expose the home dashboard's quick sprint controls.</param>
    /// <returns>Refresh callback for the active dashboard only.</returns>
    private Action BuildDashboardSessionDetails(Panel column, bool home)
    {
        var section = WorkspaceDashboard.Section(column, "Session at a glance", "Elapsed time is not a measurement of activity.");
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        section.Children.Add(summary);
        var sprintStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) };
        section.Children.Add(sprintStatus);
        var sprintBar = new ProgressBar { Minimum = 0, Maximum = 100, Height = 8, Margin = new Thickness(0, 0, 0, 8) };
        WorkspaceDashboard.Accent(sprintBar);
        System.Windows.Automation.AutomationProperties.SetName(sprintBar, "Optional sprint progress");
        section.Children.Add(sprintBar);
        var presets = new WrapPanel();
        section.Children.Add(presets);
        foreach (int minutes in new[] { 5, 10, 25, 45, 60 })
        {
            if (!home)
                break;
            WorkspacePicker.Action(presets, $"{minutes} min", "Play", () =>
            {
                if (!closing && activeTask is not null && breaks.Started is null &&
                    sprint.TryStart(session.Elapsed - breaks.TotalAt(session.Elapsed), minutes))
                    RefreshSessionIndicators();
            });
        }
        if (home)
            WorkspacePicker.Action(presets, "Custom…", "Edit", ShowCustomSprint);
        var controls = new WrapPanel();
        section.Children.Add(controls);
        var clear = WorkspacePicker.Action(controls, "Cancel sprint", "Close", () =>
        {
            if (closing || activeTask is null)
                return;
            sprint.Clear();
            RefreshSessionIndicators();
        });
        if (home)
        {
            WorkspacePicker.Action(controls, "Soundscape mixer…", "Volume", ShowAmbientMixer);
            WorkspacePicker.Action(controls, "Media controls", "Play", ToggleMediaStrip);
        }
        return () =>
        {
            TimeSpan elapsed = session.Elapsed;
            TimeSpan breakTime = breaks.TotalAt(elapsed);
            TimeSpan nonBreak = elapsed - breakTime;
            bool onBreak = breaks.Started is not null;
            bool hasSprint = sprint.Deadline is not null;
            bool running = sprint.IsRunning(nonBreak);
            summary.Visibility = workspacePreferences.ShowClock ? Visibility.Visible : Visibility.Collapsed;
            if (workspacePreferences.ShowClock)
                summary.Text = $"Session elapsed: {ClockText(elapsed)}\nNon-break elapsed: {ClockText(nonBreak)}\nRecorded breaks: {ClockText(breakTime)} ({breaks.Count})\nCurrent working interval: {ClockText(breaks.IntervalAt(elapsed))}";
            sprintStatus.Visibility = sprintBar.Visibility = home && hasSprint ? Visibility.Visible : Visibility.Collapsed;
            if (home && hasSprint)
            {
                sprintStatus.Text = running ? $"Sprint remaining: {ClockText(sprint.Remaining(nonBreak))}" + (onBreak ? " (paused)" : "") :
                    "Sprint elapsed. Continue or stop whenever ready.";
                sprintBar.Value = 100 * (1 - sprint.Remaining(nonBreak).TotalSeconds / sprint.Duration.TotalSeconds);
            }
            presets.Visibility = home ? Visibility.Visible : Visibility.Collapsed;
            presets.IsEnabled = !running && !onBreak;
            clear.Visibility = home && hasSprint ? Visibility.Visible : Visibility.Collapsed;
            clear.Content = running ? "Cancel sprint" : "Dismiss timer";
            section.Visibility = home || workspacePreferences.ShowClock ? Visibility.Visible : Visibility.Collapsed;
        };
    }

    /// <summary>Creates a collapsed, manually browsed puppy corner with no timers, activity tracking or downloads.</summary>
    /// <param name="column">Dashboard column receiving the optional corner.</param>
    private static void BuildDashboardPuppies(Panel column)
    {
        var content = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        var expander = new Expander
        {
            Header = "Puppy corner (optional)",
            IsExpanded = false,
            Content = content,
            Margin = new Thickness(0, 0, 0, 12)
        };
        var name = new TextBlock { FontWeight = FontWeights.SemiBold, FontSize = 18, TextWrapping = TextWrapping.Wrap };
        var message = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 8) };
        content.Children.Add(name);
        content.Children.Add(message);
        var actions = new WrapPanel();
        content.Children.Add(actions);
        int index = 0;
        void Refresh()
        {
            var puppy = FocusDashboardTools.Puppies[index];
            name.Text = $"{puppy.Name} ({index + 1}/{FocusDashboardTools.Puppies.Count})";
            message.Text = puppy.Message;
        }
        WorkspacePicker.Action(actions, "Previous puppy", "Back", () =>
        {
            index = FocusDashboardTools.PuppyIndex(index, -1);
            Refresh();
        });
        WorkspacePicker.Action(actions, "Next puppy", "Forward", () =>
        {
            index = FocusDashboardTools.PuppyIndex(index, 1);
            Refresh();
        });
        Refresh();
        column.Children.Add(expander);
    }
}
