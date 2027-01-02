using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Research;
using System.Windows;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private Browser? ActiveReadingBrowser => !closing && MainContentFrame.Content is Browser browser ? browser : null;

    /// <summary>Opens the task-local reading desk with the currently displayed browser tab when available.</summary>
    private void ShowReadingDesk() => ShowReadingDesk(ActiveReadingBrowser);

    /// <summary>Opens the task-local reading desk without opening a file, changing notebook text or saving positions.</summary>
    /// <param name="browser">Active browser tab used only for explicit capture and resume, or null when none is displayed.</param>
    internal void ShowReadingDesk(Browser? browser)
    {
        if (closing || activeTask is null || activeTask.TaskName.Length == 0) return;
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        ReadingDeskBookmark[] original;
        try
        {
            original = focusStore.LoadReadingBookmarks(taskName);
        }
        catch (Exception exception)
        {
            WorkspaceDialog.ShowReport(this, "Could not load reading positions", exception.Message);
            return;
        }
        var pages = NotebookWorkspace.Pages(companion);
        var desk = new ReadingDeskWindow(taskName, original, pages, ActiveNotebookPageId, ActiveNotebookSource.Text, browser, focusStore)
        {
            Owner = this
        };
        WorkspaceDialog.Show(desk, this);
        if (closing || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session) return;
        if (desk.CompletionMessage.Length > 0)
            Status.Text = desk.CompletionMessage;
    }

    /// <summary>Saves one explicitly confirmed web reading bookmark for the current task with stale-change checks.</summary>
    /// <param name="browser">Browser tab that captured the page snapshot and requested the action.</param>
    /// <param name="address">Captured supported HTTP(S) page address.</param>
    /// <param name="title">Captured page title or host fallback.</param>
    /// <param name="scrollPercent">Captured bounded fallback scroll percentage.</param>
    internal void SaveReadingBookmark(Browser browser, string address, string title, double scrollPercent)
    {
        if (closing || activeTask is null || activeTask.TaskName.Length == 0) return;
        if (!ReadingDesk.SamePage(address, browser.RetainedAddress))
        {
            Status.Text = "The browser page changed before the reading bookmark was saved. Open the page and choose Save reading bookmark again.";
            return;
        }
        string taskName = activeTask.TaskName;
        Guid session = focusSessionId;
        ReadingDeskBookmark[] original;
        try
        {
            original = focusStore.LoadReadingBookmarks(taskName);
        }
        catch (Exception exception)
        {
            WorkspaceDialog.ShowReport(this, "Could not load reading positions", exception.Message);
            return;
        }
        ReadingDeskBookmark? created = ReadingDeskWindow.ShowWebBookmarkForm(this, address, title, scrollPercent, out string failure);
        if (created is null)
        {
            if (failure.Length > 0) Status.Text = failure;
            return;
        }
        if (closing || activeTask is null || activeTask.TaskName != taskName || focusSessionId != session)
        {
            Status.Text = "The task or session changed. The reading bookmark was not saved.";
            return;
        }
        try
        {
            focusStore.SaveReadingBookmarks(taskName, original, original.Append(created).ToArray());
            Status.Text = "Saved the explicit reading bookmark for this task. Browsing positions are never recorded automatically.";
        }
        catch (Exception exception)
        {
            Status.Text = "Could not save the reading bookmark: " + exception.Message;
        }
    }
}
