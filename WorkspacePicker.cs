using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace Lockdown_and_Focus;

/// <summary>Shared presentation primitives for explicit local selection, preserving native list navigation.</summary>
internal static class WorkspacePicker
{
    /// <summary>Shows a readable primary and secondary value without replacing the original selection identity.</summary>
    internal static void Describe(ListBox list, string primary, string secondary)
    {
        list.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        var stack = new FrameworkElementFactory(typeof(StackPanel));
        stack.SetValue(FrameworkElement.MarginProperty, new Thickness(5, 7, 5, 7));
        var title = new FrameworkElementFactory(typeof(TextBlock));
        title.SetBinding(TextBlock.TextProperty, new Binding(primary));
        title.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
        title.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        stack.AppendChild(title);
        var detail = new FrameworkElementFactory(typeof(TextBlock));
        detail.SetBinding(TextBlock.TextProperty, new Binding(secondary));
        detail.SetValue(TextBlock.FontSizeProperty, 12.0);
        detail.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        detail.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 3, 0, 0));
        stack.AppendChild(detail);
        list.ItemTemplate = new DataTemplate { VisualTree = stack };
    }

    /// <summary>Creates a labeled search box and clear action using ordinary WPF controls.</summary>
    internal static TextBox Search(Panel panel, string label, ListBox results)
    {
        var search = new TextBox { Padding = new Thickness(8, 6, 8, 6) };
        System.Windows.Automation.AutomationProperties.SetName(search, label);
        panel.Children.Add(new Label { Content = label, Target = search, Padding = new Thickness(0, 6, 0, 4) });
        var row = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var clear = new Button { Content = "Clear", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(6, 0, 0, 0) };
        WorkspaceIcons.SetGlyph(clear, "Close");
        clear.ToolTip = "Clear " + label.ToLowerInvariant();
        System.Windows.Automation.AutomationProperties.SetName(clear, clear.ToolTip.ToString());
        clear.IsEnabled = false;
        search.TextChanged += (_, _) => clear.IsEnabled = search.Text.Length > 0;
        DockPanel.SetDock(clear, Dock.Right);
        clear.Click += (_, _) => { search.Clear(); search.Focus(); };
        row.Children.Add(clear);
        row.Children.Add(search);
        panel.Children.Add(row);
        search.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape && search.Text.Length > 0)
            {
                search.Clear();
                args.Handled = true;
                return;
            }
            if (args.Key != Key.Enter && args.Key != Key.Down) return;
            if (results.Items.Count > 0)
            {
                results.Focus();
                if (results.SelectedIndex >= 0)
                    results.ScrollIntoView(results.SelectedItem);
            }
            args.Handled = true;
        };
        return search;
    }

    /// <summary>Creates a consistently padded action button without hidden selection or launch behavior.</summary>
    internal static Button Action(Panel panel, string label, string icon, Action action)
    {
        var button = new Button { Content = label, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 6, 4) };
        WorkspaceIcons.SetGlyph(button, icon);
        button.Click += (_, _) => action();
        panel.Children.Add(button);
        return button;
    }
}
