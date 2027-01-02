using Lockdown_and_Focus.Dashboard;
using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Threading;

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
        CancellationTokenSource? scanCancellation = null;
        int scanGeneration = 0;
        var query = WorkspacePicker.Search(header, "Page title or source text", list, () => submit?.Invoke() == true);
        var mode = new ComboBox { ItemsSource = new[] { "Page titles", "Markdown source" }, SelectedIndex = 0 };
        System.Windows.Automation.AutomationProperties.SetName(mode, "Notebook search scope");
        header.Children.Add(mode);
        var matchCase = new CheckBox { Content = "Match case (source only)", Margin = new Thickness(0, 6, 0, 6) };
        header.Children.Add(matchCase);
        var pageOrder = new ComboBox { ItemsSource = new[] { "Notebook order", "Title A–Z", "Most source matches" }, SelectedIndex = 0 };
        header.Children.Add(new Label { Content = "Result order", Target = pageOrder });
        header.Children.Add(pageOrder);
        var tools = new WrapPanel();
        header.Children.Add(tools);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        header.Children.Add(status);
        var scanProgress = new ProgressBar { IsIndeterminate = true, Height = 4, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 0) };
        header.Children.Add(scanProgress);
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
        var copyFull = WorkspacePicker.Action(footer, "Copy full page", "Copy", () =>
        {
            if (list.SelectedItem is NotebookPageResult result)
                WorkspacePicker.CopyText(result.Page.Text, message => status.Text = message);
        });
        var copyMatch = WorkspacePicker.Action(footer, "Copy selected excerpt", "Copy", () =>
        {
            if (list.SelectedItem is not NotebookPageResult match || match.Offset < 0) return;
            try { Clipboard.SetText(match.Page.Title + Environment.NewLine + FocusDashboardTools.MatchExcerpt(match.Page.Text, match.Offset, match.Query.Length)); status.Text = "Excerpt copied."; }
            catch (Exception exception) { status.Text = "Could not copy excerpt: " + exception.Message; }
        });
        copyMatch.IsEnabled = copyFull.IsEnabled = false;
        WorkspacePicker.Action(footer, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        void CancelScan()
        {
            scanGeneration++;
            scanCancellation?.Cancel();
            scanCancellation = null;
            scanProgress.Visibility = Visibility.Collapsed;
        }

        NotebookPageResult[] lastResults = Array.Empty<NotebookPageResult>();
        void Publish(NotebookPageResult[] results, bool focusResults)
        {
            lastResults = results;
            results = (pageOrder.SelectedIndex switch
            {
                1 => results.OrderBy(row => row.Title, StringComparer.OrdinalIgnoreCase),
                2 => results.OrderByDescending(row => row.Matches).ThenBy(row => row.Title, StringComparer.OrdinalIgnoreCase),
                _ => results.AsEnumerable()
            }).ToArray();
            var previous = list.SelectedItem as NotebookPageResult;
            list.ItemsSource = results;
            list.SelectedItem = previous is null ? null : results.FirstOrDefault(row => row.Page.Id == previous.Page.Id && row.Query == previous.Query);
            open.IsEnabled = copyFull.IsEnabled = list.SelectedItem is NotebookPageResult;
            copyMatch.IsEnabled = list.SelectedItem is NotebookPageResult match && match.Offset >= 0;
            status.Text = results.Length == 0 ? "No matching pages." :
                $"{results.Length:N0} of {pages.Length:N0} pages" + (mode.SelectedIndex == 1 ? $" · {results.Sum(row => (long)row.Matches):N0} matches" : "");
            if (focusResults) WorkspacePicker.FocusResults(list);
        }

        async Task SearchAsync(bool focusResults = false)
        {
            CancelScan();
            string text = query.Text;
            bool source = mode.SelectedIndex == 1;
            bool exactCase = matchCase.IsChecked == true;
            if (!source)
            {
                Publish(pages.Where(page => FocusCompanion.ResourceSearchMatches(page.Title, text))
                    .Select(page => new NotebookPageResult(page, -1, "")).ToArray(), focusResults);
                return;
            }
            if (text.Length == 0)
            {
                Publish(Array.Empty<NotebookPageResult>(), false);
                status.Text = "Enter literal source text, then choose Search.";
                return;
            }

            var cancellation = new CancellationTokenSource();
            scanCancellation = cancellation;
            int generation = scanGeneration;
            scanProgress.Visibility = Visibility.Visible;
            lastResults = Array.Empty<NotebookPageResult>();
            list.ItemsSource = null;
            open.IsEnabled = copyFull.IsEnabled = copyMatch.IsEnabled = false;
            status.Text = "Searching notebook source…";
            try
            {
                var results = await Task.Run(() =>
                {
                    var matches = new List<NotebookPageResult>();
                    foreach (var page in pages)
                    {
                        cancellation.Token.ThrowIfCancellationRequested();
                        int offset = FocusDashboardTools.PageMatch(page.Text, text, exactCase);
                        if (offset >= 0)
                            matches.Add(new NotebookPageResult(page, offset, text, FocusDashboardTools.PageMatchCount(page.Text, text, exactCase)));
                    }
                    return matches.ToArray();
                }, cancellation.Token);
                if (generation == scanGeneration && !cancellation.IsCancellationRequested)
                    Publish(results, focusResults);
            }
            catch (OperationCanceledException) { }
            catch (Exception exception)
            {
                if (generation == scanGeneration) status.Text = "Search failed: " + exception.Message;
            }
            finally
            {
                if (ReferenceEquals(scanCancellation, cancellation))
                {
                    scanCancellation = null;
                    scanProgress.Visibility = Visibility.Collapsed;
                }
                cancellation.Dispose();
            }
        }

        void QueryChanged()
        {
            CancelScan();
            matchCase.IsEnabled = mode.SelectedIndex == 1;
            if (mode.SelectedIndex == 0) _ = SearchAsync();
            else
            {
                lastResults = Array.Empty<NotebookPageResult>();
                list.ItemsSource = null;
                open.IsEnabled = copyFull.IsEnabled = copyMatch.IsEnabled = false;
                status.Text = "Press Enter or choose Search to scan the current page snapshot.";
            }
        }
        submit = () =>
        {
            if (mode.SelectedIndex != 1) return false;
            _ = SearchAsync(true);
            return true;
        };
        WorkspacePicker.Action(tools, "Search", "Search", async () => await SearchAsync(true));
        WorkspacePicker.Action(tools, "Cancel search", "Close", () =>
        {
            if (scanCancellation is null) return;
            CancelScan();
            status.Text = "Search cancelled. Change the query or search again.";
            query.Focus();
        });
        query.TextChanged += (_, _) => QueryChanged();
        mode.SelectionChanged += (_, _) => QueryChanged();
        pageOrder.SelectionChanged += (_, _) =>
        {
            if (mode.SelectedIndex == 0 || lastResults.Length > 0) Publish(lastResults, false);
        };
        matchCase.Checked += (_, _) => QueryChanged();
        matchCase.Unchecked += (_, _) => QueryChanged();
        dialog.Closed += (_, _) => CancelScan();
        list.SelectionChanged += (_, _) =>
        {
            open.IsEnabled = copyFull.IsEnabled = list.SelectedItem is NotebookPageResult;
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
        list.MouseDoubleClick += (_, args) =>
        {
            if (open.IsEnabled && args.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(list, source) is ListBoxItem)
                open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, open));
        };
        WorkspacePicker.RowMenu(list, menu =>
        {
            if (list.SelectedItem is not NotebookPageResult result) return;
            WorkspacePicker.MenuButton(menu, open);
            WorkspacePicker.MenuButton(menu, copyMatch);
            WorkspacePicker.MenuAction(menu, "Copy page title", () => WorkspacePicker.CopyText(result.Page.Title, message => status.Text = message), glyph: "Copy");
            WorkspacePicker.MenuAction(menu, "Copy full page Markdown", () => WorkspacePicker.CopyText(result.Page.Text, message => status.Text = message), glyph: "Copy");
            WorkspacePicker.MenuAction(menu, "Read complete page source…", () =>
                WorkspaceDialog.ShowReport(dialog, result.Page.Title, result.Page.Text), glyph: "Note");
            WorkspacePicker.MenuAction(menu, "Copy all result titles", () =>
                WorkspacePicker.CopyText(string.Join(Environment.NewLine, list.Items.OfType<NotebookPageResult>().Select(row => row.Title)),
                    message => status.Text = message), glyph: "Copy");
            WorkspacePicker.MenuAction(menu, "Copy match counts", () =>
                WorkspacePicker.CopyText(string.Join(Environment.NewLine, list.Items.OfType<NotebookPageResult>().Select(row => $"{row.Matches:N0} · {row.Title}")),
                    message => status.Text = message), result.Offset >= 0, "Copy");
        });
        WorkspacePicker.EnableActionArrows(root);
        dialog.Content = root;
        dialog.Loaded += (_, _) => query.Focus();
        QueryChanged();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || activeTask is null || captured != focusSessionId || selected is null)
            return;
        var current = NotebookWorkspace.Pages(companion).FirstOrDefault(page => page.Id == selected.Page.Id);
        if (current is null) { Status.Text = "The selected notebook page no longer exists."; return; }
        if (NotebookPanel.Visibility != Visibility.Visible)
            ParkThought_Click(this, new RoutedEventArgs());
        RememberWritingPlace();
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

    /// <summary>Offers explicit choice among all retained session-local closed website entries.</summary>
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
        WorkspacePicker.Describe(list, nameof(ClosedWebsiteChoice.Name), nameof(ClosedWebsiteChoice.Detail), nameof(ClosedWebsiteChoice.Detail));
        var search = WorkspacePicker.Search(header, "Search names or addresses", list);
        var sort = new ComboBox { ItemsSource = new[] { "Most recently closed", "Oldest first", "Name A–Z", "Website host A–Z" }, SelectedIndex = 0 };
        var scope = new ComboBox { ItemsSource = new[] { "Names and addresses", "Names only", "Hosts only" }, SelectedIndex = 0 };
        header.Children.Add(new Label { Content = "Search scope", Target = scope });
        header.Children.Add(scope);
        header.Children.Add(new Label { Content = "Sort closed websites", Target = sort });
        header.Children.Add(sort);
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
        ClosedWebsiteChoice[] displayed = Array.Empty<ClosedWebsiteChoice>();
        void Refresh()
        {
            var previous = list.SelectedItem as ClosedWebsiteChoice;
            var matches = rows.Where(row => FocusCompanion.ResourceSearchMatches(scope.SelectedIndex switch
            {
                1 => row.Name, 2 => row.Address.Host, _ => row.Name + " " + row.Detail
            }, search.Text));
            var visible = (sort.SelectedIndex switch { 1 => matches.Reverse(), 2 => matches.OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase), 3 => matches.OrderBy(row => row.Address.Host, StringComparer.OrdinalIgnoreCase), _ => matches }).ToArray();
            if (!displayed.SequenceEqual(visible))
            {
                displayed = visible;
                list.ItemsSource = visible;
                list.SelectedItem = previous is not null && visible.Contains(previous) ? previous : null;
            }
            open.IsEnabled = copy.IsEnabled = list.SelectedItem is ClosedWebsiteChoice;
            status.Text = visible.Length == 0 ? "No matching closed websites." : $"{visible.Length} of {rows.Length} closed websites";
        }
        search.TextChanged += (_, _) => Refresh();
        sort.SelectionChanged += (_, _) => Refresh();
        scope.SelectionChanged += (_, _) => Refresh();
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
            WorkspacePicker.MenuAction(menu, "Copy visible addresses", () =>
                WorkspacePicker.CopyText(string.Join(Environment.NewLine, displayed.Select(row => row.Address.AbsoluteUri)), message => status.Text = message),
                displayed.Length > 0, "Copy");
            WorkspacePicker.MenuAction(menu, "Copy website host", () =>
                WorkspacePicker.CopyText(item.Address.Host, message => status.Text = message), item.Address.Host.Length > 0, "Copy");
            WorkspacePicker.MenuAction(menu, "Filter to this host", () =>
            {
                scope.SelectedIndex = 2;
                search.Text = item.Address.Host;
                search.Focus();
            }, item.Address.Host.Length > 0, "Search");
        });
        WorkspacePicker.EnableActionArrows(root);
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
