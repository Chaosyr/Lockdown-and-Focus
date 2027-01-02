using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Writing;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Win32;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Opens a read-only side-by-side comparison of two notebook pages or chosen local text files.</summary>
    private void ShowDocumentComparison()
    {
        if (closing) return;
        var pages = activeTask is null ? Array.Empty<NotebookPage>() : NotebookWorkspace.Pages(companion);
        DocumentComparisonSide? left = pages.Length > 0
            ? new DocumentComparisonSide("Notebook page: " + pages[0].Title + " (read-only)", pages[0].Text, true, pages[0].Id == Guid.Empty ? null : pages[0].Id)
            : null;
        DocumentComparisonSide? right = pages.Length > 1
            ? new DocumentComparisonSide("Notebook page: " + pages[1].Title + " (read-only)", pages[1].Text, true, pages[1].Id == Guid.Empty ? null : pages[1].Id)
            : left;
        var dialog = WriterDialog("Side-by-side document comparison",
            "Compare any two notebook pages or explicitly chosen local text files at line or word granularity. Both sources are captured read-only and are never changed by this dialog. No native window is opened or captured.",
            out var panel, 980);
        var sources = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        sources.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        sources.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        sources.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var leftPanel = new StackPanel();
        var rightPanel = new StackPanel();
        Grid.SetColumn(leftPanel, 0); Grid.SetColumn(rightPanel, 2);
        var leftPages = new ComboBox { ItemsSource = pages, DisplayMemberPath = nameof(NotebookPage.Title), SelectedIndex = pages.Length > 0 ? 0 : -1, Margin = new Thickness(0, 0, 0, 4) };
        var rightPages = new ComboBox { ItemsSource = pages, DisplayMemberPath = nameof(NotebookPage.Title), SelectedIndex = pages.Length > 1 ? 1 : pages.Length > 0 ? 0 : -1, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(leftPages, "Left notebook page");
        AutomationProperties.SetName(rightPages, "Right notebook page");
        AutomationProperties.SetHelpText(leftPages, "Choose a notebook page for the read-only left side. Choosing a page never edits it.");
        AutomationProperties.SetHelpText(rightPages, "Choose a notebook page for the read-only right side. Choosing a page never edits it.");
        var leftIdentity = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        var rightIdentity = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetLiveSetting(leftIdentity, AutomationLiveSetting.Polite);
        AutomationProperties.SetLiveSetting(rightIdentity, AutomationLiveSetting.Polite);
        var leftFile = new Button { Content = "Load left text file…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 6, 4) };
        WorkspaceIcons.SetGlyph(leftFile, "Search");
        AutomationProperties.SetName(leftFile, "Load left text file");
        AutomationProperties.SetHelpText(leftFile, "Choose one local text file explicitly. It is read only for comparison; nothing is saved, scanned or written back.");
        var rightFile = new Button { Content = "Load right text file…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 4, 6, 4) };
        WorkspaceIcons.SetGlyph(rightFile, "Search");
        AutomationProperties.SetName(rightFile, "Load right text file");
        AutomationProperties.SetHelpText(rightFile, "Choose one local text file explicitly. It is read only for comparison; nothing is saved, scanned or written back.");
        leftPanel.Children.Add(new Label { Content = "Left document", Target = leftPages });
        leftPanel.Children.Add(leftPages);
        leftPanel.Children.Add(leftFile);
        leftPanel.Children.Add(leftIdentity);
        rightPanel.Children.Add(new Label { Content = "Right document", Target = rightPages });
        rightPanel.Children.Add(rightPages);
        rightPanel.Children.Add(rightFile);
        rightPanel.Children.Add(rightIdentity);
        sources.Children.Add(leftPanel); sources.Children.Add(rightPanel);
        panel.Children.Add(sources);
        var mode = new ComboBox { ItemsSource = new[] { "Line diff", "Word diff" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6), HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 180 };
        AutomationProperties.SetName(mode, "Comparison granularity");
        AutomationProperties.SetHelpText(mode, "Line diff compares whole lines. Word diff marks changed word tokens in paired changed lines. Neither mode edits a document.");
        panel.Children.Add(new Label { Content = "Diff option", Target = mode });
        panel.Children.Add(mode);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(summary, "Comparison summary");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        var editTarget = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        AutomationProperties.SetName(editTarget, "Edit target boundary");
        panel.Children.Add(editTarget);
        var comparison = new ListView { Height = 300, MinHeight = 180, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(comparison, "Side-by-side comparison rows");
        AutomationProperties.SetHelpText(comparison, "Each row shows a change marker, left line number and text, and right line number and text. Both sides are read-only.");
        var view = new GridView();
        void Column(string header, string path, double width) => view.Columns.Add(new GridViewColumn { Header = header, Width = width, DisplayMemberBinding = new Binding(path) });
        Column("Change", nameof(DocumentComparisonRow.Marker), 52);
        Column("L line", nameof(DocumentComparisonRow.LeftLine), 52);
        Column("Left text", nameof(DocumentComparisonRow.Left), 360);
        Column("R line", nameof(DocumentComparisonRow.RightLine), 52);
        Column("Right text", nameof(DocumentComparisonRow.Right), 360);
        comparison.View = view;
        panel.Children.Add(comparison);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        AutomationProperties.SetName(feedback, "Comparison copy status");
        AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
        panel.Children.Add(feedback);
        DocumentComparisonResult? latest = null;
        void Compare()
        {
            if (left is null || right is null)
            {
                latest = null; comparison.ItemsSource = null;
                summary.Text = activeTask is null
                    ? "Choose a left and right local text file. No task is active, so no notebook pages are listed."
                    : "Choose both a left and right source. The task has fewer than two notebook pages, so load a local text file for one side if needed.";
                editTarget.Text = "Edit target: none. This comparison never edits notebook pages or local files.";
                return;
            }
            latest = DocumentComparison.Compare(left, right, mode.SelectedIndex == 1 ? DocumentComparisonMode.Word : DocumentComparisonMode.Line);
            comparison.ItemsSource = latest.Rows;
            summary.Text = latest.Summary;
            editTarget.Text = "Left: " + left.Label + " · Right: " + right.Label + ". Edit target: none from this dialog; both sides stay read-only. To edit a notebook page, select it separately in the notebook editor. Local files are never written here.";
            leftIdentity.Text = "Left (read-only): " + left.Label;
            rightIdentity.Text = "Right (read-only): " + right.Label;
        }
        leftFile.Click += (_, _) =>
        {
            if (ChooseComparisonFile("Choose left text file") is { } chosen)
            {
                left = new DocumentComparisonSide("Local file: " + chosen.Label + " (read-only)", chosen.Text, false, null);
                Compare();
            }
        };
        rightFile.Click += (_, _) =>
        {
            if (ChooseComparisonFile("Choose right text file") is { } chosen)
            {
                right = new DocumentComparisonSide("Local file: " + chosen.Label + " (read-only)", chosen.Text, false, null);
                Compare();
            }
        };
        leftPages.SelectionChanged += (_, _) =>
        {
            if (leftPages.SelectedItem is NotebookPage page)
                left = new DocumentComparisonSide("Notebook page: " + page.Title + " (read-only)", page.Text, true, page.Id == Guid.Empty ? null : page.Id);
            Compare();
        };
        rightPages.SelectionChanged += (_, _) =>
        {
            if (rightPages.SelectedItem is NotebookPage page)
                right = new DocumentComparisonSide("Notebook page: " + page.Title + " (read-only)", page.Text, true, page.Id == Guid.Empty ? null : page.Id);
            Compare();
        };
        mode.SelectionChanged += (_, _) => Compare();
        var actions = WriterActions(dialog);
        WorkspacePicker.Action(actions, "Copy comparison", "Copy", () =>
        {
            if (latest is null) { feedback.Text = "Choose both documents before copying."; return; }
            WorkspacePicker.CopyText(latest.CopyText(), message => feedback.Text = message, "side-by-side comparison");
        });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Loaded += (_, _) => mode.Focus();
        Compare();
        WorkspaceDialog.Show(dialog, this);
    }

    /// <summary>Reads one explicitly chosen local text file for a read-only comparison snapshot.</summary>
    /// <param name="title">Picker title that identifies left or right side.</param>
    /// <returns>Display label and text, or null when cancelled or unreadable.</returns>
    private (string Label, string Text)? ChooseComparisonFile(string title)
    {
        var picker = new OpenFileDialog
        {
            Title = title, CheckFileExists = true, Multiselect = false,
            Filter = "Text documents (*.txt;*.md;*.text;*.csv;*.json;*.xml;*.log)|*.txt;*.md;*.text;*.csv;*.json;*.xml;*.log|All files (*.*)|*.*"
        };
        if (picker.ShowDialog(this) != true) return null;
        try
        {
            return (System.IO.Path.GetFileName(picker.FileName), File.ReadAllText(picker.FileName));
        }
        catch (Exception exception)
        {
            Status.Text = "Could not read comparison file: " + exception.Message;
            return null;
        }
    }
}
