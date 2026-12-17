using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Lockdown_and_Focus;

/// <summary>Standalone local editor for a four-by-four cabinet board with preview, undo, reset, validation and combat explanation.</summary>
internal sealed class CabinetWorkshopWindow : Window
{
    private const string EmptyLabel = "Empty";
    private readonly Action<InscryptionSliderBoard>? useBoard;
    private InscryptionSliderBoard original, board;
    private readonly Stack<string> undo = new();
    private readonly ComboBox[,] cardBoxes = new ComboBox[InscryptionSliderBoard.Size, InscryptionSliderBoard.Size];
    private readonly CheckBox[,] lockBoxes = new CheckBox[InscryptionSliderBoard.Size, InscryptionSliderBoard.Size];
    private readonly TextBlock[,] previewCells = new TextBlock[InscryptionSliderBoard.Size, InscryptionSliderBoard.Size];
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
        body.Children.Add(new TextBlock
        {
            Text = "Edit one slot at a time. The preview, validation and combat explanation use the same local vanilla subset as the cabinet. No mods, assemblies, wagering or compulsory play are involved.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 6)
        });

        var editor = new Grid { Margin = new Thickness(0, 0, 0, 6) };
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
                System.Windows.Automation.AutomationProperties.SetName(lockBox, $"Row {row + 1}, lane {col + 1} locked");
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

        body.Children.Add(new TextBlock { Text = "Board preview", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 2) });
        var previewSurface = new Border { BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(3), Padding = new Thickness(5), Margin = new Thickness(0, 0, 0, 6) };
        previewSurface.SetResourceReference(Border.BackgroundProperty, "WorkspaceHeaderBrush");
        previewSurface.SetResourceReference(Border.BorderBrushProperty, "WorkspaceSeparatorBrush");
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
                previewCells[row, col] = label;
                Grid.SetRow(tile, row);
                Grid.SetColumn(tile, col);
                preview.Children.Add(tile);
            }
        }
        previewSurface.Child = preview;
        body.Children.Add(previewSurface);

        body.Children.Add(new TextBlock { Text = "Combat explanation", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 2) });
        System.Windows.Automation.AutomationProperties.SetName(explanation, "Workshop combat explanation");
        explanation.SetResourceReference(TextBox.ForegroundProperty, "WorkspaceTextBrush");
        body.Children.Add(explanation);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        body.Children.Add(status);
        body.Children.Add(new TextBlock
        {
            Text = "Use Saved/Open .pdef to keep a layout locally. Unsupported or malformed files leave the current board unchanged.",
            TextWrapping = TextWrapping.Wrap,
            Opacity = .8,
            Margin = new Thickness(0, 4, 0, 0)
        });

        var footer = WorkspaceDialog.Actions();
        undoButton = WorkspacePicker.Action(footer, "Undo edit", "Undo", Undo);
        resetButton = WorkspacePicker.Action(footer, "Reset to start", "Refresh", Reset);
        clearButton = WorkspacePicker.Action(footer, "Clear board", "Delete", Clear);
        WorkspacePicker.Action(footer, "Copy layout", "Copy", () => WorkspacePicker.CopyText(board.Export(), message => status.Text = message));
        WorkspacePicker.Action(footer, "Open .pdef…", "Open", OpenFile);
        WorkspacePicker.Action(footer, "Save .pdef…", "Save", SaveFile);
        if (useBoard is not null)
            WorkspacePicker.Action(footer, "Use this board", "Check", ApplyToPuzzle);
        WorkspacePicker.Action(footer, "Close", "Close", Close).IsCancel = true;

        var layout = WorkspaceDialog.Form(
            WorkspaceDialog.Heading("Cabinet puzzle workshop", "Edit", "Optional local four-by-four slider editor; no game installation is required."),
            body, footer);
        Content = layout;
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
            return;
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
            return;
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
            return;
        try
        {
            File.WriteAllText(picker.FileName, board.Export());
            status.Text = "Layout saved locally.";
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
                    continue;
                }
                var card = InscryptionSliderBoard.Cards[tile.Id];
                string abilities = card.Ability.Length == 0 ? "no printed sigils" : card.Ability;
                previewCells[row, col].Text = $"{SliderPresentation.CardName(tile.Id)}\n{card.PowerLabel}/{card.Health}" + (tile.Locked ? "\nLocked" : "");
                previewCells[row, col].Opacity = 1;
                previewCells[row, col].ToolTip = $"{SliderPresentation.CardName(tile.Id)}: {card.PowerLabel}/{card.Health}; {abilities}";
            }
        }
    }

    private void RefreshAll(string message)
    {
        RefreshEditors();
        RefreshPreview();
        explanation.Text = SliderReplay.Format(SliderReplay.Build(board));
        undoButton.IsEnabled = undo.Count > 0;
        resetButton.IsEnabled = board.Export() != original.Export();
        clearButton.IsEnabled = board.Export() != SliderWorkshop.Empty().Export();
        status.Text = message;
    }
}
