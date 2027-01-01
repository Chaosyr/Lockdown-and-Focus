using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Lockdown_and_Focus;

/// <summary>Initial section of the shared workspace preferences editor.</summary>
internal enum WorkspaceSettingsPage
{
    Theme,
    Sizing,
    Visibility,
    Behavior,
    Comfort,
    Typography,
    Notebook,
    Review
}

/// <summary>Edits local workspace appearance without recreating tool views or modifying restrictions.</summary>
internal sealed class WorkspacePreferencesWindow : Window
{
    /// <summary>Accepted preferences; unchanged when cancelled.</summary>
    internal WorkspacePreferences Result { get; private set; }
    /// <summary>Accepted current workspace mode, independent of the persisted default for future sessions.</summary>
    internal bool CompactViewResult { get; private set; }

    /// <summary>Creates the theme, layout and visibility editor with a live sample.</summary>
    /// <param name="current">Existing presentation settings.</param>
    /// <param name="page">Initially selected preferences section.</param>
    /// <param name="compactView">Whether the current workspace is compact.</param>
    internal WorkspacePreferencesWindow(WorkspacePreferences current, WorkspaceSettingsPage page = WorkspaceSettingsPage.Theme, bool compactView = false)
    {
        Result = current;
        CompactViewResult = compactView;
        Title = "Workspace settings";
        Width = 1180;
        Height = 800;
        MinWidth = 420;
        MinHeight = 340;
        MaxHeight = SystemParameters.WorkArea.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var preview = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var previewTitle = new TextBlock { Text = "Your Task: Focus session", TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };
        var previewHelper = new TextBlock { Text = "Below are tabs you may switch to.", TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 2, 0, 2) };
        var previewBar = new Border { Padding = new Thickness(8, 4, 8, 4) };
        var previewTabs = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        var config = new TextBlock { Text = "⚙ Configuration", Margin = new Thickness(4) };
        System.Windows.Automation.AutomationProperties.SetHelpText(config, "Illustrative Configuration tab in the live draft preview. It is not clickable and changes no setting.");
        config.ToolTip = "Illustrative preview tab; preview-only.";
        var active = new TextBlock { Text = "Work tool", Margin = new Thickness(4) };
        System.Windows.Automation.AutomationProperties.SetHelpText(active, "Illustrative active Work tool tab in the live draft preview. It is not clickable and changes no setting.");
        active.ToolTip = "Illustrative active preview tab; preview-only.";
        var activeSurface = new Border { Child = active, BorderThickness = new Thickness(0, 0, 0, 2) };
        previewTabs.Children.Add(config);
        previewTabs.Children.Add(activeSurface);
        previewBar.Child = previewTabs;
        System.Windows.Automation.AutomationProperties.SetName(previewBar, "Live preview sample toolbar region");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewBar, "Illustrative toolbar area inside the live preview showing draft colors and density. It is preview-only and changes no real workspace control.");
        previewBar.ToolTip = "Illustrative live preview toolbar; preview-only.";
        System.Windows.Automation.AutomationProperties.SetName(previewTabs, "Live preview sample workspace tabs");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewTabs, "Illustrative workspace tab strip inside the live preview showing draft toolbar and selection colors. It is not interactive and changes no setting.");
        previewTabs.ToolTip = "Illustrative preview tab strip; preview-only.";
        var sample = new TextBlock { Text = "Complete the next useful step.", TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4) };
        var detail = new TextBlock { Text = "Next: Continue the current task", TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4) };
        System.Windows.Automation.AutomationProperties.SetName(detail, "Live preview sample next-action helper line");
        System.Windows.Automation.AutomationProperties.SetHelpText(detail, "Sample next-action helper line showing draft helper text size and accent color. It is preview-only and never edits a task next action.");
        detail.ToolTip = "Illustrative next-action preview line; preview-only.";
        var previewGoal = new TextBlock { Text = "Recorded goal: 12 / 25", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        var previewProse = new TextBlock { Text = "Notebook: a page of notes.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4) };
        var previewSource = new TextBlock { Text = "**Markdown source**", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4) };
        var previewCode = new TextBlock { Text = "var note = 1;", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4) };
        var previewProgress = new Grid { Height = 7 };
        System.Windows.Automation.AutomationProperties.SetName(previewProgress, "Live preview sample recorded progress bar");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewProgress, "Illustrative recorded progress bar inside the live preview. It shows no live measurement and changes no session or task progress.");
        previewProgress.ToolTip = "Illustrative recorded progress bar; preview-only.";
        previewProgress.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12, GridUnitType.Star) });
        previewProgress.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(13, GridUnitType.Star) });
        var progressFill = new Border();
        previewProgress.Children.Add(progressFill);
        var goalPanel = new StackPanel { Margin = new Thickness(8) };
        goalPanel.Children.Add(previewGoal);
        goalPanel.Children.Add(previewProgress);
        var goalSurface = new Border { Child = goalPanel, BorderThickness = new Thickness(1), Margin = new Thickness(8, 0, 8, 8) };
        System.Windows.Automation.AutomationProperties.SetName(goalSurface, "Live preview sample recorded goal area");
        System.Windows.Automation.AutomationProperties.SetHelpText(goalSurface, "Illustrative recorded goal panel in the live preview showing draft toolbar and separator colors. It never displays or changes real progress.");
        goalSurface.ToolTip = "Illustrative recorded goal preview area; preview-only.";
        var workspaceSample = new StackPanel();
        System.Windows.Automation.AutomationProperties.SetName(workspaceSample, "Live workspace preview sample region");
        System.Windows.Automation.AutomationProperties.SetHelpText(workspaceSample, "Groups the illustrative workspace task, tabs, recorded goal and footer samples. It shows unsaved draft appearance only and edits no real workspace data.");
        workspaceSample.ToolTip = "Illustrative workspace preview region; preview-only.";
        var notebookSample = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(notebookSample, "Live notebook preview sample region");
        System.Windows.Automation.AutomationProperties.SetHelpText(notebookSample, "Groups the illustrative notebook heading, Markdown source and rendered prose samples. It is preview-only and never opens or edits a notebook page.");
        notebookSample.ToolTip = "Illustrative notebook preview region; preview-only.";
        var previewFooter = new TextBlock { TextWrapping = TextWrapping.Wrap, Padding = new Thickness(8, 4, 8, 4) };
        var notebookHeading = new TextBlock { Text = "Notebook · Source & rendered", FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6, 4, 6, 4) };
        System.Windows.Automation.AutomationProperties.SetName(previewTitle, "Live preview sample task title");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewTitle, "Sample task title showing the draft heading font and text color. This is preview content only and never edits a real task.");
        System.Windows.Automation.AutomationProperties.SetName(previewHelper, "Live preview sample helper text");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewHelper, "Sample helper line showing draft text readability. Preview samples are read-only and never change task instructions.");
        System.Windows.Automation.AutomationProperties.SetName(previewGoal, "Live preview sample recorded goal");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewGoal, "Sample self-reported goal line for previewing palette contrast and sizing. No real progress is displayed or changed.");
        System.Windows.Automation.AutomationProperties.SetName(previewProse, "Live preview sample rendered notebook prose");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewProse, "Sample rendered notebook prose showing the draft prose font and colors. It is read-only preview text and never changes saved notes.");
        System.Windows.Automation.AutomationProperties.SetName(previewSource, "Live preview sample Markdown source");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewSource, "Sample Markdown source showing the draft source font and colors. It is read-only preview text and does not open or edit a notebook page.");
        System.Windows.Automation.AutomationProperties.SetName(previewCode, "Live preview sample formatted code");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewCode, "Sample formatted code showing the draft code font and colors. It is read-only preview text and changes no notebook content.");
        System.Windows.Automation.AutomationProperties.SetName(previewFooter, "Live preview sample footer summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewFooter, "Sample footer showing draft toolbar, text and density values. Preview footer items are illustrative and never measure or save a session.");
        System.Windows.Automation.AutomationProperties.SetName(notebookHeading, "Live preview sample notebook heading");
        System.Windows.Automation.AutomationProperties.SetHelpText(notebookHeading, "Sample notebook heading showing the draft heading font and colors. It is preview-only and never selects or renames a notebook page.");
        preview.Children.Add(workspaceSample);
        preview.Children.Add(notebookSample);
        workspaceSample.Children.Add(previewTitle);
        workspaceSample.Children.Add(previewHelper);
        workspaceSample.Children.Add(previewBar);
        workspaceSample.Children.Add(sample);
        workspaceSample.Children.Add(detail);
        workspaceSample.Children.Add(goalSurface);
        workspaceSample.Children.Add(previewFooter);
        notebookSample.Children.Add(notebookHeading);
        var sourceSurface = new Border { Child = previewSource, BorderThickness = new Thickness(1), Margin = new Thickness(6, 0, 6, 4) };
        System.Windows.Automation.AutomationProperties.SetName(sourceSurface, "Live preview notebook Markdown source region");
        System.Windows.Automation.AutomationProperties.SetHelpText(sourceSurface, "Illustrative Markdown source sample surface showing draft toolbar background and separator colors. It is preview-only and never edits source text.");
        sourceSurface.ToolTip = "Illustrative Markdown source preview surface; preview-only.";
        var renderedPanel = new StackPanel();
        renderedPanel.Children.Add(previewProse);
        renderedPanel.Children.Add(previewCode);
        var renderedSurface = new Border { Child = renderedPanel, BorderThickness = new Thickness(1), Margin = new Thickness(6, 0, 6, 6) };
        System.Windows.Automation.AutomationProperties.SetName(renderedSurface, "Live preview notebook rendered prose and code region");
        System.Windows.Automation.AutomationProperties.SetHelpText(renderedSurface, "Illustrative rendered notebook sample surface showing draft background and separator colors. It is preview-only and never changes saved notes.");
        renderedSurface.ToolTip = "Illustrative rendered notebook preview surface; preview-only.";
        notebookSample.Children.Add(sourceSurface);
        notebookSample.Children.Add(renderedSurface);
        TabControl? settingsTabs = null;
        var previewPanel = WorkspaceDialog.Heading("Live preview", "Appearance");
        var contrastSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(contrastSummary, "Live preview contrast and phase");
        System.Windows.Automation.AutomationProperties.SetHelpText(contrastSummary, "Reports the draft palette phase and minimum base contrast for the live preview without saving.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(contrastSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        var changedSectionStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(changedSectionStatus, "Changed settings sections");
        System.Windows.Automation.AutomationProperties.SetHelpText(changedSectionStatus, "Lists the settings sections that differ from the accepted settings, including compact presentation when changed.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(changedSectionStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        var copyPreviewStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(copyPreviewStatus, "Live preview copy and section feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyPreviewStatus, "Reports preview area changes and clipboard copy outcomes for the live preview summary. Nothing is saved or applied by copy actions.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(copyPreviewStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        var copyPreviewSummary = new Button { Content = "Copy live preview summary", Padding = WorkspaceDialog.ButtonPadding, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0),
            ToolTip = "Copy the current draft palette phase, contrast, visual comfort, zoom, dependencies and changed sections without saving." };
        WorkspaceIcons.SetGlyph(copyPreviewSummary, "Copy");
        System.Windows.Automation.AutomationProperties.SetName(copyPreviewSummary, "Copy live preview summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyPreviewSummary, "Copies the current draft palette phase, control polarity, contrast, visual comfort, zoom, dependencies and changed sections without saving. Clipboard content is local; Save is still required to apply the draft.");
        var dependencyHeading = new TextBlock { Text = "Settings dependencies", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 0), TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(dependencyHeading, "Settings dependencies heading");
        System.Windows.Automation.AutomationProperties.SetHelpText(dependencyHeading, "Heading above the read-only settings dependency summary and related-section route buttons. It has no action and changes nothing.");
        dependencyHeading.ToolTip = "Heading for read-only settings dependencies and related sections.";
        var dependencySummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(dependencySummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        System.Windows.Automation.AutomationProperties.SetHelpText(dependencySummary, "Current indirect or scoped effects of the draft settings, such as auto-fit limits, theme fonts, visual comfort suspension and next-session defaults.");
        System.Windows.Automation.AutomationProperties.SetName(dependencySummary, "Settings dependency summary");
        var dependencyRoutes = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(dependencyRoutes, "Related settings sections");
        foreach (var (routeLabel, routeIndex) in new[] { ("Theme", 0), ("Sizing", 1), ("Visibility", 2), ("Behavior", 3), ("Comfort", 4), ("Typography", 5), ("Notebook", 6), ("Review", 7) })
        {
            var routeButton = new Button { Content = routeLabel, Padding = new Thickness(6, 1, 6, 1), Margin = new Thickness(0, 0, 4, 4), FontSize = 11 };
            int targetSection = routeIndex;
            System.Windows.Automation.AutomationProperties.SetName(routeButton, "Review " + routeLabel + " settings");
            System.Windows.Automation.AutomationProperties.SetHelpText(routeButton, "Selects the " + routeLabel + " section without changing the draft.");
            routeButton.Click += (_, _) => { if (settingsTabs is not null) settingsTabs.SelectedIndex = targetSection; };
            dependencyRoutes.Children.Add(routeButton);
        }
        var previewDetails = new StackPanel();
        previewDetails.Children.Add(copyPreviewSummary);
        previewDetails.Children.Add(dependencyHeading);
        previewDetails.Children.Add(dependencySummary);
        previewDetails.Children.Add(dependencyRoutes);
        var previewMode = new ComboBox { ItemsSource = new[] { "Workspace and notebook", "Workspace only", "Notebook only" }, SelectedIndex = 0, Margin = new Thickness(0, 8, 0, 0),
            ToolTip = "Choose which part of the live draft preview is visible. Preview mode is not saved as a workspace setting." };
        System.Windows.Automation.AutomationProperties.SetName(previewMode, "Live preview area");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewMode, "Shows workspace and notebook samples, workspace only or notebook only. Changing the preview area never changes the settings draft.");
        previewPanel.Children.Add(previewMode);
        var previewVisibilityStatus = new TextBlock { Text = "Live preview pane shown for this dialog; draft changes stay unsaved until Save.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(previewVisibilityStatus, "Live preview visibility status");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewVisibilityStatus, "Reports whether the live preview pane is shown or hidden for this dialog. Toggling preview never changes the settings draft.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(previewVisibilityStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        previewDetails.Children.Add(previewVisibilityStatus);
        previewMode.SelectionChanged += (_, _) =>
        {
            workspaceSample.Visibility = previewMode.SelectedIndex == 2 ? Visibility.Collapsed : Visibility.Visible;
            notebookSample.Visibility = previewMode.SelectedIndex == 1 ? Visibility.Collapsed : Visibility.Visible;
            copyPreviewStatus.Text = "Preview area: " + (previewMode.SelectedItem as string ?? "Workspace and notebook") + ".";
        };
        previewPanel.Children.Add(preview);
        previewPanel.Children.Add(contrastSummary);
        previewPanel.Children.Add(copyPreviewStatus);
        previewPanel.Children.Add(new Expander { Header = "Details and sharing", Content = previewDetails });
        preview.Margin = new Thickness(0, 12, 0, 0);
        var settingsHeading = new StackPanel();
        var options = new WrapPanel();
        settingsHeading.Children.Add(options);
        var showPreview = new CheckBox { Content = "Show live preview", IsChecked = false, Margin = new Thickness(0, 4, 0, 0),
            ToolTip = "Show or hide the live preview pane (Ctrl+Shift+P). Hiding it does not change the draft or saved settings." };
        System.Windows.Automation.AutomationProperties.SetName(showPreview, "Show live preview pane");
        System.Windows.Automation.AutomationProperties.SetHelpText(showPreview, "Toggles the live preview pane that shows unsaved appearance changes without changing the draft. Shortcut: Ctrl+Shift+P.");
        options.Children.Add(showPreview);
        var reviewToggle = new CheckBox { Content = "Review changes", Margin = new Thickness(16, 4, 0, 0) };
        options.Children.Add(reviewToggle);
        var settingsHelp = new Button { Content = "Shortcuts and help", Margin = new Thickness(16, 0, 0, 0),
            ToolTip = "Read-only list of settings shortcuts, draft boundaries and navigation routes. Opening it changes nothing." };
        System.Windows.Automation.AutomationProperties.SetName(settingsHelp, "Settings shortcuts and draft rules");
        System.Windows.Automation.AutomationProperties.SetHelpText(settingsHelp, "Explains Ctrl+1 through Ctrl+8 section navigation, Ctrl+Tab switching, Ctrl+Shift+P preview visibility, Ctrl+S validated save, Escape cancel, draft-only restore actions and live preview scope.");
        const string helpText = "Shortcuts: Ctrl+1 through Ctrl+8 select a settings section; Ctrl+Tab moves between sections. Ctrl+Shift+P shows or hides the live preview without changing the draft. Ctrl+S validates and saves the draft; Escape or Cancel discards it.\n\nDraft rules: every section and preview edits only this dialog's draft. Restore and reset actions inside sections change only the draft until Save. The live preview shows unsaved appearance changes and never applies restrictions, starts sessions or changes saved files. Cancel or closing the window leaves accepted settings and the current workspace unchanged. Theme exchange and palette copy actions read the draft only.";
        settingsHelp.Click += (_, _) => WorkspaceDialog.ShowReport(this, "Settings shortcuts and draft rules", helpText);
        options.Children.Add(settingsHelp);
        root.Children.Add(WorkspaceDialog.Band(settingsHeading, Dock.Top));

        var footer = new StackPanel();
        var draftDetails = new StackPanel();
        draftDetails.Children.Add(changedSectionStatus);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(status, "Workspace settings validation status");
        System.Windows.Automation.AutomationProperties.SetHelpText(status, "Reports palette polarity, high contrast and local font fallback status for the draft.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        draftDetails.Children.Add(status);
        var operationStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(operationStatus, "Settings action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(operationStatus, "Reports import, export, clipboard and section navigation feedback without changing the draft.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(operationStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(operationStatus);
        var draftStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(draftStatus, "Settings draft change status");
        System.Windows.Automation.AutomationProperties.SetHelpText(draftStatus, "Indicates whether the draft differs from accepted settings. Save applies the draft; Cancel discards it.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(draftStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        options.Children.Add(draftStatus);
        var copyChangedSections = WorkspacePicker.ActionButton(draftDetails, "Copy changed sections", "Copy");
        copyChangedSections.ToolTip = "Copy the list of changed settings sections and draft status without saving or changing settings.";
        System.Windows.Automation.AutomationProperties.SetName(copyChangedSections, "Copy changed settings sections");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyChangedSections, "Copies which settings sections differ from accepted settings plus the draft status. Clipboard content is local; Save is still required to apply the draft.");
        WorkspacePicker.SetActionState(copyChangedSections, false, "Copy the changed settings sections and draft status without saving.", "No draft changes to list yet.");
        var sectionStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(sectionStatus, "Current settings section status");
        System.Windows.Automation.AutomationProperties.SetHelpText(sectionStatus, "Reports the selected settings section and whether it has unsaved draft changes. Navigation only; no setting changes.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(sectionStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        draftDetails.Children.Add(sectionStatus);
        draftDetails.Visibility = Visibility.Collapsed;
        settingsHeading.Children.Add(draftDetails);
        reviewToggle.Checked += (_, _) => draftDetails.Visibility = Visibility.Visible;
        reviewToggle.Unchecked += (_, _) => draftDetails.Visibility = Visibility.Collapsed;
        var warning = new TextBlock { TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
        AutomationProperties.SetLiveSetting(warning, AutomationLiveSetting.Assertive);
        footer.Children.Add(warning);
        var save = new Button { Content = "Save", IsDefault = true, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        // Keep primary actions outside the scrolling feedback area.
        var actionBar = WorkspaceDialog.Surface(actions, 6);
        DockPanel.SetDock(actionBar, Dock.Bottom);
        root.Children.Add(actionBar);
        var feedback = WorkspaceDialog.Band(footer, Dock.Bottom);
        feedback.Margin = new Thickness(0);
        feedback.Padding = new Thickness(0);
        feedback.BorderThickness = new Thickness(0);
        root.Children.Add(feedback);
        var tabs = new TabControl();
        // Keep section names stationary when the editor has room for a vertical list.
        tabs.SizeChanged += (_, _) =>
            tabs.TabStripPlacement = tabs.ActualHeight >= 450 && tabs.ActualWidth >= 740 && tabs.ActualHeight <= root.ActualHeight ? Dock.Left : Dock.Top;
        settingsTabs = tabs;
        System.Windows.Automation.AutomationProperties.SetName(tabs, "Workspace settings sections");
        var editor = new ScrollViewer
        {
            Content = tabs, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false
        };
        // When tab rows would consume the whole pane, scroll the entire section as a fallback.
        editor.SizeChanged += (_, _) =>
        {
            bool shortPane = editor.ActualHeight < 320 || (editor.ActualWidth < 580 && editor.ActualHeight < 430);
            editor.VerticalScrollBarVisibility = shortPane ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        };
        root.Children.Add(WorkspaceDialog.EditorWithPreview(editor, WorkspaceDialog.Surface(previewPanel), showPreview));
        var colors = new StackPanel();
        var sizes = new StackPanel();
        sizes.Children.Add(WorkspaceDialog.Heading("Interface sizing and spacing", "Expand"));
        var visibility = new StackPanel();
        visibility.Children.Add(WorkspaceDialog.Heading("Visible workspace elements", "Info"));
        tabs.Items.Add(WorkspaceDialog.Page("Theme", "Appearance", colors));
        tabs.Items.Add(WorkspaceDialog.Page("Sizing & spacing", "Expand", sizes));
        tabs.Items.Add(WorkspaceDialog.Page("Visibility", "Info", visibility));
        var picker = new WorkspacePalettePicker();
        System.Windows.Automation.AutomationProperties.SetName(picker, "Theme palette gallery preview");
        System.Windows.Automation.AutomationProperties.SetHelpText(picker, "Browse and preview named palettes for the settings draft. Choosing a preview changes the draft only and is not saved until Save is chosen.");
        picker.ToolTip = "Browse and preview theme palettes in the draft; Save applies and Cancel discards.";
        var custom = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(custom, "Custom workspace color editor region");
        System.Windows.Automation.AutomationProperties.SetHelpText(custom, "Groups six custom color fields, swatches, reset actions. All edits stay in the draft until Save.");
        custom.ToolTip = "Custom workspace colors; draft-only edits until Save.";
        custom.Children.Add(new TextBlock { Text = "Customize all six workspace colors using #RRGGBB. Windows high contrast takes priority; native Fluent control appearance follows the accepted palette; hosted content remains independent.",
            TextWrapping = TextWrapping.Wrap });
        var colorFields = new List<TextBox>();
        TextBox ColorField(string label, string value)
        {
            var row = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
            var field = new TextBox { Text = value, Width = 110 };
            System.Windows.Automation.AutomationProperties.SetName(field, label);
            var copy = new Button { Content = "Copy", Margin = new Thickness(4, 0, 0, 0), ToolTip = "Copy " + label };
            System.Windows.Automation.AutomationProperties.SetName(copy, "Copy " + label);
            WorkspaceIcons.SetGlyph(copy, "Copy");
            copy.Click += (_, _) => WorkspacePicker.CopyText(field.Text, message => operationStatus.Text = message);
            DockPanel.SetDock(copy, Dock.Right);
            row.Children.Add(copy);
            var swatch = new Border { Width = 30, Height = 26, Margin = new Thickness(6, 0, 0, 0), BorderBrush = SystemColors.ControlDarkBrush, BorderThickness = new Thickness(1) };
            void UpdateSwatch()
            {
                bool valid = WorkspacePreferences.IsColor(field.Text);
                swatch.Background = valid ? Brush(field.Text) : Brushes.Transparent;
                field.ToolTip = valid ? label + ": " + field.Text : "Enter #RRGGBB (six hexadecimal digits).";
                copy.IsEnabled = valid;
            }
            field.TextChanged += (_, _) => UpdateSwatch();
            UpdateSwatch();
            DockPanel.SetDock(swatch, Dock.Right);
            DockPanel.SetDock(field, Dock.Right);
            row.Children.Add(swatch);
            row.Children.Add(field);
            row.Children.Add(new Label { Content = label, Target = field });
            custom.Children.Add(row);
            colorFields.Add(field);
            return field;
        }
        var background = ColorField("Workspace background", current.Background);
        var toolbar = ColorField("Toolbar background", current.Toolbar);
        var selection = ColorField("Selected / hovered tab", current.Selection);
        var textColor = ColorField("Text", current.TextColor);
        var accent = ColorField("Accent", current.Accent);
        var separator = ColorField("Separators", current.Separator);
        string[] colorLabels = { "Workspace background", "Toolbar background", "Selected / hovered tab", "Text", "Accent", "Separators" };
        var colorHealthStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(colorHealthStatus, "Draft palette color validation status");
        System.Windows.Automation.AutomationProperties.SetHelpText(colorHealthStatus, "Reports how many of the six draft color fields use valid #RRGGBB values and names any invalid fields. Draft only; Save applies.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(colorHealthStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        var customActions = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        var revertColors = new Button { Content = "Revert to saved colors", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
        WorkspaceIcons.SetGlyph(revertColors, "Undo");
        System.Windows.Automation.AutomationProperties.SetName(revertColors, "Revert draft colors to saved colors");
        System.Windows.Automation.AutomationProperties.SetHelpText(revertColors, "Restores the six draft color fields to the accepted saved palette without saving until Save is chosen.");
        var defaultColors = new Button { Content = "Reset colors only", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 0, 4) };
        WorkspaceIcons.SetGlyph(defaultColors, "Refresh");
        System.Windows.Automation.AutomationProperties.SetName(defaultColors, "Reset draft colors to default colors");
        System.Windows.Automation.AutomationProperties.SetHelpText(defaultColors, "Resets only the six draft color fields to the neutral default palette; other draft settings and accepted settings stay unchanged until Save.");
        customActions.Children.Add(revertColors);
        customActions.Children.Add(defaultColors);
        var importTheme = new Button { Content = "Import palette…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4),
            ToolTip = "Import a validated palette JSON into the draft only; Save applies it to accepted settings." };
        var exportTheme = new Button { Content = "Export palette…", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
        WorkspaceIcons.SetGlyph(importTheme, "Add");
        WorkspaceIcons.SetGlyph(exportTheme, "Save");
        System.Windows.Automation.AutomationProperties.SetName(importTheme, "Import palette JSON into draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(importTheme, "Opens a local palette JSON file and puts valid values into the draft only. Invalid files leave the draft unchanged; nothing applies until Save.");
        System.Windows.Automation.AutomationProperties.SetName(exportTheme, "Export validated draft palette");
        System.Windows.Automation.AutomationProperties.SetHelpText(exportTheme, "Saves the validated draft palette to local JSON. Requires valid colors and at least 4.5:1 contrast; does not save workspace settings.");
        custom.Children.Add(customActions);
        var paletteExchange = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        paletteExchange.Children.Add(importTheme);
        paletteExchange.Children.Add(exportTheme);
        var exchange = new StackPanel();
        exchange.Children.Add(paletteExchange);
        colors.Children.Add(new Expander { Header = "Import, export and copy", Content = exchange });
        custom.Children.Insert(0, colorHealthStatus);
        colors.Children.Add(new Expander { Header = "Custom colors", Content = custom, IsExpanded = current.PaletteName() is null,
            Margin = new Thickness(0, 0, 0, 12) });
        var typographyPanel = WorkspaceDialog.Heading("Theme typography and optional overrides", "Edit");
        typographyPanel.Children.Add(new TextBlock { Text = "Theme fonts are optional. Each personal override follows the theme unless you choose a family. Personal overrides remain active when changing themes, including task themes.", TextWrapping = TextWrapping.Wrap });
        WorkspaceTypography themeTypography = current.Typography;
        var useThemeFonts = new CheckBox { Content = "Use theme typography", IsChecked = current.UseThemeTypography, Margin = new Thickness(0, 8, 0, 4),
            ToolTip = "Include the selected theme's typography in the draft when checked. Personal overrides remain active; Save applies and Cancel discards." };
        System.Windows.Automation.AutomationProperties.SetName(useThemeFonts, "Use selected theme typography in draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(useThemeFonts, "Controls whether the selected theme's typography applies in the draft. Personal font overrides remain active, and no change applies until Save; Cancel keeps accepted typography.");
        typographyPanel.Children.Add(useThemeFonts);
        var themeFontSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(themeFontSummary, "Theme typography summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(themeFontSummary, "Describes the draft theme font roles and any personal overrides. Nothing applies until Save; existing fonts stay unchanged while editing.");
        typographyPanel.Children.Add(themeFontSummary);
        const string follow = "(Follow theme / default)";
        var families = WorkspaceFonts.Families();
        ComboBox FontField(string label, string? value)
        {
            var choices = new[] { follow }.Concat(families);
            if (value is not null && !families.Contains(value, StringComparer.OrdinalIgnoreCase))
                choices = choices.Append(value);
            var field = new ComboBox { ItemsSource = choices.ToArray(), Margin = new Thickness(0, 0, 0, 6),
                MaxDropDownHeight = 280, IsTextSearchEnabled = true,
                ToolTip = "Choose a locally installed font family or follow the theme/default. No fonts are downloaded." };
            field.SelectedItem = field.Items.Cast<string>().First(name => string.Equals(name, value ?? follow, StringComparison.OrdinalIgnoreCase));
            System.Windows.Automation.AutomationProperties.SetName(field, label);
            System.Windows.Automation.AutomationProperties.SetHelpText(field, "Choose a local font family for this role or follow the theme/default. Missing local families use documented fallbacks.");
            typographyPanel.Children.Add(new Label { Content = label, Target = field });
            typographyPanel.Children.Add(field);
            return field;
        }
        var uiFont = FontField("Interface / controls override", current.FontOverrides.Interface);
        var headingFont = FontField("Headings override", current.FontOverrides.Heading);
        var sourceFont = FontField("Markdown source override", current.FontOverrides.Source);
        var proseFont = FontField("Formatted notebook prose override", current.FontOverrides.Prose);
        var codeFont = FontField("Formatted code override", current.FontOverrides.Code);
        var fontFields = new[] { uiFont, headingFont, sourceFont, proseFont, codeFont };
        var fontActions = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(fontActions, "Typography action group");
        System.Windows.Automation.AutomationProperties.SetHelpText(fontActions, "Groups actions that keep, clear or adopt the draft typography overrides. Changes remain in the draft until Save; Cancel discards them.");
        fontActions.ToolTip = "Typography override actions; draft-only until Save.";
        var keepFonts = new Button { Content = "Keep current fonts", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
        var resetFonts = new Button { Content = "Clear personal overrides", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
        var adoptPresetFonts = new Button { Content = "Use matching preset fonts", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
        WorkspaceIcons.SetGlyph(keepFonts, "Pin");
        WorkspaceIcons.SetGlyph(resetFonts, "Undo");
        WorkspaceIcons.SetGlyph(adoptPresetFonts, "Appearance");
        System.Windows.Automation.AutomationProperties.SetName(keepFonts, "Keep current fonts as personal overrides");
        System.Windows.Automation.AutomationProperties.SetHelpText(keepFonts, "Pins the current effective five font roles as personal overrides in the draft.");
        System.Windows.Automation.AutomationProperties.SetName(resetFonts, "Clear personal font overrides");
        System.Windows.Automation.AutomationProperties.SetHelpText(resetFonts, "Returns all five font roles to follow the theme in the draft.");
        System.Windows.Automation.AutomationProperties.SetName(adoptPresetFonts, "Use matching preset fonts");
        System.Windows.Automation.AutomationProperties.SetHelpText(adoptPresetFonts, "Applies the selected named theme's typography to the theme draft; available only when the draft uses a named palette.");
        fontActions.Children.Add(keepFonts);
        fontActions.Children.Add(resetFonts);
        fontActions.Children.Add(adoptPresetFonts);
        typographyPanel.Children.Add(fontActions);
        var exportFonts = new CheckBox { Content = "Include effective typography when exporting a theme", IsChecked = true, Margin = new Thickness(0, 8, 0, 4),
            ToolTip = "Include the effective five-role typography in exported or copied palette JSON. Does not change colors or saved settings." };
        System.Windows.Automation.AutomationProperties.SetName(exportFonts, "Include effective typography in theme export");
        System.Windows.Automation.AutomationProperties.SetHelpText(exportFonts, "When checked, Export palette and Copy draft palette JSON include the effective typography. The draft typography and workspace settings stay unchanged.");
        exchange.Children.Add(exportFonts);
        var copyPalette = WorkspacePicker.ActionButton(paletteExchange, "Copy draft palette JSON", "Copy");
        System.Windows.Automation.AutomationProperties.SetName(copyPalette, "Copy draft palette JSON");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyPalette, "Copies the validated draft palette as JSON without saving workspace settings. Unavailable until draft colors and contrast are valid.");
        colors.Children.Add(picker);
        var notebook = WorkspaceDialog.Heading("Notebook preferences", "Note", "Adjust source and rendered notes independently of the surrounding workspace.");

        var sliders = new List<Slider>();
        var sliderValues = new Dictionary<Slider, int>();
        Slider AddSlider(string label, int minimum, int maximum, int value, StackPanel? section = null)
        {
            var text = new TextBlock { Text = label + ": " + value, Margin = new Thickness(0, 8, 0, 4) };
            var slider = new Slider { Minimum = minimum, Maximum = maximum, Value = value, TickFrequency = 1, IsSnapToTickEnabled = true };
            slider.ValueChanged += (_, _) => text.Text = label + ": " + (int)slider.Value;
            System.Windows.Automation.AutomationProperties.SetName(slider, label);
            System.Windows.Automation.AutomationProperties.SetHelpText(slider, "Use arrow keys to adjust " + label + ". Changes stay in the draft until Save; Revert restores the saved value.");
            slider.ToolTip = "Adjust " + label + " with arrow keys. Draft changes apply only after Save.";
            var line = new DockPanel();
            var resetValue = new Button { Content = "Revert", Margin = new Thickness(8, 0, 0, 0) };
            WorkspaceIcons.SetGlyph(resetValue, "Undo");
            System.Windows.Automation.AutomationProperties.SetName(resetValue, "Revert " + label);
            System.Windows.Automation.AutomationProperties.SetHelpText(resetValue, "Restore the saved " + label + " value. Arrow keys adjust the slider; changes remain in the draft until Save.");
            resetValue.Click += (_, _) => slider.Value = value;
            slider.ValueChanged += (_, _) => WorkspacePicker.SetActionState(resetValue, (int)slider.Value != value,
                $"Restore saved {label}: {value}", "Already at the saved value.");
            DockPanel.SetDock(resetValue, Dock.Right);
            line.Children.Add(resetValue);
            line.Children.Add(slider);
            (section ?? sizes).Children.Add(text);
            (section ?? sizes).Children.Add(line);
            WorkspacePicker.SetActionState(resetValue, false, "Restore the saved value.", "Already at the saved value.");
            sliders.Add(slider);
            sliderValues.Add(slider, value);
            return slider;
        }
        var density = new ComboBox { ItemsSource = WorkspaceDensity.Options, SelectedItem = WorkspaceDensity.Resolve(current.DensityPreset).Name, Margin = new Thickness(0, 4, 0, 4), MinWidth = 220 };
        System.Windows.Automation.AutomationProperties.SetName(density, "Spacing density preset independent of font size and zoom");
        System.Windows.Automation.AutomationProperties.SetHelpText(density, "Choose Comfortable, Standard or Compact spacing. Changes footer placement, section gaps and control padding without changing font sizes, workspace zoom, theme or high-contrast behavior. Draft only until Save.");
        density.ToolTip = "Choose spacing density independent of font size and workspace zoom. Minimum hit targets stay at least 28 DIP; Save applies this draft choice.";
        sizes.Children.Add(new Label { Content = "Spacing density preset (independent of font size and zoom)", Target = density });
        sizes.Children.Add(density);
        var densityStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(densityStatus, "Density spacing and hit target summary");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(densityStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        sizes.Children.Add(densityStatus);
        var workspaceZoom = AddSlider("Workspace UI zoom (%)", WorkspacePreferences.MinimumWorkspaceZoom, WorkspacePreferences.MaximumWorkspaceZoom, current.WorkspaceZoom);
        sizes.Children.Add(new TextBlock { Text = "Scales the application interface and workspace dialogs; browser pages and embedded desktop applications keep their own content zoom.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) });
        var heading = AddSlider("Title size", 18, 48, current.HeadingSize);
        var instructions = AddSlider("Instruction size (maximum when auto-fit is on)", 16, 48, current.InstructionSize ?? current.HeadingSize);
        var autoFit = new CheckBox { Content = "Automatically fit task instructions to available width", IsChecked = current.AutoFitInstructions,
            Margin = new Thickness(0, 8, 0, 4),
            ToolTip = "Fit long task instructions to the available width down to the minimum fitted size. Task text is never edited; Save applies this draft choice." };
        System.Windows.Automation.AutomationProperties.SetName(autoFit, "Automatically fit task instructions to available width");
        System.Windows.Automation.AutomationProperties.SetHelpText(autoFit, "When checked, long task instructions wrap down to the chosen minimum fitted size instead of overflowing. Short descriptions keep the configured size. Changes stay in the draft until Save.");
        sizes.Children.Add(autoFit);
        var minimumInstruction = AddSlider("Minimum fitted instruction size", 16, 48, current.MinimumInstructionSize);
        sizes.Children.Add(new TextBlock { Text = "Long descriptions wrap at the minimum size. The minimum never exceeds the configured instruction size or compact-mode limit.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) });
        var toolbarText = AddSlider("Toolbar text size", 10, 24, current.ToolbarTextSize);
        var icon = AddSlider("Application icon size", 16, 48, current.IconSize);
        var spacing = AddSlider("Horizontal tab padding", 2, 24, current.TabSpacing);
        var vertical = AddSlider("Vertical tab padding", 2, 12, current.TabVerticalSpacing);
        var details = AddSlider("Helper / next action size", 10, 24, current.DetailSize);
        var footerSize = AddSlider("Footer text size", 10, 24, current.FooterSize);
        var notebookSize = AddSlider("Notebook source text size (DIP)", WorkspacePreferences.MinimumNotebookFontSize, WorkspacePreferences.MaximumNotebookFontSize, current.NotebookFontSize, notebook);
        var notebookZoom = AddSlider("Notebook rendered zoom (%)", WorkspacePreferences.MinimumNotebookPreviewZoom, WorkspacePreferences.MaximumNotebookPreviewZoom, current.NotebookPreviewZoom, notebook);
                var notebookSpelling = new CheckBox { Content = "Check notebook spelling", IsChecked = current.NotebookSpellCheck, Margin = new Thickness(0, 8, 0, 4),
            ToolTip = "Use the native local spelling checker in the Markdown source editor. Text stays local; Save applies this draft choice." };
        System.Windows.Automation.AutomationProperties.SetName(notebookSpelling, "Check notebook spelling locally");
        System.Windows.Automation.AutomationProperties.SetHelpText(notebookSpelling, "Enables the native local spelling checker in the Markdown source editor. Spelling text is not sent to a remote service; the checkbox changes only the draft until Save.");

        notebook.Children.Add(notebookSpelling);
        var plainPreview = new CheckBox { Content = "Plain fonts for rendered notebook notes", IsChecked = current.PlainNotebookPreview,
            Margin = new Thickness(0, 4, 0, 8), ToolTip = "Use Segoe UI and Consolas in preview and formatted editing without changing source, saved notes or theme fonts. Save applies this draft choice." };
        System.Windows.Automation.AutomationProperties.SetName(plainPreview, "Plain fonts for rendered notebook notes");
        System.Windows.Automation.AutomationProperties.SetHelpText(plainPreview, "Uses Segoe UI and Consolas for rendered notebook preview and formatted editing only. Raw Markdown, saved notes and theme typography stay unchanged; Save applies this draft choice.");
        notebook.Children.Add(plainPreview);
        var margin = AddSlider("Application content margin", 0, 32, current.ContentMargin);
        CheckBox Toggle(string label, bool value)
        {
            var check = new CheckBox { Content = label, IsChecked = value, Margin = new Thickness(0, 4, 0, 4) };
            visibility.Children.Add(check);
            return check;
        }
        var returnCard = Toggle("Show next action and notebook link after a break", current.ShowBreakReturn);
        var next = Toggle("Show next action and quick checklist controls", current.ShowNextAction);
        var helper = Toggle("Show toolbar helper text", current.ShowHelper);
        var clock = Toggle("Show elapsed session time", current.ShowClock);
        System.Windows.Automation.AutomationProperties.SetName(returnCard, "Show next action and notebook link after a break");
        System.Windows.Automation.AutomationProperties.SetHelpText(returnCard, "Controls the optional return card shown after a break in the draft. It never restores pages or opens a resource automatically; Save applies and Cancel keeps accepted behavior.");
        System.Windows.Automation.AutomationProperties.SetName(next, "Show next action and quick checklist controls");
        System.Windows.Automation.AutomationProperties.SetHelpText(next, "Shows or hides next-action and quick checklist controls in the workspace draft. Visibility only; checklist data and session state are unchanged until Save.");
        System.Windows.Automation.AutomationProperties.SetName(helper, "Show toolbar helper text");
        System.Windows.Automation.AutomationProperties.SetHelpText(helper, "Shows or hides optional toolbar helper text in the draft. Hiding guidance changes no shortcut, restriction or saved task data.");
        System.Windows.Automation.AutomationProperties.SetName(clock, "Show elapsed session time");
        System.Windows.Automation.AutomationProperties.SetHelpText(clock, "Shows or hides the session elapsed-time indicator in the draft. This is presentation only and does not stop or start any timer.");
        var localClock = Toggle("Show real-world local time in header", current.ShowLocalClock);
        var followWindowsClock = Toggle("Follow Windows regional time format", current.FollowWindowsClock);
        var local24 = Toggle("Use 24-hour local time (explicit format)", current.LocalClock24Hour);
        var localSeconds = Toggle("Show seconds in local time", current.LocalClockSeconds);
        var localDate = Toggle("Show local date beneath time", current.ShowLocalDate);
        var systemStatus = Toggle("Show system status", current.ShowSystemStatus);
        var emojiPicker = Toggle("Show Emoji and more", current.ShowEmojiPicker);
        var compactStatus = Toggle("Use compact system status button", current.CompactSystemStatus);
        var clockDraft = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(clockDraft, "Local clock format summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(clockDraft, "Reports whether the local clock is hidden, follows Windows regional formatting or uses an explicit 12/24-hour draft format.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(clockDraft, System.Windows.Automation.AutomationLiveSetting.Polite);
        visibility.Children.Add(clockDraft);
        void UpdateClockControls()
        {
            bool localShown = localClock.IsChecked == true;
            bool windowsFormat = followWindowsClock.IsChecked == true;
            followWindowsClock.IsEnabled = localSeconds.IsEnabled = localDate.IsEnabled = localShown;
            local24.IsEnabled = localShown && !windowsFormat;
            clockDraft.Text = !localShown ? "Local clock hidden; format preferences retained." :
                windowsFormat ? "Local clock uses Windows regional formatting." :
                "Local clock uses the explicit " + (local24.IsChecked == true ? "24-hour" : "12-hour") + " format.";
            clockDraft.ToolTip = clockDraft.Text;
            string hiddenHelp = "Disabled because Show real-world local time is unchecked. The choice is retained in the draft.";
            string followHelp = localShown ? "Follow Windows regional time format for the local clock (draft)." : hiddenHelp;
            followWindowsClock.ToolTip = followHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(followWindowsClock, followHelp);
            string secondsHelp = localShown ? "Show seconds in the local clock (draft)." : hiddenHelp;
            localSeconds.ToolTip = secondsHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(localSeconds, secondsHelp);
            string dateHelp = localShown ? "Show the local date beneath the clock (draft)." : hiddenHelp;
            localDate.ToolTip = dateHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(localDate, dateHelp);
            string hourHelp = !localShown ? hiddenHelp : windowsFormat ?
                "Disabled while Follow Windows regional time format is checked. Uncheck it to choose explicit 24-hour format." :
                "Use explicit 24-hour local time instead of 12-hour time (draft).";
            local24.ToolTip = hourHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(local24, hourHelp);
        }
        localClock.Checked += (_, _) => UpdateClockControls();
        localClock.Unchecked += (_, _) => UpdateClockControls();
        followWindowsClock.Checked += (_, _) => UpdateClockControls();
        followWindowsClock.Unchecked += (_, _) => UpdateClockControls();
        local24.Checked += (_, _) => UpdateClockControls();
        local24.Unchecked += (_, _) => UpdateClockControls();
        UpdateClockControls();
        void UpdateSystemStatusControls()
        {
            bool statusShown = systemStatus.IsChecked == true;
            compactStatus.IsEnabled = statusShown;
            string statusHelp = "Show local system status in the header (draft).";
            systemStatus.ToolTip = statusHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(systemStatus, statusHelp);
            string compactHelp = statusShown ? "Use the compact system status button in the header (draft)." :
                "Disabled because Show system status is unchecked. The compact choice is retained in the draft.";
            compactStatus.ToolTip = compactHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(compactStatus, compactHelp);
        }
        systemStatus.Checked += (_, _) => UpdateSystemStatusControls();
        systemStatus.Unchecked += (_, _) => UpdateSystemStatusControls();
        UpdateSystemStatusControls();
        var icons = Toggle("Show application icons", current.ShowIcons);
        var capture = Toggle("Show quick thought capture", current.ShowQuickCapture);
        var strip = Toggle("Show recorded progress strip", current.ShowProgressStrip);
        System.Windows.Automation.AutomationProperties.SetName(icons, "Show application icons");
        System.Windows.Automation.AutomationProperties.SetHelpText(icons, "Shows or hides recognizable application icons in the draft. Labels, tool targets and focus restrictions stay present when icons are hidden.");
        System.Windows.Automation.AutomationProperties.SetName(capture, "Show quick thought capture");
        System.Windows.Automation.AutomationProperties.SetHelpText(capture, "Controls the quick thought-capture affordance in the draft. Parking stays explicit; hiding or showing it changes no saved note or restriction.");
        System.Windows.Automation.AutomationProperties.SetName(strip, "Show recorded progress strip");
        System.Windows.Automation.AutomationProperties.SetHelpText(strip, "Shows or hides the self-reported recorded progress strip in the draft. Progress, checklist and exit behavior remain unchanged.");
        visibility.Children.Add(WorkspaceDialog.Heading("Compact presentation", "Expand"));
        var compactNow = Toggle("Use compact view now (all workspace views)", compactView);
        System.Windows.Automation.AutomationProperties.SetName(compactNow, "Use compact view now for all workspace views");
        System.Windows.Automation.AutomationProperties.SetHelpText(compactNow, "Changes the current workspace presentation only when Save is chosen. It does not change the separate startup and new-session compact default.");
        compactNow.ToolTip = "Apply compact view to the current workspace on Save. Independent of the startup/new-session default (draft).";
        var compact = Toggle("Start in compact view at launch and in new sessions", current.StartCompact);
        System.Windows.Automation.AutomationProperties.SetName(compact, "Start in compact view at launch and in new sessions");
        System.Windows.Automation.AutomationProperties.SetHelpText(compact, "Sets the startup and new-session compact default only when Save is chosen; the current workspace mode stays separate.");
        compact.ToolTip = "Use compact view at launch and for new sessions on Save. Independent of the current workspace mode (draft).";
        compactNow.Checked += (_, _) => operationStatus.Text = "Compact view now will change on Save only. The startup compact default is separate.";
        compactNow.Unchecked += (_, _) => operationStatus.Text = "Compact view now will change on Save only. The startup compact default is separate.";
        compact.Checked += (_, _) => operationStatus.Text = "Startup and new-session compact default will change on Save only; the current workspace mode is separate.";
        compact.Unchecked += (_, _) => operationStatus.Text = "Startup and new-session compact default will change on Save only; the current workspace mode is separate.";
        visibility.Children.Add(new TextBlock { Text = "The current mode takes effect on Save and stays the same across Configuration, Task home and tools. The default is used at launch and when starting a new session.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) });
        var visibilityActions = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(visibilityActions, "Visibility reset action group");
        System.Windows.Automation.AutomationProperties.SetHelpText(visibilityActions, "Groups the restore-saved-visibility action. Restoring changes only the draft until Save; Cancel keeps accepted visibility.");
        visibilityActions.ToolTip = "Visibility reset action group; draft-only until Save.";
        var restoreVisibility = WorkspacePicker.ActionButton(visibilityActions, "Restore saved visibility", "Undo");
        System.Windows.Automation.AutomationProperties.SetName(restoreVisibility, "Restore saved visibility");
        System.Windows.Automation.AutomationProperties.SetHelpText(restoreVisibility, "Restores visibility options to accepted settings in the draft only. Disabled when they already match; Save to apply.");
        visibility.Children.Add(visibilityActions);
        var behavior = new StackPanel();
        behavior.Children.Add(WorkspaceDialog.Heading("Session preferences", "Focus"));
        tabs.Items.Add(WorkspaceDialog.Page("Session behavior", "Focus", behavior));
        var comfort = WorkspaceDialog.Heading("Visual comfort", "Appearance", "Adjust workspace colors independently of your theme. Blue light reduction warms the palette; reading tint blends a chosen hue. This is not a system-wide screen filter and does not recolor websites or embedded applications.");
        tabs.Items.Add(WorkspaceDialog.Page("Visual comfort", "Appearance", comfort));
        tabs.Items.Add(WorkspaceDialog.Page("Typography", "Edit", typographyPanel));
        tabs.Items.Add(WorkspaceDialog.Page("Notebook", "Note", notebook));
        var review = new StackPanel();
        tabs.Items.Add(WorkspaceDialog.Page("Profiles, compare & preview", "View", review));
        var comfortMode = new ComboBox { ItemsSource = new[] { "Off", "Reading tint", "Blue light reduction" }, SelectedItem = current.ComfortMode, Margin = new Thickness(0, 0, 0, 8),
            ToolTip = "Choose Off, Reading tint or Blue light reduction for the draft. Windows high contrast suspends adjustment; Save applies it." };
        System.Windows.Automation.AutomationProperties.SetName(comfortMode, "Visual comfort mode");
        System.Windows.Automation.AutomationProperties.SetHelpText(comfortMode, "Chooses the draft visual comfort mode without applying a system-wide filter. Save applies it; Cancel leaves accepted settings unchanged.");
        comfort.Children.Add(new Label { Content = "Mode", Target = comfortMode });
        comfort.Children.Add(comfortMode);
        var comfortStrength = new Slider { Minimum = 0, Maximum = 60, TickFrequency = 1, IsSnapToTickEnabled = true, Value = current.ComfortStrength };
        var comfortLabel = new TextBlock();
        System.Windows.Automation.AutomationProperties.SetName(comfortLabel, "Current requested visual comfort strength");
        System.Windows.Automation.AutomationProperties.SetHelpText(comfortLabel, "Shows the requested draft visual comfort strength percentage. It is display-only and does not apply any color filter until Save.");
        comfortLabel.ToolTip = "Requested draft visual comfort strength; display only.";
        comfort.Children.Add(comfortLabel);
        comfort.Children.Add(comfortStrength);
        System.Windows.Automation.AutomationProperties.SetName(comfortStrength, "Visual comfort strength");
        System.Windows.Automation.AutomationProperties.SetHelpText(comfortStrength, "Adjusts draft visual comfort strength with arrow keys. Disabled while visual comfort mode is Off; saved strength stays retained.");
        var tint = new TextBox { Text = current.ComfortTint, Width = 120 };
        System.Windows.Automation.AutomationProperties.SetName(tint, "Reading tint color");
        System.Windows.Automation.AutomationProperties.SetHelpText(tint, "Enter a valid #RRGGBB reading tint color. Enabled only when visual comfort mode is Reading tint; draft only until Save.");
        var tintSwatch = new Border { Width = 30, Height = 26, Margin = new Thickness(6, 0, 0, 0), BorderBrush = SystemColors.ControlDarkBrush, BorderThickness = new Thickness(1) };
        System.Windows.Automation.AutomationProperties.SetName(tintSwatch, "Reading tint color swatch");
        System.Windows.Automation.AutomationProperties.SetHelpText(tintSwatch, "Visual preview of the draft reading tint color. The swatch is display-only and does not apply any system-wide color filter.");
        comfort.Children.Add(new Label { Content = "Reading tint color (#RRGGBB)", Target = tint });
        var tintRow = new StackPanel { Orientation = Orientation.Horizontal };
        System.Windows.Automation.AutomationProperties.SetName(tintRow, "Reading tint color and swatch preview group");
        System.Windows.Automation.AutomationProperties.SetHelpText(tintRow, "Groups the draft reading tint color field and its color swatch. Editing changes only the draft field until Save.");
        tintRow.ToolTip = "Reading tint field and swatch group; draft-only.";
        tintRow.Children.Add(tint);
        tintRow.Children.Add(tintSwatch);
        comfort.Children.Add(tintRow);
        var tintStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(tintStatus, "Reading tint preview status");
        System.Windows.Automation.AutomationProperties.SetHelpText(tintStatus, "Reports whether the draft reading tint color is valid and whether it will apply after Save while mode is Reading tint.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(tintStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        comfort.Children.Add(tintStatus);
        var tintChoices = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(tintChoices, "Reading tint color choices");
        System.Windows.Automation.AutomationProperties.SetHelpText(tintChoices, "Preset tint colors fill the draft color field only. Enabled only when visual comfort mode is Reading tint.");
        foreach (var (label, color) in new[] { ("Amber", "#E6C890"), ("Rose", "#E8B6C9"), ("Mint", "#A9D9BF"), ("Blue", "#B3C8E9"), ("Lavender", "#C8B8E6"), ("Gray", "#BDBDBD") })
            WorkspacePicker.Action(tintChoices, label, "Appearance", () => tint.Text = color);
        comfort.Children.Add(tintChoices);
        comfort.Children.Add(new TextBlock { Text = "Contrast protection automatically reduces strength if necessary. Windows high contrast suspends this adjustment. Save applies it; Cancel leaves the accepted settings unchanged.", TextWrapping = TextWrapping.Wrap });
        var comfortResult = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(comfortResult, "Visual comfort effective result");
        System.Windows.Automation.AutomationProperties.SetHelpText(comfortResult, "Reports effective visual comfort strength, the Off state or high-contrast suspension for the draft without saving.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(comfortResult, System.Windows.Automation.AutomationLiveSetting.Polite);
        comfort.Children.Add(comfortResult);
        var shortcuts = new CheckBox { Content = "Extended distraction shortcut filtering (next session)", IsChecked = current.ExtendedShortcuts, Margin = new Thickness(0, 4, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(shortcuts, "Extended distraction shortcut filtering for the next session");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcuts, "Adds Windows Search, Widgets, Game Bar and taskbar-number shortcuts to the optional foreground filter after starting a new session. Accessibility, lock screen, Task Manager and Windows recovery remain available; changes stay in the draft until Save.");
        behavior.Children.Add(shortcuts);
        behavior.Children.Add(new TextBlock { Text = "Adds Windows Search, Widgets, Game Bar and taskbar-number shortcuts to the existing foreground filter. Accessibility, lock screen, Task Manager and independent Windows recovery remain available. Applies only when the workspace owns the foreground, and only after starting a new session.", TextWrapping = TextWrapping.Wrap });
        visibility.Children.Add(new TextBlock { Text = "Focus Tools and emergency exit remain available. Hiding an indicator does not change session state.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });

        var windowsKey = new CheckBox { Content = "Reduce accidental Start-menu activation (next session)", IsChecked = current.MaskWindowsKey, Margin = new Thickness(0, 12, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(windowsKey, "Reduce accidental Start-menu activation for the next session");
        System.Windows.Automation.AutomationProperties.SetHelpText(windowsKey, "Best-effort optional masking of a Windows-key tap for the next session without swallowing the modifier or blocking Windows recovery and accessibility combinations. Draft only until Save.");
        behavior.Children.Add(windowsKey);
        behavior.Children.Add(new TextBlock { Text = "Attempts to prevent a tap of either Windows key from opening Start, without swallowing the modifier itself. Windows recovery and accessibility combinations remain available. This is best-effort and depends on Windows input handling. Check Configuration → Focus → Keyboard filter status to compare the active and next-session settings.", TextWrapping = TextWrapping.Wrap });

        var legacyLocal = new CheckBox { Content = "Original-inspired local browser key behavior (next session)", IsChecked = current.LegacyLocalKeys, Margin = new Thickness(0, 12, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(legacyLocal, "Original-inspired local browser key behavior for the next session");
        System.Windows.Automation.AutomationProperties.SetHelpText(legacyLocal, "Disables embedded browser developer tools while optional focus restrictions are active in the next session. It does not intercept Windows recovery, native applications or Windows modifier keys; Alt+F4 keeps the normal exit review. Draft only until Save.");
        behavior.Children.Add(legacyLocal);
        behavior.Children.Add(new TextBlock { Text = "Disables embedded browser developer tools while focus restrictions are active. Does not intercept Windows recovery, native applications or Windows modifier keys. Alt+F4 retains the normal exit review.", TextWrapping = TextWrapping.Wrap });

        var historyDefault = new CheckBox { Content = "Record local history by default in future sessions", IsChecked = current.RecordHistoryByDefault, Margin = new Thickness(0, 12, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(historyDefault, "Record local session history by default in future sessions");
        System.Windows.Automation.AutomationProperties.SetHelpText(historyDefault, "Optional persistent consent for local-only session summaries in future sessions. Individual sessions can still opt out; no browsing activity or surveillance is recorded. Draft only until Save.");
        behavior.Children.Add(historyDefault);
        behavior.Children.Add(new TextBlock { Text = "Optional persistent consent. History stays on this device; individual sessions can still opt out. No activity surveillance.", TextWrapping = TextWrapping.Wrap });

        var spokenDefault = new CheckBox { Content = "Speak timed reminders by default in new sessions", IsChecked = current.SpokenRemindersByDefault, Margin = new Thickness(0, 12, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(spokenDefault, "Speak timed reminders by default in new sessions");
        System.Windows.Automation.AutomationProperties.SetHelpText(spokenDefault, "Sets whether timed reminders use an installed local Windows voice by default in future sessions. Individual sessions can still turn speech off; draft only until Save.");
        spokenDefault.ToolTip = "Speak timed reminders by default in new sessions using an installed Windows voice. Draft only until Save.";
        behavior.Children.Add(spokenDefault);
        behavior.Children.Add(new TextBlock { Text = "Uses an installed Windows voice. You can turn speech off for an individual session in Spoken reminders.", TextWrapping = TextWrapping.Wrap });
        var announcementLevel = new ComboBox
        {
            ItemsSource = WorkspacePreferences.StatusAnnouncementOptions,
            SelectedItem = current.StatusAnnouncementLevel,
            Margin = new Thickness(0, 12, 0, 4),
            MinWidth = 220,
            ToolTip = "Controls concise UI Automation status announcements for saves, errors, reminders, puzzle feedback, undo and focus navigation."
        };
        System.Windows.Automation.AutomationProperties.SetName(announcementLevel, "Accessible status announcement verbosity");
        System.Windows.Automation.AutomationProperties.SetHelpText(announcementLevel, "Off disables announcements; Important limits to errors and reminders; Standard adds saves, puzzle feedback and undo; All adds focus navigation feedback.");
        behavior.Children.Add(new Label { Content = "Accessible status announcements", Target = announcementLevel });
        behavior.Children.Add(announcementLevel);
        behavior.Children.Add(new TextBlock { Text = "Concise live-region announcements cover saved state, errors, reminders, puzzle feedback, undo and optional focus navigation. They never read notebook or task text and never steal keyboard focus. Standard is the default.", TextWrapping = TextWrapping.Wrap });
        var intentionInterval = new Slider { Minimum = 0, Maximum = 120, TickFrequency = 5, SmallChange = 5, LargeChange = 15, Value = current.IntentionReminderMinutes };
        var intentionIntervalLabel = new TextBlock { Margin = new Thickness(0, 12, 0, 4), TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetName(intentionIntervalLabel, "Intention reminder interval summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(intentionIntervalLabel, "Shows whether working-time intention reminders are off or the selected interval in working minutes. Draft only until Save.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(intentionIntervalLabel, System.Windows.Automation.AutomationLiveSetting.Polite);
        void UpdateIntentionIntervalLabel() => intentionIntervalLabel.Text = intentionInterval.Value < 1 ? "Intention reminders: Off" : $"Intention reminders: every {(int)intentionInterval.Value} working minutes";
        System.Windows.Automation.AutomationProperties.SetName(intentionInterval, "Intention reminder interval in working minutes; zero disables reminders");
        UpdateIntentionIntervalLabel();
        intentionInterval.ValueChanged += (_, _) => UpdateIntentionIntervalLabel();
        behavior.Children.Add(intentionIntervalLabel);
        behavior.Children.Add(intentionInterval);
        behavior.Children.Add(new TextBlock { Text = "Breaks pause this interval. Acknowledge the reminder when ready; it never changes your selected tool, starts a timer, or blocks exit.", TextWrapping = TextWrapping.Wrap });
        var behaviorActions = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(behaviorActions, "Session behavior reset action group");
        System.Windows.Automation.AutomationProperties.SetHelpText(behaviorActions, "Groups the restore-saved-behavior action. Restoring changes only the draft until Save; accepted behavior stays unchanged on Cancel.");
        behaviorActions.ToolTip = "Session behavior reset action group; draft-only until Save.";
        var restoreBehavior = WorkspacePicker.ActionButton(behaviorActions, "Restore saved behavior", "Undo");
        System.Windows.Automation.AutomationProperties.SetName(restoreBehavior, "Restore saved behavior");
        System.Windows.Automation.AutomationProperties.SetHelpText(restoreBehavior, "Restores session behavior options to accepted settings in the draft only. Disabled when they already match; Save to apply.");
        behavior.Children.Add(behaviorActions);

        string? ReadFont(ComboBox field) => field.SelectedItem is string family && family != follow ? family : null;
        WorkspaceFontOverrides ReadOverrides() => new(ReadFont(uiFont), ReadFont(headingFont), ReadFont(sourceFont), ReadFont(proseFont), ReadFont(codeFont));
        WorkspacePreferences Read() => new((int)heading.Value, (int)margin.Value, next.IsChecked == true, helper.IsChecked == true, clock.IsChecked == true)
        {
            ShowBreakReturn = returnCard.IsChecked == true,
            Keybindings = current.Keybindings,
            InstructionSize = (int)instructions.Value, AutoFitInstructions = autoFit.IsChecked == true,
            MinimumInstructionSize = (int)minimumInstruction.Value, ToolbarTextSize = (int)toolbarText.Value, IconSize = (int)icon.Value,
            TabSpacing = (int)spacing.Value, TabVerticalSpacing = (int)vertical.Value, DetailSize = (int)details.Value, FooterSize = (int)footerSize.Value,
            DensityPreset = WorkspaceDensity.Resolve(density.SelectedItem as string).Name,
            WorkspaceZoom = (int)workspaceZoom.Value, NotebookPreviewZoom = (int)notebookZoom.Value,
            NotebookFontSize = (int)notebookSize.Value, NotebookSpellCheck = notebookSpelling.IsChecked == true,
            PlainNotebookPreview = plainPreview.IsChecked == true,
            ShowIcons = icons.IsChecked == true, ShowQuickCapture = capture.IsChecked == true,
            ShowLocalClock = localClock.IsChecked == true, LocalClock24Hour = local24.IsChecked == true, LocalClockSeconds = localSeconds.IsChecked == true,
            FollowWindowsClock = followWindowsClock.IsChecked == true, ShowLocalDate = localDate.IsChecked == true, ShowSystemStatus = systemStatus.IsChecked == true, ShowEmojiPicker = emojiPicker.IsChecked == true, CompactSystemStatus = compactStatus.IsChecked == true,
            ShowProgressStrip = strip.IsChecked == true, StartCompact = compact.IsChecked == true, ExtendedShortcuts = shortcuts.IsChecked == true, MaskWindowsKey = windowsKey.IsChecked == true, LegacyLocalKeys = legacyLocal.IsChecked == true, RecordHistoryByDefault = historyDefault.IsChecked == true,
            SpokenRemindersByDefault = spokenDefault.IsChecked == true, IntentionReminderMinutes = (int)intentionInterval.Value,
            StatusAnnouncementLevel = announcementLevel.SelectedItem as string ?? "Standard",
            Background = background.Text, Toolbar = toolbar.Text, Selection = selection.Text, TextColor = textColor.Text, Accent = accent.Text, Separator = separator.Text,
            Typography = themeTypography, UseThemeTypography = useThemeFonts.IsChecked == true, FontOverrides = ReadOverrides(),
            ComfortMode = comfortMode.SelectedItem as string ?? "Off", ComfortStrength = (int)comfortStrength.Value, ComfortTint = tint.Text
        };
        copyPalette.Click += (_, _) =>
        {
            var draft = Read();
            var palette = WorkspacePalette.From(draft with { Typography = draft.EffectiveTypography });
            if (exportFonts.IsChecked != true) palette = palette with { Typography = null };
            if (!palette.IsValid) { operationStatus.Text = "Choose a valid palette before copying."; return; }
            WorkspacePicker.CopyText(System.Text.Json.JsonSerializer.Serialize(palette, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }), message => operationStatus.Text = message);
        };
        bool applyingColors = false;
        var previewDelay = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        void QueuePreview()
        {
            if (applyingColors) return;
            previewDelay.Stop();
            previewDelay.Start();
        }
        Action<WorkspacePreferences> updateRestoreStates = _ => { };
        Action refreshReview = () => { };
        previewDelay.Tick += (_, _) => { previewDelay.Stop(); UpdatePreview(); };
        Closed += (_, _) => previewDelay.Stop();
        void UpdateSectionStatus()
        {
            if (tabs.SelectedItem is not TabItem selectedTab) return;
            string title = System.Windows.Automation.AutomationProperties.GetName(selectedTab);
            if (string.IsNullOrWhiteSpace(title)) title = selectedTab.Header?.ToString() ?? "Settings";
            var draft = Read();
            var changed = ChangedSections(draft, current);
            sectionStatus.Text = $"Current section: {title} ({tabs.SelectedIndex + 1} of {tabs.Items.Count}). " +
                (changed.Contains(title) ? "This section has unsaved draft changes." :
                 tabs.SelectedIndex == tabs.Items.Count - 1 ? "Preview and comparison tools change only the draft; use Save to apply any draft changes." : "This section matches accepted settings.");
            sectionStatus.ToolTip = sectionStatus.Text;
            System.Windows.Automation.AutomationProperties.SetItemStatus(sectionStatus, sectionStatus.Text);
        }
        void UpdatePreview()
        {
            if (applyingColors)
                return;
            previewDelay.Stop();
            var value = Read();
            bool namedDraft = value.PaletteName() is not null;
            dependencySummary.Text = string.Join(Environment.NewLine,
                WorkspaceSettingsGuidance.Dependencies(value, SystemParameters.HighContrast).Select(item => "• " + item.Display));
            picker.Synchronize(value);
            double minimumContrast = value.MinimumTextContrast;
            contrastSummary.Text = minimumContrast > 0 ?
                $"{value.PalettePhase} · minimum base contrast {minimumContrast:0.00}:1 (required 4.5:1)" :
                "Contrast unavailable until all text and surface colors are valid.";
            comfortLabel.Text = "Strength: " + (int)comfortStrength.Value + "%";
            bool tintMode = value.ComfortMode == "Reading tint";
            tint.IsEnabled = tintChoices.IsEnabled = tintMode;
            comfortStrength.IsEnabled = value.ComfortMode != "Off";
            string strengthHelp = value.ComfortMode == "Off"
                ? "Visual comfort is Off. The strength value is retained but disabled until a mode is chosen in the draft."
                : "Adjust draft visual comfort strength with arrow keys; changes stay in the draft until Save.";
            comfortStrength.ToolTip = strengthHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(comfortStrength, strengthHelp);
            string tintHelp = tintMode
                ? "Draft reading tint color. Enter #RRGGBB; applies only after Save while Reading tint is selected."
                : "Disabled because visual comfort mode is not Reading tint. The value is retained for when Reading tint is chosen in the draft.";
            tint.ToolTip = tintHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(tint, tintHelp);
            string tintChoicesHelp = tintMode ? "Preset tint colors fill the draft tint field only." : "Disabled because visual comfort mode is not Reading tint. Choose Reading tint in the draft first.";
            tintChoices.ToolTip = tintChoicesHelp;
            System.Windows.Automation.AutomationProperties.SetHelpText(tintChoices, tintChoicesHelp);
            bool valid = value.IsValid;
            warning.Visibility = valid ? Visibility.Collapsed : Visibility.Visible;
            WorkspacePicker.SetActionState(save, valid, "Validate the draft and save settings (Ctrl+S or Enter).",
                "Fix invalid colors or font names before saving.");
            string[] changedSectionNames = ChangedSections(value, current);
            changedSectionStatus.Text = changedSectionNames.Length == 0 && (compactNow.IsChecked == true) == compactView
                ? "Changed sections: none."
                : "Changed sections: " + (changedSectionNames.Length == 0 ? "none" : string.Join(", ", changedSectionNames)) +
                    ((compactNow.IsChecked == true) != compactView ? (changedSectionNames.Length == 0 ? "" : ", ") + "Compact presentation" : "") + ".";
            draftStatus.Text = changedSectionNames.Length == 0 && (compactNow.IsChecked == true) == compactView ? "No changes" : "Unsaved changes";
            draftStatus.ToolTip = draftStatus.Text;
            System.Windows.Automation.AutomationProperties.SetItemStatus(draftStatus, draftStatus.Text);
            WorkspacePicker.SetActionState(copyChangedSections, changedSectionNames.Length > 0 || (compactNow.IsChecked == true) != compactView,
                "Copy the changed settings sections and draft status without saving.", "No draft changes to list yet.");
            UpdateSectionStatus();
            bool[] colorValid = colorFields.Select(field => WorkspacePreferences.IsColor(field.Text)).ToArray();
            string[] invalidColorLabels = colorLabels.Where((_, index) => index < colorValid.Length && !colorValid[index]).ToArray();
            colorHealthStatus.Text = invalidColorLabels.Length == 0
                ? "Draft colors: 6 of 6 fields use valid #RRGGBB values."
                : $"Draft colors: {6 - invalidColorLabels.Length} of 6 fields valid. Fix: {string.Join(", ", invalidColorLabels)}.";
            bool tintValid = WorkspacePreferences.IsColor(tint.Text);
            tintSwatch.Background = tintValid ? Brush(tint.Text) : Brushes.Transparent;
            tintSwatch.ToolTip = tintValid ? "Reading tint preview: " + tint.Text : "Enter #RRGGBB (six hexadecimal digits) for the tint preview.";
            tintStatus.Visibility = value.ComfortMode == "Reading tint" ? Visibility.Visible : Visibility.Collapsed;
            tintStatus.Text = tintValid ? $"Tint preview {tint.Text} · applied only after Save while visual comfort is set to Reading tint." :
                "Reading tint needs a valid #RRGGBB value before Save.";
            bool paletteReady = value.MinimumTextContrast >= 4.5 && colorFields.All(field => WorkspacePreferences.IsColor(field.Text));
            WorkspacePicker.SetActionState(revertColors, !value.MatchesPalette(current),
                "Revert the six draft colors to the saved palette.", "Draft colors already match the saved colors.");
            WorkspacePicker.SetActionState(defaultColors, !value.MatchesPalette(WorkspacePreferences.Default),
                "Reset the six draft colors to the neutral default palette.", "Draft colors already match the default colors.");
            WorkspacePicker.SetActionState(exportTheme, paletteReady,
                "Export the validated draft palette as JSON.", "Fix draft colors and reach 4.5:1 contrast before exporting.");
            WorkspacePicker.SetActionState(copyPalette, paletteReady,
                "Copy the validated draft palette as JSON.", "Fix draft colors and reach 4.5:1 contrast before copying.");
            WorkspacePicker.SetActionState(adoptPresetFonts, namedDraft, "Use the matching preset fonts for theme typography.",
                "Choose a named theme before adopting matching preset fonts.");
            WorkspacePicker.SetActionState(resetFonts, value.FontOverrides != WorkspaceFontOverrides.Empty,
                "Clear all personal font overrides so every role follows the theme.", "All font roles already follow the theme.");
            WorkspacePicker.SetActionState(keepFonts, true, "Pin the current effective fonts as personal overrides in the draft.", "");
            updateRestoreStates(value);
            if (!valid)
            {
                warning.Text = status.Text = "Cannot save draft. Use valid #RRGGBB colors with at least 4.5:1 contrast for text and accent on each surface, and valid local font-family names.";
                return;
            }
            status.Text = SystemParameters.HighContrast ? "High contrast is active; the actual workspace uses system colors." :
                value.PalettePhase + " palette · " + (value.UsesLightControls ? "Light Fluent controls on Save." : "Dark Fluent controls on Save.");
            var displayed = value.ComfortPalette(out int actualStrength);
            comfortResult.Text = SystemParameters.HighContrast ? "High contrast: adjustment suspended in the live workspace." :
                value.ComfortMode == "Off" ? "Visual comfort off." : $"Effective strength: {actualStrength}% (requested {value.ComfortStrength}%).";
            if (value.ComfortMode != "Off" && !SystemParameters.HighContrast)
                contrastSummary.Text += $" · adjusted {displayed.MinimumTextContrast:0.00}:1";
            if (!SystemParameters.HighContrast)
                value = displayed;
            var typography = value.EffectiveTypography;
            themeFontSummary.Text = "Theme: " + value.Typography.Interface + " / " + value.Typography.Heading + " / " + value.Typography.Source + " / " + value.Typography.Prose + " / " + value.Typography.Code +
                "\nEffective: " + typography.Interface + " / " + typography.Heading + " / " + typography.Source + " / " + typography.Prose + " / " + typography.Code;
            var missing = new[] { typography.Interface, typography.Heading, typography.Source, typography.Prose, typography.Code }
                .Distinct().Where(name => !WorkspaceFonts.IsInstalled(name)).ToArray();
            if (missing.Length > 0)
                status.Text += (status.Text.Length == 0 ? "" : " ") + "Local fallback for: " + string.Join(", ", missing);
            preview.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty, WorkspaceFonts.Resolve(typography.Interface));
            previewTitle.FontFamily = WorkspaceFonts.Resolve(typography.Heading);
            previewProse.FontFamily = WorkspaceFonts.Resolve(typography.Prose);
            previewSource.FontFamily = WorkspaceFonts.Resolve(typography.Source);
            previewCode.FontFamily = WorkspaceFonts.Resolve(typography.Code, "Consolas");
            previewProse.Foreground = previewSource.Foreground = previewCode.Foreground = Brush(value.TextColor);
            preview.Background = Brush(value.Background);
            previewFooter.Background = sourceSurface.Background = Brush(value.Toolbar);
            renderedSurface.Background = Brush(value.Background);
            sourceSurface.BorderBrush = renderedSurface.BorderBrush = Brush(value.Separator);
            previewFooter.Foreground = notebookHeading.Foreground = Brush(value.TextColor);
            notebookHeading.FontFamily = WorkspaceFonts.Resolve(typography.Heading);
            previewFooter.FontSize = value.FooterSize;
            WorkspaceDensityProfile densityProfile = WorkspaceDensity.Resolve(value.DensityPreset);
            workspaceSample.Margin = new Thickness(densityProfile.SectionGap);
            goalPanel.Margin = new Thickness(densityProfile.SectionGap);
            previewFooter.Padding = new Thickness(densityProfile.ButtonPaddingX, densityProfile.ButtonPaddingY, densityProfile.ButtonPaddingX, densityProfile.ButtonPaddingY);
            previewFooter.MinHeight = densityProfile.MinimumHitTarget;
            densityStatus.Text = WorkspaceDensity.Summary(densityProfile.Name);
            densityStatus.ToolTip = densityStatus.Text;
            System.Windows.Automation.AutomationProperties.SetItemStatus(densityStatus, densityStatus.Text);
            var footerItems = new List<string>();
            if (value.ShowQuickCapture) footerItems.Add("Park a thought");
            if (value.ShowClock) footerItems.Add("Session 00:24");
            if (value.ShowLocalClock) footerItems.Add(value.LocalClock24Hour ? "14:30" : "2:30 PM");
            if (value.ShowSystemStatus) footerItems.Add("Wi-Fi · 85%");
            if (value.ShowEmojiPicker) footerItems.Add("Emoji");
            previewFooter.Text = string.Join(" · ", footerItems);
            previewFooter.Visibility = footerItems.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            config.Text = value.ShowIcons ? "⚙ Configuration" : "Configuration";
            active.Text = value.ShowIcons ? "▣ Work tool" : "Work tool";
            previewTitle.Foreground = previewHelper.Foreground = sample.Foreground = active.Foreground = Brush(value.TextColor);
            config.Foreground = detail.Foreground = Brush(value.Accent);
            previewBar.Background = Brush(value.Toolbar);
            activeSurface.Background = Brush(value.Selection);
            activeSurface.BorderBrush = Brush(value.Accent);
            goalSurface.Background = Brush(value.Toolbar);
            goalSurface.BorderBrush = Brush(value.Separator);
            previewGoal.Foreground = Brush(value.TextColor);
            previewProgress.Background = Brush(value.Selection);
            progressFill.Background = Brush(value.Accent);
            goalSurface.Visibility = value.ShowProgressStrip ? Visibility.Visible : Visibility.Collapsed;
            bool isCompact = compactNow.IsChecked == true;
            previewTitle.FontSize = Math.Max(18, (isCompact ? Math.Min(22, value.HeadingSize) : value.HeadingSize) * 0.65);
            previewTitle.FontWeight = FontWeights.SemiBold;
            sample.FontSize = Math.Max(14, value.FitInstructionSize(isCompact, _ => true) * 0.65);
            previewHelper.FontSize = Math.Max(13, value.DetailSize * 0.65);
            previewSource.FontSize = value.NotebookFontSize;
            previewProse.FontSize = previewCode.FontSize = value.NotebookRenderSize;
            preview.LayoutTransform = new ScaleTransform(value.WorkspaceZoom / (double)current.WorkspaceZoom, value.WorkspaceZoom / (double)current.WorkspaceZoom);
            var renderTypography = value.NotebookRenderTypography(typography);
            previewProse.FontFamily = WorkspaceFonts.Resolve(renderTypography.Prose);
            previewCode.FontFamily = WorkspaceFonts.Resolve(renderTypography.Code, "Consolas");
            previewProse.FontWeight = previewSource.FontWeight = previewCode.FontWeight = FontWeights.Normal;
            previewGoal.FontSize = Math.Max(13, value.DetailSize);
            previewHelper.Visibility = !isCompact && value.ShowHelper ? Visibility.Visible : Visibility.Collapsed;
            config.FontSize = active.FontSize = Math.Max(13, value.ToolbarTextSize);
            activeSurface.Padding = new Thickness(value.TabSpacing, value.TabVerticalSpacing, value.TabSpacing, value.TabVerticalSpacing);
            detail.FontSize = Math.Max(13, value.DetailSize);
            detail.Visibility = value.ShowNextAction ? Visibility.Visible : Visibility.Collapsed;
            refreshReview();
        }
        void SetColors(WorkspacePreferences value)
        {
            applyingColors = true;
            try
            {
                background.Text = value.Background; toolbar.Text = value.Toolbar; selection.Text = value.Selection;
                textColor.Text = value.TextColor; accent.Text = value.Accent; separator.Text = value.Separator;
            }
            finally { applyingColors = false; }
            UpdatePreview();
        }
        void SetOverrides(WorkspaceFontOverrides value)
        {
            applyingColors = true;
            try
            {
                foreach (var (field, family) in new[] { (uiFont, value.Interface), (headingFont, value.Heading), (sourceFont, value.Source), (proseFont, value.Prose), (codeFont, value.Code) })
                {
                    string selectedFamily = family ?? follow;
                    var choices = field.Items.Cast<string>().ToArray();
                    if (!choices.Contains(selectedFamily, StringComparer.OrdinalIgnoreCase))
                        field.ItemsSource = choices.Append(selectedFamily).ToArray();
                    field.SelectedItem = field.Items.Cast<string>().First(name => string.Equals(name, selectedFamily, StringComparison.OrdinalIgnoreCase));
                }
            }
            finally { applyingColors = false; }
            UpdatePreview();
        }
        void SetTheme(WorkspacePreferences value)
        {
            themeTypography = value.Typography;
            SetColors(value);
        }
        picker.PaletteChosen += SetTheme;
        keepFonts.Click += (_, _) => SetOverrides(WorkspaceFontOverrides.From(Read().EffectiveTypography));
        var restoreTypography = WorkspacePicker.Action(fontActions, "Restore saved typography", "Undo", () =>
        {
            themeTypography = current.Typography;
            useThemeFonts.IsChecked = current.UseThemeTypography;
            SetOverrides(current.FontOverrides);
            operationStatus.Text = "Typography restored to saved settings in the draft. Save to apply.";
        });
        System.Windows.Automation.AutomationProperties.SetName(restoreTypography, "Restore saved typography");
        System.Windows.Automation.AutomationProperties.SetHelpText(restoreTypography, "Restores theme typography mode and personal font overrides to accepted settings in the draft only. Disabled when they already match; Save to apply.");
        var copyFonts = WorkspacePicker.Action(fontActions, "Copy effective fonts", "Copy", () =>
        {
            var fonts = Read().EffectiveTypography;
            WorkspacePicker.CopyText($"Interface: {fonts.Interface}\nHeading: {fonts.Heading}\nSource: {fonts.Source}\nProse: {fonts.Prose}\nCode: {fonts.Code}", message => operationStatus.Text = message);
        });
        System.Windows.Automation.AutomationProperties.SetName(copyFonts, "Copy effective five-role fonts");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyFonts, "Copies the five effective draft font role names to the clipboard, including theme or fallback resolution. Copying changes no font override or saved setting.");
        resetFonts.Click += (_, _) => SetOverrides(WorkspaceFontOverrides.Empty);
        adoptPresetFonts.Click += (_, _) =>
        {
            string? name = Read().PaletteName();
            if (name is not null)
            {
                themeTypography = WorkspacePreferences.Palettes.Single(palette => palette.Name == name).Colors.Typography;
                UpdatePreview();
            }
        };
        useThemeFonts.Checked += (_, _) => UpdatePreview();
        useThemeFonts.Unchecked += (_, _) => UpdatePreview();
        foreach (var field in fontFields)
            field.SelectionChanged += (_, _) => UpdatePreview();
        importTheme.Click += (_, _) =>
        {
            var file = new Microsoft.Win32.OpenFileDialog { Filter = "Palette JSON (*.json)|*.json" };
            if (file.ShowDialog(this) != true)
                return;
            try
            {
                using var stream = System.IO.File.OpenRead(file.FileName);
                var palette = System.Text.Json.JsonSerializer.Deserialize<WorkspacePalette>(stream);
                if (palette is not { IsValid: true })
                    throw new FormatException("Invalid palette or insufficient contrast.");
                SetTheme(palette.Apply(Read()));
                operationStatus.Text = "Imported into draft only. Save to apply.";
            }
            catch (Exception exception) { operationStatus.Text = "Could not import palette: " + exception.Message; }
        };
        exportTheme.Click += (_, _) =>
        {
            var draft = Read();
            var palette = WorkspacePalette.From(draft with { Typography = draft.EffectiveTypography });
            if (exportFonts.IsChecked != true)
                palette = palette with { Typography = null };
            if (!palette.IsValid)
            {
                status.Text = "Choose valid palette colors before exporting.";
                return;
            }
            var file = new Microsoft.Win32.SaveFileDialog { Filter = "Palette JSON (*.json)|*.json", FileName = "WorkspacePalette.json", OverwritePrompt = true };
            if (file.ShowDialog(this) != true)
                return;
            try { System.IO.File.WriteAllText(file.FileName, System.Text.Json.JsonSerializer.Serialize(palette, new System.Text.Json.JsonSerializerOptions { WriteIndented = true })); operationStatus.Text = "Palette exported."; }
            catch (Exception exception) { operationStatus.Text = "Could not export palette: " + exception.Message; }
        };
        revertColors.Click += (sender, args) =>
        {
            SetColors(current);
            operationStatus.Text = "Draft colors reverted to the saved palette. Save to apply; Cancel keeps accepted settings.";
        };
        defaultColors.Click += (sender, args) =>
        {
            SetColors(WorkspacePreferences.Default);
            operationStatus.Text = "Draft colors reset to defaults. Other draft settings remain; Save to apply.";
        };
        autoFit.Checked += (_, _) => { minimumInstruction.IsEnabled = true; UpdatePreview(); };
        autoFit.Unchecked += (_, _) => { minimumInstruction.IsEnabled = false; UpdatePreview(); };
        minimumInstruction.IsEnabled = autoFit.IsChecked == true;
        comfortMode.SelectionChanged += (_, _) => UpdatePreview();
        comfortStrength.ValueChanged += (_, _) => QueuePreview();
        tint.TextChanged += (_, _) => QueuePreview();
        foreach (var field in colorFields) field.TextChanged += (_, _) => QueuePreview();
        foreach (var slider in sliders) slider.ValueChanged += (_, _) => QueuePreview();
        density.SelectionChanged += (_, _) => QueuePreview();
        intentionInterval.ValueChanged += (_, _) => QueuePreview();
        plainPreview.Checked += (_, _) => UpdatePreview();
        plainPreview.Unchecked += (_, _) => UpdatePreview();
        foreach (var check in new[] { returnCard, next, helper, clock, localClock, followWindowsClock, local24, localSeconds, localDate, systemStatus, emojiPicker, compactStatus, icons, capture, strip, compactNow })
        {
            check.Checked += (_, _) => UpdatePreview();
            check.Unchecked += (_, _) => UpdatePreview();
        }
        foreach (var check in new[] { compact, historyDefault, shortcuts, windowsKey, legacyLocal, notebookSpelling, spokenDefault })
        {
            check.Checked += (_, _) => QueuePreview();
            check.Unchecked += (_, _) => QueuePreview();
        }
        announcementLevel.SelectionChanged += (_, _) => QueuePreview();
        var sizingActions = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(sizingActions, "Sizing reset action group");
        System.Windows.Automation.AutomationProperties.SetHelpText(sizingActions, "Groups the restore-saved-sizing action for size sliders, density and auto-fit. Restoring changes only the draft until Save.");
        sizingActions.ToolTip = "Sizing reset action group; draft-only until Save.";
        var restoreSizing = WorkspacePicker.Action(sizingActions, "Restore saved sizing", "Undo", () =>
        {
            foreach (var slider in sliders.Where(slider => slider != notebookSize && slider != notebookZoom)) slider.Value = sliderValues[slider];
            density.SelectedItem = WorkspaceDensity.Resolve(current.DensityPreset).Name;
            autoFit.IsChecked = current.AutoFitInstructions;
            UpdatePreview();
            operationStatus.Text = "Sizing restored to saved settings in the draft. Save to apply.";
        });
        System.Windows.Automation.AutomationProperties.SetHelpText(restoreSizing, "Restores sizing sliders and auto-fit to accepted settings in the draft only, leaving notebook settings intact. Disabled when they already match; Save to apply.");
        sizes.Children.Insert(1, sizingActions);
        var notebookActions = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(notebookActions, "Notebook reset action group");
        System.Windows.Automation.AutomationProperties.SetHelpText(notebookActions, "Groups the restore-saved-notebook action for notebook size, zoom, spelling and plain-preview settings. Restoring changes only the draft until Save.");
        notebookActions.ToolTip = "Notebook reset action group; draft-only until Save.";
        var restoreNotebook = WorkspacePicker.Action(notebookActions, "Restore saved notebook settings", "Undo", () =>
        {
            notebookSize.Value = current.NotebookFontSize; notebookZoom.Value = current.NotebookPreviewZoom;
            notebookSpelling.IsChecked = current.NotebookSpellCheck; plainPreview.IsChecked = current.PlainNotebookPreview;
            UpdatePreview();
            operationStatus.Text = "Notebook settings restored to saved values in the draft. Save to apply.";
        });
        System.Windows.Automation.AutomationProperties.SetHelpText(restoreNotebook, "Restores notebook source size, rendered zoom, spelling and plain-preview options to accepted values in the draft only. Disabled when they already match; Save to apply.");
        notebook.Children.Add(notebookActions);
        var comfortActions = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(comfortActions, "Visual comfort action group");
        System.Windows.Automation.AutomationProperties.SetHelpText(comfortActions, "Groups restore-saved-comfort and turn-comfort-off draft actions. Changes apply to the workspace only after Save; Cancel discards them.");
        comfortActions.ToolTip = "Visual comfort draft actions; Save applies.";
        var restoreComfort = WorkspacePicker.Action(comfortActions, "Restore saved comfort", "Undo", () =>
        {
            comfortMode.SelectedItem = current.ComfortMode; comfortStrength.Value = current.ComfortStrength; tint.Text = current.ComfortTint;
            UpdatePreview();
            operationStatus.Text = "Visual comfort restored to saved settings in the draft. Save to apply.";
        });
        System.Windows.Automation.AutomationProperties.SetHelpText(restoreComfort, "Restores visual comfort mode, strength and tint to accepted settings in the draft only. Disabled when they already match; Save to apply.");
        WorkspacePicker.Action(comfortActions, "Turn comfort off (draft)", "Close", () => { comfortMode.SelectedItem = "Off"; UpdatePreview(); });
        comfort.Children.Add(comfortActions);
        restoreBehavior.Click += (_, _) =>
        {
            shortcuts.IsChecked = current.ExtendedShortcuts;
            windowsKey.IsChecked = current.MaskWindowsKey;
            legacyLocal.IsChecked = current.LegacyLocalKeys;
            historyDefault.IsChecked = current.RecordHistoryByDefault;
            spokenDefault.IsChecked = current.SpokenRemindersByDefault;
            announcementLevel.SelectedItem = current.StatusAnnouncementLevel;
            intentionInterval.Value = current.IntentionReminderMinutes;
            UpdatePreview();
            operationStatus.Text = "Session behavior restored to saved settings in the draft. Save to apply.";
        };
        restoreVisibility.Click += (_, _) =>
        {
            returnCard.IsChecked = current.ShowBreakReturn;
            next.IsChecked = current.ShowNextAction;
            helper.IsChecked = current.ShowHelper;
            clock.IsChecked = current.ShowClock;
            localClock.IsChecked = current.ShowLocalClock;
            followWindowsClock.IsChecked = current.FollowWindowsClock;
            local24.IsChecked = current.LocalClock24Hour;
            localSeconds.IsChecked = current.LocalClockSeconds;
            localDate.IsChecked = current.ShowLocalDate;
            systemStatus.IsChecked = current.ShowSystemStatus;
            emojiPicker.IsChecked = current.ShowEmojiPicker;
            compactStatus.IsChecked = current.CompactSystemStatus;
            icons.IsChecked = current.ShowIcons;
            capture.IsChecked = current.ShowQuickCapture;
            strip.IsChecked = current.ShowProgressStrip;
            compact.IsChecked = current.StartCompact;
            UpdateClockControls();
            UpdateSystemStatusControls();
            UpdatePreview();
            operationStatus.Text = "Visibility restored to saved settings in the draft. Save to apply.";
        };
        updateRestoreStates = draft =>
        {
            var changed = ChangedSections(draft, current);
            WorkspacePicker.SetActionState(restoreVisibility, changed.Contains("Visibility"),
                "Restore visibility options to saved settings in the draft.", "Visibility options already match saved settings.");
            WorkspacePicker.SetActionState(restoreBehavior, changed.Contains("Session behavior"),
                "Restore session behavior options to saved settings in the draft.", "Session behavior options already match saved settings.");
            WorkspacePicker.SetActionState(restoreTypography, changed.Contains("Typography"),
                "Restore typography settings to saved values in the draft.", "Typography settings already match saved values.");
            WorkspacePicker.SetActionState(restoreSizing, changed.Contains("Sizing & spacing"),
                "Restore sizing options to saved settings in the draft.", "Sizing options already match saved settings.");
            WorkspacePicker.SetActionState(restoreNotebook, changed.Contains("Notebook"),
                "Restore notebook settings to saved values in the draft.", "Notebook settings already match saved values.");
            WorkspacePicker.SetActionState(restoreComfort, changed.Contains("Visual comfort"),
                "Restore visual comfort settings to saved values in the draft.", "Visual comfort settings already match saved values.");
        };
        var reset = new Button { Content = "Restore all defaults (draft)", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 4) };
        WorkspaceIcons.SetGlyph(reset, "Undo");
        reset.Click += (_, _) =>
        {
            if (!FocusDialog.Confirm(this, "Replace the current settings draft with defaults? Accepted settings remain unchanged until Save.", "Restore defaults")) return;
            var value = WorkspacePreferences.Default;
            comfortMode.SelectedItem = value.ComfortMode;
            comfortStrength.Value = value.ComfortStrength;
            tint.Text = value.ComfortTint;
            SetTheme(value);
            useThemeFonts.IsChecked = value.UseThemeTypography;
            SetOverrides(value.FontOverrides);
            heading.Value = value.HeadingSize; instructions.Value = value.InstructionSize ?? value.HeadingSize; toolbarText.Value = value.ToolbarTextSize;
            autoFit.IsChecked = value.AutoFitInstructions; minimumInstruction.Value = value.MinimumInstructionSize;
            density.SelectedItem = WorkspaceDensity.Resolve(value.DensityPreset).Name;
            icon.Value = value.IconSize; spacing.Value = value.TabSpacing; vertical.Value = value.TabVerticalSpacing;
            details.Value = value.DetailSize; footerSize.Value = value.FooterSize; notebookSize.Value = value.NotebookFontSize; margin.Value = value.ContentMargin;
            workspaceZoom.Value = value.WorkspaceZoom;
            notebookZoom.Value = value.NotebookPreviewZoom;
            notebookSpelling.IsChecked = value.NotebookSpellCheck;
            plainPreview.IsChecked = value.PlainNotebookPreview;
            returnCard.IsChecked = value.ShowBreakReturn;
            next.IsChecked = value.ShowNextAction; helper.IsChecked = value.ShowHelper; clock.IsChecked = value.ShowClock;
            localClock.IsChecked = value.ShowLocalClock; local24.IsChecked = value.LocalClock24Hour; localSeconds.IsChecked = value.LocalClockSeconds;
            followWindowsClock.IsChecked = value.FollowWindowsClock; localDate.IsChecked = value.ShowLocalDate; systemStatus.IsChecked = value.ShowSystemStatus; emojiPicker.IsChecked = value.ShowEmojiPicker; compactStatus.IsChecked = value.CompactSystemStatus;
            UpdateClockControls();
            icons.IsChecked = value.ShowIcons; capture.IsChecked = value.ShowQuickCapture;
            strip.IsChecked = value.ShowProgressStrip; compactNow.IsChecked = value.StartCompact; compact.IsChecked = value.StartCompact; shortcuts.IsChecked = value.ExtendedShortcuts; windowsKey.IsChecked = value.MaskWindowsKey; legacyLocal.IsChecked = value.LegacyLocalKeys; historyDefault.IsChecked = value.RecordHistoryByDefault;
            spokenDefault.IsChecked = value.SpokenRemindersByDefault;
            announcementLevel.SelectedItem = value.StatusAnnouncementLevel;
            intentionInterval.Value = value.IntentionReminderMinutes;
            UpdatePreview();
        };
        copyPreviewSummary.Click += (_, _) =>
        {
            UpdatePreview();
            var draft = Read();
            var summary = new List<string>
            {
                $"Theme: {draft.PaletteName() ?? "Custom colors"} · {draft.PalettePhase} · {(draft.UsesLightControls ? "Light" : "Dark")} controls · minimum base contrast {draft.MinimumTextContrast:0.00}:1",
                $"Visual comfort: {draft.ComfortMode} · requested {draft.ComfortStrength}% · {comfortResult.Text}",
                $"Workspace zoom: {draft.WorkspaceZoom}% · Compact presentation: {(compactNow.IsChecked == true ? "on" : "off")} · Preview area: {previewMode.SelectedItem}",
                "Settings dependencies: " + string.Join("; ", WorkspaceSettingsGuidance.Dependencies(draft, SystemParameters.HighContrast).Select(item => item.Display)),
                changedSectionStatus.Text,
                draftStatus.Text
            };
            WorkspacePicker.CopyText(string.Join(Environment.NewLine, summary), message =>
            {
                copyPreviewStatus.Text = message;
                operationStatus.Text = message;
            });
        };
        review.Children.Add(WorkspaceDialog.Heading("Profiles, settings comparison and layout preview", "View",
            "Compare draft, saved and default values, preview named focus presets and try representative responsive layouts. Everything on this page changes only the draft and only when an explicit apply or restore action is chosen; Save still applies and Cancel discards."));
        void ApplyDraftValues(WorkspacePreferences value)
        {
            applyingColors = true;
            try
            {
                heading.Value = value.HeadingSize;
                instructions.Value = value.InstructionSize ?? value.HeadingSize;
                margin.Value = value.ContentMargin;
                autoFit.IsChecked = value.AutoFitInstructions;
                minimumInstruction.Value = value.MinimumInstructionSize;
                toolbarText.Value = value.ToolbarTextSize;
                icon.Value = value.IconSize;
                density.SelectedItem = WorkspaceDensity.Resolve(value.DensityPreset).Name;
                spacing.Value = value.TabSpacing;
                vertical.Value = value.TabVerticalSpacing;
                details.Value = value.DetailSize;
                footerSize.Value = value.FooterSize;
                workspaceZoom.Value = value.WorkspaceZoom;
                notebookSize.Value = value.NotebookFontSize;
                notebookZoom.Value = value.NotebookPreviewZoom;
                notebookSpelling.IsChecked = value.NotebookSpellCheck;
                plainPreview.IsChecked = value.PlainNotebookPreview;
                next.IsChecked = value.ShowNextAction;
                helper.IsChecked = value.ShowHelper;
                clock.IsChecked = value.ShowClock;
                returnCard.IsChecked = value.ShowBreakReturn;
                icons.IsChecked = value.ShowIcons;
                capture.IsChecked = value.ShowQuickCapture;
                strip.IsChecked = value.ShowProgressStrip;
                localClock.IsChecked = value.ShowLocalClock;
                local24.IsChecked = value.LocalClock24Hour;
                localSeconds.IsChecked = value.LocalClockSeconds;
                followWindowsClock.IsChecked = value.FollowWindowsClock;
                localDate.IsChecked = value.ShowLocalDate;
                systemStatus.IsChecked = value.ShowSystemStatus;
                emojiPicker.IsChecked = value.ShowEmojiPicker;
                compactStatus.IsChecked = value.CompactSystemStatus;
                compact.IsChecked = value.StartCompact;
                shortcuts.IsChecked = value.ExtendedShortcuts;
                windowsKey.IsChecked = value.MaskWindowsKey;
                legacyLocal.IsChecked = value.LegacyLocalKeys;
                historyDefault.IsChecked = value.RecordHistoryByDefault;
                spokenDefault.IsChecked = value.SpokenRemindersByDefault;
                announcementLevel.SelectedItem = value.StatusAnnouncementLevel;
                intentionInterval.Value = value.IntentionReminderMinutes;
                comfortMode.SelectedItem = value.ComfortMode;
                comfortStrength.Value = value.ComfortStrength;
                tint.Text = value.ComfortTint;
                background.Text = value.Background;
                toolbar.Text = value.Toolbar;
                selection.Text = value.Selection;
                textColor.Text = value.TextColor;
                accent.Text = value.Accent;
                separator.Text = value.Separator;
                themeTypography = value.Typography;
                useThemeFonts.IsChecked = value.UseThemeTypography;
                foreach (var (field, family) in new[] { (uiFont, value.FontOverrides.Interface), (headingFont, value.FontOverrides.Heading), (sourceFont, value.FontOverrides.Source), (proseFont, value.FontOverrides.Prose), (codeFont, value.FontOverrides.Code) })
                {
                    string selectedFamily = family ?? follow;
                    var choices = field.Items.Cast<string>().ToArray();
                    if (!choices.Contains(selectedFamily, StringComparer.OrdinalIgnoreCase))
                        field.ItemsSource = choices.Append(selectedFamily).ToArray();
                    field.SelectedItem = field.Items.Cast<string>().First(name => string.Equals(name, selectedFamily, StringComparison.OrdinalIgnoreCase));
                }
                UpdateClockControls();
                UpdateSystemStatusControls();
            }
            finally { applyingColors = false; }
            UpdatePreview();
        }

        var compareHeading = WorkspaceDialog.Heading("Compare settings", "History");
        review.Children.Add(compareHeading);
        var compareFilterLabel = new TextBlock { Text = "Filters compare draft, saved and default values. Use the list to select rows, then restore only those rows.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(compareFilterLabel, "Settings comparison instructions");
        System.Windows.Automation.AutomationProperties.SetHelpText(compareFilterLabel, "Explains that the comparison filter and list are view-only until one or more rows are explicitly restored into the draft; Save still applies and Cancel discards.");
        review.Children.Add(compareFilterLabel);
        var compareFilter = new TextBox { Margin = new Thickness(0, 0, 0, 4), ToolTip = "Filter settings by section, name, or any displayed draft/saved/default value. Filtering changes nothing." };
        System.Windows.Automation.AutomationProperties.SetName(compareFilter, "Filter settings comparison");
        System.Windows.Automation.AutomationProperties.SetHelpText(compareFilter, "Literal case-insensitive filter over setting section, name, draft, saved and default values. Filtering changes no setting.");
        review.Children.Add(new Label { Content = "Filter settings", Target = compareFilter });
        review.Children.Add(compareFilter);
        var compareCount = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(compareCount, "Settings comparison count and draft differences");
        System.Windows.Automation.AutomationProperties.SetHelpText(compareCount, "Counts shown comparison rows and rows differing from saved settings or defaults. Counts update from the draft only and save nothing.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(compareCount, System.Windows.Automation.AutomationLiveSetting.Polite);
        review.Children.Add(compareCount);
        var compareList = new ListBox { DisplayMemberPath = "Summary", SelectionMode = SelectionMode.Extended, MinHeight = 120, MaxHeight = 190, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(compareList, "Setting rows with draft saved and default values");
        System.Windows.Automation.AutomationProperties.SetHelpText(compareList, "Select one or more settings with arrow keys and Ctrl or Shift. Restore copies only selected rows into the draft; Save applies and Cancel discards.");
        review.Children.Add(compareList);
        var compareStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(compareStatus, "Settings comparison and restore feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(compareStatus, "Reports comparison filter and row restore feedback in the draft. Restoring rows does not apply or save settings until Save is chosen.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(compareStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        review.Children.Add(compareStatus);
        var compareActions = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(compareActions, "Settings comparison action group");
        System.Windows.Automation.AutomationProperties.SetHelpText(compareActions, "Groups restore-to-saved, restore-to-default and copy-differences actions for the selected comparison rows. Restores edit the draft only; Save applies.");
        compareActions.ToolTip = "Settings comparison restore and copy actions; draft-only.";
        review.Children.Add(compareActions);
        var restoreSavedRows = WorkspacePicker.ActionButton(compareActions, "Restore selected to saved", "Undo");
        var restoreDefaultRows = WorkspacePicker.ActionButton(compareActions, "Restore selected to defaults", "Refresh");
        var copyCompare = WorkspacePicker.ActionButton(compareActions, "Copy differences", "Copy");
        System.Windows.Automation.AutomationProperties.SetName(restoreSavedRows, "Restore selected comparison rows to saved values");
        System.Windows.Automation.AutomationProperties.SetHelpText(restoreSavedRows, "Copies only the selected setting rows from saved settings into the draft. Nothing is applied until Save; Cancel discards and saved settings stay unchanged.");
        System.Windows.Automation.AutomationProperties.SetName(restoreDefaultRows, "Restore selected comparison rows to default values");
        System.Windows.Automation.AutomationProperties.SetHelpText(restoreDefaultRows, "Copies only the selected setting rows from default settings into the draft. Nothing is applied until Save; saved settings and unrelated draft rows stay unchanged.");
        System.Windows.Automation.AutomationProperties.SetName(copyCompare, "Copy setting differences from saved values");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyCompare, "Copies rows that differ from saved settings as Markdown to the local clipboard without changing the draft or saved settings.");
        WorkspaceSettingComparisonRow[] allComparisonRows = Array.Empty<WorkspaceSettingComparisonRow>();
        void UpdateCompareActions()
        {
            bool hasSelection = compareList.SelectedItems.Count > 0;
            WorkspacePicker.SetActionState(restoreSavedRows, hasSelection,
                "Restore only the selected rows from saved settings into the draft; Save to apply.", "Select one or more setting rows first.");
            WorkspacePicker.SetActionState(restoreDefaultRows, hasSelection,
                "Restore only the selected rows from default settings into the draft; Save to apply.", "Select one or more setting rows first.");
            WorkspacePicker.SetActionState(copyCompare, allComparisonRows.Length > 0,
                "Copy rows that differ from saved settings as Markdown without changing the draft.", "No settings are available to compare.");
        }
        void RefreshComparison()
        {
            var draft = Read();
            allComparisonRows = WorkspaceSettingsComparison.Build(draft, current);
            WorkspaceSettingComparisonRow[] shown = WorkspaceSettingsComparison.Filter(allComparisonRows, compareFilter.Text);
            compareList.ItemsSource = shown;
            compareCount.Text = $"{shown.Length:N0} of {allComparisonRows.Length:N0} row(s) shown · {allComparisonRows.Count(row => row.DiffersFromSaved):N0} differ from saved settings and {allComparisonRows.Count(row => row.DiffersFromDefault):N0} differ from defaults. Draft/current values update live without saving.";
            UpdateCompareActions();
        }
        compareFilter.TextChanged += (_, _) => RefreshComparison();
        compareList.SelectionChanged += (_, _) => UpdateCompareActions();
        restoreSavedRows.Click += (_, _) =>
        {
            WorkspaceSettingKey[] keys = compareList.SelectedItems.OfType<WorkspaceSettingComparisonRow>().Select(row => row.Key).ToArray();
            if (keys.Length == 0)
            {
                compareStatus.Text = "Select one or more setting rows to restore.";
                return;
            }
            ApplyDraftValues(WorkspaceSettingsComparison.Restore(Read(), current, WorkspacePreferences.Default, keys, false));
            compareStatus.Text = $"Restored {keys.Length:N0} selected setting row(s) from saved settings into the draft only. Save to apply; Cancel discards.";
            RefreshComparison();
        };
        restoreDefaultRows.Click += (_, _) =>
        {
            WorkspaceSettingKey[] keys = compareList.SelectedItems.OfType<WorkspaceSettingComparisonRow>().Select(row => row.Key).ToArray();
            if (keys.Length == 0)
            {
                compareStatus.Text = "Select one or more setting rows to restore.";
                return;
            }
            ApplyDraftValues(WorkspaceSettingsComparison.Restore(Read(), current, WorkspacePreferences.Default, keys, true));
            compareStatus.Text = $"Restored {keys.Length:N0} selected setting row(s) from defaults into the draft only. Save to apply; Cancel discards.";
            RefreshComparison();
        };
        copyCompare.Click += (_, _) => WorkspacePicker.CopyText(WorkspaceSettingsComparison.Markdown(allComparisonRows),
            message => compareStatus.Text = message);

        var profileHeading = WorkspaceDialog.Heading("Focus profile presets", "View");
        review.Children.Add(profileHeading);
        review.Children.Add(new TextBlock { Text = "Layer a reading, writing, coding, research or revision preset onto the current draft. Presets adjust presentation sizing, spacing, visibility, notebook display and visual comfort only. Theme colors, typography, personal font overrides, keybindings, behavior, history and restrictions stay untouched. Save applies; Cancel discards.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
        var profileChoice = new ComboBox { ItemsSource = WorkspaceProfiles.All, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 4), ToolTip = "Choose a named presentation profile to preview. Selecting a profile alone changes no setting." };
        System.Windows.Automation.AutomationProperties.SetName(profileChoice, "Focus profile preset");
        System.Windows.Automation.AutomationProperties.SetHelpText(profileChoice, "Preview how a reading, writing, coding, research or revision preset would change the draft. Selection alone changes nothing; Apply preset to draft copies only presentation keys.");
        review.Children.Add(new Label { Content = "Preset", Target = profileChoice });
        review.Children.Add(profileChoice);
        var profileDescription = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(profileDescription, "Selected focus profile description");
        System.Windows.Automation.AutomationProperties.SetHelpText(profileDescription, "Describes the chosen reading, writing, coding, research or revision preset and states that only presentation values are previewed; restrictions and personalization stay unchanged until Apply and Save.");
        review.Children.Add(profileDescription);
        var profilePreview = new ListBox { DisplayMemberPath = "Summary", MinHeight = 95, MaxHeight = 165, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(profilePreview, "Profile preset differences from the current draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(profilePreview, "Read-only preview of values the chosen preset would change in the draft. Nothing is applied until Apply preset to draft is chosen.");
        review.Children.Add(profilePreview);
        var profileStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(profileStatus, "Profile preset feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(profileStatus, "Reports how many draft values a selected presentation preset would change or confirms draft-only apply and undo actions. Save is still required to apply and Cancel discards.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(profileStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        review.Children.Add(profileStatus);
        var profileActions = new WrapPanel();
        System.Windows.Automation.AutomationProperties.SetName(profileActions, "Focus profile preset action group");
        System.Windows.Automation.AutomationProperties.SetHelpText(profileActions, "Groups apply-preset-to-draft and undo-last-preset actions. Both change only the draft presentation until Save; Cancel discards.");
        profileActions.ToolTip = "Focus profile preset draft actions; Save applies.";
        review.Children.Add(profileActions);
        var applyProfile = WorkspacePicker.ActionButton(profileActions, "Apply preset to draft", "Check");
        var undoProfile = WorkspacePicker.ActionButton(profileActions, "Undo last preset", "Undo");
        System.Windows.Automation.AutomationProperties.SetName(applyProfile, "Apply focus profile preset to draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(applyProfile, "Copies only the chosen preset's presentation values into the draft. Colors, typography overrides, keybindings, behavior, history and restrictions stay unchanged; Save applies and Cancel discards.");
        System.Windows.Automation.AutomationProperties.SetName(undoProfile, "Undo last focus profile application");
        System.Windows.Automation.AutomationProperties.SetHelpText(undoProfile, "Restores the draft values captured before the last preset application. Available only after a preset is applied in this dialog; Save applies and Cancel discards.");
        WorkspacePreferences? lastProfileDraft = null;
        void RefreshProfilePreview()
        {
            if (profileChoice.SelectedItem is not WorkspaceProfile selected)
                return;
            profileDescription.Text = selected.Name + ": " + selected.Description + " Only presentation settings are previewed; restrictions and personalization stay unchanged.";
            WorkspaceProfileChange[] changes = WorkspaceProfiles.Preview(Read(), selected);
            profilePreview.ItemsSource = changes;
            profileStatus.Text = $"{changes.Count(item => item.Changed)} presentation value(s) would change in the draft. Nothing applies until Apply preset to draft; Save is still required.";
            WorkspacePicker.SetActionState(applyProfile, true,
                "Apply this preset's presentation values to the draft only; Save applies and Cancel discards.", "");
            WorkspacePicker.SetActionState(undoProfile, lastProfileDraft is not null,
                "Undo the last profile application in the draft, restoring the values present immediately before it.", "No preset has been applied in this dialog yet.");
        }
        profileChoice.SelectionChanged += (_, _) => RefreshProfilePreview();
        applyProfile.Click += (_, _) =>
        {
            if (profileChoice.SelectedItem is not WorkspaceProfile selected)
                return;
            lastProfileDraft = Read();
            ApplyDraftValues(WorkspaceProfiles.Apply(Read(), selected));
            profileStatus.Text = $"Applied {selected.Name} presentation values to the draft only. Undo last preset is available; Save applies and Cancel discards.";
            RefreshProfilePreview();
        };
        undoProfile.Click += (_, _) =>
        {
            if (lastProfileDraft is null)
                return;
            WorkspacePreferences restored = lastProfileDraft;
            lastProfileDraft = null;
            ApplyDraftValues(restored);
            profileStatus.Text = "Restored the draft values captured before the last preset application. Save applies; Cancel discards.";
            RefreshProfilePreview();
        };

        var simulationHeading = WorkspaceDialog.Heading("Responsive layout simulator", "Expand");
        review.Children.Add(simulationHeading);
        review.Children.Add(new TextBlock { Text = "Try representative controls at narrow, standard and wide widths with zoom and density choices. This is a model preview only: it never resizes the real workspace or a foreign application and never saves a preview.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
        var simWidth = new ComboBox { ItemsSource = new[] { "Narrow · 420 DIP", "Standard · 760 DIP", "Wide · 1080 DIP" }, SelectedIndex = 1, Margin = new Thickness(0, 0, 0, 4) };
        var simZoom = new ComboBox { ItemsSource = new[] { "75%", "100%", "125%" }, SelectedIndex = 1, Margin = new Thickness(0, 0, 0, 4) };
        var simDensity = new ComboBox { ItemsSource = WorkspaceDensity.Options, SelectedItem = WorkspaceDensity.Resolve(current.DensityPreset).Name, Margin = new Thickness(0, 0, 0, 4) };
        foreach (var (label, control, help) in new[]
        {
            ("Simulated width", simWidth, "Choose a representative narrow, standard or wide workspace width. Changes only the model preview."),
            ("Simulated zoom", simZoom, "Choose representative application UI zoom. Browser content and foreign applications are never affected."),
            ("Simulated density", simDensity, "Choose comfortable, standard or compact representative spacing. This does not apply the workspace compact mode or save a setting.")
        })
        {
            System.Windows.Automation.AutomationProperties.SetName(control, label);
            System.Windows.Automation.AutomationProperties.SetHelpText(control, help);
            control.ToolTip = help;
            review.Children.Add(new Label { Content = label, Target = control });
            review.Children.Add(control);
        }
        var simulatedViewport = new Border { BorderThickness = new Thickness(1), BorderBrush = SystemColors.ControlDarkBrush, Background = SystemColors.ControlBrush, Padding = new Thickness(8), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(simulatedViewport, "Responsive layout representative controls");
        System.Windows.Automation.AutomationProperties.SetHelpText(simulatedViewport, "Representative toolbar buttons and overflow markers for the chosen model width, zoom and density. This is not a live workspace and never resizes foreign apps.");
        var simulatedBar = new WrapPanel();
        simulatedViewport.Child = simulatedBar;
        review.Children.Add(simulatedViewport);
        var simulatorSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 2) };
        System.Windows.Automation.AutomationProperties.SetName(simulatorSummary, "Responsive layout simulated condition summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(simulatorSummary, "Summarizes the selected model width, zoom and density preview conditions. The simulator is illustrative only and never resizes the real workspace or saves settings.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(simulatorSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        review.Children.Add(simulatorSummary);
        var simulatorMarkers = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(simulatorMarkers, "Responsive layout overflow markers");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(simulatorMarkers, System.Windows.Automation.AutomationLiveSetting.Polite);
        review.Children.Add(simulatorMarkers);
        void RefreshSimulator()
        {
            int[] widths = { 420, 760, 1080 };
            int[] zooms = { 75, 100, 125 };
            int width = widths[Math.Clamp(simWidth.SelectedIndex, 0, widths.Length - 1)];
            int zoom = zooms[Math.Clamp(simZoom.SelectedIndex, 0, zooms.Length - 1)];
            WorkspaceLayoutPreviewResult result = WorkspaceLayoutPreview.Evaluate(width, zoom, simDensity.SelectedItem as string);
            simulatedViewport.MaxWidth = Math.Min(900, Math.Max(320, result.WindowWidth));
            simulatedViewport.Padding = new Thickness(result.EdgePadding);
            simulatedBar.Children.Clear();
            foreach (string label in result.VisibleControls)
            {
                var sample = new Button
                {
                    Content = label, FontSize = result.RepresentativeFontSize,
                    Padding = new Thickness(result.EdgePadding, Math.Max(2, result.EdgePadding / 2), result.EdgePadding, Math.Max(2, result.EdgePadding / 2)),
                    Margin = new Thickness(0, 0, result.Gap, result.Gap),
                    IsHitTestVisible = false, Focusable = false
                };
                AutomationProperties.SetName(sample, "Representative control: " + label);
                simulatedBar.Children.Add(sample);
            }
            simulatorSummary.Text = result.Summary + " " + WorkspaceLayoutPreviewResult.ValidationNote;
            simulatorMarkers.Text = string.Join(Environment.NewLine, result.OverflowMarkers);
        }
        simWidth.SelectionChanged += (_, _) => RefreshSimulator();
        simZoom.SelectionChanged += (_, _) => RefreshSimulator();
        simDensity.SelectionChanged += (_, _) => RefreshSimulator();

        refreshReview = () =>
        {
            RefreshComparison();
            RefreshProfilePreview();
        };
        RefreshComparison();
        RefreshProfilePreview();
        RefreshSimulator();

        WorkspaceIcons.SetGlyph(save, "Save");
        save.ToolTip = "Validate the draft and save settings (Ctrl+S or Enter).";
        System.Windows.Automation.AutomationProperties.SetName(save, "Save workspace settings");
        System.Windows.Automation.AutomationProperties.SetHelpText(save, "Validates the draft and applies it on Save. Ctrl+S activates the same validated save; Cancel or Escape discards the draft.");
        void SaveDraft()
        {
            var value = Read();
            if (!value.IsValid) { UpdatePreview(); return; }
            Result = value;
            CompactViewResult = compactNow.IsChecked == true;
            DialogResult = true;
        }
        save.Click += (_, _) => SaveDraft();
        reset.ToolTip = "Replace the draft with defaults after confirmation. Accepted settings stay unchanged until Save.";
        System.Windows.Automation.AutomationProperties.SetName(reset, "Restore all settings defaults in draft");
        System.Windows.Automation.AutomationProperties.SetHelpText(reset, "Replaces the draft with default settings after confirmation. No accepted setting changes until Save.");
        draftDetails.Children.Add(reset);
        actions.Children.Add(save);
        var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 0, 4),
            ToolTip = "Close without applying the draft (Escape). Accepted settings and the current workspace stay unchanged." };
        WorkspaceIcons.SetGlyph(cancel, "Close");
        System.Windows.Automation.AutomationProperties.SetName(cancel, "Cancel workspace settings");
        System.Windows.Automation.AutomationProperties.SetHelpText(cancel, "Discards all unsaved draft changes and closes the dialog without applying them. Accepted settings, the current workspace and stored files stay unchanged; Escape has the same effect.");
        actions.Children.Add(cancel);
        System.Windows.Automation.AutomationProperties.SetHelpText(tabs, "Switch settings sections with Ctrl+Tab or Ctrl+1 through Ctrl+8. Ctrl+Shift+P toggles the live preview pane without changing the draft. Draft changes remain intact across sections; Save applies, Cancel discards.");
        void AnnouncePreviewVisibility()
        {
            bool shown = showPreview.IsChecked == true;
            previewVisibilityStatus.Text = shown
                ? "Live preview pane shown for this dialog; draft changes stay unsaved until Save."
                : "Live preview pane hidden; draft changes stay intact until Save or Cancel.";
            showPreview.ToolTip = shown ? "Live preview pane is shown for this dialog (Ctrl+Shift+P). Hiding it changes no draft or saved setting." : "Live preview pane is hidden for this dialog (Ctrl+Shift+P). The draft stays intact.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(showPreview, shown ? "Live preview shown." : "Live preview hidden.");
            System.Windows.Automation.AutomationProperties.SetHelpText(showPreview, showPreview.ToolTip.ToString());
        }
        showPreview.Checked += (_, _) => AnnouncePreviewVisibility();
        showPreview.Unchecked += (_, _) => AnnouncePreviewVisibility();
        AnnouncePreviewVisibility();
        tabs.SelectionChanged += (_, _) => UpdateSectionStatus();
        PreviewKeyDown += (_, args) =>
        {
            ModifierKeys modifiers = Keyboard.Modifiers;
            if (modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && args.Key == Key.P)
            {
                showPreview.IsChecked = showPreview.IsChecked != true;
                args.Handled = true;
                return;
            }
            if (modifiers != ModifierKeys.Control) return;
            if (args.Key == Key.S)
            {
                SaveDraft();
                args.Handled = true;
                return;
            }
            int section = args.Key switch
            {
                Key.D1 => 0, Key.D2 => 1, Key.D3 => 2, Key.D4 => 3, Key.D5 => 4, Key.D6 => 5, Key.D7 => 6, Key.D8 => 7, _ => -1
            };
            if (section >= 0 && section < tabs.Items.Count)
            {
                tabs.SelectedIndex = section;
                operationStatus.Text = "Section: " + (System.Windows.Automation.AutomationProperties.GetName((TabItem)tabs.SelectedItem) is { Length: > 0 } sectionName ? sectionName : "Settings") + ".";
                args.Handled = true;
            }
        };
        Content = root;
        tabs.SelectedIndex = (int)page;
        WorkspacePicker.EnableActionArrows(root);
        copyChangedSections.Click += (_, _) =>
        {
            UpdatePreview();
            WorkspacePicker.CopyText(changedSectionStatus.Text + Environment.NewLine + draftStatus.Text, message => operationStatus.Text = message, "changed settings sections");
        };
        UpdatePreview();
    }

    /// <summary>Lists the settings sections that differ between a draft and accepted preferences.</summary>
    /// <param name="draft">Current settings draft.</param>
    /// <param name="accepted">Last accepted settings.</param>
    /// <returns>Ordered section names that contain at least one changed value.</returns>
    internal static string[] ChangedSections(WorkspacePreferences draft, WorkspacePreferences accepted)
    {
        accepted = accepted with { InstructionSize = accepted.InstructionSize ?? accepted.HeadingSize };
        var changed = new List<string>();
        if (draft.Background != accepted.Background || draft.Toolbar != accepted.Toolbar || draft.Selection != accepted.Selection ||
            draft.TextColor != accepted.TextColor || draft.Accent != accepted.Accent || draft.Separator != accepted.Separator)
            changed.Add("Theme");
        if (draft.HeadingSize != accepted.HeadingSize || draft.InstructionSize != accepted.InstructionSize ||
            draft.AutoFitInstructions != accepted.AutoFitInstructions || draft.MinimumInstructionSize != accepted.MinimumInstructionSize ||
            draft.ToolbarTextSize != accepted.ToolbarTextSize || draft.IconSize != accepted.IconSize ||
            draft.TabSpacing != accepted.TabSpacing || draft.TabVerticalSpacing != accepted.TabVerticalSpacing ||
            draft.DetailSize != accepted.DetailSize || draft.FooterSize != accepted.FooterSize ||
            draft.WorkspaceZoom != accepted.WorkspaceZoom || draft.ContentMargin != accepted.ContentMargin ||
            !string.Equals(WorkspaceDensity.Resolve(draft.DensityPreset).Name, WorkspaceDensity.Resolve(accepted.DensityPreset).Name, StringComparison.Ordinal))
            changed.Add("Sizing & spacing");
        if (draft.ShowBreakReturn != accepted.ShowBreakReturn || draft.ShowNextAction != accepted.ShowNextAction ||
            draft.ShowHelper != accepted.ShowHelper || draft.ShowClock != accepted.ShowClock ||
            draft.ShowLocalClock != accepted.ShowLocalClock || draft.FollowWindowsClock != accepted.FollowWindowsClock ||
            draft.LocalClock24Hour != accepted.LocalClock24Hour || draft.LocalClockSeconds != accepted.LocalClockSeconds ||
            draft.ShowLocalDate != accepted.ShowLocalDate || draft.ShowSystemStatus != accepted.ShowSystemStatus ||
            draft.ShowEmojiPicker != accepted.ShowEmojiPicker || draft.CompactSystemStatus != accepted.CompactSystemStatus ||
            draft.ShowIcons != accepted.ShowIcons || draft.ShowQuickCapture != accepted.ShowQuickCapture ||
            draft.ShowProgressStrip != accepted.ShowProgressStrip || draft.StartCompact != accepted.StartCompact)
            changed.Add("Visibility");
        if (draft.ExtendedShortcuts != accepted.ExtendedShortcuts || draft.MaskWindowsKey != accepted.MaskWindowsKey ||
            draft.LegacyLocalKeys != accepted.LegacyLocalKeys || draft.RecordHistoryByDefault != accepted.RecordHistoryByDefault ||
            draft.SpokenRemindersByDefault != accepted.SpokenRemindersByDefault || draft.IntentionReminderMinutes != accepted.IntentionReminderMinutes ||
            draft.StatusAnnouncementLevel != accepted.StatusAnnouncementLevel)
            changed.Add("Session behavior");
        if (draft.ComfortMode != accepted.ComfortMode || draft.ComfortStrength != accepted.ComfortStrength || draft.ComfortTint != accepted.ComfortTint)
            changed.Add("Visual comfort");
        if (draft.Typography != accepted.Typography || draft.UseThemeTypography != accepted.UseThemeTypography || draft.FontOverrides != accepted.FontOverrides)
            changed.Add("Typography");
        if (draft.NotebookFontSize != accepted.NotebookFontSize || draft.NotebookPreviewZoom != accepted.NotebookPreviewZoom ||
            draft.NotebookSpellCheck != accepted.NotebookSpellCheck || draft.PlainNotebookPreview != accepted.PlainNotebookPreview)
            changed.Add("Notebook");
        return changed.ToArray();
    }

    /// <summary>Creates a brush from an already validated RGB color.</summary>
    /// <param name="value">Opaque hex color.</param>
    /// <returns>Sample brush.</returns>
    private static SolidColorBrush Brush(string value) => new(Color.FromRgb(Convert.ToByte(value.Substring(1, 2), 16),
        Convert.ToByte(value.Substring(3, 2), 16), Convert.ToByte(value.Substring(5, 2), 16)));

}
