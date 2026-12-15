using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>A page result retains exact page identity and source offset, not a truncated manuscript.</summary>
    private sealed record NotebookPageResult(NotebookPage Page, int Offset, string Query, int Matches = 0)
    {
        public string Title => Page.Title;
        public string Detail => Offset < 0 ? $"{Page.Text.Length:N0} source units" :
            $"{Matches} match(es) · {FocusDashboardTools.MatchExcerpt(Page.Text, Offset, Query.Length)}";
    }

    /// <summary>Locates notebook pages by title or explicitly submitted literal source query.</summary>
    private void ShowNotebookPageFinder()
    {
        if (closing || activeTask is null) return;
        Guid captured = focusSessionId;
        var pages = NotebookWorkspace.Pages(companion);
        var dialog = new Window { Title = "Find notebook pages", Width = 740, Height = 560, MinWidth = 360, MinHeight = 320 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = WorkspaceDialog.Heading("Find notebook pages", "Search",
            "Search page names or submit a literal Markdown source search. Content search returns the first occurrence in each matching page.");
        var list = new ListBox();
        WorkspacePicker.Describe(list, nameof(NotebookPageResult.Title), nameof(NotebookPageResult.Detail));
        Func<bool>? submit = null;
        var query = WorkspacePicker.Search(header, "Page title or source text", list, () => submit?.Invoke() == true);
        var mode = new ComboBox { ItemsSource = new[] { "Page titles", "Markdown source" }, SelectedIndex = 0 };
        System.Windows.Automation.AutomationProperties.SetName(mode, "Notebook search scope");
        header.Children.Add(mode);
        var matchCase = new CheckBox { Content = "Match case (source only)", Margin = new Thickness(0, 6, 0, 6) };
        header.Children.Add(matchCase);
        var tools = new WrapPanel();
        header.Children.Add(tools);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        header.Children.Add(status);
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var footer = WorkspaceDialog.Actions();
        NotebookPageResult? selected = null;
        var open = WorkspacePicker.Action(footer, "Open selected page", "Forward", () =>
        {
            if (list.SelectedItem is NotebookPageResult result)
            {
                selected = result;
                dialog.DialogResult = true;
            }
        });
        var copyMatch = WorkspacePicker.Action(footer, "Copy selected excerpt", "Copy", () =>
        {
            if (list.SelectedItem is not NotebookPageResult match || match.Offset < 0) return;
            try { Clipboard.SetText(match.Page.Title + Environment.NewLine + FocusDashboardTools.MatchExcerpt(match.Page.Text, match.Offset, match.Query.Length)); status.Text = "Excerpt copied."; }
            catch (Exception exception) { status.Text = "Could not copy excerpt: " + exception.Message; }
        });
        copyMatch.IsEnabled = false;
        WorkspacePicker.Action(footer, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        void Search()
        {
            string text = query.Text;
            bool source = mode.SelectedIndex == 1;
            bool exactCase = matchCase.IsChecked == true;
            var results = source ? (text.Length == 0 ? Array.Empty<NotebookPageResult>() :
                pages.Select(page => new NotebookPageResult(page, FocusDashboardTools.PageMatch(page.Text, text, exactCase), text))
                    .Where(row => row.Offset >= 0).Select(row => row with { Matches = FocusDashboardTools.PageMatchCount(row.Page.Text, text, exactCase) }).ToArray()) :
                pages.Where(page => FocusCompanion.ResourceSearchMatches(page.Title, text)).Select(page => new NotebookPageResult(page, -1, "")).ToArray();
            list.ItemsSource = results;
            list.SelectedIndex = -1;
            open.IsEnabled = false;
            status.Text = source && text.Length == 0 ? "Enter literal source text, then choose Search." :
                results.Length == 0 ? "No matching pages." : $"{results.Length} of {pages.Length} pages";
        }
        void QueryChanged()
        {
            matchCase.IsEnabled = mode.SelectedIndex == 1;
            if (mode.SelectedIndex == 0) Search();
            else
            {
                list.ItemsSource = null;
                open.IsEnabled = false;
                status.Text = "Press Enter or choose Search to scan the current page snapshot.";
            }
        }
        submit = () =>
        {
            if (mode.SelectedIndex != 1) return false;
            Search();
            return true;
        };
        WorkspacePicker.Action(tools, "Search", "Search", () => { Search(); WorkspacePicker.FocusResults(list); });
        query.TextChanged += (_, _) => QueryChanged();
        mode.SelectionChanged += (_, _) => QueryChanged();
        matchCase.Checked += (_, _) => QueryChanged();
        matchCase.Unchecked += (_, _) => QueryChanged();
        list.SelectionChanged += (_, _) =>
        {
            open.IsEnabled = list.SelectedItem is NotebookPageResult;
            copyMatch.IsEnabled = list.SelectedItem is NotebookPageResult match && match.Offset >= 0;
        };
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter && open.IsEnabled)
            {
                open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, open));
                args.Handled = true;
            }
        };
        WorkspacePicker.RowMenu(list, menu =>
        {
            if (list.SelectedItem is not NotebookPageResult result) return;
            WorkspacePicker.MenuButton(menu, open);
            WorkspacePicker.MenuButton(menu, copyMatch);
            WorkspacePicker.MenuAction(menu, "Copy page title", () => WorkspacePicker.CopyText(result.Page.Title, message => status.Text = message), glyph: "Copy");
            WorkspacePicker.MenuAction(menu, "Copy full page Markdown", () => WorkspacePicker.CopyText(result.Page.Text, message => status.Text = message), glyph: "Copy");
        });
        dialog.Content = root;
        dialog.Loaded += (_, _) => query.Focus();
        QueryChanged();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || captured != focusSessionId || selected is null)
            return;
        var current = NotebookWorkspace.Pages(companion).FirstOrDefault(page => page.Id == selected.Page.Id);
        if (current is null) { Status.Text = "The selected notebook page no longer exists."; return; }
        if (NotebookPanel.Visibility != Visibility.Visible)
            ParkThought_Click(this, new RoutedEventArgs());
        if (splitNotebook && current.Id == secondNotebookPageId)
            SetNotebookTarget(true, false);
        else
        {
            notebookPageId = current.Id;
            SetNotebookTarget(false, false);
        }
        SynchronizeNotebook();
        if (selected.Offset >= 0)
        {
            int offset = FocusDashboardTools.PageMatch(current.Text, selected.Query, matchCase.IsChecked == true);
            if (offset >= 0) ActiveNotebookSource.Select(offset, selected.Query.Length);
            else Status.Text = "Source changed; opened the page without selecting a stale match.";
        }
        RestoreNotebookSelection();
        SaveTaskCheckpoint();
    }

    /// <summary>Offers explicit choice among the bounded existing session-local closed website entries.</summary>
    private void ShowRecentlyClosed()
    {
        if (closing || activeTask is null || closedWebsites.Count == 0) return;
        Guid captured = focusSessionId;
        var snapshot = closedWebsites.ToArray();
        var rows = snapshot.Select((item, index) => new ClosedWebsiteChoice(index, item.Name, item.Address)).ToArray();
        var dialog = new Window { Title = "Recently closed websites", Width = 680, Height = 440, MinWidth = 320, MinHeight = 300 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = WorkspaceDialog.Heading("Recently closed websites", "History", "Session-local temporary tabs only. Reopening uses the usual workspace navigation.");
        var list = new ListBox();
        WorkspacePicker.Describe(list, nameof(ClosedWebsiteChoice.Name), nameof(ClosedWebsiteChoice.Detail));
        var search = WorkspacePicker.Search(header, "Search names or addresses", list);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        header.Children.Add(status);
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var footer = WorkspaceDialog.Actions();
        ClosedWebsiteChoice? chosen = null;
        var open = WorkspacePicker.Action(footer, "Reopen selected", "Forward", () =>
        {
            if (list.SelectedItem is ClosedWebsiteChoice item) { chosen = item; dialog.DialogResult = true; }
        });
        var copy = WorkspacePicker.Action(footer, "Copy address", "Copy", () =>
        {
            if (list.SelectedItem is not ClosedWebsiteChoice item) return;
            try { Clipboard.SetText(item.Address.AbsoluteUri); status.Text = "Address copied."; }
            catch (Exception exception) { status.Text = "Could not copy address: " + exception.Message; }
        });
        WorkspacePicker.Action(footer, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        void Refresh()
        {
            var previous = list.SelectedItem as ClosedWebsiteChoice;
            var visible = rows.Where(row => FocusCompanion.ResourceSearchMatches(row.Name + " " + row.Detail, search.Text)).ToArray();
            list.ItemsSource = visible;
            list.SelectedItem = previous is not null && visible.Contains(previous) ? previous : null;
            open.IsEnabled = copy.IsEnabled = list.SelectedItem is ClosedWebsiteChoice;
            status.Text = visible.Length == 0 ? "No matching closed websites." : $"{visible.Length} of {rows.Length} closed websites";
        }
        search.TextChanged += (_, _) => Refresh();
        list.SelectionChanged += (_, _) => open.IsEnabled = copy.IsEnabled = list.SelectedItem is ClosedWebsiteChoice;
        list.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None || !open.IsEnabled) return;
            args.Handled = true;
            open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, open));
        };
        list.MouseDoubleClick += (_, args) =>
        {
            if (open.IsEnabled && args.OriginalSource is DependencyObject source &&
                ItemsControl.ContainerFromElement(list, source) is ListBoxItem)
                open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, open));
        };
        WorkspacePicker.RowMenu(list, menu =>
        {
            if (list.SelectedItem is not ClosedWebsiteChoice item) return;
            WorkspacePicker.MenuButton(menu, open);
            WorkspacePicker.MenuButton(menu, copy);
            WorkspacePicker.MenuAction(menu, "Copy title and address", () =>
                WorkspacePicker.CopyText(item.Name + Environment.NewLine + item.Address.AbsoluteUri, message => status.Text = message), glyph: "Copy");
        });
        dialog.Content = root;
        dialog.Loaded += (_, _) => search.Focus();
        Refresh();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || captured != focusSessionId || chosen is null) return;
        if (!closedWebsites.SequenceEqual(snapshot))
        {
            Status.Text = "Recently closed websites changed; reopen the chooser to select a current entry.";
            return;
        }
        try
        {
            OpenWorkspaceLink(chosen.Address);
            int index = closedWebsites.FindIndex(item => item == snapshot[chosen.Index]);
            if (closedWebsites.SequenceEqual(snapshot)) closedWebsites.RemoveAt(chosen.Index);
            else if (index >= 0) closedWebsites.RemoveAt(index);
        }
        catch (Exception exception) { Status.Text = "Could not reopen page: " + exception.Message; }
    }

    /// <summary>Exact closed website entry and its snapshot index.</summary>
    private sealed record ClosedWebsiteChoice(int Index, string Name, Uri Address)
    {
        public string Detail => Address.AbsoluteUri;
    }
}
