using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus.Presentation;

/// <summary>Page navigation for adaptive tab hosts. Never reconstructs content or runs page actions.</summary>
internal static class PageNavigation
{
    /// <summary>Adds page history and a keyboard directory to one host.</summary>
    /// <param name="tabs">Workspace tab control whose pages may be enabled or hidden at runtime.</param>
    internal static void Attach(TabControl tabs)
    {
        TabItem? previous = null;
        bool CanVisit(TabItem? page) => page is { IsEnabled: true, Visibility: Visibility.Visible } && tabs.Items.Contains(page);
        void Visit(TabItem? page)
        {
            if (page is null || !CanVisit(page)) return;
            tabs.SelectedItem = page;
            page.Focus();
            page.BringIntoView();
        }
        tabs.SelectionChanged += (_, e) =>
        {
            if (ReferenceEquals(e.OriginalSource, tabs) && e.RemovedItems.Count > 0)
                previous = e.RemovedItems[0] as TabItem;
        };
        void Directory()
        {
            var menu = new ContextMenu { PlacementTarget = tabs.SelectedItem as TabItem ?? (UIElement)tabs };
            WorkspacePicker.MenuAction(menu, "Previous page · Ctrl+Shift+F8", () => Visit(previous), CanVisit(previous), "Back");
            menu.Items.Add(new Separator());
            foreach (var page in tabs.Items.OfType<TabItem>().Where(CanVisit))
            {
                string label = AutomationProperties.GetName(page);
                if (string.IsNullOrWhiteSpace(label)) label = page.Header as string ?? $"Page {tabs.Items.IndexOf(page) + 1}";
                var item = new MenuItem { Header = label, IsChecked = page.IsSelected };
                item.Click += (_, _) => Visit(page);
                menu.Items.Add(item);
            }
            menu.IsOpen = true;
        }
        tabs.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.F8) return;
            if (Keyboard.Modifiers == ModifierKeys.Control) Directory();
            else if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift)) Visit(previous);
            else return;
            e.Handled = true;
        };
        tabs.Loaded += (_, _) =>
        {
            foreach (var page in tabs.Items.OfType<TabItem>())
                if (page.Header is FrameworkElement header && header.ToolTip is null)
                    header.ToolTip = "Ctrl+F8 lists pages. Ctrl+Shift+F8 returns to the previous page.";
        };
    }
}
