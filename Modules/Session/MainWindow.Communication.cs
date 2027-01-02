using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Settings;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private readonly StatusAnnouncementPolicy statusAnnouncementPolicy = new();
    private readonly UndoNoticeController undoNoticeController = new();
    private Action? pendingUndoAction;
    private Func<bool>? pendingUndoStillValid;
    private Guid pendingUndoSession;
    private IInputElement? undoReturnFocus;

    /// <summary>Initializes accessible region labels, announcement state and the nonmodal undo bar.</summary>
    private void InitializeCommunication()
    {
        AutomationProperties.SetName(MainContentFrame, "Resource content area");
        AutomationProperties.SetHelpText(MainContentFrame, "Active workspace page or resource. Hosted websites and native applications keep their own keyboard navigation and input.");
        AutomationProperties.SetName(WorkspaceFooter, "Workspace footer actions");
        AutomationProperties.SetName(UndoNoticeBar, "Undo notification");
        UpdateUndoNoticeBar();
    }

    /// <summary>Applies accepted announcement verbosity and refreshes stale undo availability.</summary>
    private void ApplyCommunicationPreferences()
    {
        statusAnnouncementPolicy.Level = workspacePreferences.StatusAnnouncementLevel;
        UpdateUndoNoticeBar();
    }

    /// <summary>Applies user verbosity and repeat coalescing, then updates a hidden live region without moving focus.</summary>
    /// <param name="kind">Announcement category.</param>
    /// <param name="message">Concise, non-private status text.</param>
    private void AnnounceStatus(StatusAnnouncementKind kind, string message)
    {
        if (closing) return;
        var decision = statusAnnouncementPolicy.Evaluate(kind, message, Environment.TickCount64);
        if (!decision.Announce) return;
        StatusAnnouncer.Text = decision.Text;
        AutomationProperties.SetName(StatusAnnouncer, decision.Text);
        if (UIElementAutomationPeer.CreatePeerForElement(StatusAnnouncer) is { } peer)
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    /// <summary>Checks announcement permission for a modal puzzle view that owns its local feedback region.</summary>
    /// <param name="kind">Announcement category.</param>
    /// <param name="message">Concise, non-private puzzle feedback.</param>
    /// <returns>True when the local modal live region should raise a change event.</returns>
    private bool AllowLocalAnnouncement(StatusAnnouncementKind kind, string message) =>
        !closing && statusAnnouncementPolicy.Evaluate(kind, message, Environment.TickCount64).Announce;

    /// <summary>Offers one exact-token undo action and updates the visible nonmodal bar without taking focus.</summary>
    /// <param name="actionLabel">Short action description.</param>
    /// <param name="detail">Visible concise detail that excludes notebook or task text.</param>
    /// <param name="undoLabel">Short label for the Undo button.</param>
    /// <param name="undo">Exact state-reversing action.</param>
    /// <param name="stillValid">Validation against the exact task, session and state captured at offer time.</param>
    private void OfferUndo(string actionLabel, string detail, string undoLabel, Action undo, Func<bool> stillValid)
    {
        if (closing) return;
        if (UndoNoticeBar is not null && !UndoNoticeBar.IsKeyboardFocusWithin)
            undoReturnFocus = Keyboard.FocusedElement as IInputElement;
        pendingUndoAction = undo;
        pendingUndoStillValid = stillValid;
        pendingUndoSession = focusSessionId;
        undoNoticeController.Offer(actionLabel, detail, undoLabel);
        UpdateUndoNoticeBar();
        AnnounceStatus(StatusAnnouncementKind.Undo, "Undo available for " + actionLabel + ".");
    }

    /// <summary>Clears the active undo offer and its bound delegate.</summary>
    private void ClearUndoNotice()
    {
        undoNoticeController.Clear();
        pendingUndoAction = null;
        pendingUndoStillValid = null;
        UpdateUndoNoticeBar();
    }

    /// <summary>Refreshes visible undo-bar state and hides an offer after a task, session or state change.</summary>
    private void UpdateUndoNoticeBar()
    {
        if (UndoNoticeBar is null || UndoNoticeText is null || UndoNoticeAction is null) return;
        bool wasFocusInBar = UndoNoticeBar.IsKeyboardFocusWithin;
        bool wasVisible = UndoNoticeBar.Visibility == Visibility.Visible;
        var notice = undoNoticeController.Active;
        if (notice is not null && (closing || activeTask is null || pendingUndoSession != focusSessionId ||
            (pendingUndoStillValid is not null && !pendingUndoStillValid())))
        {
            undoNoticeController.Clear();
            pendingUndoAction = null;
            pendingUndoStillValid = null;
            notice = null;
        }
        UndoNoticeBar.Visibility = notice is null ? Visibility.Collapsed : Visibility.Visible;
        if (notice is null)
        {
            UndoNoticeText.Text = "";
            UndoNoticeAction.Content = "Undo";
            if (wasVisible && wasFocusInBar) RestoreUndoFocus();
            else undoReturnFocus = null;
            return;
        }
        UndoNoticeText.Text = notice.Display;
        UndoNoticeAction.Content = notice.UndoLabel;
        AutomationProperties.SetName(UndoNoticeAction, notice.UndoLabel);
        AutomationProperties.SetHelpText(UndoNoticeAction, "Reverses the last exact action (" + notice.ActionLabel + "). Keyboard focus stays where it is.");
    }

    /// <summary>Restores focus after an activated undo-bar control collapses the bar.</summary>
    private void RestoreUndoFocus()
    {
        var target = undoReturnFocus;
        undoReturnFocus = null;
        if (target is UIElement element && element.IsVisible && element.IsEnabled && element.Focus()) return;
        if (target is FrameworkContentElement content && content.Focus()) return;
        var fallback = FirstFocusableControl(WorkspaceFooterStack) ?? FirstFocusableControl(WorkspaceFooter);
        fallback?.Focus();
    }

    /// <summary>Executes the active undo only when its exact token and action state remain valid.</summary>
    private void UndoNotice_Click(object sender, RoutedEventArgs e)
    {
        if (closing || undoNoticeController.Active is not { } notice) return;
        if (pendingUndoStillValid is not null && !pendingUndoStillValid())
        {
            ClearUndoNotice();
            Status.Text = "That change is no longer available to undo.";
            AnnounceStatus(StatusAnnouncementKind.Undo, "Undo is no longer available.");
            return;
        }
        var action = pendingUndoAction;
        if (undoNoticeController.Consume(notice.Token) is null) return;
        pendingUndoAction = null;
        pendingUndoStillValid = null;
        UpdateUndoNoticeBar();
        action?.Invoke();
        Status.Text = "Undid " + notice.ActionLabel + ".";
        AnnounceStatus(StatusAnnouncementKind.Undo, "Undid " + notice.ActionLabel + ".");
    }

    /// <summary>Dismisses the undo offer without changing task state or stealing focus.</summary>
    private void UndoNoticeDismiss_Click(object sender, RoutedEventArgs e)
    {
        ClearUndoNotice();
        AnnounceStatus(StatusAnnouncementKind.Navigation, "Undo offer dismissed.");
    }

    /// <summary>Finds the first visible, enabled, tabbable control in a logical subtree.</summary>
    /// <param name="root">Subtree root.</param>
    /// <param name="depth">Remaining recursion guard.</param>
    /// <returns>First focusable control, or null.</returns>
    private static Control? FirstFocusableControl(DependencyObject root, int depth = 0)
    {
        if (depth > 24) return null;
        if (root is UIElement element && (!element.IsVisible || !element.IsEnabled)) return null;
        if (root is Control control && control.Focusable && control.IsTabStop && control.IsVisible && control.IsEnabled)
            return control;
        foreach (object child in LogicalTreeHelper.GetChildren(root))
            if (child is DependencyObject dependency && FirstFocusableControl(dependency, depth + 1) is { } found)
                return found;
        return null;
    }

    /// <summary>Moves local keyboard focus to a named workspace region without touching foreign input.</summary>
    /// <param name="regionId">Stable region id: toolbar, resource, notebook or footer.</param>
    private void FocusNavigationRegion(string regionId)
    {
        if (closing || activeTask is null) return;
        string label = "";
        Control? target = null;
        switch (regionId)
        {
            case "toolbar":
                label = "task toolbar";
                target = FirstFocusableControl(TaskToolbarScroll) ?? ConfigurationTab;
                break;
            case "resource":
                label = "resource content";
                if (MainContentFrame.Content is DependencyObject content)
                    target = FirstFocusableControl(content);
                if (target is null)
                {
                    MainContentFrame.Focusable = true;
                    if (MainContentFrame.Focus())
                    {
                        Status.Text = "Focused resource content area. Use the hosted content's own Tab order when present.";
                        AnnounceStatus(StatusAnnouncementKind.Navigation, "Focused resource content area.");
                        return;
                    }
                }
                break;
            case "notebook":
                label = "notebook editor";
                if (NotebookPanel.Visibility != Visibility.Visible || !NotebookAvailable(MainContentFrame.Content))
                {
                    Status.Text = "Open the notebook dock before focusing the notebook editor.";
                    AnnounceStatus(StatusAnnouncementKind.Navigation, "Notebook editor is not open.");
                    return;
                }
                target = NotebookText.IsVisible ? NotebookText : NotebookRichPrimary;
                break;
            case "footer":
                label = "footer actions";
                target = FirstFocusableControl(WorkspaceFooterStack) ?? FirstFocusableControl(WorkspaceFooter);
                break;
            default:
                return;
        }
        bool moved = target is not null && target.Focus();
        if (moved)
        {
            Status.Text = "Focused " + label + ".";
            AnnounceStatus(StatusAnnouncementKind.Navigation, "Focused " + label + ".");
        }
        else
        {
            Status.Text = label + " is not available to focus.";
            AnnounceStatus(StatusAnnouncementKind.Navigation, label + " is unavailable.");
        }
    }

    /// <summary>Shows the keyboard navigation map with current focus, saved shortcuts and direct focus moves.</summary>
    private void ShowKeyboardNavigationMap()
    {
        if (closing) return;
        bool notebookAvailable = NotebookPanel.Visibility == Visibility.Visible && NotebookAvailable(MainContentFrame.Content);
        bool toolbarFocused = TaskToolbarScroll.IsKeyboardFocusWithin || ConfigurationTab.IsKeyboardFocusWithin ||
            SessionHomeTab.IsKeyboardFocusWithin || FocusDeskTab.IsKeyboardFocusWithin ||
            TabManagerButton.IsKeyboardFocusWithin || OpenUrlButton.IsKeyboardFocusWithin;
        bool resourceFocused = MainContentFrame.IsKeyboardFocusWithin;
        bool notebookFocused = NotebookPanel.IsKeyboardFocusWithin;
        bool footerFocused = WorkspaceFooter.IsKeyboardFocusWithin;
        string? current = WorkspaceNavigationMap.DetectFocusedRegion(toolbarFocused, resourceFocused, notebookFocused, footerFocused);
        var map = WorkspaceNavigationMap.Build(notebookAvailable, current, WorkspaceKeybindings.Effective(workspacePreferences.Keybindings));
        var dialog = WriterDialog("Keyboard navigation map",
            "Shows the visible focus path through the task toolbar, resource content, notebook and footer. Select a region to move focus after this dialog closes. Shortcuts stay local to this workspace window.",
            out var panel, 740);
        var list = new ListBox
        {
            ItemsSource = map.Regions,
            MinHeight = 150,
            MaxHeight = 220
        };
        AutomationProperties.SetName(list, "Workspace keyboard focus regions");
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetLiveSetting(detail, AutomationLiveSetting.Polite);
        var policy = new TextBlock { Text = map.PolicyNote, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        panel.Children.Add(new Label { Content = "Focus regions in workspace order", Target = list });
        panel.Children.Add(list);
        panel.Children.Add(detail);
        panel.Children.Add(policy);
        var actions = WriterActions(dialog);
        string? requestedRegion = null;
        bool openBindings = false;
        void RefreshDetail()
        {
            if (list.SelectedItem is KeyboardRegion region)
                detail.Text = region.SummaryLine + (region.Id == "notebook" && !region.Available ?
                    " Open the notebook dock before focusing this region." : "");
        }
        list.SelectionChanged += (_, _) => RefreshDetail();
        list.MouseDoubleClick += (_, _) =>
        {
            if (list.SelectedItem is KeyboardRegion region && region.Available)
            {
                requestedRegion = region.Id;
                dialog.DialogResult = true;
            }
        };
        WorkspacePicker.Action(actions, "Focus selected region", "Focus", () =>
        {
            if (list.SelectedItem is not KeyboardRegion region) return;
            if (!region.Available)
            {
                detail.Text = "This region is unavailable in the current layout. " + region.Description;
                return;
            }
            requestedRegion = region.Id;
            dialog.DialogResult = true;
        });
        WorkspacePicker.Action(actions, "Copy map", "Copy", () => WorkspacePicker.CopyText(map.Summary, message => detail.Text = message, "keyboard navigation map"));
        WorkspacePicker.Action(actions, "Keybindings…", "Edit", () => { openBindings = true; dialog.DialogResult = true; });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        int initialIndex = Array.FindIndex(map.Regions, region => region.Id == current);
        list.SelectedIndex = initialIndex >= 0 ? initialIndex : 0;
        RefreshDetail();
        dialog.Loaded += (_, _) => list.Focus();
        if (WorkspaceDialog.Show(dialog, this) != true || closing) return;
        if (openBindings) { ShowKeybindings(); return; }
        if (requestedRegion is not null) FocusNavigationRegion(requestedRegion);
    }
}
