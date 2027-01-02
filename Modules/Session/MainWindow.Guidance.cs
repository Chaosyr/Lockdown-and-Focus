using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Settings;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Copies local keybinding action definitions into the pure guidance model.</summary>
    private static ShortcutAction[] GuidanceShortcutActions() => WorkspaceKeybindings.Actions
        .Select(action => new ShortcutAction(action.Id, action.Name, action.Scope, action.Default)).ToArray();

    /// <summary>Shows contextual shortcuts for the focused editor or workspace with search and saved-state feedback.</summary>
    private void ShowShortcutReference()
    {
        if (closing) return;
        bool editorFocused = NotebookPanel.Visibility == Visibility.Visible &&
            (NotebookText.IsKeyboardFocusWithin || NotebookSecondText.IsKeyboardFocusWithin ||
             NotebookRichPrimary.IsKeyboardFocusWithin || NotebookRichSecond.IsKeyboardFocusWithin);
        string detectedScope = WorkspaceShortcutReference.DetectScope(editorFocused);
        var shortcutActions = GuidanceShortcutActions();
        var effectiveBindings = WorkspaceKeybindings.Effective(workspacePreferences.Keybindings);
        string? savedIssue = WorkspaceShortcutReference.SavedIssue(workspacePreferences.Keybindings, shortcutActions, WorkspaceKeybindings.Validate);
        var dialog = WriterDialog("Shortcut reference",
            "Shows shortcuts for the focused editor or workspace from saved local bindings. Search by action, scope or chord. Native editing and recovery shortcuts stay outside this sheet.",
            out var panel, 720);
        var scope = new ComboBox { ItemsSource = new[] { "Workspace", "Editor" }, SelectedItem = detectedScope, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(scope, "Shortcut context scope");
        var search = new TextBox { Margin = new Thickness(0, 0, 0, 4), ToolTip = "Search action name, scope, shortcut or state." };
        AutomationProperties.SetName(search, "Search shortcut reference");
        var allScopes = new CheckBox { Content = "Show all scopes", Margin = new Thickness(0, 4, 0, 4) };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 4) };
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        var list = new ListBox { DisplayMemberPath = nameof(ShortcutReferenceRow.Display), MinHeight = 190, MaxHeight = 270 };
        AutomationProperties.SetName(list, "Contextual shortcuts");
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetLiveSetting(detail, AutomationLiveSetting.Polite);
        var reserved = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0), Text = WorkspaceShortcutReference.ReservedNote };
        panel.Children.Add(new Label { Content = "Context", Target = scope });
        panel.Children.Add(scope);
        panel.Children.Add(allScopes);
        panel.Children.Add(new Label { Content = "Find shortcuts", Target = search });
        panel.Children.Add(search);
        panel.Children.Add(status);
        panel.Children.Add(new Label { Content = "Matching shortcuts", Target = list });
        panel.Children.Add(list);
        panel.Children.Add(detail);
        panel.Children.Add(reserved);
        var actions = WriterActions(dialog);
        ShortcutReferenceRow[] rows = Array.Empty<ShortcutReferenceRow>();
        void Refresh()
        {
            string activeScope = scope.SelectedItem as string ?? "Workspace";
            rows = WorkspaceShortcutReference.Rows(effectiveBindings, shortcutActions, activeScope, search.Text, allScopes.IsChecked == true);
            list.ItemsSource = rows;
            status.Text = rows.Length.ToString(CultureInfo.InvariantCulture) + " shortcut(s) shown · context " + activeScope +
                " · saved state: " + (savedIssue ?? "valid saved bindings") + ". Changes use Keybindings…; this sheet never rebinds or intercepts keys.";
            if (rows.Length > 0) list.SelectedIndex = 0;
            else detail.Text = "No shortcuts match these filters. Clear the search or choose Show all scopes.";
        }
        scope.SelectionChanged += (_, _) => Refresh();
        allScopes.Checked += (_, _) => Refresh();
        allScopes.Unchecked += (_, _) => Refresh();
        search.TextChanged += (_, _) => Refresh();
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedItem is ShortcutReferenceRow row)
                detail.Text = row.Display + (row.Conflict.Length == 0 ? " · No chord conflict." : " · Resolve this conflict in Keybindings….");
        };
        search.PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape && search.Text.Length > 0)
            {
                search.Clear();
                args.Handled = true;
            }
            else if (args.Key == Key.Down && list.Items.Count > 0)
            {
                list.Focus();
                args.Handled = true;
            }
        };
        list.MouseDoubleClick += (_, _) => dialog.DialogResult = true;
        bool openBindings = false;
        WorkspacePicker.Action(actions, "Copy shortcuts", "Copy", () =>
            WorkspacePicker.CopyText(WorkspaceShortcutReference.CopyText(rows), message => detail.Text = message, "visible shortcuts"));
        WorkspacePicker.Action(actions, "Open keybindings…", "Edit", () => { openBindings = true; dialog.DialogResult = true; });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Loaded += (_, _) => search.Focus();
        Refresh();
        if (WorkspaceDialog.Show(dialog, this) == true && !closing && openBindings)
            ShowKeybindings();
    }

    /// <summary>Opens the replayable walkthrough from the Application menu without applying settings or changing the task.</summary>
    private void WorkspaceTour_Click(object sender, RoutedEventArgs e) => ShowWorkspaceTour();

    /// <summary>Shows short optional walkthroughs tied to real workspace controls with Skip, Copy and Show control actions.</summary>
    private void ShowWorkspaceTour()
    {
        if (closing) return;
        var steps = WorkspaceOnboarding.Steps;
        var dialog = WriterDialog("Feature walkthroughs",
            "Replay short tours of real workspace controls and keyboard routes. Skip or close at any time; viewing guidance changes no preference, task or session state.",
            out var panel, 700);
        var list = new ListBox
        {
            ItemsSource = steps,
            DisplayMemberPath = nameof(OnboardingStep.Display),
            MinHeight = 170,
            MaxHeight = 220
        };
        AutomationProperties.SetName(list, "Walkthrough steps");
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        AutomationProperties.SetLiveSetting(detail, AutomationLiveSetting.Polite);
        var summary = new TextBlock { Text = WorkspaceOnboarding.Summary(steps), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
        panel.Children.Add(summary);
        panel.Children.Add(new Label { Content = "Choose a walkthrough step", Target = list });
        panel.Children.Add(list);
        panel.Children.Add(detail);
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedItem is OnboardingStep step)
                detail.Text = step.Detail;
        };
        if (steps.Length > 0) list.SelectedIndex = 0;
        var actions = WriterActions(dialog);
        bool showControl = false;
        var show = WorkspacePicker.Action(actions, "Show control", "Search", () =>
        {
            showControl = list.SelectedItem is OnboardingStep step && step.Target != OnboardingTarget.None;
            dialog.DialogResult = showControl;
        });
        WorkspacePicker.Action(actions, "Copy walkthrough", "Copy", () =>
            WorkspacePicker.CopyText(WorkspaceOnboarding.CopyText(steps), message => detail.Text = message, "walkthrough steps"));
        var skip = WorkspacePicker.Action(actions, "Skip tour", "Close", () => dialog.DialogResult = false);
        skip.IsCancel = true;
        dialog.Loaded += (_, _) => list.Focus();
        if (WorkspaceDialog.Show(dialog, this) != true || closing || !showControl || list.SelectedItem is not OnboardingStep chosen)
            return;
        FocusOnboardingTarget(chosen.Target);
    }

    /// <summary>Focuses an existing workspace control for a walkthrough step without invoking it or changing state.</summary>
    /// <param name="target">Control chosen in the replayable walkthrough.</param>
    private void FocusOnboardingTarget(OnboardingTarget target)
    {
        Control? control = target switch
        {
            OnboardingTarget.Configuration => ConfigurationTab,
            OnboardingTarget.Resources => WhitelistIcons.Children.OfType<Button>().FirstOrDefault() ?? (Control)TaskToolbarScroll,
            OnboardingTarget.ProgressTools => ProgressButton,
            OnboardingTarget.Notebook => ParkThoughtButton.Visibility == Visibility.Visible ? ParkThoughtButton : CommandCenterButton,
            OnboardingTarget.FindActions => CommandCenterButton,
            OnboardingTarget.Break => BreakButton,
            OnboardingTarget.EmergencyExit => FooterEmergency,
            _ => null
        };
        if (control is null) return;
        control.BringIntoView();
        control.Focus();
        AnnounceStatus(StatusAnnouncementKind.Navigation, "Walkthrough control focused. Nothing was activated.");
    }

    /// <summary>Shows a central accessibility index with current settings state and direct settings routes.</summary>
    private void ShowAccessibilityOverview()
    {
        if (closing) return;
        var shortcutActions = GuidanceShortcutActions();
        var overview = WorkspaceAccessibility.Build(workspacePreferences, SystemParameters.HighContrast, shortcutActions,
            WorkspaceKeybindings.Effective(workspacePreferences.Keybindings),
            WorkspaceShortcutReference.SavedIssue(workspacePreferences.Keybindings, shortcutActions, WorkspaceKeybindings.Validate));
        var dialog = WriterDialog("Accessibility overview",
            "Central index for contrast, typography, sizing, motion, shortcuts and assistive technology guidance. It describes current local behavior and limitations; it is not an accessibility certification.",
            out var panel, 720);
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap, Text = "Review the sections below, then use a settings route. Windows high contrast and native keyboard focus remain authoritative." };
        var list = new ListBox
        {
            ItemsSource = overview.Sections,
            DisplayMemberPath = nameof(AccessibilitySection.Display),
            MinHeight = 190,
            MaxHeight = 260
        };
        AutomationProperties.SetName(list, "Accessibility overview sections");
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        AutomationProperties.SetLiveSetting(detail, AutomationLiveSetting.Polite);
        panel.Children.Add(summary);
        panel.Children.Add(new Label { Content = "Accessibility areas and current state", Target = list });
        panel.Children.Add(list);
        panel.Children.Add(detail);
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedItem is AccessibilitySection section)
                detail.Text = section.State + (section.Target == AccessibilityTarget.None ? "" :
                    " Use the matching action below to review or change this area.");
        };
        if (overview.Sections.Length > 0) list.SelectedIndex = 0;
        var actions = WriterActions(dialog);
        AccessibilityTarget target = AccessibilityTarget.None;
        bool openShortcutReference = false, openKeybindings = false;
        void Choose(AccessibilityTarget next)
        {
            target = next;
            dialog.DialogResult = true;
        }
        list.MouseDoubleClick += (_, _) =>
        {
            if (list.SelectedItem is AccessibilitySection section && section.Target != AccessibilityTarget.None)
                Choose(section.Target);
        };
        WorkspacePicker.Action(actions, "Contrast settings…", "Appearance", () => Choose(AccessibilityTarget.ThemeSettings));
        WorkspacePicker.Action(actions, "Typography settings…", "Edit", () => Choose(AccessibilityTarget.TypographySettings));
        WorkspacePicker.Action(actions, "Sizing settings…", "Expand", () => Choose(AccessibilityTarget.SizingSettings));
        WorkspacePicker.Action(actions, "Visibility settings…", "Info", () => Choose(AccessibilityTarget.VisibilitySettings));
        WorkspacePicker.Action(actions, "Visual comfort…", "Appearance", () => Choose(AccessibilityTarget.ComfortSettings));
        WorkspacePicker.Action(actions, "Shortcut reference…", "Search", () => { openShortcutReference = true; dialog.DialogResult = true; });
        WorkspacePicker.Action(actions, "Keybindings…", "Edit", () => { openKeybindings = true; dialog.DialogResult = true; });
        WorkspacePicker.Action(actions, "Copy overview", "Copy", () =>
            WorkspacePicker.CopyText(overview.Summary, message => detail.Text = message, "accessibility overview"));
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        dialog.Loaded += (_, _) => list.Focus();
        if (WorkspaceDialog.Show(dialog, this) != true || closing) return;
        if (openShortcutReference) { ShowShortcutReference(); return; }
        if (openKeybindings) { ShowKeybindings(); return; }
        switch (target)
        {
            case AccessibilityTarget.ThemeSettings: OpenWorkspaceSettings(WorkspaceSettingsPage.Theme); break;
            case AccessibilityTarget.TypographySettings: OpenWorkspaceSettings(WorkspaceSettingsPage.Typography); break;
            case AccessibilityTarget.SizingSettings: OpenWorkspaceSettings(WorkspaceSettingsPage.Sizing); break;
            case AccessibilityTarget.VisibilitySettings: OpenWorkspaceSettings(WorkspaceSettingsPage.Visibility); break;
            case AccessibilityTarget.ComfortSettings: OpenWorkspaceSettings(WorkspaceSettingsPage.Comfort); break;
            case AccessibilityTarget.ShortcutReference: ShowShortcutReference(); break;
            case AccessibilityTarget.Keybindings: ShowKeybindings(); break;
        }
    }
}
