using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Lockdown_and_Focus.Tasks;

/// <summary>
/// Edits the existing task configuration with validation and atomic replacement.
/// </summary>
internal sealed class TaskConfigurationWindow : Window
{
    /// <summary>Creates a task configuration editor without modifying the existing file until Save.</summary>
    /// <param name="path">Original configuration location.</param>
    /// <param name="original">Original file contents, or null when absent.</param>
    /// <param name="text">Original text or initial sample.</param>
    internal TaskConfigurationWindow(string path, string? original, string text)
    {
        Title = "Advanced CSV editor";
        Width = 900;
        Height = 620;
        MinWidth = 480;
        MinHeight = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var layout = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        System.Windows.Automation.AutomationProperties.SetName(layout, "Advanced CSV editor content region");
        System.Windows.Automation.AutomationProperties.SetHelpText(layout, "Groups the format guidance, draft editor, validation feedback and action buttons. Editing changes only this draft until Save tasks validates and writes the configuration.");
        layout.ToolTip = "Advanced CSV editor content; draft edits are not saved until Save tasks.";
        var heading = new TextBlock
        {
            Text = "One task per line: Task name,[Name:URL;Name:\"C:\\Path\\App.exe\"],Instructions,Browser icon path\n" +
                "Use double quotes around CSV fields containing commas. Tools are optional. Nothing is launched while editing.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        };
        System.Windows.Automation.AutomationProperties.SetName(heading, "CSV format guidance");
        System.Windows.Automation.AutomationProperties.SetHelpText(heading, "Explains the legacy task-per-line CSV format, comma quoting and that editing never launches tasks.");
        heading.ToolTip = "Legacy CSV format guidance for this editor.";
        var header = WorkspaceDialog.Heading("Advanced CSV editor", "Edit");
        System.Windows.Automation.AutomationProperties.SetName(header, "CSV editor guidance and draft status region");
        System.Windows.Automation.AutomationProperties.SetHelpText(header, "Contains CSV format guidance, draft and caret summaries, view-only wrapping, shortcut reference and the draft editor. No file is written from this region alone.");
        header.ToolTip = "CSV format guidance, draft status and editing region; nothing here writes the file by itself.";
        header.Children.Add(heading);
        var draftSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(draftSummary, "CSV draft size and change summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(draftSummary, "Shows draft line and character counts and whether the draft matches or differs from the loaded text. Updates as you edit without saving.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(draftSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        draftSummary.ToolTip = "Draft size and loaded-text comparison; updates live without saving.";
        header.Children.Add(draftSummary);
        var cursorSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(cursorSummary, "CSV caret and selection position");
        System.Windows.Automation.AutomationProperties.SetHelpText(cursorSummary, "Shows the caret line and column plus selected character count in the draft. Moving the caret or selecting text changes nothing and saves nothing.");
        cursorSummary.ToolTip = "Current draft caret position and selection length. View-only information.";
        header.Children.Add(cursorSummary);
        var wrapLines = new CheckBox
        {
            Content = "Wrap long lines (view only)",
            IsChecked = false,
            Margin = new Thickness(0, 6, 0, 0),
            ToolTip = "Wrap long CSV lines in the editor without changing the draft text (Alt+Z)."
        };
        System.Windows.Automation.AutomationProperties.SetName(wrapLines, "Wrap long CSV lines in editor");
        System.Windows.Automation.AutomationProperties.SetHelpText(wrapLines, "View-only wrapping for this editor. Saved text, validation and line counts are unchanged. Shortcut: Alt+Z.");
        header.Children.Add(wrapLines);
        var shortcutsBody = new StackPanel();
        System.Windows.Automation.AutomationProperties.SetName(shortcutsBody, "Keyboard shortcuts and CSV rules content");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcutsBody, "Contains the read-only shortcut and CSV quoting summary plus Copy guidance. Copying guidance changes no draft and saves no file.");
        shortcutsBody.ToolTip = "Read-only CSV shortcut and quoting reference; copying changes nothing.";
        var shortcutsSummary = new TextBlock { TextWrapping = TextWrapping.Wrap,
            Text = "Keyboard: Ctrl+S validates and saves tasks · F5 or Ctrl+Enter validates without saving · Ctrl+Shift+C copies the draft · Ctrl+Shift+R restores loaded text · Alt+Z toggles view-only wrapping · Escape cancels without saving. CSV: quote fields containing commas or quotes; tools are optional and nothing launches while editing. Save tasks writes only after validation succeeds." };
        System.Windows.Automation.AutomationProperties.SetName(shortcutsSummary, "CSV editor keyboard shortcuts and format rules");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcutsSummary, "Lists CSV editor shortcuts and quoting rules. Shortcuts change only this draft or its view; only Ctrl+S and Save tasks can write the configuration file.");
        System.Windows.Automation.AutomationProperties.SetItemStatus(shortcutsSummary, "Read-only shortcut and CSV format reference.");
        shortcutsSummary.ToolTip = "Read-only shortcut and CSV quoting rules; only Save tasks can write the configuration.";
        shortcutsBody.Children.Add(shortcutsSummary);
        var shortcutsDetails = new Expander { Header = "Keyboard shortcuts and CSV rules", Content = shortcutsBody,
            IsExpanded = false, Margin = new Thickness(0, 6, 0, 0),
            ToolTip = "Expand shortcuts, Escape cancellation, CSV quoting rules, copy guidance and draft-summary actions (Ctrl+S saves only after validation). Collapsed by default; expanding changes nothing." };
        System.Windows.Automation.AutomationProperties.SetName(shortcutsDetails, "Keyboard shortcuts and CSV rules reference");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcutsDetails, "Expands a read-only reference for shortcuts and CSV formatting. No file is written just by expanding this section.");
        header.Children.Add(shortcutsDetails);
        layout.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        System.Windows.Automation.AutomationProperties.SetName(actions, "CSV editor action buttons");
        System.Windows.Automation.AutomationProperties.SetHelpText(actions, "Contains copy, restore, validate, save and cancel actions. Only Save tasks writes the configuration file after validation.");
        actions.ToolTip = "Draft actions for this CSV editor; only Save tasks writes the configuration after validation.";
        layout.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
        var status = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = 90, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var validation = WorkspaceDialog.Heading("Validation", "Check");
        System.Windows.Automation.AutomationProperties.SetName(validation, "CSV validation region");
        System.Windows.Automation.AutomationProperties.SetHelpText(validation, "Contains read-only validation results, copy/restore feedback and status for the current draft. Validation never writes the file unless Save tasks is chosen.");
        validation.ToolTip = "Read-only validation results and draft action feedback; validation never saves unless Save tasks succeeds.";
        validation.Children.Add(status);
        layout.Children.Add(WorkspaceDialog.Band(validation, Dock.Bottom));
        System.Windows.Automation.AutomationProperties.SetName(status, "CSV validation results");
        System.Windows.Automation.AutomationProperties.SetHelpText(status, "Shows validation results or the result of restoring, copying or saving the draft. F5 or Ctrl+Enter validates without saving.");
        System.Windows.Automation.AutomationProperties.SetLabeledBy(status, validation);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        status.ToolTip = "Validation results for the current draft.";
        var copyStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetName(copyStatus, "CSV draft action feedback");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyStatus, "Announces copy, restore, wrap and draft feedback. Messages never write the configuration file by themselves.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(copyStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        copyStatus.ToolTip = "Feedback for copy, restore and view-only wrap actions; nothing is saved until Save tasks.";
        void SetActionFeedback(string message)
        {
            copyStatus.Text = message;
            System.Windows.Automation.AutomationProperties.SetItemStatus(copyStatus, message);
            System.Windows.Automation.AutomationProperties.SetHelpText(copyStatus, message + " Nothing is saved until Save tasks.");
            copyStatus.ToolTip = message + " Nothing is saved until Save tasks.";
        }
        SetActionFeedback("Copy, restore and view-only wrap feedback appears here; nothing is saved until Save tasks.");
        validation.Children.Add(copyStatus);
        var copyGuidance = WorkspacePicker.Action(shortcutsBody, "Copy guidance", "Copy", () =>
            WorkspacePicker.CopyText(heading.Text + Environment.NewLine + shortcutsSummary.Text, message => SetActionFeedback(message), "CSV guidance"));
        System.Windows.Automation.AutomationProperties.SetName(copyGuidance, "Copy CSV format and shortcut guidance");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyGuidance, "Copies the visible CSV format guidance, Escape cancellation and keyboard shortcut reference without changing or saving the draft.");
        copyGuidance.ToolTip = "Copy the CSV format guidance and shortcut list.";
        copyGuidance.Margin = new Thickness(0, 6, 0, 0);
        var editor = new TextBox
        {
            Text = text, AcceptsReturn = true, AcceptsTab = true, FontFamily = new FontFamily("Consolas"),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            TextWrapping = TextWrapping.NoWrap
        };
        System.Windows.Automation.AutomationProperties.SetName(editor, "Task CSV source");
        System.Windows.Automation.AutomationProperties.SetHelpText(editor, "Edit one task per line using the legacy CSV format. Nothing is launched while editing and no file changes until Save tasks. Shortcuts: Ctrl+S saves, F5 or Ctrl+Enter validates, Ctrl+Shift+C copies, Ctrl+Shift+R restores and Alt+Z wraps long lines. Tab inserts a tab in the draft.");
        System.Windows.Automation.AutomationProperties.SetLabeledBy(editor, heading);
        editor.ToolTip = "Draft only. Ctrl+S validates and saves; F5 or Ctrl+Enter validates; Ctrl+Shift+C copies; Ctrl+Shift+R restores; Alt+Z wraps long lines; Tab inserts a tab.";
        var editorSurface = WorkspaceDialog.Surface(editor, 4);
        System.Windows.Automation.AutomationProperties.SetName(editorSurface, "CSV draft editing surface");
        System.Windows.Automation.AutomationProperties.SetHelpText(editorSurface, "Holds the read-write task CSV draft. Editing changes only this draft; nothing launches and no file changes until Save tasks.");
        editorSurface.ToolTip = "Draft CSV editing surface; Ctrl+S validates and saves, Escape cancels.";
        layout.Children.Add(editorSurface);
        void UpdateCursorInfo()
        {
            int caret = Math.Clamp(editor.CaretIndex, 0, editor.Text.Length);
            int line = Math.Max(0, editor.GetLineIndexFromCharacterIndex(caret));
            int lineStart = Math.Max(0, editor.GetCharacterIndexFromLineIndex(line));
            int column = Math.Max(0, caret - lineStart) + 1;
            cursorSummary.Text = $"Caret: line {line + 1:N0}, column {column:N0} · selection: {editor.SelectionLength:N0} of {editor.Text.Length:N0} character(s).";
            System.Windows.Automation.AutomationProperties.SetItemStatus(cursorSummary, cursorSummary.Text);
            System.Windows.Automation.AutomationProperties.SetHelpText(cursorSummary, cursorSummary.Text + " View-only; moving the caret or selecting text never saves or changes the file.");
            cursorSummary.ToolTip = cursorSummary.Text + " View-only; no file is saved.";
        }
        editor.SelectionChanged += (_, _) => UpdateCursorInfo();
        bool hasValidated = false;
        Action updateValidationState = () => { };
        void ShowStatus(string message)
        {
            status.Text = message;
            System.Windows.Automation.AutomationProperties.SetItemStatus(status, message);
            System.Windows.Automation.AutomationProperties.SetHelpText(status, message + " Validation never writes the configuration unless Save tasks succeeds.");
            status.ToolTip = message;
        }
        void Validate(bool save)
        {
            var result = FocusTasks.Parse(editor.Text);
            hasValidated = true;
            if (result.Problems.Count == 0)
                ShowStatus(save ? $"Validated {result.Tasks.Count} valid task(s); saving now." :
                    $"Draft valid: {result.Tasks.Count} valid task(s). Nothing saved yet.");
            else
                ShowStatus((save ? "Not saved. Fix these problems:" : "Validation problems found:") +
                    Environment.NewLine + string.Join(Environment.NewLine, result.Problems));
            if (!save || result.Problems.Count > 0)
            {
                updateValidationState();
                return;
            }
            string? problem = FocusTasks.SaveConfiguration(path, original, editor.Text);
            if (problem is null)
                DialogResult = true;
            else
            {
                ShowStatus("Not saved: " + problem);
                updateValidationState();
            }
        }
        Button Action(string label, Action action)
        {
            var button = new Button { Content = label, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
            WorkspaceIcons.SetGlyph(button, label == "Validate" ? "Check" : label == "Save tasks" ? "Save" : "Close");
            button.Click += (_, _) => action();
            return button;
        }
        string loadedText = text;
        static int LineCountOf(string value)
        {
            string normalized = value.Replace("\r\n", "\n").Replace('\r', '\n');
            return normalized.Length == 0 ? 0 : normalized.Split('\n').Length;
        }
        void UpdateWrapStateMetadata()
        {
            string state = wrapLines.IsChecked == true ? "on" : "off";
            string draftState = string.Equals(editor.Text, loadedText, StringComparison.Ordinal) ? "matches loaded text" : "differs from loaded text";
            string text = $"Long-line wrapping is {state} for this editor (view only; Alt+Z). Draft {draftState}; nothing is saved until Save tasks.";
            System.Windows.Automation.AutomationProperties.SetItemStatus(wrapLines, text);
            System.Windows.Automation.AutomationProperties.SetHelpText(wrapLines, text);
            wrapLines.ToolTip = text;
        }
        void UpdateDraftInfo()
        {
            string normalized = editor.Text.Replace("\r\n", "\n").Replace('\r', '\n');
            int lineCount = normalized.Length == 0 ? 0 : normalized.Split('\n').Length;
            bool matchesLoaded = string.Equals(editor.Text, loadedText, StringComparison.Ordinal);
            Title = matchesLoaded ? "Advanced CSV editor" : "Advanced CSV editor — unsaved changes";
            draftSummary.Text = $"Current draft: {lineCount:N0} line(s) · {editor.Text.Length:N0} character(s) · " +
                (matchesLoaded ? "matches loaded text." : "differs from loaded text.");
            System.Windows.Automation.AutomationProperties.SetItemStatus(draftSummary, draftSummary.Text);
            System.Windows.Automation.AutomationProperties.SetHelpText(draftSummary,
                $"Draft summary: {lineCount:N0} line(s), {editor.Text.Length:N0} character(s), " +
                (matchesLoaded ? "matching the loaded text." : "different from the loaded text.") + " Updates live without saving.");
            draftSummary.ToolTip = matchesLoaded ? "The draft matches the text loaded when this editor opened." :
                "The draft differs from the text loaded when this editor opened. Restore loaded text discards these draft changes.";
            string editorHelp = $"Edit one task per line in the legacy CSV format. Draft {lineCount:N0} line(s), {editor.Text.Length:N0} character(s), " +
                (matchesLoaded ? "matching the loaded text." : "different from the loaded text.") +
                " Nothing launches while editing and no file changes until Save tasks. Ctrl+S saves, F5 or Ctrl+Enter validates, Ctrl+Shift+C copies, Ctrl+Shift+R restores, Alt+Z wraps; Escape cancels without saving. Tab inserts a tab in the draft.";
            System.Windows.Automation.AutomationProperties.SetHelpText(editor, editorHelp);
            System.Windows.Automation.AutomationProperties.SetItemStatus(editor, matchesLoaded ? "Draft matches loaded text." : "Draft differs from loaded text; Save tasks is required to write changes.");
            editor.ToolTip = editorHelp;
            UpdateWrapStateMetadata();
        }
        WorkspacePicker.Action(shortcutsBody, "Copy draft summary", "Copy", () =>
        {
            string summary = "Advanced CSV editor draft summary" + Environment.NewLine + draftSummary.Text + Environment.NewLine +
                cursorSummary.Text + Environment.NewLine +
                $"Long-line wrapping: {(wrapLines.IsChecked == true ? "on" : "off")} (view only)" + Environment.NewLine +
                "Validation: " + (string.IsNullOrWhiteSpace(status.Text) ? "not checked" : status.Text.Replace(Environment.NewLine, " | ")) + Environment.NewLine +
                "Copying this summary changes no draft or file. Save tasks writes only after validation succeeds; Cancel discards draft changes.";
            WorkspacePicker.CopyText(summary, message => SetActionFeedback(message), "CSV draft summary");
        });
        void CopyDraft() => WorkspacePicker.CopyText(editor.Text, message => SetActionFeedback(message), "CSV source");
        void RestoreLoaded()
        {
            if (string.Equals(editor.Text, loadedText, StringComparison.Ordinal))
            {
                SetActionFeedback("The draft already matches the loaded text.");
                return;
            }
            string comparison = $"Current draft: {LineCountOf(editor.Text):N0} line(s), {editor.Text.Length:N0} character(s).{Environment.NewLine}" +
                $"Loaded text: {LineCountOf(loadedText):N0} line(s), {loadedText.Length:N0} character(s).{Environment.NewLine}{Environment.NewLine}" +
                "Replace the current draft with the text loaded when this editor opened? Save tasks writes changes only when you choose it.";
            if (!FocusDialog.Confirm(this, comparison, "Restore loaded text"))
                return;
            editor.Text = loadedText;
            SetActionFeedback("Draft restored to the loaded text. Nothing is saved until Save tasks.");
            editor.Focus();
        }
        var copySource = WorkspacePicker.Action(actions, "Copy source", "Copy", CopyDraft);
        System.Windows.Automation.AutomationProperties.SetName(copySource, "Copy draft CSV source");
        System.Windows.Automation.AutomationProperties.SetHelpText(copySource, "Copies the current draft CSV text without validating or saving it. Shortcut: Ctrl+Shift+C.");
        copySource.ToolTip = "Copy the current draft CSV source (Ctrl+Shift+C).";
        var restore = WorkspacePicker.Action(actions, "Restore loaded text", "Undo", RestoreLoaded);
        System.Windows.Automation.AutomationProperties.SetName(restore, "Restore loaded draft text");
        System.Windows.Automation.AutomationProperties.SetHelpText(restore, "Replaces the draft with the text loaded when this editor opened after confirmation. No file changes until Save tasks. Shortcut: Ctrl+Shift+R.");
        restore.ToolTip = "Restore the loaded draft text after confirmation (Ctrl+Shift+R).";
        var copyValidation = WorkspacePicker.Action(actions, "Copy validation", "Copy", () =>
            WorkspacePicker.CopyText(status.Text, message => SetActionFeedback(message), "Validation results"));
        System.Windows.Automation.AutomationProperties.SetName(copyValidation, "Copy validation results");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyValidation, "Copies the latest validation or save-check result without saving. Validate the current draft first.");
        copyValidation.ToolTip = "Copy the latest validation results (available after Validate or Save tasks checks the current draft).";
        updateValidationState = () => WorkspacePicker.SetActionState(copyValidation, hasValidated && !string.IsNullOrWhiteSpace(status.Text),
            "Copy the latest validation results without saving.", "Validate or save-check the current draft before copying results.");
        WorkspacePicker.SetActionState(copyValidation, false, "Copy the latest validation results without saving.", "Validate or save-check the current draft before copying results.");
        editor.TextChanged += (_, _) =>
        {
            hasValidated = false;
            ShowStatus("Draft changed. Validate or save to check the current text.");
            SetActionFeedback("");
            UpdateDraftInfo();
            UpdateCursorInfo();
            WorkspacePicker.SetActionState(copySource, editor.Text.Length > 0, "Copy the current draft CSV source.", "The draft is empty.");
            WorkspacePicker.SetActionState(restore, !string.Equals(editor.Text, loadedText, StringComparison.Ordinal),
                "Restore the text loaded when this editor opened.", "The draft already matches the loaded text.");
            updateValidationState();
        };
        var validateButton = Action("Validate", () => Validate(false));
        System.Windows.Automation.AutomationProperties.SetName(validateButton, "Validate draft without saving");
        System.Windows.Automation.AutomationProperties.SetItemStatus(validateButton, "Validates the draft without saving or writing configuration.");
        validateButton.ToolTip = "Check the draft without saving (F5 or Ctrl+Enter).";
        var saveButton = Action("Save tasks", () => Validate(true));
        System.Windows.Automation.AutomationProperties.SetName(saveButton, "Save valid CSV tasks");
        System.Windows.Automation.AutomationProperties.SetItemStatus(saveButton, "Validates and writes configuration only when no problems exist.");
        System.Windows.Automation.AutomationProperties.SetHelpText(validateButton, "Parses the current draft and reports problems without writing the configuration file. Shortcut: F5 or Ctrl+Enter.");
        saveButton.ToolTip = "Validate and save tasks (Ctrl+S). No file changes if validation fails.";
        System.Windows.Automation.AutomationProperties.SetHelpText(saveButton, "Validates the current draft and atomically saves the configuration. Shortcut: Ctrl+S. Nothing is saved when problems exist.");
        actions.Children.Add(validateButton);
        actions.Children.Add(saveButton);
        var cancel = Action("Cancel", () => DialogResult = false);
        cancel.IsCancel = true;
        System.Windows.Automation.AutomationProperties.SetName(cancel, "Cancel without saving CSV changes");
        System.Windows.Automation.AutomationProperties.SetItemStatus(cancel, "Closes the editor without saving draft changes. Escape has the same effect.");
        cancel.ToolTip = "Close without saving changes to the configuration file (Escape).";
        System.Windows.Automation.AutomationProperties.SetHelpText(cancel, "Closes the editor without saving draft changes. Shortcut: Escape.");
        actions.Children.Add(cancel);
        wrapLines.Checked += (_, _) =>
        {
            editor.TextWrapping = TextWrapping.Wrap;
            editor.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            SetActionFeedback("Long-line wrapping on for this editor (view only). Draft text is unchanged.");
            UpdateWrapStateMetadata();
        };
        wrapLines.Unchecked += (_, _) =>
        {
            editor.TextWrapping = TextWrapping.NoWrap;
            editor.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            SetActionFeedback("Long-line wrapping off for this editor (view only). Draft text is unchanged.");
            UpdateWrapStateMetadata();
        };
        PreviewKeyDown += (_, args) =>
        {
            ModifierKeys modifiers = Keyboard.Modifiers;
            if (modifiers == ModifierKeys.Control && args.Key == Key.S)
            {
                Validate(true);
                args.Handled = true;
            }
            else if (args.Key == Key.F5 || (modifiers == ModifierKeys.Control && args.Key == Key.Enter))
            {
                Validate(false);
                args.Handled = true;
            }
            else if (modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && args.Key == Key.C)
            {
                if (editor.Text.Length > 0)
                    CopyDraft();
                else
                    SetActionFeedback("The draft is empty; there is nothing to copy.");
                args.Handled = true;
            }
            else if (modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && args.Key == Key.R)
            {
                RestoreLoaded();
                args.Handled = true;
            }
            else if (modifiers == ModifierKeys.Alt && args.Key == Key.Z)
            {
                wrapLines.IsChecked = wrapLines.IsChecked != true;
                args.Handled = true;
            }
        };
        UpdateDraftInfo();
        UpdateCursorInfo();
        WorkspacePicker.SetActionState(copySource, editor.Text.Length > 0, "Copy the current draft CSV source.", "The draft is empty.");
        WorkspacePicker.SetActionState(restore, !string.Equals(editor.Text, loadedText, StringComparison.Ordinal),
            "Restore the text loaded when this editor opened.", "The draft already matches the loaded text.");
        Content = layout;
        Validate(false);
        Loaded += (_, _) => editor.Focus();
    }
}
