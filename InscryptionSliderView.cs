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
    private readonly List<(string Path, InscryptionSliderBoard Board)> imported = new();
    private int importedIndex = -1;
    private int importGeneration;
    private readonly TextBlock sourceLabel = new() { Text = "Source: generated practice", TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock moveCount = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button previousFile, nextFile;

    internal InscryptionSliderView(InscryptionSliderBoard initial, Action verify, Action resume, Action emergency, Action? returnToPuzzle = null)
    {
        original = initial.Copy();
        board = initial.Copy();
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = "Move sliders vertically into vacant spaces. Locked cards cannot move. The third row attacks the second row; outer rows are storage. Score at least five direct damage.", TextWrapping = TextWrapping.Wrap });
        for (int i=0; i<5; i++) { grid.RowDefinitions.Add(new RowDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition()); }
        grid.ColumnDefinitions[0].Width = new GridLength(84);
        grid.Margin = new Thickness(0,8,0,8);
        body.Children.Add(grid);
        body.Children.Add(description);
        body.Children.Add(sourceLabel);
        body.Children.Add(moveCount);
        var moves = new WrapPanel();
        up = WorkspacePicker.Action(moves, "Move up", "Back", () => Move(-1));
        down = WorkspacePicker.Action(moves, "Move down", "Forward", () => Move(1));
        undoButton = WorkspacePicker.Action(moves, "Undo move", "Undo", Undo);
        WorkspacePicker.Action(moves, "Reset board", "Refresh", () => Load(original, "Board reset."));
        WorkspacePicker.Action(moves, "Ring bell / check", "Check", Check);
        WorkspacePicker.Action(moves, "Hint", "Info", Hint);
        WorkspacePicker.Action(moves, "Show solution", "List", ShowSolution);
        body.Children.Add(moves);
        var sources = new WrapPanel();
        WorkspacePicker.Action(sources, "Open .pdef…", "Open", Import);
        WorkspacePicker.Action(sources, "Open puzzle folder…", "Open", ImportFolder);
        previousFile = WorkspacePicker.Action(sources, "Previous imported puzzle", "Back", () => SelectImported(importedIndex-1));
        nextFile = WorkspacePicker.Action(sources, "Next imported puzzle", "Forward", () => SelectImported(importedIndex+1));
        WorkspacePicker.Action(sources, "Copy damage breakdown", "Copy", () => WorkspacePicker.CopyText(trace.Text, message => status.Text = message));
        WorkspacePicker.Action(sources, "Copy board layout", "Copy", () => WorkspacePicker.CopyText(board.Export(), message => status.Text = message));
        WorkspacePicker.Action(sources, "New practice board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.Practice(Random.Shared);
            importGeneration++;
            importedIndex=-1; sourceLabel.Text="Source: generated practice";
            Load(original, "New practice board.");
        });
        Unloaded += (_, _) => importGeneration++;
        if (returnToPuzzle is not null)
            WorkspacePicker.Action(sources, "Return to previous puzzle", "Back", returnToPuzzle);
        body.Children.Add(sources);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        body.Children.Add(status); body.Children.Add(trace);
        body.Children.Add(new TextBlock { Text = "Vanilla-only supported subset. Unknown or unsupported cards reject the entire file. No mod assemblies or card overrides are loaded.", TextWrapping = TextWrapping.Wrap });
        var footer = WorkspaceDialog.Actions();
        WorkspacePicker.Action(footer, "Skip puzzle & continue", "Check", verify);
        WorkspacePicker.Action(footer, "Return to task", "Back", resume).IsCancel = true;
        WorkspacePicker.Action(footer, "Emergency exit…", "Exit", emergency);
        var layout = WorkspaceDialog.Form(WorkspaceDialog.Heading("Inscryption · cabinet sliders", "Note", "Optional local puzzle; no game installation required."), body, footer);
        WorkspacePicker.EnableActionArrows(layout);
        Content = layout;
        Render();
    }

    private void Render()
    {
        grid.Children.Clear();
        void Add(UIElement element,int row,int col) { Grid.SetRow(element,row); Grid.SetColumn(element,col); grid.Children.Add(element); }
        string[] rowNames = { "Enemy reserve", "Enemy active", "Your attack", "Your reserve" };
        for (int col=0; col<4; col++) Add(new TextBlock { Text=$"Lane {col+1}", TextAlignment=TextAlignment.Center },0,col+1);
        for (int row=0; row<4; row++)
        {
            Add(new TextBlock { Text=rowNames[row], TextWrapping=TextWrapping.Wrap, VerticalAlignment=VerticalAlignment.Center },row+1,0);
            for (int col=0; col<4; col++)
            {
                int r=row,c=col;
                var tile=board.At(r,c);
                var card=tile is null ? null : InscryptionSliderBoard.Cards[tile.Id];
                string label=tile is null ? "Empty" : $"{(tile.Locked?"Locked · ":"")}{tile.Id}\n{card!.PowerLabel}/{card.Health}" + (card.Ability.Length>0?"\n"+card.Ability:"");
                var button=new Button { Content=new TextBlock { Text=label, TextWrapping=TextWrapping.Wrap, TextAlignment=TextAlignment.Center },
                    MinHeight=60, Margin=new Thickness(2), Padding=new Thickness(3), FontWeight=selectedRow==r&&selectedColumn==c?FontWeights.Bold:FontWeights.Normal,
                    ToolTip=label };
                System.Windows.Automation.AutomationProperties.SetName(button,$"Row {r+1}, lane {c+1}: {label}");
                button.Click += (_,_) => { selectedRow=r; selectedColumn=c; foreach (var cell in grid.Children.OfType<Button>()) cell.FontWeight = ReferenceEquals(cell,button) ? FontWeights.Bold : FontWeights.Normal; UpdateMoves(); };
                button.PreviewKeyDown += (_,args) =>
                {
                    if (Keyboard.Modifiers != ModifierKeys.None) return;
                    if (args.Key is Key.Left or Key.Right)
                    {
                        int target=c+(args.Key==Key.Left?-1:1);
                        grid.Children.OfType<Button>().FirstOrDefault(item=>Grid.GetRow(item)==r+1&&Grid.GetColumn(item)==target+1)?.Focus();
                        args.Handled=true; return;
                    }
                    if (args.Key is not (Key.Up or Key.Down)) return;
                    selectedRow=r; selectedColumn=c; Move(args.Key==Key.Up?-1:1); args.Handled=true;
                };
                Add(button,r+1,c+1);
            }
        }
        UpdateMoves();
    }

    private void UpdateMoves()
    {
        up.IsEnabled=!solved&&board.CanMove(selectedRow,selectedColumn,-1);
        down.IsEnabled=!solved&&board.CanMove(selectedRow,selectedColumn,1);
        undoButton.IsEnabled=undo.Count>0;
        moveCount.Text=$"{undo.Count} undoable board change(s)";
        previousFile.IsEnabled=importedIndex>0;
        nextFile.IsEnabled=imported.Count>0 && importedIndex<imported.Count-1;
        description.Text=selectedRow<0?"Select a slider to move it, or use Up/Down while it is focused.":
            $"Selected row {selectedRow+1}, lane {selectedColumn+1}: {board.At(selectedRow,selectedColumn)?.Id ?? "Empty"}";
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
        board=InscryptionSliderBoard.Parse(previous); solved=false; selectedRow=selectedColumn=-1;
        status.Text="Move undone."; trace.Text=""; Render();
    }

    private void Load(InscryptionSliderBoard source,string message)
    {
        importGeneration++;
        board=source.Copy(); undo.Clear(); solved=false; selectedRow=selectedColumn=-1;
        status.Text=message; trace.Text=""; Render();
    }

    private void Check()
    {
        var result=board.Evaluate();
        solved=result.Damage>=InscryptionSliderBoard.Goal;
        status.Text=$"{result.Damage}/5 direct damage · "+(solved?"Solved! Continue whenever ready.":"Try another arrangement, or skip.");
        trace.Text=string.Join(Environment.NewLine,result.Trace);
        UpdateMoves();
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
