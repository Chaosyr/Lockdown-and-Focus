using Lockdown_and_Focus.Presentation;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Lockdown_and_Focus.Puzzles;

/// <summary>Standalone local editor for a four-by-four cabinet board with preview, undo, reset, validation and combat explanation.</summary>
internal sealed class CabinetWorkshopWindow : Window
{
    private const string EmptyLabel = "Empty";
    private readonly Action<InscryptionSliderBoard>? useBoard;
    private InscryptionSliderBoard original, board;
    private readonly Stack<string> undo = new();
    private readonly ComboBox[,] cardBoxes = new ComboBox[InscryptionSliderBoard.Size, InscryptionSliderBoard.Size];
    private readonly CheckBox[,] lockBoxes = new CheckBox[InscryptionSliderBoard.Size, InscryptionSliderBoard.Size];
    private readonly Border[,] previewTiles = new Border[InscryptionSliderBoard.Size, InscryptionSliderBoard.Size];
    private readonly TextBlock[,] previewCells = new TextBlock[InscryptionSliderBoard.Size, InscryptionSliderBoard.Size];
    private readonly TextBlock boardSummary = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
    private readonly TextBox explanation = new()
    {
        IsReadOnly = true,
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        MinHeight = 96,
        MaxHeight = 200,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        BorderThickness = new Thickness(0),
        Background = Brushes.Transparent
    };
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 2) };
    private readonly Button undoButton, resetButton, clearButton;
    private readonly string[] cardChoices = new[] { EmptyLabel }.Concat(SliderWorkshop.AllowedCards).ToArray();
    private bool loading;

    /// <summary>Builds the workshop window around an independent copy of the supplied board.</summary>
    /// <param name="initial">Board snapshot to edit.</param>
    /// <param name="useBoard">Optional action that applies the edited board to the calling puzzle view.</param>
    /// <param name="owner">Optional owner used for placement and palette application.</param>
    internal CabinetWorkshopWindow(InscryptionSliderBoard initial, Action<InscryptionSliderBoard>? useBoard, Window? owner)
    {
        this.useBoard = useBoard;
        original = initial.Copy();
        board = initial.Copy();
        Title = "Cabinet puzzle workshop";
        Width = 760;
        Height = 720;
        MinWidth = 420;
        MinHeight = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        if (owner is not null)
            Owner = owner;

        var body = new StackPanel();
        AutomationProperties.SetName(body, "Workshop editor, preview and explanation content");
        AutomationProperties.SetHelpText(body, "Scrollable local workshop content with slot editors, read-only board preview, board summary, combat explanation, status, layout file actions and close actions. Edits stay local until Use this board or saving a .pdef file.");
        var intro = new TextBlock
        {
            Text = "Edit one slot at a time. The preview, validation and combat explanation use the same local vanilla subset as the cabinet. No mods, assemblies, wagering or compulsory play are involved. Ctrl+Home moves focus to the first slot; Ctrl+End moves to the last slot; Ctrl+Z undoes the last edit.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 6)
        };
        AutomationProperties.SetName(intro, "Workshop scope and keyboard help");
        AutomationProperties.SetHelpText(intro, "Explains the local vanilla editing boundary and keyboard shortcuts. Viewing or ignoring this guidance changes nothing and starts no combat.");
        body.Children.Add(intro);

        var editor = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        System.Windows.Automation.AutomationProperties.SetName(editor, "Workshop card editor grid");
        System.Windows.Automation.AutomationProperties.SetHelpText(editor, "Four rows by four lanes of card selectors and locked checkboxes. Use Tab to move between slots, Space to toggle Locked, Ctrl+Home or Ctrl+End to jump to the first or last slot, and Ctrl+Z to undo edits. Changes stay in this workshop until Use this board or saving a .pdef file.");
        editor.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });
        for (int col = 0; col < InscryptionSliderBoard.Size; col++)
            editor.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int row = 0; row < InscryptionSliderBoard.Size + 1; row++)
            editor.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (int col = 0; col < InscryptionSliderBoard.Size; col++)
        {
            var laneLabel = new TextBlock
            {
                Text = $"Lane {col + 1}",
                FontWeight = FontWeights.SemiBold,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 2, 4)
            };
            AutomationProperties.SetName(laneLabel, $"Lane {col + 1} column heading");
            AutomationProperties.SetHelpText(laneLabel, $"Column heading for lane {col + 1}, used by every row selector and preview slot in this lane.");
            Grid.SetRow(laneLabel, 0);
            Grid.SetColumn(laneLabel, col + 1);
            editor.Children.Add(laneLabel);
        }

        for (int row = 0; row < InscryptionSliderBoard.Size; row++)
        {
            var rowLabel = new TextBlock
            {
                Text = $"Row {row + 1}\n{SliderPresentation.RowShortNames[row]}",
                TextWrapping = TextWrapping.Wrap,
                FontWeight = row is 1 or 2 ? FontWeights.SemiBold : FontWeights.Normal,
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 2, 4, 2)
            };
            AutomationProperties.SetName(rowLabel, $"Row {row + 1} role heading");
            AutomationProperties.SetHelpText(rowLabel, $"Row heading for row {row + 1} ({SliderPresentation.RowShortNames[row]}). It labels the four slot selectors in this row; changing a selector changes only the local workshop draft.");
            Grid.SetRow(rowLabel, row + 1);
            Grid.SetColumn(rowLabel, 0);
            editor.Children.Add(rowLabel);

            for (int col = 0; col < InscryptionSliderBoard.Size; col++)
            {
                int r = row, lane = col;
                var cell = new Border
                {
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(2),
                    Padding = new Thickness(4),
                    Margin = new Thickness(2)
                };
                cell.SetResourceReference(Border.BorderBrushProperty, "WorkspaceSeparatorBrush");
                cell.SetResourceReference(Border.BackgroundProperty, "WorkspaceToolbarBrush");
                var stack = new StackPanel();
                var cardBox = new ComboBox
                {
                    ItemsSource = cardChoices,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Margin = new Thickness(0, 0, 0, 3)
                };
                cardBoxes[row, col] = cardBox;
                var lockBox = new CheckBox { Content = "Locked", FontSize = 11 };
                lockBoxes[row, col] = lockBox;
                System.Windows.Automation.AutomationProperties.SetName(cardBox, $"Row {row + 1}, lane {col + 1} card");
                System.Windows.Automation.AutomationProperties.SetHelpText(cardBox, $"Choose a local vanilla card or Empty for row {row + 1}, lane {col + 1}. Changes stay in this workshop until Use this board or saving a .pdef file.");
                cardBox.ToolTip = $"Row {row + 1}, lane {col + 1}: choose Empty or a supported vanilla card. Changes are local to this workshop.";
                System.Windows.Automation.AutomationProperties.SetName(lockBox, $"Row {row + 1}, lane {col + 1} locked");
                System.Windows.Automation.AutomationProperties.SetHelpText(lockBox, $"Lock the card in row {row + 1}, lane {col + 1} against movement. Disabled when the slot is Empty.");
                lockBox.ToolTip = $"Lock the card in row {row + 1}, lane {col + 1} against movement.";
                cardBox.SelectionChanged += (_, _) => ApplyCellEdit(r, lane);
                lockBox.Checked += (_, _) => ApplyCellEdit(r, lane);
                lockBox.Unchecked += (_, _) => ApplyCellEdit(r, lane);
                stack.Children.Add(cardBox);
                stack.Children.Add(lockBox);
                cell.Child = stack;
                Grid.SetRow(cell, row + 1);
                Grid.SetColumn(cell, col + 1);
                editor.Children.Add(cell);
            }
        }
        body.Children.Add(editor);

        var previewHeading = new TextBlock { Text = "Board preview", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 2) };
        AutomationProperties.SetName(previewHeading, "Workshop board preview heading");
        AutomationProperties.SetHelpText(previewHeading, "Labels the read-only four-by-four board preview below. The preview never edits the board or starts combat.");
        body.Children.Add(previewHeading);
        var previewSurface = new Border { BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(3), Padding = new Thickness(5), Margin = new Thickness(0, 0, 0, 6) };
        previewSurface.SetResourceReference(Border.BackgroundProperty, "WorkspaceHeaderBrush");
        previewSurface.SetResourceReference(Border.BorderBrushProperty, "WorkspaceSeparatorBrush");
        System.Windows.Automation.AutomationProperties.SetName(previewSurface, "Workshop board preview");
        System.Windows.Automation.AutomationProperties.SetHelpText(previewSurface, "Read-only four-by-four preview of filled lanes, cards, stats and locks. Edit with the row and lane controls above. Selecting or pointing at this preview never edits the board or starts combat.");
        previewSurface.ToolTip = "Read-only board preview. Use the row and lane selectors above to edit; no combat runs here.";
        AutomationProperties.SetLabeledBy(previewSurface, previewHeading);
        var preview = new Grid();
        for (int col = 0; col < InscryptionSliderBoard.Size; col++)
            preview.ColumnDefinitions.Add(new ColumnDefinition());
        for (int row = 0; row < InscryptionSliderBoard.Size; row++)
            preview.RowDefinitions.Add(new RowDefinition { Height = new GridLength(60) });
        for (int row = 0; row < InscryptionSliderBoard.Size; row++)
        {
            for (int col = 0; col < InscryptionSliderBoard.Size; col++)
            {
                var tile = new Border
                {
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(2),
                    Margin = new Thickness(2),
                    Padding = new Thickness(3),
                    Background = Brushes.Transparent
                };
                tile.SetResourceReference(Border.BorderBrushProperty, "WorkspaceSeparatorBrush");
                var label = new TextBlock
                {
                    Text = "Empty",
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    FontSize = 10
                };
                tile.Child = label;
                previewTiles[row, col] = tile;
                previewCells[row, col] = label;
                System.Windows.Automation.AutomationProperties.SetName(tile, $"Row {row + 1}, lane {col + 1} preview");
                System.Windows.Automation.AutomationProperties.SetHelpText(tile, "Read-only board preview slot. Use the row and lane controls above to edit it.");
                Grid.SetRow(tile, row);
                Grid.SetColumn(tile, col);
                preview.Children.Add(tile);
            }
        }
        previewSurface.Child = preview;
        body.Children.Add(previewSurface);
        System.Windows.Automation.AutomationProperties.SetName(boardSummary, "Workshop board summary");
        System.Windows.Automation.AutomationProperties.SetHelpText(boardSummary, "Reports filled and locked slot counts and whether the board differs from the starting layout without saving.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(boardSummary, System.Windows.Automation.AutomationLiveSetting.Polite);
        body.Children.Add(boardSummary);

        var explanationHeading = new TextBlock { Text = "Combat explanation", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 2) };
        AutomationProperties.SetName(explanationHeading, "Workshop combat explanation heading");
        AutomationProperties.SetHelpText(explanationHeading, "Labels the read-only local combat explanation for the current board. It is a model preview only and never changes the calling puzzle.");
        body.Children.Add(explanationHeading);
        System.Windows.Automation.AutomationProperties.SetName(explanation, "Workshop combat explanation");
        System.Windows.Automation.AutomationProperties.SetHelpText(explanation, "Live local combat preview for the current workshop board. It explains modeled damage and movement using the supported vanilla subset only and never changes the calling puzzle.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(explanation, System.Windows.Automation.AutomationLiveSetting.Polite);
        explanation.ToolTip = "Read-only combat explanation for the current workshop board.";
        explanation.SetResourceReference(TextBox.ForegroundProperty, "WorkspaceTextBrush");
        AutomationProperties.SetLabeledBy(explanation, explanationHeading);
        body.Children.Add(explanation);
        System.Windows.Automation.AutomationProperties.SetName(status, "Workshop action status");
        System.Windows.Automation.AutomationProperties.SetHelpText(status, "Reports workshop edits, undo, validation and local file feedback. No workshop action changes the puzzle until Use this board.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        body.Children.Add(status);
        var fileGuidance = new TextBlock
        {
            Text = "Use Saved/Open .pdef to keep a layout locally. Unsupported or malformed files leave the current board unchanged.",
            TextWrapping = TextWrapping.Wrap,
            Opacity = .8,
            Margin = new Thickness(0, 4, 0, 0)
        };
        AutomationProperties.SetName(fileGuidance, "Workshop local layout file guidance");
        AutomationProperties.SetHelpText(fileGuidance, "Explains that .pdef Open and Save use explicit local files only, and rejected or malformed files leave the current board unchanged.");
        body.Children.Add(fileGuidance);

        var footer = WorkspaceDialog.Actions();
        AutomationProperties.SetName(footer, "Workshop undo, file and close actions");
        AutomationProperties.SetHelpText(footer, "Contains Undo edit, Reset to start, Clear board, copy actions, local .pdef Open and Save, optional Use this board and Close. Closing never applies edits; Use this board is the only action that changes the calling puzzle.");
        undoButton = WorkspacePicker.Action(footer, "Undo edit", "Undo", Undo);
        resetButton = WorkspacePicker.Action(footer, "Reset to start", "Refresh", Reset);
        clearButton = WorkspacePicker.Action(footer, "Clear board", "Delete", Clear);
        System.Windows.Automation.AutomationProperties.SetName(undoButton, "Undo last workshop edit");
        System.Windows.Automation.AutomationProperties.SetHelpText(undoButton, "Removes the last workshop edit from the current board without changing the starting layout. Shortcut: Ctrl+Z. Disabled when there is no edit to undo.");
        undoButton.ToolTip = "Undo the last workshop edit (Ctrl+Z).";
        System.Windows.Automation.AutomationProperties.SetName(resetButton, "Reset workshop board to starting layout");
        System.Windows.Automation.AutomationProperties.SetHelpText(resetButton, "Restores the starting layout in this workshop only. Disabled when the board already matches the start.");
        resetButton.ToolTip = "Restore the starting layout in this workshop only.";
        System.Windows.Automation.AutomationProperties.SetName(clearButton, "Clear all cards from workshop board");
        System.Windows.Automation.AutomationProperties.SetHelpText(clearButton, "Removes every card from this workshop board. Disabled when the board is already empty.");
        clearButton.ToolTip = "Remove every card from this workshop board.";
        var copyLayout = WorkspacePicker.Action(footer, "Copy layout", "Copy", () => WorkspacePicker.CopyText(board.Export(), message => status.Text = message, "Cabinet layout"));
        System.Windows.Automation.AutomationProperties.SetName(copyLayout, "Copy workshop layout text");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyLayout, "Copies the current workshop layout as local text without saving a file or changing the puzzle.");
        copyLayout.ToolTip = "Copy the current layout as local text.";
        var copySummary = WorkspacePicker.Action(footer, "Copy board summary", "Copy", () =>
        {
            var slots = new List<string>();
            for (int row = 0; row < InscryptionSliderBoard.Size; row++)
            {
                for (int col = 0; col < InscryptionSliderBoard.Size; col++)
                {
                    var tile = board.At(row, col);
                    if (tile is null) continue;
                    var card = InscryptionSliderBoard.Cards[tile.Id];
                    slots.Add($"Row {row + 1}, lane {col + 1}: {SliderPresentation.CardName(tile.Id)} ({card.PowerLabel}/{card.Health})" + (tile.Locked ? ", locked" : ""));
                }
            }
            string roster = slots.Count == 0 ? "No cards are placed." : "Placed slots:" + Environment.NewLine + string.Join(Environment.NewLine, slots);
            WorkspacePicker.CopyText(boardSummary.Text + Environment.NewLine + roster, message => status.Text = message, "workshop board summary");
        });
        System.Windows.Automation.AutomationProperties.SetName(copySummary, "Copy workshop board summary and filled slot roster");
        System.Windows.Automation.AutomationProperties.SetHelpText(copySummary, "Copies the current board summary and filled slot card, stat and lock roster as local text. No file is saved and the puzzle is unchanged.");
        copySummary.ToolTip = "Copy the current board summary and filled slot roster.";
        var copyExplanation = WorkspacePicker.Action(footer, "Copy explanation", "Copy", () =>
            WorkspacePicker.CopyText("Local combat preview (model only; no game engine, file or session change):" + Environment.NewLine + explanation.Text,
                message => status.Text = message, "combat explanation"));
        System.Windows.Automation.AutomationProperties.SetName(copyExplanation, "Copy workshop combat explanation");
        System.Windows.Automation.AutomationProperties.SetHelpText(copyExplanation, "Copies the read-only local combat explanation for the current workshop board. The calling puzzle, saved files and session state are unchanged.");
        copyExplanation.ToolTip = "Copy the local combat explanation.";
        var openPdef = WorkspacePicker.Action(footer, "Open .pdef…", "Open", OpenFile);
        System.Windows.Automation.AutomationProperties.SetName(openPdef, "Open local pdef layout file");
        System.Windows.Automation.AutomationProperties.SetHelpText(openPdef, "Opens a local supported .pdef file only after validation. Unsupported or malformed files leave the current board unchanged.");
        openPdef.ToolTip = "Open a validated local .pdef layout.";
        var savePdef = WorkspacePicker.Action(footer, "Save .pdef…", "Save", SaveFile);
        System.Windows.Automation.AutomationProperties.SetName(savePdef, "Save workshop layout to pdef file");
        System.Windows.Automation.AutomationProperties.SetHelpText(savePdef, "Saves the current workshop board to a local .pdef file. Does not apply it to the puzzle.");
        savePdef.ToolTip = "Save the current workshop layout locally; does not apply it.";
        if (useBoard is not null)
        {
            var useBoardButton = WorkspacePicker.Action(footer, "Use this board", "Check", ApplyToPuzzle);
            System.Windows.Automation.AutomationProperties.SetName(useBoardButton, "Apply workshop board to puzzle");
            System.Windows.Automation.AutomationProperties.SetHelpText(useBoardButton, "Applies the current board to the calling puzzle view and closes the workshop. Cancelling or closing leaves the puzzle unchanged.");
            useBoardButton.ToolTip = "Apply this board to the puzzle and close the workshop.";
        }
        var closeButton = WorkspacePicker.Action(footer, "Close", "Close", Close);
        System.Windows.Automation.AutomationProperties.SetName(closeButton, "Close workshop without applying board");
        System.Windows.Automation.AutomationProperties.SetHelpText(closeButton, "Closes the workshop without applying edits to the calling puzzle. Escape has the same effect.");
        closeButton.ToolTip = "Close without applying this workshop board (Escape).";
        closeButton.IsCancel = true;

        var heading = WorkspaceDialog.Heading("Cabinet puzzle workshop", "Edit", "Optional local four-by-four slider editor; no game installation is required.");
        var shortcutsHelp = new Expander
        {
            Header = "Workshop shortcuts and local-only rules",
            Margin = new Thickness(0, 4, 0, 4),
            ToolTip = "Read-only reference for workshop shortcuts and local-only model boundaries. Opening it changes nothing."
        };
        AutomationProperties.SetName(heading, "Cabinet puzzle workshop heading and scope");
        AutomationProperties.SetHelpText(heading, "Introduces the optional local four-by-four slider editor, shortcut reference and local-only model boundary. Opening or closing changes nothing until Use this board is chosen.");
        System.Windows.Automation.AutomationProperties.SetName(shortcutsHelp, "Workshop shortcuts and local-only rules");
        System.Windows.Automation.AutomationProperties.SetHelpText(shortcutsHelp,
            "Explains Ctrl+Z undo, Ctrl+Home and Ctrl+End slot focus, Alt+C layout copy, Alt+B board summary copy, Alt+E explanation copy, grid navigation and local-only file boundaries. Opening it changes nothing.");
        var shortcutsText = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0),
            Text = "Shortcuts: Ctrl+Z undoes the last workshop edit; Ctrl+Home or Ctrl+End moves focus to the first or last slot card selector; Tab moves between slot selectors and Locked checkboxes; arrow keys change a focused card selector; Space toggles a focused Locked checkbox; Alt+C copies the current layout; Alt+B copies the board summary and filled-slot roster; Alt+E copies the combat explanation; Escape closes without applying edits to the calling puzzle.\n\nLocal-only rules: the editor accepts only allowlisted local vanilla card IDs. No mods, DLLs, external overrides, network access or game installation are loaded or executed. Open and Save .pdef use only local files chosen by you. Edits remain in this workshop until Use this board or saving a .pdef file; cancelling, Open rejection or closing leaves the calling puzzle unchanged. Combat explanation is a model preview only, not a game-engine claim."
        };
        AutomationProperties.SetName(shortcutsText, "Workshop shortcut and local-only rules text");
        AutomationProperties.SetHelpText(shortcutsText, "Read-only shortcut and local-only rules reference. It is informational and cannot edit the board, load external code or start combat.");
        shortcutsHelp.Content = shortcutsText;
        heading.Children.Add(shortcutsHelp);
        var layout = WorkspaceDialog.Form(heading, body, footer);
        AutomationProperties.SetName(layout, "Cabinet puzzle workshop dialog layout");
        AutomationProperties.SetHelpText(layout, "Local four-by-four workshop with heading, editor, preview, combat explanation and action footer. Closing or cancelling never applies edits; Use this board applies only after explicit activation.");
        Content = layout;
        PreviewKeyDown += (_, args) =>
        {
            Key pressed = args.Key == Key.System ? args.SystemKey : args.Key;
            if (Keyboard.Modifiers == ModifierKeys.Alt && pressed is Key.C or Key.B or Key.E)
            {
                args.Handled = true;
                if (pressed == Key.C) copyLayout.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, copyLayout));
                else if (pressed == Key.B) copySummary.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, copySummary));
                else copyExplanation.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, copyExplanation));
                return;
            }
            if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.Z)
            {
                Undo();
                args.Handled = true;
            }
            else if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.Home)
            {
                cardBoxes[0, 0].Focus();
                status.Text = "Focused row 1, lane 1 card selector.";
                args.Handled = true;
            }
            else if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.End)
            {
                cardBoxes[InscryptionSliderBoard.Size - 1, InscryptionSliderBoard.Size - 1].Focus();
                status.Text = $"Focused row {InscryptionSliderBoard.Size}, lane {InscryptionSliderBoard.Size} card selector.";
                args.Handled = true;
            }
        };
        RefreshAll("Workshop ready.");
    }

    private string? SelectedId(int row, int lane)
    {
        string? value = cardBoxes[row, lane].SelectedItem as string;
        return value is null || value == EmptyLabel ? null : value;
    }

    private void ApplyCellEdit(int row, int lane)
    {
        if (loading)
            return;
        string? id = SelectedId(row, lane);
        bool locked = id is not null && lockBoxes[row, lane].IsChecked == true;
        try
        {
            InscryptionSliderBoard updated = SliderWorkshop.SetCell(board, row, lane, id, locked);
            if (updated.Export() == board.Export())
            {
                lockBoxes[row, lane].IsEnabled = id is not null;
                return;
            }
            undo.Push(board.Export());
            board = updated;
            RefreshAll($"Changed row {row + 1}, lane {lane + 1}.");
        }
        catch (Exception ex)
        {
            status.Text = "Rejected change; existing board kept. " + ex.Message;
            RefreshEditors();
        }
    }

    private void Undo()
    {
        if (!undo.TryPop(out string? previous))
        {
            status.Text = "No workshop edits to undo. The board is unchanged.";
            return;
        }
        board = InscryptionSliderBoard.Parse(previous);
        RefreshAll("Undid the last workshop edit.");
    }

    private void Reset()
    {
        if (board.Export() == original.Export())
        {
            status.Text = "Already at the starting layout.";
            return;
        }
        undo.Push(board.Export());
        board = original.Copy();
        RefreshAll("Board reset to the starting layout.");
    }

    private void Clear()
    {
        var empty = SliderWorkshop.Empty();
        if (board.Export() == empty.Export())
        {
            status.Text = "The board is already empty.";
            return;
        }
        undo.Push(board.Export());
        board = empty;
        RefreshAll("Board cleared. Use Undo edit to restore it.");
    }

    private void OpenFile()
    {
        var picker = new Microsoft.Win32.OpenFileDialog { Filter = "Slider puzzle (*.pdef)|*.pdef", CheckFileExists = true, Multiselect = false };
        if (picker.ShowDialog(this) != true)
        {
            status.Text = "Open cancelled; existing board and starting layout are unchanged.";
            return;
        }
        try
        {
            var candidate = InscryptionSliderBoard.LoadFile(picker.FileName);
            undo.Clear();
            board = candidate;
            original = candidate.Copy();
            RefreshAll($"Opened {Path.GetFileName(picker.FileName)}. Starting layout updated.");
        }
        catch (Exception ex)
        {
            status.Text = "Open rejected; existing board kept. " + ex.Message;
        }
    }

    private void SaveFile()
    {
        var picker = new Microsoft.Win32.SaveFileDialog { Filter = "Slider puzzle (*.pdef)|*.pdef", DefaultExt = ".pdef", AddExtension = true };
        if (picker.ShowDialog(this) != true)
        {
            status.Text = "Save cancelled; no layout file was written and the workshop board is unchanged.";
            return;
        }
        try
        {
            File.WriteAllText(picker.FileName, board.Export());
            status.Text = $"Layout saved locally to {Path.GetFileName(picker.FileName)}. Use this board or Open to reuse it.";
        }
        catch (Exception ex)
        {
            status.Text = "Save failed: " + ex.Message;
        }
    }

    private void ApplyToPuzzle()
    {
        var apply = useBoard;
        if (apply is null)
            return;
        try
        {
            apply(board.Copy());
            Close();
        }
        catch (Exception ex)
        {
            status.Text = "Could not apply the board; existing puzzle kept. " + ex.Message;
        }
    }

    private void RefreshEditors()
    {
        loading = true;
        try
        {
            for (int row = 0; row < InscryptionSliderBoard.Size; row++)
            {
                for (int col = 0; col < InscryptionSliderBoard.Size; col++)
                {
                    var tile = board.At(row, col);
                    cardBoxes[row, col].SelectedItem = tile?.Id ?? EmptyLabel;
                    lockBoxes[row, col].IsChecked = tile?.Locked == true;
                    lockBoxes[row, col].IsEnabled = tile is not null;
                    string lockHelp = tile is null ? "Disabled because this slot is Empty. Choose a card before locking it." :
                        $"{(tile.Locked ? "Unlock" : "Lock")} {tile.Id} in row {row + 1}, lane {col + 1} against movement. Changes stay in this workshop until Use this board or saving a .pdef file.";
                    lockBoxes[row, col].ToolTip = lockHelp;
                    System.Windows.Automation.AutomationProperties.SetHelpText(lockBoxes[row, col], lockHelp);
                    string cardHelp, cardStatus, lockStatus;
                    if (tile is null)
                    {
                        cardHelp = $"Row {row + 1}, lane {col + 1}: Empty slot. Choose Empty or a supported local vanilla card. Locked is disabled until a card is selected. Changes stay in this workshop until Use this board or saving a .pdef file.";
                        cardStatus = "Empty";
                        lockStatus = "Lock disabled; slot is Empty.";
                    }
                    else
                    {
                        var card = InscryptionSliderBoard.Cards[tile.Id];
                        string cardName = SliderPresentation.CardName(tile.Id);
                        string abilities = card.Ability.Length == 0 ? "no printed sigils" : card.Ability;
                        cardHelp = $"Row {row + 1}, lane {col + 1}: {cardName} with {card.PowerLabel}/{card.Health}; {abilities}. Choose another local vanilla card or Empty. Changes stay in this workshop until Use this board or saving a .pdef file.";
                        cardStatus = $"{cardName}, {card.PowerLabel}/{card.Health}, {(tile.Locked ? "locked" : "unlocked")}; {abilities}.";
                        lockStatus = tile.Locked ? "Locked against movement." : "Unlocked; allowed to move.";
                    }
                    cardBoxes[row, col].ToolTip = cardHelp;
                    System.Windows.Automation.AutomationProperties.SetHelpText(cardBoxes[row, col], cardHelp);
                    System.Windows.Automation.AutomationProperties.SetItemStatus(cardBoxes[row, col], cardStatus);
                    System.Windows.Automation.AutomationProperties.SetItemStatus(lockBoxes[row, col], lockStatus);
                }
            }
        }
        finally
        {
            loading = false;
        }
    }

    private void RefreshPreview()
    {
        for (int row = 0; row < InscryptionSliderBoard.Size; row++)
        {
            for (int col = 0; col < InscryptionSliderBoard.Size; col++)
            {
                var tile = board.At(row, col);
                if (tile is null)
                {
                    previewCells[row, col].Text = "Empty";
                    previewCells[row, col].Opacity = .55;
                    previewCells[row, col].ToolTip = "Empty slot";
                    System.Windows.Automation.AutomationProperties.SetName(previewTiles[row, col], $"Row {row + 1}, lane {col + 1} preview: Empty");
                    System.Windows.Automation.AutomationProperties.SetItemStatus(previewTiles[row, col], "Row " + (row + 1) + ", lane " + (col + 1) + " preview: empty slot.");
                    continue;
                }
                var card = InscryptionSliderBoard.Cards[tile.Id];
                string abilities = card.Ability.Length == 0 ? "no printed sigils" : card.Ability;
                string cardName = SliderPresentation.CardName(tile.Id);
                previewCells[row, col].Text = $"{cardName}\n{card.PowerLabel}/{card.Health}" + (tile.Locked ? "\nLocked" : "");
                previewCells[row, col].Opacity = 1;
                previewCells[row, col].ToolTip = $"{cardName}: {card.PowerLabel}/{card.Health}; {abilities}";
                System.Windows.Automation.AutomationProperties.SetName(previewTiles[row, col],
                    $"Row {row + 1}, lane {col + 1} preview: {cardName}, {card.PowerLabel}/{card.Health}" + (tile.Locked ? ", locked" : ""));
                System.Windows.Automation.AutomationProperties.SetItemStatus(previewTiles[row, col],
                    $"Row {row + 1}, lane {col + 1} preview: {cardName}, {card.PowerLabel}/{card.Health}, {(tile.Locked ? "locked" : "unlocked")}; {abilities}.");
            }
        }
    }

    private void RefreshAll(string message)
    {
        RefreshEditors();
        RefreshPreview();
        explanation.Text = SliderReplay.Format(SliderReplay.Build(board));
        int filled = 0, locked = 0;
        for (int row = 0; row < InscryptionSliderBoard.Size; row++)
        {
            for (int col = 0; col < InscryptionSliderBoard.Size; col++)
            {
                var tile = board.At(row, col);
                if (tile is null)
                    continue;
                filled++;
                if (tile.Locked)
                    locked++;
            }
        }
        bool matchesStart = board.Export() == original.Export();
        boardSummary.Text = $"Board: {filled} of {InscryptionSliderBoard.Size * InscryptionSliderBoard.Size} slots filled · {locked} locked · " +
            (matchesStart ? "matches the starting layout." : "differs from the starting layout.");
        boardSummary.ToolTip = boardSummary.Text;
        WorkspacePicker.SetActionState(undoButton, undo.Count > 0, "Undo the last workshop edit (Ctrl+Z).", "No workshop edits to undo.");
        WorkspacePicker.SetActionState(resetButton, !matchesStart, "Reset the board to the starting layout.", "The board already matches the starting layout.");
        WorkspacePicker.SetActionState(clearButton, filled > 0, "Clear every slot on the board.", "The board is already empty.");
        status.Text = message;
        AutomationProperties.SetItemStatus(status, message);
        AutomationProperties.SetItemStatus(boardSummary, boardSummary.Text);
    }
}
