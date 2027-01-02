using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Lockdown_and_Focus.Dashboard;

/// <summary>Provides a flat, palette-aware responsive layout for the session dashboards.</summary>
internal static class WorkspaceDashboard
{
    /// <summary>Minimum viewport width in device-independent pixels for two columns.</summary>
    internal const double WideThreshold = 920;

    /// <summary>Groups optional actions without rebuilding the live controls.</summary>
    /// <param name="parent">Section containing the disclosure.</param>
    /// <param name="title">Visible label and accessible name.</param>
    /// <returns>Wrapping host for the optional buttons.</returns>
    internal static WrapPanel More(Panel parent, string title)
    {
        var row = new WrapPanel { Margin = new Thickness(0, 4, 0, 4) };
        var group = new Expander
        {
            Header = new TextBlock { Text = title, TextWrapping = TextWrapping.Wrap },
            Content = row,
            Margin = new Thickness(0, 4, 0, 0)
        };
        System.Windows.Automation.AutomationProperties.SetName(group, title);
        parent.Children.Add(group);
        return row;
    }

    /// <summary>Appends a plain section with an optional supporting description.</summary>
    /// <param name="column">Parent column.</param>
    /// <param name="heading">Section heading.</param>
    /// <param name="description">Optional supporting text.</param>
    /// <returns>The section's content panel.</returns>
    internal static StackPanel Section(Panel column, string heading, string? description = null)
    {
        var content = new StackPanel();
        var section = new Border
        {
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(18, 14, 18, 16),
            Margin = new Thickness(0, 0, 0, 12),
            Child = content
        };
        if (heading is "Next action" or "Focus desk")
        {
            section.BorderThickness = new Thickness(4, 0, 0, 0);
            section.SetResourceReference(Border.BorderBrushProperty, "WorkspaceConfigurationBrush");
        }
        else
            section.SetResourceReference(Border.BorderBrushProperty, "WorkspaceSeparatorBrush");
        section.SetResourceReference(Border.BackgroundProperty, "WorkspaceToolbarBrush");
        section.SetResourceReference(TextElement.ForegroundProperty, "WorkspaceTextBrush");
        column.Children.Add(section);
        var title = new TextBlock
        {
            Text = heading,
            FontSize = 19,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0)
        };
        title.SetResourceReference(TextBlock.FontFamilyProperty, "WorkspaceHeadingFont");
        string glyph = heading switch
        {
            "Next action" or "Focus desk" => "Focus",
            "Recorded goal" or "Recorded progress" => "Check",
            "Checklist" or "Task instructions" => "Tasks",
            "Session at a glance" or "Focus blocks" => "Clock",
            "Breaks & check-ins" or "Breaks & notes" => "Break",
            "Session settings and history" => "Settings",
            "Notebook & notes" or "Intention & stopping point" => "Note",
            "Plan and review progress" => "Calendar",
            _ => "List"
        };
        var row = WorkspaceDesign.Heading(glyph, title);
        row.Margin = new Thickness(0, 0, 0, 10);
        content.Children.Add(row);
        if (!string.IsNullOrWhiteSpace(description))
            content.Children.Add(new TextBlock { Text = description, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
        return content;
    }

    /// <summary>Creates a wide two-column surface that stacks on narrow displays without rebuilding controls.</summary>
    /// <param name="primary">Main work column.</param>
    /// <param name="secondary">Supporting actions column.</param>
    /// <returns>Scrollable dashboard.</returns>
    internal static ScrollViewer Create(FrameworkElement primary, FrameworkElement secondary)
    {
        var grid = new Grid { Margin = new Thickness(16), HorizontalAlignment = HorizontalAlignment.Stretch };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.Children.Add(primary);
        grid.Children.Add(secondary);
        Grid.SetRow(secondary, 1);
        var scroll = new ScrollViewer
        {
            Content = grid,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalContentAlignment = HorizontalAlignment.Stretch
        };
        ConfigureColumns(scroll, grid, secondary);
        return scroll;
    }

    /// <summary>Hosts one dedicated dashboard page with a bounded, scrollable work area.</summary>
    /// <param name="content">Existing page controls, retained for the current session.</param>
    /// <returns>A scrollable surface that does not recreate the page on resize.</returns>
    internal static ScrollViewer ScrollPage(FrameworkElement content)
    {
        content.Margin = new Thickness(16);
        return new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, HorizontalContentAlignment = HorizontalAlignment.Stretch };
    }

    /// <summary>Applies the shared breakpoint to an existing two-column grid without reparenting its controls.</summary>
    internal static void ConfigureColumns(ScrollViewer scroll, Grid grid, FrameworkElement secondary)
    {
        bool wide = false;
        void Reflow()
        {
            bool next = scroll.ViewportWidth >= WideThreshold;
            if (next == wide)
                return;
            wide = next;
            grid.ColumnDefinitions[0].Width = new GridLength(wide ? 1.5 : 1, GridUnitType.Star);
            grid.ColumnDefinitions[1].Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            Grid.SetColumn(secondary, wide ? 1 : 0);
            Grid.SetRow(secondary, wide ? 0 : 1);
            secondary.Margin = wide ? new Thickness(12, 0, 0, 0) : new Thickness(0);
        }
        scroll.Loaded += (sender, args) => Reflow();
        scroll.ScrollChanged += (sender, args) =>
        {
            if (args.ViewportWidthChange != 0)
                Reflow();
        };
    }

    /// <summary>Uses the current workspace accent for recorded progress.</summary>
    /// <param name="bar">Progress indicator.</param>
    internal static void Accent(ProgressBar bar) => bar.SetResourceReference(Control.ForegroundProperty, "WorkspaceConfigurationBrush");
}
