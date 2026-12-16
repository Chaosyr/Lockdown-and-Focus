using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

/// <summary>Optional cabinet-style board. Uses local data only; leaving the puzzle never requires a solution.</summary>
internal sealed class InscryptionSliderView : UserControl
{
    private InscryptionSliderBoard original, board;
    private readonly Stack<string> undo = new();
    private readonly Grid grid = new();
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock trace = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock description = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button up, down, undoButton;
    private int selectedRow = -1, selectedColumn = -1;
    private bool solved;
    private static string? iconDirectory;
    /// <summary>Text-only mode is an explicit session choice; the default uses the automatic cache.</summary>
    private static bool textOnlyIcons;
    /// <summary>Current validated icon snapshot.</summary>
    private SliderIconPack icons = new(textOnlyIcons ? null : iconDirectory ?? SliderIconPack.AutomaticDirectory);
    /// <summary>Lifetime of the current optional asset request.</summary>
    private CancellationTokenSource? iconFetch;
    /// <summary>Status for the automatic asset operation, independent of puzzle progress.</summary>
    private string? iconFetchStatus;
    private readonly TextBlock iconStatus = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock damagePreview = new() { TextWrapping = TextWrapping.Wrap };
    private readonly CheckBox previewEnabled = new() { Content = "Live damage preview (optional)" };
    private readonly CheckBox showNames = new() { Content = "Show card names on tiles" };
    private readonly Button copyTrace, copyLayout, nextHint;
    private readonly ProgressBar scale = new() { Minimum=0,Maximum=5,Height=10,Margin=new Thickness(0,4,0,4) };
    private readonly List<(string Path, InscryptionSliderBoard Board)> imported = new();
    private int importedIndex = -1;
    private int importGeneration;
    private readonly TextBlock sourceLabel = new() { Text = "Source: generated practice", TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock moveCount = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button previousFile, nextFile;
    /// <summary>Progressive disclosure for the current combat trace.</summary>
    private readonly Expander traceExpander = new() { Header = "Damage breakdown", IsExpanded = false, Margin = new Thickness(0, 8, 0, 4) };
    /// <summary>Continuation remains usable regardless of puzzle result.</summary>
    private readonly Button proceed;
    /// <summary>Label for advancing from this board to the next stage.</summary>
    private readonly string continuationLabel;
    /// <summary>Optional actions supplied by the calling exit flow.</summary>
    private readonly WrapPanel alternativeActions = new();

    /// <summary>Builds the cabinet and independent continuation actions.</summary>
    /// <param name="initial">Initial board snapshot.</param>
    /// <param name="verify">Next ordinary exit stage, independent of solution.</param>
    /// <param name="resume">Cancel exit.</param>
    /// <param name="emergency">Independent emergency recovery.</param>
    /// <param name="returnToPuzzle">Optional return to the previous puzzle.</param>
    /// <param name="heading">Optional stage-specific heading.</param>
    /// <param name="continuationLabel">Action label after solving or revealing the solution.</param>
    internal InscryptionSliderView(InscryptionSliderBoard initial, Action verify, Action resume, Action emergency, Action? returnToPuzzle = null,
        string heading = "Inscryption · cabinet sliders", string continuationLabel = "Continue")
    {
        this.continuationLabel = continuationLabel;
        original = initial.Copy();
        board = initial.Copy();
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = "Move sliders vertically into vacant spaces. Locked cards cannot move. The third row attacks the second row; outer rows are storage. Score at least five direct damage.", TextWrapping = TextWrapping.Wrap });
        for (int i = 0; i < 5; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
        }
        grid.ColumnDefinitions[0].Width = new GridLength(112);
        for (int column = 1; column < 5; column++)
            grid.ColumnDefinitions[column].Width = new GridLength(1, GridUnitType.Star);
        grid.Margin = new Thickness(0, 8, 0, 8);
        grid.HorizontalAlignment = HorizontalAlignment.Stretch;
        System.Windows.Automation.AutomationProperties.SetName(grid, "Four lane cabinet board");
        System.Windows.Automation.AutomationProperties.SetHelpText(grid, "Use left and right to move focus between lanes. Up and down move an unlocked selected card into an empty adjacent row.");
        body.Children.Add(grid);

        description.FontWeight = FontWeights.SemiBold;
        System.Windows.Automation.AutomationProperties.SetLiveSetting(description, System.Windows.Automation.AutomationLiveSetting.Polite);
        body.Children.Add(description);

        var boardStatus = new Grid { Margin = new Thickness(0, 2, 0, 4) };
        boardStatus.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        boardStatus.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(sourceLabel, 0);
        Grid.SetColumn(moveCount, 1);
        moveCount.Margin = new Thickness(12, 0, 0, 0);
        boardStatus.Children.Add(sourceLabel);
        boardStatus.Children.Add(moveCount);
        body.Children.Add(boardStatus);

        System.Windows.Automation.AutomationProperties.SetName(scale, "Cabinet damage scale");
        System.Windows.Automation.AutomationProperties.SetHelpText(scale, "Five direct damage solves the optional cabinet puzzle.");
        body.Children.Add(scale);

        var displayOptions = new StackPanel();
        previewEnabled.Margin = new Thickness(0, 2, 0, 2);
        showNames.Margin = new Thickness(0, 2, 0, 2);
        displayOptions.Children.Add(previewEnabled);
        displayOptions.Children.Add(showNames);
        displayOptions.Children.Add(damagePreview);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(damagePreview, System.Windows.Automation.AutomationLiveSetting.Polite);
        body.Children.Add(new Expander { Header = "Board display", Content = displayOptions, Margin = new Thickness(0, 4, 0, 4) });
        previewEnabled.Checked += (_,_) => UpdateMoves();
        previewEnabled.Unchecked += (_,_) => UpdateMoves();
        showNames.Checked += (_,_) => Render();
        showNames.Unchecked += (_,_) => Render();

        var movement = new WrapPanel();
        up = WorkspacePicker.Action(movement, "Move up", "Back", () => Move(-1));
        down = WorkspacePicker.Action(movement, "Move down", "Forward", () => Move(1));
        undoButton = WorkspacePicker.Action(movement, "Undo move", "Undo", Undo);
        body.Children.Add(new TextBlock { Text = "Move selected card", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 2) });
        body.Children.Add(movement);

        var boardActions = new WrapPanel();
        WorkspacePicker.Action(boardActions, "Ring bell / check", "Check", Check);
        WorkspacePicker.Action(boardActions, "Reset board", "Refresh", () => Load(original, "Board reset."));
        body.Children.Add(boardActions);

        var helpActions = new WrapPanel();
        nextHint = WorkspacePicker.Action(helpActions, "Hint", "Info", Hint);
        WorkspacePicker.Action(helpActions, "Show solution", "List", ShowSolution);
        body.Children.Add(new Expander { Header = "Hints & solution", Content = helpActions, Margin = new Thickness(0, 4, 0, 4) });
        var sources = new WrapPanel();
        WorkspacePicker.Action(sources, "Open .pdef…", "Open", Import);
        WorkspacePicker.Action(sources, "Open puzzle folder…", "Open", ImportFolder);
        previousFile = WorkspacePicker.Action(sources, "Previous imported puzzle", "Back", () => SelectImported(importedIndex-1));
        nextFile = WorkspacePicker.Action(sources, "Next imported puzzle", "Forward", () => SelectImported(importedIndex+1));
        copyTrace = WorkspacePicker.Action(sources, "Copy damage breakdown", "Copy", () => WorkspacePicker.CopyText(trace.Text, message => status.Text = message));
        copyLayout = WorkspacePicker.Action(sources, "Copy board layout", "Copy", () => WorkspacePicker.CopyText(board.Export(), message => status.Text = message));
        WorkspacePicker.Action(sources, "New practice board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.Practice(Random.Shared);
            importGeneration++;
            importedIndex=-1; sourceLabel.Text="Source: generated practice";
            Load(original, "New practice board.");
        });
        WorkspacePicker.Action(sources, "Fetch / retry vanilla icons", "Refresh", () =>
        {
            textOnlyIcons = false;
            iconDirectory = null;
            _ = LoadAutomaticIconsAsync(forceRetry: true);
        });
        WorkspacePicker.Action(sources, "Choose vanilla icon folder…", "Open", ChooseIcons);
        WorkspacePicker.Action(sources, "Sigil coverage…", "Info", ShowCoverage);
        WorkspacePicker.Action(sources, "Copy selected card ID", "Copy", () => { if(selectedRow>=0 && board.At(selectedRow,selectedColumn) is { } tile) WorkspacePicker.CopyText(tile.Id,message=>status.Text=message); });
        WorkspacePicker.Action(sources, "Use text labels", "Close", () =>
        {
            CancelIconFetch();
            textOnlyIcons = true;
            iconDirectory = null;
            icons = new(null);
            iconFetchStatus = "Text-only mode.";
            RefreshTileIcons();
        });
        WorkspacePicker.Action(sources, "Copy original layout", "Copy", () => WorkspacePicker.CopyText(original.Export(), message => status.Text=message));
        WorkspacePicker.Action(sources, "Paste .pdef", "Copy", PasteLayout);
        WorkspacePicker.Action(sources, "Save layout as .pdef…", "Save", SaveLayout);
        Loaded += (_, _) =>
        {
            if (!textOnlyIcons && iconDirectory is null)
                _ = LoadAutomaticIconsAsync();
        };
        Unloaded += (_, _) =>
        {
            importGeneration++;
            CancelIconFetch();
        };
        if (returnToPuzzle is not null)
            WorkspacePicker.Action(sources, "Return to previous puzzle", "Back", returnToPuzzle);
        body.Children.Add(new Expander { Header = "Puzzle tools & imports", Content = sources, Margin = new Thickness(0, 8, 0, 4) });
        body.Children.Add(alternativeActions);
        body.Children.Add(iconStatus);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(iconStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        status.Margin = new Thickness(0, 4, 0, 2);
        body.Children.Add(status);
        traceExpander.Content = trace;
        traceExpander.Visibility = Visibility.Collapsed;
        body.Children.Add(traceExpander);
        body.Children.Add(new TextBlock { Text = "Vanilla-only supported subset. Unknown or unsupported cards reject the entire file. No mod assemblies or card overrides are loaded.", TextWrapping = TextWrapping.Wrap });
        var footer = WorkspaceDialog.Actions();
        proceed = WorkspacePicker.Action(footer, "Skip puzzle & continue", "Check", verify);
        WorkspacePicker.Action(footer, "Return to task", "Back", resume).IsCancel = true;
        WorkspacePicker.Action(footer, "Emergency exit…", "Exit", emergency);
        var layout = WorkspaceDialog.Form(WorkspaceDialog.Heading(heading, "Note", "Optional local puzzle; no game installation required."), body, footer);
        WorkspacePicker.EnableActionArrows(layout);
        Content = layout;
        Render();
    }

    /// <summary>Offers an alternate puzzle without requiring the current board to be solved.</summary>
    /// <param name="show">Explicit navigation to the alternative.</param>
    internal void AddAlternativePuzzle(Action show) => WorkspacePicker.Action(alternativeActions, "Try another kind of puzzle…", "Note", show);

    /// <summary>Portrait-free card tile with stable stat, sigil and state regions.</summary>
    private FrameworkElement TileContent(SliderTile? tile, SliderCard? card)
    {
        var panel = new Grid { Margin = new Thickness(2), MinHeight = 74 };
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        if (tile is null || card is null)
        {
            var empty = new TextBlock
            {
                Text = "Empty",
                Opacity = .7,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
            Grid.SetRow(empty, 1);
            panel.Children.Add(empty);
            return panel;
        }

        var stats = new Grid { HorizontalAlignment = HorizontalAlignment.Stretch };
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var attack = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        if (int.TryParse(card.PowerLabel, out _))
            attack.Children.Add(SliderIconPack.Display(icons.Stat("Attack"), "Power", 18));
        else
            attack.Children.Add(SliderIconPack.Display(icons.Stat(card.PowerLabel), card.PowerLabel, 20));
        attack.Children.Add(new TextBlock
        {
            Text = card.PowerLabel,
            FontWeight = FontWeights.Bold,
            FontSize = 16,
            Margin = new Thickness(4, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        });
        System.Windows.Automation.AutomationProperties.SetName(attack, "Power " + card.PowerLabel);

        var health = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        health.Children.Add(SliderIconPack.Display(icons.Stat("Health"), "Health", 18));
        health.Children.Add(new TextBlock
        {
            Text = card.Health.ToString(),
            FontWeight = FontWeights.Bold,
            FontSize = 16,
            Margin = new Thickness(4, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        });
        System.Windows.Automation.AutomationProperties.SetName(health, "Health " + card.Health);

        Grid.SetColumn(attack, 0);
        Grid.SetColumn(health, 1);
        stats.Children.Add(attack);
        stats.Children.Add(health);
        Grid.SetRow(stats, 0);
        panel.Children.Add(stats);

        var sigils = new WrapPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 4, 0, 4)
        };
        string[] abilities = card.Ability.Split(", ", StringSplitOptions.RemoveEmptyEntries);
        foreach (string ability in abilities)
        {
            if (ability is not ("Ants" or "Bell" or "Mirror"))
                sigils.Children.Add(SliderIconPack.Display(icons.Ability(ability), ability, 26));
        }
        if (sigils.Children.Count == 0)
            sigils.Children.Add(new TextBlock { Text = "No combat sigil", Opacity = .6, FontSize = 10 });
        Grid.SetRow(sigils, 1);
        panel.Children.Add(sigils);

        var state = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        if (tile.Locked)
            state.Children.Add(new TextBlock { Text = "Locked", FontWeight = FontWeights.SemiBold, FontSize = 10, TextAlignment = TextAlignment.Center });
        if (showNames.IsChecked == true)
            state.Children.Add(new TextBlock { Text = tile.Id, TextWrapping = TextWrapping.Wrap, FontSize = 10, TextAlignment = TextAlignment.Center });
        Grid.SetRow(state, 2);
        panel.Children.Add(state);

        panel.ToolTip = abilities.Length == 0 ? "No printed sigils." :
            string.Join(Environment.NewLine, abilities.Select(ability => ability + ": " + InscryptionSliderBoard.SigilCoverage(ability)));
        return panel;
    }

    private void ShowCoverage()
    {
        var lines = InscryptionSliderBoard.CombatSigils.Concat(InscryptionSliderBoard.OutsidePhaseSigils).Concat(InscryptionSliderBoard.UnresolvedSigils)
            .OrderBy(name=>name,StringComparer.Ordinal).Select(name=>name+": "+InscryptionSliderBoard.SigilCoverage(name));
        trace.Text=string.Join(Environment.NewLine,lines);
        status.Text="Coverage reference: outside-phase effects are not invoked; unresolved combat abilities are not supported.";
        UpdateMoves();
    }

    /// <summary>Cancels the current optional download without blocking the board or its exit controls.</summary>
    private void CancelIconFetch()
    {
        var pending = iconFetch;
        iconFetch = null;
        pending?.Cancel();
    }

    /// <summary>Populates the cache automatically on cabinet entry, preserving selection and current focus.</summary>
    /// <param name="forceRetry">Whether the user explicitly requested another attempt.</param>
    private async Task LoadAutomaticIconsAsync(bool forceRetry = false)
    {
        CancelIconFetch();
        var request = new CancellationTokenSource();
        iconFetch = request;
        iconFetchStatus = "Fetching missing vanilla icons; the cabinet is ready to use.";
        UpdateMoves();
        try
        {
            var result = await SliderIconPack.FetchAutomaticAsync(request.Token, forceRetry);
            if (!ReferenceEquals(iconFetch, request) || !IsLoaded)
                return;
            icons = result;
            iconFetchStatus = $"{icons.Count} cached vanilla icons; unavailable assets use text.";
            RefreshTileIcons();
        }
        catch (OperationCanceledException)
        {
            // Closed view or replaced request; never repopulate a stale view.
        }
        catch (Exception)
        {
            if (ReferenceEquals(iconFetch, request) && IsLoaded)
            {
                iconFetchStatus = "Automatic icons unavailable; cached icons and text remain usable.";
                UpdateMoves();
            }
        }
        finally
        {
            if (ReferenceEquals(iconFetch, request))
                iconFetch = null;
            request.Dispose();
        }
    }

    /// <summary>Updates only the content of existing tile buttons, retaining keyboard focus and the arrangement.</summary>
    private void RefreshTileIcons()
    {
        foreach (var button in grid.Children.OfType<Button>())
        {
            int row = Grid.GetRow(button) - 1, column = Grid.GetColumn(button) - 1;
            var tile = board.At(row, column);
            button.Content = TileContent(tile, tile is null ? null : InscryptionSliderBoard.Cards[tile.Id]);
        }
        UpdateMoves();
    }

    /// <summary>Explicitly overrides the automatic cache with a local vanilla texture export.</summary>
    private void ChooseIcons()
    {
        var picker=new Microsoft.Win32.OpenFolderDialog { Title="Select locally exported vanilla Inscryption PNG textures" };
        if(picker.ShowDialog(Window.GetWindow(this))!=true) return;
        try
        {
            var candidate = new SliderIconPack(picker.FolderName);
            CancelIconFetch();
            textOnlyIcons = false;
            iconDirectory = picker.FolderName;
            icons = candidate;
            iconFetchStatus = $"{icons.Count} local override icons; missing icons use text.";
            RefreshTileIcons();
        }
        catch(Exception ex) { status.Text="Icon folder not loaded: "+ex.Message; }
    }

    private void PasteLayout()
    {
        try
        {
            var candidate=InscryptionSliderBoard.Parse(Clipboard.GetText());
            if (candidate.FindSolution() is null) throw new FormatException("No reachable solution under local rules.");
            importedIndex=-1; original=candidate; sourceLabel.Text="Source: clipboard"; Load(original,"Pasted layout.");
        }
        catch(Exception ex) { status.Text="Paste rejected; board unchanged. "+ex.Message; }
    }

    private void SaveLayout()
    {
        var picker=new Microsoft.Win32.SaveFileDialog { Filter="Slider puzzle (*.pdef)|*.pdef",DefaultExt=".pdef",AddExtension=true };
        if(picker.ShowDialog(Window.GetWindow(this))!=true) return;
        try { File.WriteAllText(picker.FileName,board.Export()); status.Text="Layout saved."; }
        catch(Exception ex) { status.Text="Save failed: "+ex.Message; }
    }

    private void Render()
    {
        grid.Children.Clear();

        void Add(UIElement element, int row, int col)
        {
            Grid.SetRow(element, row);
            Grid.SetColumn(element, col);
            grid.Children.Add(element);
        }

        string[] rowNames = { "Enemy reserve", "Enemy active", "Your attack", "Your reserve" };
        for (int col = 0; col < InscryptionSliderBoard.Size; col++)
        {
            Add(new TextBlock
            {
                Text = $"Lane {col + 1}",
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(2, 0, 2, 4)
            }, 0, col + 1);
        }

        for (int row = 0; row < InscryptionSliderBoard.Size; row++)
        {
            Add(new TextBlock
            {
                Text = rowNames[row],
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = row is 1 or 2 ? FontWeights.SemiBold : FontWeights.Normal,
                Margin = new Thickness(0, 2, 8, 2)
            }, row + 1, 0);

            for (int col = 0; col < InscryptionSliderBoard.Size; col++)
            {
                int r = row, lane = col;
                var tile = board.At(r, lane);
                var card = tile is null ? null : InscryptionSliderBoard.Cards[tile.Id];
                string label = tile is null ? "Empty" :
                    $"{(tile.Locked ? "Locked · " : "")}{tile.Id}; power {card!.PowerLabel}; health {card.Health}" +
                    (card.Ability.Length > 0 ? "; " + card.Ability : "; no printed sigils");
                bool selected = selectedRow == r && selectedColumn == lane;
                var button = new Button
                {
                    Content = TileContent(tile, card),
                    MinHeight = 96,
                    Margin = new Thickness(3),
                    Padding = new Thickness(4),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    VerticalContentAlignment = VerticalAlignment.Stretch,
                    FontWeight = selected ? FontWeights.Bold : FontWeights.Normal,
                    BorderThickness = selected ? new Thickness(2) : new Thickness(1),
                    TabIndex = r * InscryptionSliderBoard.Size + lane
                };
                if (selected)
                    button.BorderBrush = SystemColors.HighlightBrush;
                System.Windows.Automation.AutomationProperties.SetName(button, $"Row {r + 1}, lane {lane + 1}: {label}");
                System.Windows.Automation.AutomationProperties.SetHelpText(button,
                    tile?.Locked == true ? "Locked card. It cannot move." : "Select this slot. Up and Down move a legal card vertically.");
                button.ToolTip = label;
                button.Click += (_, _) =>
                {
                    selectedRow = r;
                    selectedColumn = lane;
                    RenderSelection();
                    UpdateMoves();
                };
                button.PreviewKeyDown += (_, args) =>
                {
                    if (Keyboard.Modifiers == ModifierKeys.Control && args.Key == Key.Z)
                    {
                        if (undo.Count > 0)
                            Undo();
                        args.Handled = true;
                        return;
                    }
                    if (Keyboard.Modifiers != ModifierKeys.None)
                        return;
                    if (args.Key is Key.Left or Key.Right)
                    {
                        int target = lane + (args.Key == Key.Left ? -1 : 1);
                        grid.Children.OfType<Button>().FirstOrDefault(item =>
                            Grid.GetRow(item) == r + 1 && Grid.GetColumn(item) == target + 1)?.Focus();
                        args.Handled = true;
                        return;
                    }
                    if (args.Key is Key.Home or Key.End)
                    {
                        int target = args.Key == Key.Home ? 0 : InscryptionSliderBoard.Size - 1;
                        grid.Children.OfType<Button>().FirstOrDefault(item =>
                            Grid.GetRow(item) == r + 1 && Grid.GetColumn(item) == target + 1)?.Focus();
                        args.Handled = true;
                        return;
                    }
                    if (args.Key is not (Key.Up or Key.Down))
                        return;
                    selectedRow = r;
                    selectedColumn = lane;
                    Move(args.Key == Key.Up ? -1 : 1);
                    args.Handled = true;
                };
                Add(button, r + 1, lane + 1);
            }
        }
        UpdateMoves();
    }

    /// <summary>Updates selection emphasis without rebuilding card content.</summary>
    private void RenderSelection()
    {
        foreach (var button in grid.Children.OfType<Button>())
        {
            bool selected = Grid.GetRow(button) == selectedRow + 1 && Grid.GetColumn(button) == selectedColumn + 1;
            button.FontWeight = selected ? FontWeights.Bold : FontWeights.Normal;
            button.BorderThickness = selected ? new Thickness(2) : new Thickness(1);
            button.ClearValue(BorderBrushProperty);
            if (selected)
                button.BorderBrush = SystemColors.HighlightBrush;
        }
    }

    private void UpdateMoves()
    {
        up.IsEnabled=!solved&&board.CanMove(selectedRow,selectedColumn,-1);
        down.IsEnabled=!solved&&board.CanMove(selectedRow,selectedColumn,1);
        undoButton.IsEnabled=undo.Count>0;
        copyTrace.IsEnabled=!string.IsNullOrWhiteSpace(trace.Text);
        nextHint.IsEnabled=!solved;
        iconStatus.Text = iconFetchStatus ?? (textOnlyIcons ? "Text-only mode." :
            $"{icons.Count} cached/local vanilla icons; missing icons use text.");
        if (previewEnabled.IsChecked==true) { int damage=board.Evaluate().Damage; damagePreview.Text=$"Preview: {damage}/5"; scale.Value=Math.Min(5,damage); }
        else { damagePreview.Text="Live preview off."; if (!solved) scale.Value=0; }
        moveCount.Text=$"{undo.Count} undoable board change(s)";
        previousFile.IsEnabled=importedIndex>0;
        nextFile.IsEnabled=imported.Count>0 && importedIndex<imported.Count-1;
        traceExpander.Visibility = string.IsNullOrWhiteSpace(trace.Text) ? Visibility.Collapsed : Visibility.Visible;
        if (selectedRow < 0)
        {
            description.Text = "Select a card or empty slot. Left/Right changes lane; Up/Down moves a legal card.";
        }
        else
        {
            string identity = board.At(selectedRow, selectedColumn)?.Id ?? "Empty";
            var directions = new List<string>();
            if (!solved && board.CanMove(selectedRow, selectedColumn, -1)) directions.Add("up");
            if (!solved && board.CanMove(selectedRow, selectedColumn, 1)) directions.Add("down");
            string movement = directions.Count == 0 ? "no legal vertical move" : "can move " + string.Join(" or ", directions);
            description.Text = $"Selected row {selectedRow + 1}, lane {selectedColumn + 1}: {identity} · {movement}.";
        }
    }

    private void Move(int direction)
    {
        if (solved||!board.CanMove(selectedRow,selectedColumn,direction)) return;
        importGeneration++;
        undo.Push(board.Export());
        board.Move(selectedRow,selectedColumn,direction);
        selectedRow+=direction; status.Text="Slider moved."; trace.Text=""; Render();
        var focused=grid.Children.OfType<Button>().FirstOrDefault(b=>Grid.GetRow(b)==selectedRow+1&&Grid.GetColumn(b)==selectedColumn+1);
        focused?.Focus();
    }

    private void Undo()
    {
        if (!undo.TryPop(out string? previous)) return;
        importGeneration++;
        board=InscryptionSliderBoard.Parse(previous); solved=false; proceed.Content="Skip puzzle & continue"; selectedRow=selectedColumn=-1;
        status.Text="Move undone."; trace.Text=""; Render();
    }

    private void Load(InscryptionSliderBoard source,string message)
    {
        importGeneration++;
        board=source.Copy(); undo.Clear(); solved=false; proceed.Content="Skip puzzle & continue"; selectedRow=selectedColumn=-1;
        status.Text=message; trace.Text=""; Render();
    }

    private void Check()
    {
        var result=board.Evaluate();
        solved=result.Damage>=InscryptionSliderBoard.Goal;
        proceed.Content = solved ? continuationLabel : "Skip puzzle & continue";
        status.Text=$"{result.Damage}/5 direct damage · "+(solved?"Solved! Continue whenever ready.":"Try another arrangement, or skip.");
        trace.Text=string.Join(Environment.NewLine,result.Trace);
        UpdateMoves();
        scale.Value=Math.Min(5,result.Damage);
    }

    private void Hint()
    {
        var solution=board.FindSolution();
        if (solution is null) { status.Text="No reachable solution under the supported local rules. Reset or skip."; return; }
        for (int col=0;col<4;col++)
            if (Enumerable.Range(0,4).Any(row=>board.At(row,col)!=solution.At(row,col)))
            { status.Text=$"Try adjusting lane {col+1}. Keep the third row attacking."; return; }
        status.Text="This layout already meets the goal. Ring the bell.";
    }

    private void ShowSolution()
    {
        var solution=board.FindSolution();
        if (solution is null) { status.Text="No reachable solution under the supported local rules. Reset or skip."; return; }
        importGeneration++;
        undo.Push(board.Export()); board=solution; selectedRow=selectedColumn=-1; Render(); Check();
        status.Text="Solution revealed · "+status.Text;
    }

    /// <summary>Explicit, read-only folder scan. Skips templates, reports rejected files and preserves current board when none qualify.</summary>
    private async void ImportFolder()
    {
        var picker = new Microsoft.Win32.OpenFolderDialog { Title = "Select a SliderPuzzlesAPI puzzle folder or BepInEx plugins folder" };
        if (picker.ShowDialog(Window.GetWindow(this)) != true) return;
        int generation = ++importGeneration;
        try
        {
            status.Text = "Checking puzzle files…";
            string path = picker.FolderName;
            var result = await System.Threading.Tasks.Task.Run(() =>
            {
                var accepted = new List<(string Path, InscryptionSliderBoard Board)>();
                var rejected = new List<string>();
                var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
                foreach (string file in Directory.EnumerateFiles(path, "*.pdef", options).Where(InscryptionSliderBoard.IsLoadablePath).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
                {
                    try { accepted.Add((file, InscryptionSliderBoard.LoadFile(file))); }
                    catch (Exception ex) { rejected.Add(Path.GetFileName(file) + ": " + ex.Message); }
                }
                return (accepted,rejected);
            });
            if (!IsLoaded || generation != importGeneration) return;
            if (result.accepted.Count > 0)
            {
                imported.Clear(); imported.AddRange(result.accepted); SelectImported(0);
            }
            status.Text = $"{result.accepted.Count} accepted · {result.rejected.Count} rejected. " + (result.accepted.Count==0?"Existing board unchanged.":"Use previous/next to browse.");
            trace.Text = string.Join(Environment.NewLine,result.rejected);
        }
        catch (Exception ex) { if (IsLoaded && generation == importGeneration) status.Text = "Folder import failed; existing board unchanged. " + ex.Message; }
    }

    private void SelectImported(int index)
    {
        if (index<0||index>=imported.Count) return;
        importGeneration++;
        importedIndex=index; original=imported[index].Board.Copy();
        sourceLabel.Text=$"Imported {index+1}/{imported.Count}: {Path.GetFileName(imported[index].Path)}";
        Load(original,"Imported board ready.");
    }

    private void Import()
    {
        var picker=new Microsoft.Win32.OpenFileDialog { Filter="SliderPuzzlesAPI puzzle (*.pdef)|*.pdef", CheckFileExists=true, Multiselect=false };
        if (picker.ShowDialog(Window.GetWindow(this))!=true) return;
        try
        {
            var candidate=InscryptionSliderBoard.LoadFile(picker.FileName);
            imported.Clear(); imported.Add((picker.FileName,candidate)); SelectImported(0);
        }
        catch (Exception exception) { status.Text="Import failed; existing board unchanged. "+exception.Message; }
    }
}
