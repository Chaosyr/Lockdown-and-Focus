using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Guards asynchronous quotation reads across task changes.</summary>
    internal Guid QuotationSession => focusSessionId;

    /// <summary>Shows the exact Markdown draft before appending to the captured notebook page.</summary>
    /// <param name="text">Selected article text.</param>
    /// <param name="title">Page title as supplied by the browser.</param>
    /// <param name="address">Verified browser address.</param>
    /// <param name="current">Original navigation and session guard.</param>
    internal void ReviewQuotation(string text, string title, string address, Func<bool> current)
    {
        if (closing || activeTask is null || !current()) return;
        var page = ActiveNotebookPage();
        var source = ActiveNotebookSource;
        var date = DateTime.Today;
        var dialog = WriterDialog("Quote selection", "Append to " + page.Title + " · Change pages in Notebook before capture to choose another destination.", out var body, 680);
        var location = new TextBox();
        body.Children.Add(new Label { Content = "Entered locator · chapter, page, section, timestamp or anchor", Target = location });
        body.Children.Add(location);
        var preview = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, MaxHeight = 280, MinLines = 4,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        body.Children.Add(new Label { Content = "Markdown preview · quoted text followed by source", Target = preview });
        body.Children.Add(preview);
        var message = new TextBlock { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(message);
        var actions = WriterActions(dialog);
        var copy = WorkspacePicker.Action(actions, "Copy locator", "Copy", () =>
            WorkspacePicker.CopyText(location.Text.Trim(), value => message.Text = value));
        void Refresh()
        {
            copy.IsEnabled = !string.IsNullOrWhiteSpace(location.Text);
            preview.Text = ResearchNote.Quotation(text, title, address, date, location.Text);
        }
        location.TextChanged += (_, _) => Refresh();
        Refresh();
        WorkspacePicker.Action(actions, "Append quotation", "Add", () =>
        {
            if (closing || activeTask is null || !current() || ActiveNotebookPageId != page.Id ||
                source != ActiveNotebookSource || source.Text != page.Text || ActiveNotebookPage() != page ||
                !NotebookWorkspace.Pages(companion).Contains(page))
            {
                message.Text = "Source or destination changed. Cancel and select the passage again.";
                return;
            }
            companion = NotebookWorkspace.SetText(companion, page.Id, NotebookMarkup.AppendDraft(page.Text, preview.Text));
            dialog.DialogResult = true;
            SynchronizeNotebook();
            SaveTaskCheckpoint();
        });
        WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
        WorkspaceDialog.Show(dialog, this);
    }
}
