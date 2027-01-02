using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace Lockdown_and_Focus.Presentation;

/// <summary>Shared presentation primitives for explicit local selection, preserving native list navigation.</summary>
internal static class WorkspacePicker
{
    /// <summary>Shows a readable primary and secondary value without replacing the original selection identity.</summary>
    internal static void Describe(ListBox list, string primary, string secondary, string? fullDetail = null)
    {
        list.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VirtualizingPanel.SetScrollUnit(list, ScrollUnit.Pixel);
        VirtualizingPanel.SetIsVirtualizing(list, true);
        VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);
        ScrollViewer.SetCanContentScroll(list, true);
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
        detail.SetValue(TextBlock.FontSizeProperty, 13.0);
        detail.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        detail.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 3, 0, 0));
        stack.AppendChild(detail);
        stack.SetBinding(FrameworkElement.ToolTipProperty, new Binding(fullDetail ?? primary));
        stack.SetBinding(System.Windows.Automation.AutomationProperties.NameProperty, new Binding(primary));
        stack.SetBinding(System.Windows.Automation.AutomationProperties.HelpTextProperty, new Binding(fullDetail ?? secondary));
        list.ItemTemplate = new DataTemplate { VisualTree = stack };
    }

    /// <summary>Creates a labeled search box and clear action using ordinary WPF controls.</summary>
    internal static TextBox Search(Panel panel, string label, ListBox results, Func<bool>? submitQuery = null)
    {
        VirtualizingPanel.SetScrollUnit(results, ScrollUnit.Pixel);
        var search = new TextBox { Padding = new Thickness(8, 6, 8, 6),
            ToolTip = "Type to filter. Escape clears, or moves to results when empty; Down or Enter moves to results. Ctrl+F returns here from results." };
        System.Windows.Automation.AutomationProperties.SetName(search, label);
        System.Windows.Automation.AutomationProperties.SetHelpText(search, "Escape clears the filter, or moves focus to results when empty. Down or Enter moves focus to results. Ctrl+F returns focus here from the result list.");
        if (string.IsNullOrWhiteSpace(System.Windows.Automation.AutomationProperties.GetName(results)))
            System.Windows.Automation.AutomationProperties.SetName(results, label + " results");
        var searchHeading = new DockPanel();
        var count = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(count, System.Windows.Automation.AutomationLiveSetting.Polite);
        void UpdateCount() => count.Text = results.Items.Count switch
        {
            0 => "No results",
            1 => "1 result",
            int total => $"{total:N0} results"
        };
        ((System.Collections.Specialized.INotifyCollectionChanged)results.Items).CollectionChanged += (_, _) => UpdateCount();
        UpdateCount();
        DockPanel.SetDock(count, Dock.Right);
        searchHeading.Children.Add(count);
        searchHeading.Children.Add(new Label { Content = label, Target = search, Padding = new Thickness(0, 6, 0, 4) });
        panel.Children.Add(searchHeading);
        var row = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var clear = new Button { Content = "Clear", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(6, 0, 0, 0) };
        WorkspaceIcons.SetGlyph(clear, "Close");
        clear.ToolTip = "Clear " + label.ToLowerInvariant();
        System.Windows.Automation.AutomationProperties.SetName(clear, clear.ToolTip.ToString());
        System.Windows.Automation.AutomationProperties.SetHelpText(clear, "Clears " + label.ToLowerInvariant() + " and returns focus to the search box.");
        clear.IsEnabled = false;
        search.TextChanged += (_, _) => clear.IsEnabled = search.Text.Length > 0;
        DockPanel.SetDock(clear, Dock.Right);
        clear.Click += (_, _) => { search.Clear(); search.Focus(); };
        row.Children.Add(clear);
        row.Children.Add(search);
        panel.Children.Add(row);
        search.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Up && Keyboard.Modifiers == ModifierKeys.None && results.Items.Count > 0)
            {
                results.SelectedIndex = results.Items.Count - 1;
                FocusResults(results);
                args.Handled = true;
                return;
            }
            if (args.Key == Key.Escape && search.Text.Length > 0)
            {
                search.Clear();
                args.Handled = true;
                return;
            }
            if (args.Key == Key.Escape && search.Text.Length == 0 && results.Items.Count > 0)
            {
                FocusResults(results);
                args.Handled = true;
                return;
            }
            if (args.Key == Key.Back && Keyboard.Modifiers == ModifierKeys.Control && search.Text.Length > 0)
            {
                search.Clear();
                args.Handled = true;
                return;
            }
            if (args.Key == Key.Down && Keyboard.Modifiers == ModifierKeys.Alt && results.Items.Count > 0)
            {
                FocusResults(results);
                args.Handled = true;
                return;
            }
            if (Keyboard.Modifiers != ModifierKeys.None || args.Key is not (Key.Enter or Key.Down)) return;
            if (args.Key == Key.Enter && submitQuery?.Invoke() == true)
            {
                FocusResults(results);
                args.Handled = true;
                return;
            }
            FocusResults(results);
            args.Handled = true;
        };
        results.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                search.Focus();
                search.SelectAll();
                args.Handled = true;
                return;
            }
            if (Keyboard.Modifiers != ModifierKeys.None) return;
            if (args.Key is Key.Home or Key.End && results.Items.Count > 0)
            {
                results.SelectedIndex = args.Key == Key.Home ? 0 : results.Items.Count - 1;
                FocusResults(results);
                args.Handled = true;
                return;
            }
            if (args.Key == Key.Up && args.OriginalSource is DependencyObject source &&
                ItemsControl.ContainerFromElement(results, source) is ListBoxItem item &&
                results.ItemContainerGenerator.IndexFromContainer(item) == 0)
            {
                args.Handled = true;
                search.Focus();
            }
            else if (args.Key == Key.Escape)
            {
                args.Handled = true;
                if (search.Text.Length > 0) search.Clear();
                search.Focus();
            }
            else if (Keyboard.Modifiers == ModifierKeys.None && results.Items.Count > 0 && args.Key is Key.PageUp or Key.PageDown)
            {
                int current = results.SelectedIndex < 0 ? 0 : results.SelectedIndex;
                int target = Math.Clamp(current + (args.Key == Key.PageDown ? 10 : -10), 0, results.Items.Count - 1);
                results.SelectedIndex = target;
                FocusResults(results);
                args.Handled = true;
            }
        };
        return search;
    }

    /// <summary>Focuses the current result, or the first result, without activating it.</summary>
    internal static bool FocusResults(ListBox results)
    {
        if (results.Items.Count == 0) return false;
        if (results.SelectedIndex < 0) results.SelectedIndex = 0;
        var selected = results.SelectedItem;
        if (selected is null && results.Items.Count > 0)
        {
            results.SelectedIndex = 0;
            selected = results.SelectedItem;
        }
        if (selected is null) return false;
        if (results.ItemContainerGenerator.ContainerFromItem(selected) is ListBoxItem realized && realized.IsVisible)
            return realized.Focus();
        results.ScrollIntoView(selected);
        results.UpdateLayout();
        return results.ItemContainerGenerator.ContainerFromItem(selected) is ListBoxItem container ? container.Focus() : results.Focus();
    }

    /// <summary>Enables directional focus on action buttons while leaving text, list and combo-box keys native.</summary>
    internal static void EnableActionArrows(UIElement root)
    {
        root.PreviewKeyDown += (_, args) =>
        {
            if (args.Handled || Keyboard.Modifiers != ModifierKeys.None || Keyboard.FocusedElement is not Button button)
                return;
            FocusNavigationDirection? direction = args.Key switch
            {
                Key.Left => FocusNavigationDirection.Left,
                Key.Right => FocusNavigationDirection.Right,
                Key.Up => FocusNavigationDirection.Up,
                Key.Down => FocusNavigationDirection.Down,
                _ => null
            };
            if (direction is { } next && button.MoveFocus(new TraversalRequest(next)))
                args.Handled = true;
        };
    }

    /// <summary>Creates an action with an explicit target and optional icon.</summary>
    internal static void MenuAction(ItemsControl menu, string label, Action action, bool enabled = true, string? glyph = null, string? disabledReason = null)
    {
        var item = new MenuItem { Header = label, IsEnabled = enabled };
        WorkspaceIcons.SetGlyph(item, glyph ?? WorkspaceIcons.ForLabel(label));
        if (!enabled && !string.IsNullOrWhiteSpace(disabledReason))
        {
            item.ToolTip = disabledReason;
            System.Windows.Automation.AutomationProperties.SetHelpText(item, disabledReason);
        }
        item.Click += (_, _) => action();
        menu.Items.Add(item);
    }

    /// <summary>Creates a native keyboard-navigable submenu with a semantic icon.</summary>
    /// <param name="parent">Owning menu or submenu.</param>
    /// <param name="label">Visible group label.</param>
    /// <param name="glyph">Local icon identity.</param>
    /// <returns>The submenu to populate with existing guarded actions.</returns>
    internal static MenuItem MenuGroup(ItemsControl parent, string label, string glyph)
    {
        var group = new MenuItem { Header = label };
        WorkspaceIcons.SetGlyph(group, glyph);
        parent.Items.Add(group);
        return group;
    }

    /// <summary>Reuses an existing action button's current enabled state and click handler.</summary>
    internal static void MenuButton(ItemsControl menu, Button button, string? label = null)
    {
        MenuAction(menu, label ?? button.Content?.ToString() ?? "Action", () =>
        {
            if (button.IsEnabled) button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, button));
        }, button.IsEnabled, WorkspaceIcons.GetGlyph(button));
        if (menu.Items.Count > 0 && menu.Items[menu.Items.Count - 1] is MenuItem item && button.ToolTip is not null)
            item.ToolTip = button.ToolTip;
    }

    /// <summary>Builds menus from the exact clicked or keyboard-focused list row. Empty space never acts on a stale selection.</summary>
    /// <remarks>Right-clicking within an existing multi-selection preserves it; another row replaces it. No action runs on opening.</remarks>
    internal static void RowMenu(ListBox list, Action<ContextMenu> build, Action? onEmpty = null)
    {
        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem { Header = "Row actions", IsEnabled = false });
        list.ContextMenu = menu;
        bool keyboardRequest = false;
        menu.Closed += (_, _) => keyboardRequest = false;
        list.PreviewKeyDown += (_, args) =>
        {
            bool menuKey = args.Key == Key.Apps || (args.Key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift);
            if (args.Handled || !menuKey || Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase || Keyboard.FocusedElement is ComboBox)
                return;
            if (list.Items.Count == 0)
            {
                args.Handled = true;
                onEmpty?.Invoke();
                return;
            }
            if (list.SelectedIndex < 0)
                list.SelectedIndex = 0;
            var container = list.ItemContainerGenerator.ContainerFromItem(list.SelectedItem) as ListBoxItem;
            if (container is not null)
                container.Focus();
            keyboardRequest = true;
            menu.PlacementTarget = (UIElement?)container ?? list;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
            args.Handled = true;
        };
        list.ContextMenuOpening += (_, args) =>
        {
            bool keyboard = keyboardRequest || (args.CursorLeft < 0 && args.CursorTop < 0);
            DependencyObject? hit = keyboard ? Keyboard.FocusedElement as DependencyObject : list.InputHitTest(Mouse.GetPosition(list)) as DependencyObject;
            var row = hit is null ? null : ItemsControl.ContainerFromElement(list, hit) as ListBoxItem;
            if (row is null && !keyboard)
            {
                args.Handled = true;
                return;
            }
            if (row is not null && !row.IsSelected)
            {
                if (list.SelectionMode != SelectionMode.Single) list.UnselectAll();
                row.IsSelected = true;
            }
            if (list.SelectedItem is null)
            {
                args.Handled = true;
                return;
            }
            menu.Items.Clear();
            build(menu);
            if (menu.Items.Count == 0) args.Handled = true;
        };
        System.Windows.Automation.AutomationProperties.SetHelpText(list, "Use Up and Down to move through rows. Right-click, press Shift+F10 or press the Menu key for available actions.");
    }

    /// <summary>Copies explicit local text and reports errors without replacing the original data.</summary>
    internal static void CopyText(string value, Action<string> feedback)
    {
        if (string.IsNullOrEmpty(value))
        {
            feedback("Nothing to copy.");
            return;
        }
        try { Clipboard.SetText(value); feedback("Copied."); }
        catch (Exception exception) { feedback("Could not copy: " + exception.Message); }
    }

    /// <summary>Copies explicit local text and identifies the copied subject and size in feedback.</summary>
    /// <param name="value">Exact text to copy without rewriting.</param>
    /// <param name="feedback">Visible and live-region feedback callback.</param>
    /// <param name="subject">Short lowercase name for the copied content.</param>
    internal static void CopyText(string value, Action<string> feedback, string subject)
    {
        if (string.IsNullOrEmpty(value))
        {
            feedback("Nothing to copy: " + subject + " is empty.");
            return;
        }
        try
        {
            Clipboard.SetText(value);
            feedback("Copied " + subject + " (" + value.Length.ToString("N0", CultureInfo.InvariantCulture) + " characters).");
        }
        catch (Exception exception) { feedback("Could not copy " + subject + ": " + exception.Message); }
    }

    /// <summary>Updates a button's enabled state and explains disabled actions without changing its click handler.</summary>
    /// <param name="button">Existing action button.</param>
    /// <param name="enabled">Current availability.</param>
    /// <param name="enabledToolTip">Tooltip restored when the action is available.</param>
    /// <param name="disabledReason">Visible and accessible explanation shown while unavailable.</param>
    internal static void SetActionState(Button button, bool enabled, string? enabledToolTip = null, string? disabledReason = null)
    {
        button.IsEnabled = enabled;
        if (enabled)
        {
            if (!string.IsNullOrWhiteSpace(enabledToolTip))
            {
                button.ToolTip = enabledToolTip;
                System.Windows.Automation.AutomationProperties.SetHelpText(button, "Activate: " + enabledToolTip);
            }
            return;
        }
        if (!string.IsNullOrWhiteSpace(disabledReason))
        {
            button.ToolTip = disabledReason;
            System.Windows.Automation.AutomationProperties.SetHelpText(button, disabledReason);
        }
    }

    /// <summary>Creates an action and binds its single click handler.</summary>
    /// <param name="panel">Host for the button.</param>
    /// <param name="label">Visible and accessible name.</param>
    /// <param name="icon">Workspace glyph name.</param>
    /// <param name="action">Operation invoked by explicit activation.</param>
    /// <returns>The newly added button.</returns>
    internal static Button Action(Panel panel, string label, string icon, Action action)
    {
        var button = ActionButton(panel, label, icon);
        button.Click += (_, _) => action();
        return button;
    }

    /// <summary>Creates a button before binding callbacks that need the complete set of controls.</summary>
    /// <param name="panel">Host for the button.</param>
    /// <param name="label">Visible and accessible name.</param>
    /// <param name="icon">Workspace glyph name.</param>
    /// <returns>A fully initialized button with no click handler.</returns>
    internal static Button ActionButton(Panel panel, string label, string icon)
    {
        var button = new Button { Content = label, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 6, 4), ToolTip = label };
        System.Windows.Automation.AutomationProperties.SetName(button, label);
        System.Windows.Automation.AutomationProperties.SetHelpText(button, "Activate " + label + ".");
        WorkspaceIcons.SetGlyph(button, icon);
        panel.Children.Add(button);
        return button;
    }
}
