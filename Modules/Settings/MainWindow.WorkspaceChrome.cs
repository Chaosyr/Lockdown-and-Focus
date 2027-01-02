using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Settings;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private WorkspaceCommandToolbarState commandToolbarState = WorkspaceCommandToolbarState.Empty;
    private readonly List<(string Id, Button Button)> secondaryCommandButtons = new();
    private string? commandToolbarLoadWarning;

    /// <summary>Applies the chosen spacing preset independently of font sizes and workspace zoom.</summary>
    /// <param name="compact">Whether the existing compact presentation is active.</param>
    private void ApplyDensityLayout(bool compact)
    {
        WorkspaceDensityProfile density = WorkspaceDensity.Resolve(workspacePreferences.DensityPreset);
        int baseMargin = compact ? Math.Min(4, workspacePreferences.ContentMargin) : workspacePreferences.ContentMargin;
        MainContentFrame.Margin = new Thickness(WorkspaceDensity.ContentMargin(baseMargin, density.Name));
        WorkspaceFooter.Margin = new Thickness(16, density.FooterTop, 16, density.FooterBottom);
        int horizontal = WorkspaceDensity.TabSpacing(workspacePreferences.TabSpacing, density.Name);
        int vertical = WorkspaceDensity.TabVerticalSpacing(workspacePreferences.TabVerticalSpacing, density.Name);
        Resources["WorkspaceTabPadding"] = new Thickness(horizontal, vertical, horizontal, vertical);
        Resources["WorkspaceTabHeight"] = (double)Math.Max(density.MinimumHitTarget,
            workspacePreferences.IconSize + 2 * vertical + 2);
        var padding = new Thickness(density.ButtonPaddingX, density.ButtonPaddingY, density.ButtonPaddingX, density.ButtonPaddingY);
        foreach (var child in FooterActions.Children)
        {
            if (child is not Button button) continue;
            button.Padding = padding;
            button.MinHeight = density.MinimumHitTarget;
        }
        FooterEmergency.Padding = padding;
        FooterEmergency.MinHeight = density.MinimumHitTarget;
        foreach (var (_, button) in secondaryCommandButtons)
        {
            button.Padding = padding;
            button.MinHeight = density.MinimumHitTarget;
        }
    }

    /// <summary>Loads the optional secondary command composition without creating files or changing primary controls.</summary>
    private void LoadSecondaryCommandToolbar()
    {
        try
        {
            commandToolbarState = focusStore.LoadWorkspaceCommandToolbar();
            commandToolbarLoadWarning = null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or FormatException or JsonException)
        {
            commandToolbarState = WorkspaceCommandToolbarState.Empty;
            commandToolbarLoadWarning = exception.Message;
            Status.Text = "Could not load optional command toolbar: " + exception.Message;
            AnnounceStatus(StatusAnnouncementKind.Error, "Optional command toolbar could not be loaded. Primary controls are unchanged.");
        }
        ApplySecondaryCommandToolbar();
    }

    /// <summary>Opens the draft editor for optional secondary commands from the Configuration menu.</summary>
    private void CustomizeCommandToolbar_Click(object sender, RoutedEventArgs e) => CustomizeCommandToolbar();

    /// <summary>Opens the draft editor for optional secondary commands and applies only a reviewed save.</summary>
    private void CustomizeCommandToolbar()
    {
        if (closing) return;
        var window = new WorkspaceCommandToolbarWindow(commandToolbarState, focusStore);
        if (WorkspaceDialog.Show(window, this) == true)
        {
            commandToolbarState = window.Result;
            commandToolbarLoadWarning = null;
            ApplySecondaryCommandToolbar();
            string message = "Optional command toolbar saved. " + WorkspaceCommandToolbar.Summary(commandToolbarState);
            Status.Text = message;
            AnnounceStatus(StatusAnnouncementKind.SavedState, message);
        }
        else if (commandToolbarLoadWarning is not null)
        {
            Status.Text = "Optional command toolbar was not changed. Load warning: " + commandToolbarLoadWarning;
        }
    }

    /// <summary>Clears optional secondary commands after confirmation; primary controls stay unchanged.</summary>
    private void ResetCommandToolbar()
    {
        if (closing) return;
        if (commandToolbarState.Commands.Length == 0)
        {
            Status.Text = "No optional secondary commands are selected. Primary controls are unchanged.";
            AnnounceStatus(StatusAnnouncementKind.Navigation, "Optional command toolbar is already empty.");
            return;
        }
        if (!FocusDialog.Confirm(this,
            "Remove all optional secondary commands? Primary footer, task, resource and recovery controls remain in place. A backup of the prior toolbar file is kept.",
            "Reset command toolbar")) return;
        try
        {
            commandToolbarState = focusStore.ResetWorkspaceCommandToolbar(commandToolbarState);
            commandToolbarLoadWarning = null;
            ApplySecondaryCommandToolbar();
            string message = "Optional command toolbar reset. " + WorkspaceCommandToolbar.Summary(commandToolbarState);
            Status.Text = message;
            AnnounceStatus(StatusAnnouncementKind.SavedState, message);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or JsonException)
        {
            Status.Text = "Could not reset optional command toolbar: " + exception.Message;
            AnnounceStatus(StatusAnnouncementKind.Error, "Optional command toolbar could not be reset.");
        }
    }

    /// <summary>Clears remembered dialog geometry from the Appearance menu after confirmation.</summary>
    private void ResetDialogGeometry_Click(object sender, RoutedEventArgs e) => ResetRememberedDialogGeometry();

    /// <summary>Resets persisted and per-process remembered dialog sizes and positions after confirmation.</summary>
    private void ResetRememberedDialogGeometry()
    {
        if (closing) return;
        if (!FocusDialog.Confirm(this,
            "Return all remembered dialog sizes and positions to centered defaults? A backup of the prior geometry file is kept. No task, note, history or session data is changed.",
            "Reset dialog layouts")) return;
        try
        {
            DialogGeometryBook reset = WorkspaceDialog.ResetRememberedGeometry(focusStore);
            string message = "Dialog layouts reset. " + DialogGeometry.Summary(reset);
            Status.Text = message;
            AnnounceStatus(StatusAnnouncementKind.SavedState, "Remembered dialog sizes and positions reset.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or JsonException)
        {
            Status.Text = "Could not reset dialog layouts: " + exception.Message;
            AnnounceStatus(StatusAnnouncementKind.Error, "Remembered dialog sizes and positions could not be reset.");
        }
    }

    /// <summary>Rebuilds the optional secondary command row without moving primary footer controls.</summary>
    private void ApplySecondaryCommandToolbar()
    {
        SecondaryCommandToolbar.Children.Clear();
        secondaryCommandButtons.Clear();
        commandToolbarState = WorkspaceCommandToolbar.Normalize(commandToolbarState);
        WorkspaceDensityProfile density = WorkspaceDensity.Resolve(workspacePreferences.DensityPreset);
        var padding = new Thickness(density.ButtonPaddingX, density.ButtonPaddingY, density.ButtonPaddingX, density.ButtonPaddingY);
        foreach (string id in commandToolbarState.Commands)
        {
            WorkspaceCommandDefinition? definition = WorkspaceCommandToolbar.Find(id);
            if (definition is null) continue;
            var button = new Button
            {
                Content = definition.Label,
                Padding = padding,
                MinHeight = density.MinimumHitTarget,
                Margin = new Thickness(0, 0, 4, 4),
                ToolTip = definition.Description
            };
            WorkspaceIcons.SetGlyph(button, definition.Glyph);
            AutomationProperties.SetName(button, definition.Label);
            AutomationProperties.SetHelpText(button, definition.Description + " This optional command never changes primary controls.");
            string commandId = definition.Id;
            button.Click += (_, _) => InvokeSecondaryCommand(commandId);
            secondaryCommandButtons.Add((commandId, button));
            SecondaryCommandToolbar.Children.Add(button);
        }
        SecondaryCommandToolbar.Visibility = secondaryCommandButtons.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (secondaryCommandButtons.Count > 0)
            SecondaryCommandToolbar.ToolTip = WorkspaceCommandToolbar.Summary(commandToolbarState);
        else
            SecondaryCommandToolbar.ToolTip = null;
        RefreshSecondaryCommandToolbarState();
    }

    /// <summary>Updates enabled states for composed commands without touching primary footer state.</summary>
    private void RefreshSecondaryCommandToolbarState()
    {
        if (secondaryCommandButtons.Count == 0) return;
        foreach (var (id, button) in secondaryCommandButtons)
        {
            WorkspaceCommandDefinition? definition = WorkspaceCommandToolbar.Find(id);
            if (definition is null) continue;
            bool needsTask = id is "focus-tools" or "quick-progress" or "quick-decrement" or "park-thought" or "plan" or "find-actions" or "tools-actions";
            bool enabled = !needsTask || activeTask is not null;
            string help = definition.Description + " This optional command never changes primary controls." +
                (enabled ? "" : " Unavailable until a task is active.");
            button.IsEnabled = enabled;
            button.ToolTip = help;
            AutomationProperties.SetHelpText(button, help);
            AutomationProperties.SetItemStatus(button, enabled ? "Available." : "Unavailable until a task is active.");
        }
    }

    private void InvokeSecondaryCommand(string id)
    {
        if (closing) return;
        if ((id is "focus-tools" or "quick-progress" or "quick-decrement" or "park-thought" or "plan" or "find-actions" or "tools-actions")
            && activeTask is null)
        {
            Status.Text = "Start or select a task to use this optional command.";
            return;
        }
        switch (id)
        {
            case "focus-tools": Progress_Click(this, new RoutedEventArgs()); break;
            case "quick-progress": QuickProgress_Click(this, new RoutedEventArgs()); break;
            case "quick-decrement": QuickDecrement_Click(this, new RoutedEventArgs()); break;
            case "park-thought": ParkThought_Click(this, new RoutedEventArgs()); break;
            case "plan": StudyPlan_Click(this, new RoutedEventArgs()); break;
            case "find-actions": ShowCommandCenter(); break;
            case "tools-actions": MoreFocus_Click(this, new RoutedEventArgs()); break;
            case "history": History_Click(this, new RoutedEventArgs()); break;
            case "compact": Compact_Click(this, new RoutedEventArgs()); break;
            case "local-data": ShowLocalDataSafety(); break;
        }
    }
}
