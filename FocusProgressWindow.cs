using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

/// <summary>
/// Edits a private in-memory session checkpoint without changing the task configuration or exit rules.
/// </summary>
internal sealed class FocusProgressWindow : Window
{
    /// <summary>Last accepted checkpoint, or the original when cancelled.</summary>
    internal FocusProgress Result { get; private set; }

    /// <summary>Creates the optional progress and next-action editor.</summary>
    /// <param name="task">Visible task name.</param>
    /// <param name="current">Existing session checkpoint.</param>
    internal FocusProgressWindow(string task, FocusProgress current)
    {
        Result = current;
        Title = "Focus progress";
        Width = 520;
        MinWidth = 320;
        MaxHeight = SystemParameters.WorkArea.Height;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = task, FontSize = 22, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new TextBlock { Text = "Optional checkpoint. Record what you have achieved and what you will do next. You can take breaks or leave regardless of progress.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 12) });
        TextBox Field(string label, string value)
        {
            var input = new TextBox { Text = value, Margin = new Thickness(0, 0, 0, 8), Padding = new Thickness(6) };
            panel.Children.Add(new Label { Content = label, Target = input });
            panel.Children.Add(input);
            return input;
        }

        var unit = Field("Units (e.g. pages, lessons)", current.Unit);
        var target = Field("Target (0 = no numerical goal)", current.Target.ToString());
        var completed = Field("Completed", current.Completed.ToString());
        var next = Field("Next action / if distracted, I will…", current.NextAction);
        var intervals = new[] { 0, 15, 25, 45, 60 };
        var reminders = new ComboBox { ItemsSource = intervals.Select(value => value == 0 ? "Off" : value + " minutes").ToArray(), SelectedIndex = Array.IndexOf(intervals, current.CheckInMinutes), Margin = new Thickness(0, 0, 0, 8) };
        panel.Children.Add(new Label { Content = "Gentle check-in reminder", Target = reminders });
        panel.Children.Add(reminders);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) };
        panel.Children.Add(status);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var save = new Button { Content = "Save checkpoint", IsDefault = true, Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = new Thickness(12, 6, 12, 6) };
        save.Click += (_, _) =>
        {
            int interval = reminders.SelectedIndex >= 0 ? intervals[reminders.SelectedIndex] : 0;
            if (!FocusProgress.TryCreate(unit.Text, target.Text, completed.Text, next.Text, interval, out FocusProgress result))
            {
                status.Text = "Enter whole numbers between 0 and 1,000,000 for target and completed.";
                return;
            }
            Result = result;
            DialogResult = true;
        };
        actions.Children.Add(save);
        actions.Children.Add(cancel);
        panel.Children.Add(actions);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }
}
