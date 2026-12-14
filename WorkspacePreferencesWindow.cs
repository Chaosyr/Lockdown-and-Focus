using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

/// <summary>Edits presentation without changing task definitions, session state or exit behavior.</summary>
internal sealed class WorkspacePreferencesWindow : Window
{
    /// <summary>Accepted workspace settings.</summary>
    internal WorkspacePreferences Result { get; private set; }

    /// <summary>Creates the appearance editor.</summary>
    /// <param name="current">Current workspace settings.</param>
    internal WorkspacePreferencesWindow(WorkspacePreferences current)
    {
        Result = current;
        Title = "Workspace settings";
        Width = 480;
        MinWidth = 320;
        MaxHeight = SystemParameters.WorkArea.Height;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "Appearance", FontSize = 24, FontWeight = FontWeights.SemiBold });
        Slider AddSlider(string label, int minimum, int maximum, int value)
        {
            var text = new TextBlock { Text = label + ": " + value, Margin = new Thickness(0, 12, 0, 4) };
            var slider = new Slider { Minimum = minimum, Maximum = maximum, Value = value, TickFrequency = 1, IsSnapToTickEnabled = true };
            slider.ValueChanged += (_, _) => text.Text = label + ": " + (int)slider.Value;
            System.Windows.Automation.AutomationProperties.SetName(slider, label);
            panel.Children.Add(text);
            panel.Children.Add(slider);
            return slider;
        }
        var heading = AddSlider("Task text size", 18, 48, current.HeadingSize);
        var margin = AddSlider("Application content margin", 0, 32, current.ContentMargin);
        var next = new CheckBox { Content = "Show next action", IsChecked = current.ShowNextAction, Margin = new Thickness(0, 12, 0, 4) };
        var helper = new CheckBox { Content = "Show toolbar helper text", IsChecked = current.ShowHelper, Margin = new Thickness(0, 4, 0, 4) };
        var clock = new CheckBox { Content = "Show elapsed time", IsChecked = current.ShowClock, Margin = new Thickness(0, 4, 0, 4) };
        panel.Children.Add(next);
        panel.Children.Add(helper);
        panel.Children.Add(clock);
        var actions = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        var reset = new Button { Content = "Restore defaults", Margin = new Thickness(0, 0, 8, 4) };
        reset.Click += (_, _) =>
        {
            var defaults = WorkspacePreferences.Default;
            heading.Value = defaults.HeadingSize;
            margin.Value = defaults.ContentMargin;
            next.IsChecked = defaults.ShowNextAction;
            helper.IsChecked = defaults.ShowHelper;
            clock.IsChecked = defaults.ShowClock;
        };
        var save = new Button { Content = "Save", IsDefault = true, Margin = new Thickness(0, 0, 8, 4) };
        save.Click += (_, _) =>
        {
            Result = new WorkspacePreferences((int)heading.Value, (int)margin.Value, next.IsChecked == true, helper.IsChecked == true, clock.IsChecked == true);
            DialogResult = true;
        };
        actions.Children.Add(reset);
        actions.Children.Add(save);
        actions.Children.Add(new Button { Content = "Cancel", IsCancel = true, Margin = new Thickness(0, 0, 0, 4) });
        panel.Children.Add(actions);
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }
}
