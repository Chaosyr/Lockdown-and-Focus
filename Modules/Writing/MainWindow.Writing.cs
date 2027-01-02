using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Transient presentation only. The normal sidebar width and pane assignments stay intact.</summary>
    private bool writingMode;

    /// <summary>Changes the existing editor's layout without recreating its undo buffer or touching the hosted resource.</summary>
    /// <param name="enabled">Prefer notebook space over the tool column.</param>
    /// <param name="center">Limit the editing grid to a readable measure.</param>
    private void SetWritingMode(bool enabled, bool center = false)
    {
        writingMode = enabled;
        WritingReturn.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        NotebookCommandRow.Visibility = NotebookViewRow.Visibility = NotebookStorageHint.Visibility =
            NotebookFormattingTools.Visibility = enabled ? Visibility.Collapsed : Visibility.Visible;
        WritingGrid.MaxWidth = enabled && center ? 840 : double.PositiveInfinity;
        NotebookSplitter.Visibility = enabled ? Visibility.Collapsed : NotebookPanel.Visibility;
        ResizeNotebook(notebookWidth);
        if (enabled) RestoreNotebookSelection();
    }

    /// <summary>Returns to the current dock and previously chosen sidebar width in one action.</summary>
    private void WritingReturn_Click(object sender, RoutedEventArgs e)
    {
        SetWritingMode(false);
        RestoreNotebookSelection();
    }

    /// <summary>Explicit navigation snapshot. No typed text or individual input events are retained.</summary>
    /// <param name="Page">Stable task-local page identity.</param>
    /// <param name="Second">Preferred split pane.</param>
    /// <param name="Formatted">Whether the rendered editor was targeted.</param>
    /// <param name="Offset">Original selection start.</param>
    /// <param name="Length">Original selection length.</param>
    /// <param name="Scroll">Editor vertical offset in DIPs.</param>
    /// <param name="Revision">Session-local source fingerprint for rejecting changed destinations.</param>
    /// <param name="Label">Title and caret location for the navigation menu.</param>
    private sealed record WritingPlace(Guid Page, bool Second, bool Formatted, int Offset, int Length, double Scroll, string Revision, string Label);

    /// <summary>Prior explicit locations in this task session.</summary>
    private readonly Stack<WritingPlace> writingBack = new();
    /// <summary>Return path after Back, cleared by any new explicit jump.</summary>
    private readonly Stack<WritingPlace> writingForward = new();

    /// <summary>Checks exact UTF-16 identity without retaining obsolete drafts in navigation history.</summary>
    /// <param name="source">Unmodified editor buffer.</param>
    /// <returns>Digest for a local equality check.</returns>
    private static string WritingFingerprint(string source) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(source.AsSpan())));

    /// <summary>Captures the active editor only when leaving a location explicitly.</summary>
    /// <returns>Page identity and view state for the current revision.</returns>
    private WritingPlace CurrentWritingPlace()
    {
        var source = ActiveNotebookSource;
        double scroll = formattedNotebookTarget ? ActiveNotebookRich.VerticalOffset : source.VerticalOffset;
        return new(ActiveNotebookPageId, secondNotebookTarget, formattedNotebookTarget, source.SelectionStart,
            source.SelectionLength, scroll, WritingFingerprint(source.Text),
            $"{ActiveNotebookPage().Title} · position {source.SelectionStart + 1}");
    }

    /// <summary>Starts a new navigation branch without recording ordinary caret movement.</summary>
    private void RememberWritingPlace()
    {
        var place = CurrentWritingPlace();
        if (!writingBack.TryPeek(out var last) || last != place) writingBack.Push(place);
        writingForward.Clear();
    }

    /// <summary>Restores a valid location without redirecting a deleted or changed target to another page.</summary>
    /// <param name="back">Travel toward earlier locations when true.</param>
    private void TravelWritingHistory(bool back)
    {
        var from = back ? writingBack : writingForward;
        if (!from.TryPop(out var place)) return;
        var page = NotebookWorkspace.Pages(companion).FirstOrDefault(item => item.Id == place.Page);
        if (page is null || WritingFingerprint(page.Text) != place.Revision ||
            place.Offset > page.Text.Length - place.Length)
        {
            Status.Text = "Skipped an edited or deleted notebook destination.";
            return;
        }
        (back ? writingForward : writingBack).Push(CurrentWritingPlace());
        bool second = splitNotebook && (page.Id == secondNotebookPageId || (page.Id != notebookPageId && place.Second));
        bool switchPage = page.Id != (second ? secondNotebookPageId : notebookPageId);
        if (second) secondNotebookPageId = page.Id;
        else notebookPageId = page.Id;
        SetNotebookTarget(second, place.Formatted);
        if (switchPage) SynchronizeNotebook();
        var editor = ActiveNotebookSource;
        editor.Select(place.Offset, place.Length);
        RestoreNotebookSelection();
        if (formattedNotebookTarget == place.Formatted)
        {
            if (place.Formatted) ActiveNotebookRich.ScrollToVerticalOffset(place.Scroll);
            else editor.ScrollToVerticalOffset(place.Scroll);
        }
        Status.Text = place.Label;
    }

    /// <summary>Checks a frozen page locally. A jump requires the same session, pane and source.</summary>
    private void ShowDocumentReview()
    {
        Guid sessionId = focusSessionId, pageId = ActiveNotebookPageId;
        string snapshot = ActiveNotebookSource.Text;
        var dialog = new Window { Title = "Document review", Width = 700, Height = 560 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = WorkspaceDialog.Heading(dialog.Title, "Check", "Possible issues only. Literal markers may also occur in examples. Jump selects text without changing it.");
        var checks = new WrapPanel();
        header.Children.Add(checks);
        var tasksCheck = new CheckBox { Content = "TODOs", IsChecked = true, Margin = new Thickness(4) };
        var refs = new CheckBox { Content = "Placeholder references", IsChecked = true, Margin = new Thickness(4) };
        var titles = new CheckBox { Content = "Repeated headings", IsChecked = true, Margin = new Thickness(4) };
        var count = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(count, System.Windows.Automation.AutomationLiveSetting.Polite);
        header.Children.Add(count);
        var list = new ListBox { DisplayMemberPath = nameof(NotebookReview.Label) };
        System.Windows.Automation.AutomationProperties.SetName(list, "Review candidates");
        var actions = WorkspaceDialog.Actions();
        var jump = WorkspacePicker.Action(actions, "Jump", "Forward", () => dialog.DialogResult = true);
        jump.IsEnabled = false;
        jump.IsDefault = true;
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        list.SelectionChanged += (_, _) => jump.IsEnabled = list.SelectedItem is NotebookReview;
        void Refresh()
        {
            var results = NotebookReview.Scan(snapshot, tasksCheck.IsChecked == true, refs.IsChecked == true, titles.IsChecked == true);
            list.ItemsSource = results;
            count.Text = checks.Children.OfType<CheckBox>().Any(box => box.IsChecked == true)
                ? $"{results.Length} possible issues" : "Choose a check.";
        }
        foreach (var box in new[] { tasksCheck, refs, titles })
        {
            checks.Children.Add(box);
            box.Click += (_, _) => Refresh();
        }
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        root.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list));
        dialog.Content = root;
        Refresh();
        if (WorkspaceDialog.Show(dialog, this) != true || list.SelectedItem is not NotebookReview issue || closing) return;
        if (sessionId != focusSessionId || pageId != ActiveNotebookPageId || snapshot != ActiveNotebookSource.Text)
        {
            Status.Text = "Notebook changed. Reopen document review.";
            return;
        }
        RememberWritingPlace();
        ActiveNotebookSource.Select(issue.Offset, issue.Length);
        RestoreNotebookSelection();
    }
}
