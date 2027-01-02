using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Storage;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lockdown_and_Focus.Settings;

/// <summary>Draft editor for optional secondary commands shown above the unchanged primary footer controls.</summary>
internal sealed class WorkspaceCommandToolbarWindow : Window
{
    private readonly WorkspaceCommandToolbarState original;
    private readonly FocusLocalStore store;
    private WorkspaceCommandToolbarState draft;
    private readonly ListBox selectedList = new() { MinHeight = 150, MaxHeight = 250, Margin = new Thickness(0, 4, 0, 8) };
    private readonly ComboBox available = new() { MinWidth = 260, Margin = new Thickness(0, 4, 0, 8) };
    private readonly TextBlock summary = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
    private bool refreshing;
    private readonly Button add;
    private readonly Button remove;
    private readonly Button up;
    private readonly Button down;
    private readonly Button reset;
    private readonly Button save;

    /// <summary>Creates a modal customization dialog for the optional secondary command toolbar.</summary>
    /// <param name="current">Accepted command toolbar state.</param>
    /// <param name="store">Workspace store used for the reviewed save or reset.</param>
    internal WorkspaceCommandToolbarWindow(WorkspaceCommandToolbarState current, FocusLocalStore store)
    {
        this.store = store;
        original = WorkspaceCommandToolbar.Normalize(current);
        draft = new WorkspaceCommandToolbarState(original.SchemaVersion, original.Commands.ToArray());
        Title = "Custom command toolbar";
        Width = 620;
        Height = 560;
        MinWidth = 420;
        MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var body = new StackPanel();
        var footer = WorkspaceDialog.Actions();
        AutomationProperties.SetName(footer, "Optional command toolbar draft actions");
        AutomationProperties.SetHelpText(footer, "Draft actions for adding, removing, reordering and resetting optional secondary commands, plus Save command bar and Cancel. Only Save command bar persists the reviewed draft; Cancel discards every pending change.");
        add = WorkspacePicker.Action(footer, "Add command", "Add", AddSelected);
        remove = WorkspacePicker.Action(footer, "Remove selected", "Delete", RemoveSelected);
        up = WorkspacePicker.Action(footer, "Move up", "Back", () => MoveSelected(-1));
        down = WorkspacePicker.Action(footer, "Move down", "Forward", () => MoveSelected(1));
        reset = WorkspacePicker.Action(footer, "Reset command bar", "Undo", ResetDraft);
        save = WorkspacePicker.Action(footer, "Save command bar", "Save", SaveDraft);
        var cancel = WorkspacePicker.Action(footer, "Cancel", "Close", () => DialogResult = false);
        cancel.IsCancel = true;
        save.IsDefault = true;

        var heading = WorkspaceDialog.Heading(Title, "List",
            "Choose optional secondary commands and their order. The toolbar stays hidden when empty. Primary footer, task, resource and recovery controls are never removed or hidden.");
        AutomationProperties.SetName(heading, "Optional secondary command toolbar heading and scope");
        AutomationProperties.SetHelpText(heading, "Introduces the optional secondary command toolbar draft. Changes stay in the draft until Save command bar; primary footer, task, resource, recovery, session and restriction controls are never removed or hidden.");
        var availableLabel = new TextBlock { Text = "Available command to add", TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetName(availableLabel, "Available optional command label");
        AutomationProperties.SetHelpText(availableLabel, "Labels the list of supported optional commands that are not yet in the draft toolbar.");
        body.Children.Add(availableLabel);
        body.Children.Add(available);
        var selectedLabel = new TextBlock { Text = "Selected commands in display order", TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetName(selectedLabel, "Selected optional commands label");
        AutomationProperties.SetHelpText(selectedLabel, "Labels the ordered list of optional commands currently in the draft toolbar.");
        body.Children.Add(selectedLabel);
        body.Children.Add(selectedList);
        body.Children.Add(summary);
        body.Children.Add(status);

        AutomationProperties.SetName(selectedList, "Selected secondary commands in order");
        AutomationProperties.SetHelpText(selectedList, "Use Up and Down arrow keys to select one command, then Move up or Move down to change its order. Remove selected removes only the optional command.");
        AutomationProperties.SetLabeledBy(selectedList, selectedLabel);
        AutomationProperties.SetName(available, "Available secondary command to add");
        AutomationProperties.SetHelpText(available, "Choose a supported optional command that is not already selected, then choose Add command.");
        AutomationProperties.SetLabeledBy(available, availableLabel);
        AutomationProperties.SetName(summary, "Command toolbar summary");
        AutomationProperties.SetHelpText(summary, "Summarizes the ordered draft commands and whether they match the accepted toolbar. Changes are unsaved until Save command bar; Cancel keeps the accepted toolbar.");
        AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
        AutomationProperties.SetName(status, "Command toolbar status");
        AutomationProperties.SetHelpText(status, "Reports draft additions, removals, reordering, resets, save success and save errors. Messages describe draft state only and never start or change a session.");
        AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
        AutomationProperties.SetHelpText(add, "Add the highlighted available command to the end of the draft optional toolbar. Nothing is saved until Save command bar.");
        AutomationProperties.SetHelpText(remove, "Remove the highlighted command from the draft optional toolbar only. The primary footer stays unchanged and Save is still required.");
        AutomationProperties.SetName(save, "Save command toolbar");
        AutomationProperties.SetHelpText(save, "Validates the optional command order, backs up the previous toolbar file and saves. Does not add, stop or change any focus session or resource.");
        AutomationProperties.SetName(cancel, "Cancel command toolbar changes");
        AutomationProperties.SetHelpText(cancel, "Closes without saving; the accepted command toolbar remains unchanged.");
        AutomationProperties.SetName(reset, "Reset command bar to empty in draft");
        AutomationProperties.SetHelpText(reset, "Removes all optional commands from the draft only. Save still writes the empty toolbar; Cancel discards the reset.");
        selectedList.SelectionChanged += (_, _) => RefreshState();
        available.SelectionChanged += (_, _) => RefreshState();
        var form = WorkspaceDialog.Form(heading, body, footer);
        AutomationProperties.SetName(form, "Custom command toolbar dialog layout");
        AutomationProperties.SetHelpText(form, "Draft editor for optional secondary workspace commands with available commands, ordered selected commands, draft summary and status. Save backs up and writes the reviewed optional toolbar; Cancel leaves the accepted toolbar unchanged.");
        Content = form;
        DraftChanged("Draft shown. Choose commands, then Save to apply or Cancel to discard.");
    }

    /// <summary>Accepted draft after a successful save.</summary>
    internal WorkspaceCommandToolbarState Result => draft;

    private void DraftChanged(string message)
    {
        status.Text = message;
        AutomationProperties.SetItemStatus(status, message);
        RefreshState();
    }

    private void RefreshState()
    {
        if (refreshing) return;
        refreshing = true;
        try { RefreshStateCore(); } finally { refreshing = false; }
    }

    private void RefreshStateCore()
    {
        string? selectedId = selectedList.SelectedItem is ListBoxItem item ? item.Tag as string : selectedList.SelectedItem as string;
        selectedList.Items.Clear();
        foreach (string id in draft.Commands)
        {
            WorkspaceCommandDefinition? definition = WorkspaceCommandToolbar.Find(id);
            if (definition is null) continue;
            var row = new ListBoxItem { Content = definition.Label + " — " + definition.Description, Tag = definition.Id, ToolTip = definition.Description };
            AutomationProperties.SetName(row, definition.Label);
            AutomationProperties.SetHelpText(row, definition.Description);
            selectedList.Items.Add(row);
            if (definition.Id == selectedId) selectedList.SelectedItem = row;
        }
        string[] availableIds = WorkspaceCommandToolbar.Catalogue
            .Where(definition => !draft.Commands.Contains(definition.Id, StringComparer.Ordinal))
            .Select(definition => definition.Id).ToArray();
        string? availableId = available.SelectedItem is ComboBoxItem availableItem ? availableItem.Tag as string : available.SelectedItem as string;
        available.Items.Clear();
        foreach (string id in availableIds)
        {
            WorkspaceCommandDefinition? definition = WorkspaceCommandToolbar.Find(id);
            if (definition is null) continue;
            var row = new ComboBoxItem { Content = definition.Label + " — " + definition.Description, Tag = definition.Id, ToolTip = definition.Description };
            AutomationProperties.SetName(row, definition.Label);
            AutomationProperties.SetHelpText(row, definition.Description);
            available.Items.Add(row);
            if (row.Tag as string == availableId) available.SelectedItem = row;
        }
        if (available.SelectedItem is null && available.Items.Count > 0)
            available.SelectedIndex = 0;

        int index = SelectedCommandIndex();
        bool hasSelection = index >= 0;
        WorkspacePicker.SetActionState(add, available.Items.Count > 0, "Add the selected available command to the end of the optional bar.", "No unselected commands remain.");
        WorkspacePicker.SetActionState(remove, hasSelection, "Remove the selected command from the optional bar.", "Select a command to remove.");
        WorkspacePicker.SetActionState(up, hasSelection && index > 0, "Move the selected command one place earlier.", "Select a command that is not already first.");
        WorkspacePicker.SetActionState(down, hasSelection && index >= 0 && index < draft.Commands.Length - 1, "Move the selected command one place later.", "Select a command that is not already last.");
        WorkspacePicker.SetActionState(reset, draft.Commands.Length > 0, "Clear all optional commands in the draft; Save is still required.", "The optional command bar is already empty in the draft.");
        bool changed = !WorkspaceCommandToolbar.Same(draft, original);
        WorkspacePicker.SetActionState(save, true, changed ? "Save the reviewed optional command toolbar." : "Save the unchanged optional command toolbar.", "");
        summary.Text = WorkspaceCommandToolbar.Summary(draft) + (changed ? " Unsaved draft changes." : " Matches the accepted command toolbar.");
        summary.ToolTip = summary.Text;
        AutomationProperties.SetItemStatus(summary, summary.Text);
        AutomationProperties.SetItemStatus(selectedList, $"{draft.Commands.Length} optional command(s) selected.");
        AutomationProperties.SetItemStatus(available, $"{available.Items.Count} available command(s) to add.");
    }

    private int SelectedCommandIndex()
    {
        if (selectedList.SelectedItem is not ListBoxItem row || row.Tag is not string id) return -1;
        return Array.IndexOf(draft.Commands, id);
    }

    private void AddSelected()
    {
        if (available.SelectedItem is not ComboBoxItem row || row.Tag is not string id) return;
        draft = WorkspaceCommandToolbar.SetIncluded(draft, id, true);
        DraftChanged("Added " + (WorkspaceCommandToolbar.Find(id)?.Label ?? id) + " to the optional bar in the draft.");
    }

    private void RemoveSelected()
    {
        int index = SelectedCommandIndex();
        if (index < 0) return;
        string id = draft.Commands[index];
        draft = WorkspaceCommandToolbar.SetIncluded(draft, id, false);
        DraftChanged("Removed " + (WorkspaceCommandToolbar.Find(id)?.Label ?? id) + " from the optional bar in the draft.");
    }

    private void MoveSelected(int offset)
    {
        int index = SelectedCommandIndex();
        if (index < 0) return;
        string id = draft.Commands[index];
        draft = WorkspaceCommandToolbar.Move(draft, id, offset);
        DraftChanged("Moved " + (WorkspaceCommandToolbar.Find(id)?.Label ?? id) + (offset < 0 ? " earlier" : " later") + " in the draft.");
    }

    private void ResetDraft()
    {
        draft = WorkspaceCommandToolbar.Reset();
        DraftChanged("The optional bar is empty in the draft. Save to apply this reset; Cancel keeps the accepted commands.");
    }

    private void SaveDraft()
    {
        try
        {
            store.SaveWorkspaceCommandToolbar(original, draft);
            status.Text = "Saved " + WorkspaceCommandToolbar.Summary(draft);
            DialogResult = true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or System.Text.Json.JsonException)
        {
            status.Text = "Could not save command toolbar: " + exception.Message;
            AutomationProperties.SetItemStatus(status, status.Text);
        }
    }
}
