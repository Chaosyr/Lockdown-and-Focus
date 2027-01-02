using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Lockdown_and_Focus.Settings;

/// <summary>Quick selection surface shared by task overrides and global settings. Only explicit input requests a preview.</summary>
internal sealed class ThemeVariantSelector : StackPanel
{
    private readonly ComboBox family = new() { ItemsSource = ThemeVariants.Families, IsTextSearchEnabled = true };
    private readonly ComboBox variant = new() { ItemsSource = ThemeVariants.Appearances };
    private readonly TextBlock sample = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(10, 7, 10, 7) };
    private readonly Border surface = new() { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5) };
    private readonly TextBlock summary = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Action<WorkspacePreferences> preview;
    private bool refreshing;

    /// <summary>Builds a responsive pair of keyboard-accessible selectors and a single live draft sample.</summary>
    /// <param name="preview">The host's existing palette preview action.</param>
    internal ThemeVariantSelector(Action<WorkspacePreferences> preview)
    {
        this.preview = preview;
        var row = new UniformGrid { Columns = 2 };
        foreach (var (label, field) in new[] { ("Theme family", family), ("Appearance", variant) })
        {
            var cell = new StackPanel { Margin = new Thickness(0, 0, 6, 6) };
            cell.Children.Add(new Label { Content = label, Target = field, Padding = new Thickness(0, 0, 0, 4) });
            AutomationProperties.SetName(field, label);
            field.HorizontalAlignment = HorizontalAlignment.Stretch;
            VirtualizingPanel.SetIsVirtualizing(field, true);
            field.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
            cell.Children.Add(field);
            row.Children.Add(cell);
            field.SelectionChanged += Choose;
        }
        family.ToolTip = "Type the start of a family name to jump to it. Keeps the appearance.";
        variant.ToolTip = "Switch the draft within this family. Save to apply.";
        SizeChanged += (_, _) => row.Columns = ActualWidth < 425 ? 1 : 2;
        Children.Add(row);
        surface.Child = sample;
        Children.Add(surface);
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        summary.Margin = new Thickness(0, 4, 0, 8);
        Children.Add(summary);
    }

    /// <summary>Opens the appearance list directly from a focused theme card.</summary>
    internal void Open()
    {
        var field = variant.IsEnabled ? variant : family;
        field.BringIntoView();
        field.Focus();
        field.IsDropDownOpen = true;
    }

    /// <summary>Resolves both values together. Synchronization never creates additional history entries.</summary>
    /// <param name="sender">Changed selector.</param>
    /// <param name="args">Native selection notification.</param>
    private void Choose(object sender, SelectionChangedEventArgs args)
    {
        if (refreshing || family.SelectedItem is not string name) return;
        string label = variant.SelectedItem as string ?? "Soft night";
        if (ThemeVariants.Find(name, label) is { } colors) preview(colors);
    }

    /// <summary>Mirrors card, undo, import and custom-color changes without reapplying a palette.</summary>
    /// <param name="name">Resolved family, absent for custom colors.</param>
    /// <param name="value">Current host draft including typography overrides.</param>
    internal void Refresh(string? name, WorkspacePreferences value)
    {
        refreshing = true;
        try
        {
            family.SelectedItem = name;
            variant.SelectedItem = ThemeVariants.Label(value);
            variant.IsEnabled = name is not null;
            summary.Text = name is null ? "Custom colors · Pick a family to enable appearance switching." :
                $"{name} · {ThemeVariants.Label(value)} · {value.MinimumTextContrast:0.00}:1 contrast";
            surface.Visibility = value.IsValid ? Visibility.Visible : Visibility.Collapsed;
            if (!value.IsValid) return;
            sample.Text = "Next action   ·   Read chapter eight before lunch.";
            sample.FontFamily = WorkspaceFonts.Resolve(value.EffectiveTypography.Prose);
            if (SystemParameters.HighContrast) return;
            surface.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value.Background));
            surface.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value.Separator));
            sample.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value.TextColor));
        }
        finally { refreshing = false; }
    }
}
