using Lockdown_and_Focus.Planning;
using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Optional session-local objectives, resources and estimate selected when the session started.</summary>
    private SessionPlan sessionPlan = SessionPlan.Empty;

    /// <summary>Concise session-plan line for dashboard and focus-desk summaries.</summary>
    private string SessionPlanLine => sessionPlan.Summary;

    /// <summary>Shows the current session's optional plan without changing the session or task state.</summary>
    private void ShowSessionPlanDetails()
    {
        if (activeTask is null)
            return;
        var dialog = new Window
        {
            Title = "Session plan",
            Width = 580,
            MinWidth = 320,
            SizeToContent = SizeToContent.Height,
            MaxHeight = SystemParameters.WorkArea.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false
        };
        var body = new StackPanel();
        body.Children.Add(new TextBlock
        {
            Text = "This optional plan belongs to the current session. It does not launch resources, change the task plan and is never required to leave.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        });
        var details = new TextBlock
        {
            Text = sessionPlan.Details,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        };
        System.Windows.Automation.AutomationProperties.SetName(details, "Session plan details");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(details, System.Windows.Automation.AutomationLiveSetting.Polite);
        body.Children.Add(details);
        if (sessionPlan.HasContent)
        {
            body.Children.Add(new TextBlock
            {
                Text = "To change the optional plan, start a new session for this task and choose different options in the start dialog.",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            });
        }
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        var actions = WorkspaceDialog.Actions();
        WorkspacePicker.Action(actions, "Copy plan", "Copy", () =>
            WorkspacePicker.CopyText(sessionPlan.Details, message => status.Text = message, "session plan"));
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        var footer = new StackPanel();
        footer.Children.Add(status);
        footer.Children.Add(actions);
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("Session plan", "Focus", activeTask.TaskName), body, footer);
        dialog.Loaded += (_, _) => details.Focus();
        WorkspaceDialog.Show(dialog, this);
    }
}
