using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace Lockdown_and_Focus;

/// <summary>Optional cabinet-style board with an Act 2 inspired tray, presentation controls, replay and workshop access. Uses local data only; leaving the puzzle never requires a solution.</summary>
internal sealed class InscryptionSliderView : UserControl
{
    private InscryptionSliderBoard original, board;
    private readonly Stack<string> undo = new();
    private readonly Grid grid = new();
    private readonly Border boardSurface = new();
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock trace = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock description = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button up, down, undoButton;
    private int selectedRow = -1, selectedColumn = -1;
    private bool solved;
    private int? parMoves;
    private static string? iconDirectory;
    /// <summary>Text-only mode is an explicit session choice; the default uses the automatic cache.</summary>
    private static bool textOnlyIcons;
    /// <summary>Session-local presentation choices shared by cabinet views. They never change rules, storage or recovery.</summary>
    private static SliderPresentationSettings presentation = new();
    /// <summary>Current validated icon snapshot.</summary>
    private SliderIconPack icons = new(textOnlyIcons ? null : iconDirectory ?? SliderIconPack.AutomaticDirectory);
    /// <summary>Lifetime of the current optional asset request.</summary>
    private CancellationTokenSource? iconFetch;
    /// <summary>Status for the automatic asset operation, independent of puzzle progress.</summary>
    private string? iconFetchStatus;
    private readonly TextBlock iconStatus = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock damagePreview = new() { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
    private readonly CheckBox previewEnabled = new() { Content = "Live damage preview (optional)" };
    private readonly CheckBox showNames = new() { Content = "Show card names on tiles" };
    private readonly CheckBox reduceMotion = new() { Content = "Reduce motion (disable slide animation)" };
    private readonly CheckBox highContrastBoard = new() { Content = "High-contrast board (Windows system colors)" };
    private readonly ComboBox scaleBox = new();
    private readonly ComboBox sigilBox = new();
    private readonly ComboBox motionBox = new();
    private readonly Expander displayExpander = new() { IsExpanded = false, Margin = new Thickness(0, 4, 0, 4) };
    private readonly Button copyTrace, copyLayout, nextHint;
    private readonly ProgressBar scale = new() { Minimum = 0, Maximum = 5, Height = 8, Margin = new Thickness(0, 2, 0, 2) };
    private readonly List<(string Path, InscryptionSliderBoard Board)> imported = new();
    private int importedIndex = -1;
    private int importGeneration;
    private readonly TextBlock sourceLabel = new() { Text = "Source: generated planning board", TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock moveCount = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button previousFile, nextFile;
    /// <summary>Progressive disclosure for the current combat trace.</summary>
    private readonly Expander traceExpander = new() { Header = "Damage breakdown", IsExpanded = false, Margin = new Thickness(0, 8, 0, 4) };
    /// <summary>Progressive disclosure for step-by-step explanation.</summary>
    private readonly Expander replayExpander = new() { Header = "Combat replay & explanation", IsExpanded = false, Margin = new Thickness(0, 4, 0, 4) };
    private readonly TextBlock replayStepLabel = new() { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 2) };
    private readonly TextBlock replayTitle = new() { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
    private readonly TextBlock replayDetail = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 4) };
    private readonly Button replayPrevious, replayNext, replayCopy;
    private IReadOnlyList<SliderReplayStep> replaySteps = Array.Empty<SliderReplayStep>();
    private int replayIndex;
    private int pendingMoveRow = -1, pendingMoveColumn = -1, pendingMoveDirection;
    /// <summary>Continuation remains usable regardless of puzzle result.</summary>
    private readonly Button proceed;
    /// <summary>Label for advancing from this board to the next stage.</summary>
    private readonly string continuationLabel;
    /// <summary>Optional callback that applies workspace announcement verbosity before a local live-region event.</summary>
    private readonly Func<StatusAnnouncementKind, string, bool>? announce;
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
    /// <param name="announce">Optional callback that applies workspace announcement verbosity before a local live-region event.</param>
    /// <param name="practiceMode">True inside the standalone puzzle studio; removes exit-session actions and keeps practice voluntary.</param>
    internal InscryptionSliderView(InscryptionSliderBoard initial, Action verify, Action resume, Action emergency, Action? returnToPuzzle = null,
        string heading = "Inscryption · cabinet sliders", string continuationLabel = "Continue", Func<StatusAnnouncementKind, string, bool>? announce = null,
        bool practiceMode = false)
    {
        this.continuationLabel = continuationLabel;
        this.announce = announce;
        original = initial.Copy();
        board = initial.Copy();
        var body = new StackPanel();
        body.Children.Add(new TextBlock
        {
            Text = "Slide cards vertically into empty slots. Locked cards cannot move. Row 2 is enemy active; row 3 attacks it, and lanes resolve left to right. Planning boards need at least ten moves in the shortest plan and several stages: plan all four lanes, use Airborne cards through blockers or past decoys, clear unlocked defenders first and free temporary space before ringing the bell for five direct damage. Expert boards add buried reserves behind zero-power blockers; they need at least fourteen moves and careful order in every lane. Master boards bury all four attackers behind zero-power blockers; they need sixteen moves, with every lane required and both blockers and attackers moved in careful order. Tactician boards combine three buried lanes with one guarded Airborne lane; they need fifteen moves and require moving two zero-power blockers and then an Airborne attacker past them. Conductor boards bury an edge Leader above a blocker with three one-power allies in other buried lanes; the Leader must reach the attack row so its neighbor gains one power, or the total stays below five. Echo boards bury a Mantis in an internal lane; its Bifurcated Strike hits both neighboring lanes, so its own lane adds no direct hit and every neighboring blocker must clear for the total to reach five. Relay boards combine an internal bifurcated Mantis, two one-power allies and an edge SquidBell whose Bell power equals its distance from the far edge; the printed attack values total three, but Bell's edge power of one and Mantis's two cross-lane hits bring the fully cleared total to five, so every buried lane must move. Trident boards bury a MantisGod on an edge lane with three one-power allies; its Trifurcated Strike hits its own lane and the adjacent lane for two total, and the three allies add three more for five, so every buried lane must move. Click a card's middle to select it, or click its upper or lower edge to slide it directly.",
            TextWrapping = TextWrapping.Wrap
        });
        for (int i = 0; i < 5; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
        }
        grid.ColumnDefinitions[0].Width = new GridLength(88);
        for (int column = 1; column < 5; column++)
            grid.ColumnDefinitions[column].Width = new GridLength(1, GridUnitType.Star);
        grid.Margin = new Thickness(4);
        grid.HorizontalAlignment = HorizontalAlignment.Stretch;
        System.Windows.Automation.AutomationProperties.SetName(grid, "Four lane cabinet board");
        System.Windows.Automation.AutomationProperties.SetHelpText(grid, "Use left and right to move focus between lanes. Up and down slide the focused card into an empty adjacent row. Click the middle of a card to select it, or its upper and lower edge to slide it directly.");
        boardSurface.Child = grid;
        boardSurface.Margin = new Thickness(0, 8, 0, 6);
        boardSurface.Padding = new Thickness(6);
        boardSurface.CornerRadius = new CornerRadius(3);
        body.Children.Add(boardSurface);

        description.FontWeight = FontWeights.SemiBold;
        description.Margin = new Thickness(0, 2, 0, 4);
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

        var damageStrip = new Grid { Margin = new Thickness(0, 2, 0, 4) };
        damageStrip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        damageStrip.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(scale, 0);
        Grid.SetColumn(damagePreview, 1);
        System.Windows.Automation.AutomationProperties.SetName(scale, "Cabinet damage scale");
        System.Windows.Automation.AutomationProperties.SetHelpText(scale, "Five direct damage solves the optional cabinet puzzle.");
        System.Windows.Automation.AutomationProperties.SetLiveSetting(damagePreview, System.Windows.Automation.AutomationLiveSetting.Polite);
        damageStrip.Children.Add(scale);
        damageStrip.Children.Add(damagePreview);
        body.Children.Add(damageStrip);

        var movement = new WrapPanel();
        up = WorkspacePicker.Action(movement, "Move up", "Back", () => Move(-1));
        down = WorkspacePicker.Action(movement, "Move down", "Forward", () => Move(1));
        undoButton = WorkspacePicker.Action(movement, "Undo move", "Undo", Undo);
        up.ToolTip = "Slide the selected card up into an empty adjacent slot (Up arrow).";
        down.ToolTip = "Slide the selected card down into an empty adjacent slot (Down arrow).";
        undoButton.ToolTip = "Undo the last board change (Ctrl+Z).";
        body.Children.Add(new TextBlock { Text = "Move selected card", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 2) });
        body.Children.Add(movement);

        var boardActions = new WrapPanel();
        var checkButton = WorkspacePicker.Action(boardActions, "Ring bell / check", "Bell", Check);
        checkButton.ToolTip = "Resolve the current arrangement using the local model and show direct damage.";
        var resetButton = WorkspacePicker.Action(boardActions, "Reset board", "Refresh", () => Load(original, "Board reset."));
        resetButton.ToolTip = "Return to the starting board for this puzzle.";
        nextHint = WorkspacePicker.Action(boardActions, "Hint", "Info", Hint);
        nextHint.ToolTip = "Show a lane-focused planning hint with the shortest remaining move count, without revealing the solution arrangement.";
        body.Children.Add(boardActions);

        previewEnabled.IsChecked = presentation.LivePreview;
        showNames.IsChecked = presentation.ShowNames;
        reduceMotion.IsChecked = presentation.ReduceMotion;
        highContrastBoard.IsChecked = presentation.HighContrastBoard;
        previewEnabled.Margin = new Thickness(0, 2, 0, 2);
        showNames.Margin = new Thickness(0, 2, 0, 2);
        reduceMotion.Margin = new Thickness(0, 2, 0, 2);
        highContrastBoard.Margin = new Thickness(0, 2, 0, 2);
        scaleBox.ItemsSource = new[] { "Compact tiles", "Standard tiles", "Large tiles" };
        scaleBox.SelectedIndex = presentation.TileScale switch { SliderTileScale.Compact => 0, SliderTileScale.Large => 2, _ => 1 };
        sigilBox.ItemsSource = new[] { "Symbol sigils (local icons, text fallback)", "Text sigils" };
        sigilBox.SelectedIndex = presentation.Sigils == SliderSigilDisplay.Text ? 1 : 0;
        motionBox.ItemsSource = new[] { "Slow motion", "Normal motion", "Fast motion", "Motion off" };
        motionBox.SelectedIndex = presentation.Motion switch { SliderMotionSpeed.Slow => 0, SliderMotionSpeed.Fast => 2, SliderMotionSpeed.Off => 3, _ => 1 };
        System.Windows.Automation.AutomationProperties.SetName(scaleBox, "Tile scale");
        System.Windows.Automation.AutomationProperties.SetName(sigilBox, "Sigil display");
        System.Windows.Automation.AutomationProperties.SetName(motionBox, "Action animation speed");
        System.Windows.Automation.AutomationProperties.SetHelpText(scaleBox, "Change the independent cabinet tile height without changing workspace zoom or font size.");
        System.Windows.Automation.AutomationProperties.SetHelpText(sigilBox, "Choose symbolic local icons with text fallback, or always show printed sigil names.");
        System.Windows.Automation.AutomationProperties.SetHelpText(motionBox, "Choose slide animation speed after a legal move. Motion never changes combat rules.");
        scaleBox.MinWidth = 170;
        sigilBox.MinWidth = 210;
        motionBox.MinWidth = 150;
        var displayOptions = new StackPanel();
        AddLabeledOption(displayOptions, "Tile scale", scaleBox);
        AddLabeledOption(displayOptions, "Sigils", sigilBox);
        AddLabeledOption(displayOptions, "Action animation", motionBox);
        displayOptions.Children.Add(reduceMotion);
        displayOptions.Children.Add(highContrastBoard);
        displayOptions.Children.Add(previewEnabled);
        displayOptions.Children.Add(showNames);
        displayExpander.Content = displayOptions;
        body.Children.Add(displayExpander);
        scaleBox.SelectionChanged += (_, _) =>
        {
            if (scaleBox.SelectedIndex < 0) return;
            presentation = presentation with { TileScale = scaleBox.SelectedIndex switch { 0 => SliderTileScale.Compact, 2 => SliderTileScale.Large, _ => SliderTileScale.Standard } };
            OnPresentationChanged(rebuildBoard: true);
        };
        sigilBox.SelectionChanged += (_, _) =>
        {
            if (sigilBox.SelectedIndex < 0) return;
            presentation = presentation with { Sigils = sigilBox.SelectedIndex == 1 ? SliderSigilDisplay.Text : SliderSigilDisplay.Symbols };
            OnPresentationChanged(rebuildBoard: true);
        };
        motionBox.SelectionChanged += (_, _) =>
        {
            if (motionBox.SelectedIndex < 0) return;
            presentation = presentation with { Motion = motionBox.SelectedIndex switch { 0 => SliderMotionSpeed.Slow, 2 => SliderMotionSpeed.Fast, 3 => SliderMotionSpeed.Off, _ => SliderMotionSpeed.Normal } };
            OnPresentationChanged(rebuildBoard: false);
        };
        reduceMotion.Checked += (_, _) => { presentation = presentation with { ReduceMotion = true }; OnPresentationChanged(rebuildBoard: false); };
        reduceMotion.Unchecked += (_, _) => { presentation = presentation with { ReduceMotion = false }; OnPresentationChanged(rebuildBoard: false); };
        highContrastBoard.Checked += (_, _) => { presentation = presentation with { HighContrastBoard = true }; OnPresentationChanged(rebuildBoard: true); };
        highContrastBoard.Unchecked += (_, _) => { presentation = presentation with { HighContrastBoard = false }; OnPresentationChanged(rebuildBoard: true); };
        previewEnabled.Checked += (_, _) => { presentation = presentation with { LivePreview = true }; OnPresentationChanged(rebuildBoard: false); };
        previewEnabled.Unchecked += (_, _) => { presentation = presentation with { LivePreview = false }; OnPresentationChanged(rebuildBoard: false); };
        showNames.Checked += (_, _) => { presentation = presentation with { ShowNames = true }; OnPresentationChanged(rebuildBoard: true); };
        showNames.Unchecked += (_, _) => { presentation = presentation with { ShowNames = false }; OnPresentationChanged(rebuildBoard: true); };

        var replayPanel = new StackPanel();
        replayPanel.Children.Add(new TextBlock
        {
            Text = "Step through the board using the same deterministic model as Ring bell / check. Recognized outside-phase sigils are listed but not simulated; unsupported cards are rejected at import.",
            TextWrapping = TextWrapping.Wrap,
            Opacity = .85
        });
        var replayActions = new WrapPanel();
        replayPrevious = WorkspacePicker.Action(replayActions, "Previous step", "Back", () => StepReplay(-1));
        replayNext = WorkspacePicker.Action(replayActions, "Next step", "Forward", () => StepReplay(1));
        replayCopy = WorkspacePicker.Action(replayActions, "Copy explanation", "Copy", () =>
        {
            if (replaySteps.Count == 0) return;
            WorkspacePicker.CopyText(SliderReplay.Format(replaySteps), message => status.Text = message);
        });
        System.Windows.Automation.AutomationProperties.SetLiveSetting(replayDetail, System.Windows.Automation.AutomationLiveSetting.Polite);
        replayPanel.Children.Add(replayStepLabel);
        replayPanel.Children.Add(replayTitle);
        replayPanel.Children.Add(replayDetail);
        replayPanel.Children.Add(replayActions);
        replayExpander.Content = replayPanel;
        body.Children.Add(replayExpander);

        var helpActions = new WrapPanel();
        WorkspacePicker.Action(helpActions, "Show solution", "List", ShowSolution);
        body.Children.Add(new Expander { Header = "Hints & solution", Content = helpActions, IsExpanded = false, Margin = new Thickness(0, 4, 0, 4) });

        var sources = new WrapPanel();
        WorkspacePicker.Action(sources, "Open cabinet workshop…", "Edit", OpenWorkshop);
        WorkspacePicker.Action(sources, "Open .pdef…", "Open", Import);
        WorkspacePicker.Action(sources, "Open puzzle folder…", "Open", ImportFolder);
        previousFile = WorkspacePicker.Action(sources, "Previous imported puzzle", "Back", () => SelectImported(importedIndex - 1));
        nextFile = WorkspacePicker.Action(sources, "Next imported puzzle", "Forward", () => SelectImported(importedIndex + 1));
        copyTrace = WorkspacePicker.Action(sources, "Copy damage breakdown", "Copy", () => WorkspacePicker.CopyText(trace.Text, message => status.Text = message));
        copyLayout = WorkspacePicker.Action(sources, "Copy board layout", "Copy", () => WorkspacePicker.CopyText(board.Export(), message => status.Text = message));
        WorkspacePicker.Action(sources, "New practice board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.Practice(Random.Shared);
            importGeneration++;
            importedIndex = -1; sourceLabel.Text = "Source: generated planning board";
            Load(original, "New practice board.");
        });
        var expertAction = WorkspacePicker.Action(sources, "New expert board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.ExpertPractice(Random.Shared);
            importGeneration++;
            importedIndex = -1; sourceLabel.Text = "Source: expert planning board";
            Load(original, "New expert board: at least fourteen planned moves.");
        });
        expertAction.ToolTip = "Generate a new complex board with buried reserves and zero-power blockers; its shortest plan needs at least fourteen moves and all four lanes.";
        System.Windows.Automation.AutomationProperties.SetHelpText(expertAction, "Generate a new expert planning board whose shortest solution needs at least fourteen moves and uses all four lanes.");
        var masterAction = WorkspacePicker.Action(sources, "New master board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.MasterPractice(Random.Shared);
            importGeneration++;
            importedIndex = -1; sourceLabel.Text = "Source: master planning board";
            Load(original, "New master board: sixteen planned moves across four buried lanes.");
        });
        masterAction.ToolTip = "Generate a new complex board with all four attackers buried behind zero-power blockers; its shortest plan needs sixteen moves and every lane is required.";
        System.Windows.Automation.AutomationProperties.SetHelpText(masterAction, "Generate a new master planning board whose shortest solution needs sixteen moves, uses all four lanes and buries every attacker behind a zero-power blocker.");
        var tacticianAction = WorkspacePicker.Action(sources, "New tactician board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.TacticianPractice(Random.Shared);
            importGeneration++;
            importedIndex = -1; sourceLabel.Text = "Source: tactician planning board";
            Load(original, "New tactician board: fifteen planned moves with one guarded Airborne lane.");
        });
        tacticianAction.ToolTip = "Generate a new complex board with three buried lanes and one guarded Airborne lane; its shortest plan needs fifteen moves and every lane is required.";
        System.Windows.Automation.AutomationProperties.SetHelpText(tacticianAction, "Generate a new tactician planning board whose shortest solution needs fifteen moves, uses all four lanes and requires a guarded Airborne attacker past two zero-power blockers.");
        var conductorAction = WorkspacePicker.Action(sources, "New conductor board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.ConductorPractice(Random.Shared);
            importGeneration++;
            importedIndex = -1; sourceLabel.Text = "Source: conductor planning board";
            Load(original, "New conductor board: sixteen planned moves with an edge Leader supporting its neighbor.");
        });
        conductorAction.ToolTip = "Generate a new complex board with an edge Leader and three one-power allies buried behind zero-power blockers; its shortest plan needs sixteen moves and every lane is required.";
        System.Windows.Automation.AutomationProperties.SetHelpText(conductorAction, "Generate a new conductor planning board whose shortest solution needs sixteen moves, uses all four lanes and requires reaching the attack row with an edge Leader adjacent to a one-power ally.");
        var echoAction = WorkspacePicker.Action(sources, "New echo board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.EchoPractice(Random.Shared);
            importGeneration++;
            importedIndex = -1; sourceLabel.Text = "Source: echo planning board";
            Load(original, "New echo board: sixteen planned moves with an internal bifurcated-strike lane.");
        });
        echoAction.ToolTip = "Generate a new complex board with an internal Mantis whose Bifurcated Strike hits neighboring lanes, plus three buried one-power allies; its shortest plan needs sixteen moves and every lane is required.";
        System.Windows.Automation.AutomationProperties.SetHelpText(echoAction, "Generate a new echo planning board whose shortest solution needs sixteen moves, uses all four lanes and requires a bifurcated Mantis in an internal lane to hit both neighbors.");
        var relayAction = WorkspacePicker.Action(sources, "New relay board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.RelayPractice(Random.Shared);
            importGeneration++;
            importedIndex = -1; sourceLabel.Text = "Source: relay planning board";
            Load(original, "New relay board: sixteen planned moves with a bifurcated Mantis, an edge Bell and two allies.");
        });
        relayAction.ToolTip = "Generate a new complex board combining an internal Mantis, two buried one-power allies and an edge SquidBell whose Bell power is one; its shortest plan needs sixteen moves and every lane is required.";
        System.Windows.Automation.AutomationProperties.SetHelpText(relayAction, "Generate a new relay planning board whose shortest solution needs sixteen moves, uses all four lanes and combines a bifurcated Mantis in an internal lane with an edge Bell and two allies.");
        var tridentAction = WorkspacePicker.Action(sources, "New trident board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.TridentPractice(Random.Shared);
            importGeneration++;
            importedIndex = -1; sourceLabel.Text = "Source: trident planning board";
            Load(original, "New trident board: sixteen planned moves with an edge MantisGod and three buried allies.");
        });
        tridentAction.ToolTip = "Generate a new complex board with an edge MantisGod whose Trifurcated Strike hits its own and adjacent lanes, plus three buried one-power allies; its shortest plan needs sixteen moves and every lane is required.";
        System.Windows.Automation.AutomationProperties.SetHelpText(tridentAction, "Generate a new trident planning board whose shortest solution needs sixteen moves, uses all four lanes and requires an edge Trifurcated Strike MantisGod plus three one-power allies.");
        var circuitAction = WorkspacePicker.Action(sources, "New circuit board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.CircuitPractice(Random.Shared);
            importGeneration++;
            importedIndex = -1; sourceLabel.Text = "Source: circuit planning board";
            Load(original, "New circuit board: sixteen planned moves with linked conduits powering an internal Bell.");
        });
        circuitAction.ToolTip = "Generate a new complex board with two or three buried conduits, an internal SquidBell and one buried ally; its shortest plan needs sixteen moves and every lane is required because both conduit endpoints and the AttackConduit boost must reach the attack row.";
        System.Windows.Automation.AutomationProperties.SetHelpText(circuitAction, "Generate a new circuit planning board whose shortest solution needs sixteen moves, uses all four lanes, places two conduit endpoints on the attack row and powers an internal Bell with an AttackConduit plus the remaining card for exactly five damage.");
        var chimeAction = WorkspacePicker.Action(sources, "New chime board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.ChimePractice(Random.Shared);
            importGeneration++;
            importedIndex = -1; sourceLabel.Text = "Source: chime planning board";
            Load(original, "New chime board: sixteen planned moves with two one-power allies and two Bells.");
        });
        chimeAction.ToolTip = "Generate a new complex board with four buried lanes: two one-power allies and two SquidBells whose lane powers are two and one; its shortest plan needs sixteen moves and every lane is required.";
        System.Windows.Automation.AutomationProperties.SetHelpText(chimeAction, "Generate a new chime planning board whose shortest solution needs sixteen moves, uses all four lanes and combines two one-power allies with two Bells worth two and one for exactly five damage.");
        var wingAction = WorkspacePicker.Action(sources, "New wing board", "Refresh", () =>
        {
            original = InscryptionSliderBoard.WingPractice(Random.Shared);
            importGeneration++;
            importedIndex = -1; sourceLabel.Text = "Source: wing planning board";
            Load(original, "New wing board: sixteen planned moves with opposite edge strikers and two middle allies.");
        });
        wingAction.ToolTip = "Generate a new complex board with four buried lanes: one edge Bifurcated Mantis, the opposite edge Trifurcated Strike MantisGod and two middle one-power allies; its shortest plan needs sixteen moves and every card is required.";
        System.Windows.Automation.AutomationProperties.SetHelpText(wingAction, "Generate a new wing planning board whose shortest solution needs sixteen moves, uses all four lanes and combines opposite edge Bifurcated and Trifurcated strikers with two middle allies for exactly five damage.");
        WorkspacePicker.Action(sources, "Fetch / retry vanilla icons", "Refresh", () =>
        {
            textOnlyIcons = false;
            iconDirectory = null;
            _ = LoadAutomaticIconsAsync(forceRetry: true);
        });
        WorkspacePicker.Action(sources, "Choose vanilla icon folder…", "Open", ChooseIcons);
        WorkspacePicker.Action(sources, "Sigil coverage…", "Info", ShowCoverage);
        WorkspacePicker.Action(sources, "Copy selected card ID", "Copy", () => { if (selectedRow >= 0 && board.At(selectedRow, selectedColumn) is { } tile) WorkspacePicker.CopyText(tile.Id, message => status.Text = message); });
        WorkspacePicker.Action(sources, "Use text labels", "Close", () =>
        {
            CancelIconFetch();
            textOnlyIcons = true;
            iconDirectory = null;
            icons = new(null);
            iconFetchStatus = "Text-only mode.";
            RefreshTileIcons();
        });
        WorkspacePicker.Action(sources, "Copy original layout", "Copy", () => WorkspacePicker.CopyText(original.Export(), message => status.Text = message));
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
        if (returnToPuzzle is not null && !practiceMode)
            WorkspacePicker.Action(sources, "Return to previous puzzle", "Back", returnToPuzzle);
        if (!practiceMode)
            WorkspacePicker.Action(sources, "Puzzle collection & rulebook…", "Note", () => PuzzleStudioWindow.OpenStandalone(Window.GetWindow(this)));
        body.Children.Add(new Expander { Header = "Puzzle tools & imports", Content = sources, IsExpanded = false, Margin = new Thickness(0, 8, 0, 4) });
        body.Children.Add(alternativeActions);
        body.Children.Add(iconStatus);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(iconStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
        status.Margin = new Thickness(0, 4, 0, 2);
        body.Children.Add(status);
        traceExpander.Content = trace;
        traceExpander.Visibility = Visibility.Collapsed;
        body.Children.Add(traceExpander);
        body.Children.Add(new TextBlock { Text = "Local vanilla-only subset. Unknown or unsupported cards reject the entire file. No mod assemblies, wagering or card overrides are loaded.", TextWrapping = TextWrapping.Wrap });
        var footer = WorkspaceDialog.Actions();
        proceed = WorkspacePicker.Action(footer, practiceMode ? "Next practice board" : "Skip puzzle & continue", "Check", verify);
        if (practiceMode && returnToPuzzle is not null)
            WorkspacePicker.Action(footer, "Back to collection", "Back", returnToPuzzle);
        if (!practiceMode)
        {
            WorkspacePicker.Action(footer, "Return to task", "Back", resume).IsCancel = true;
            WorkspacePicker.Action(footer, "Emergency exit…", "Exit", emergency);
        }
        var layout = WorkspaceDialog.Form(WorkspaceDialog.Heading(heading, "Note", "Optional local puzzle; no game installation required."), body, footer);
        WorkspacePicker.EnableActionArrows(layout);
        Content = layout;
        Render();
    }

    /// <summary>Offers an alternate puzzle without requiring the current board to be solved.</summary>
    /// <param name="show">Explicit navigation to the alternative.</param>
    internal void AddAlternativePuzzle(Action show) => WorkspacePicker.Action(alternativeActions, "Try another kind of puzzle…", "Note", show);

    /// <summary>Adds a labeled option row while preserving native control behavior and keyboard focus.</summary>
    private static void AddLabeledOption(StackPanel parent, string label, FrameworkElement control)
    {
        var row = new Grid { Margin = new Thickness(0, 2, 0, 1) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(132) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var text = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        Grid.SetColumn(text, 0);
        Grid.SetColumn(control, 1);
        row.Children.Add(text);
        row.Children.Add(control);
        parent.Children.Add(row);
    }

    private bool BoardHighContrast => presentation.HighContrastBoard || SystemParameters.HighContrast;

    private void SetDynamicBrush(FrameworkElement element, DependencyProperty property, string resourceKey, Brush systemBrush)
    {
        element.ClearValue(property);
        if (BoardHighContrast)
            element.SetValue(property, systemBrush);
        else
            element.SetResourceReference(property, resourceKey);
    }

    private void SetBoardText(TextBlock text, bool accent = false)
    {
        text.ClearValue(TextBlock.ForegroundProperty);
        if (BoardHighContrast)
            text.Foreground = SystemColors.WindowTextBrush;
        else
            text.SetResourceReference(TextBlock.ForegroundProperty, accent ? "WorkspaceConfigurationBrush" : "WorkspaceTextBrush");
    }

    private void ApplyBoardSurfaceAppearance()
    {
        SetDynamicBrush(boardSurface, Border.BackgroundProperty, "WorkspaceHeaderBrush", SystemColors.ControlBrush);
        SetDynamicBrush(boardSurface, Border.BorderBrushProperty, "WorkspaceSeparatorBrush", SystemColors.ControlTextBrush);
        boardSurface.BorderThickness = new Thickness(BoardHighContrast ? 3 : 2);
        scale.ClearValue(Control.ForegroundProperty);
        if (BoardHighContrast)
            scale.Foreground = SystemColors.HighlightBrush;
        else
            scale.SetResourceReference(Control.ForegroundProperty, "WorkspaceConfigurationBrush");
    }

    private void OnPresentationChanged(bool rebuildBoard)
    {
        if (rebuildBoard)
            Render();
        UpdateMoves();
    }

    private void UpdatePresentationSummary()
    {
        displayExpander.Header = "Board display · " + presentation.Summary;
    }

    /// <summary>Portrait-free card tile with stable stat, sigil and state regions sized for the chosen tile scale.</summary>
    private FrameworkElement TileContent(SliderTile? tile, SliderCard? card, int row)
    {
        var panel = new Grid { Margin = new Thickness(4, 2, 4, 2) };
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        if (tile is null || card is null)
        {
            var empty = new TextBlock
            {
                Text = "Empty",
                Opacity = .58,
                FontSize = Math.Max(9, SliderPresentation.NameFontSize(presentation.TileScale)),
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
        var attackIcon = int.TryParse(card.PowerLabel, out _) ? icons.Stat("Attack") : icons.Stat(card.PowerLabel);
        var healthIcon = icons.Stat("Health");
        var attack = StatDisplay(true, SliderPresentation.StatCaption(true, presentation.TileScale), card.PowerLabel, attackIcon);
        var health = StatDisplay(false, SliderPresentation.StatCaption(false, presentation.TileScale), card.Health.ToString(), healthIcon);
        attack.HorizontalAlignment = HorizontalAlignment.Left;
        health.HorizontalAlignment = HorizontalAlignment.Right;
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
            Margin = new Thickness(0, 1, 0, 1)
        };
        string[] abilities = card.Ability.Split(", ", StringSplitOptions.RemoveEmptyEntries);
        foreach (string ability in abilities)
        {
            if (ability is "Ants" or "Bell" or "Mirror")
                continue;
            var bitmap = icons.Ability(ability);
            if (presentation.Sigils == SliderSigilDisplay.Symbols && bitmap is not null)
            {
                sigils.Children.Add(SliderIconPack.Display(bitmap, ability, SliderPresentation.IconSize(presentation.TileScale) + 3));
            }
            else
            {
                var label = new TextBlock
                {
                    Text = ability,
                    FontSize = Math.Max(8.5, SliderPresentation.CaptionFontSize(presentation.TileScale) + 1),
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    MaxWidth = SliderPresentation.SigilTextWidth(presentation.TileScale),
                    Margin = new Thickness(1),
                    ToolTip = ability + ": " + InscryptionSliderBoard.SigilCoverage(ability)
                };
                SetBoardText(label);
                sigils.Children.Add(label);
            }
        }
        if (sigils.Children.Count == 0)
            sigils.Children.Add(new TextBlock
            {
                Text = "No sigil",
                Opacity = .55,
                FontSize = Math.Max(8.5, SliderPresentation.CaptionFontSize(presentation.TileScale)),
                HorizontalAlignment = HorizontalAlignment.Center
            });
        Grid.SetRow(sigils, 1);
        panel.Children.Add(sigils);

        var state = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom };
        if (tile.Locked)
        {
            var locked = new TextBlock
            {
                Text = "Locked",
                FontWeight = FontWeights.SemiBold,
                FontSize = Math.Max(8, SliderPresentation.CaptionFontSize(presentation.TileScale)),
                TextAlignment = TextAlignment.Center
            };
            SetBoardText(locked, accent: true);
            state.Children.Add(locked);
        }
        if (presentation.ShowNames)
        {
            var name = new TextBlock
            {
                Text = SliderPresentation.CardName(tile.Id),
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                FontSize = SliderPresentation.NameFontSize(presentation.TileScale),
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                ToolTip = tile.Id
            };
            SetBoardText(name);
            state.Children.Add(name);
        }
        Grid.SetRow(state, 2);
        panel.Children.Add(state);

        panel.ToolTip = abilities.Length == 0 ? "No printed sigils." :
            string.Join(Environment.NewLine, abilities.Select(ability => ability + ": " + InscryptionSliderBoard.SigilCoverage(ability)));
        return panel;
    }

    private FrameworkElement StatDisplay(bool attack, string caption, string value, BitmapSource? image)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        double iconSize = SliderPresentation.IconSize(presentation.TileScale);
        if (image is not null)
        {
            panel.Children.Add(SliderIconPack.Display(image, (attack ? "Power " : "Health ") + value, iconSize));
            if (int.TryParse(value, out _))
                panel.Children.Add(new TextBlock
                {
                    Text = value,
                    FontWeight = FontWeights.Bold,
                    FontSize = SliderPresentation.StatFontSize(presentation.TileScale),
                    Margin = new Thickness(2, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
        }
        else
        {
            panel.Children.Add(new TextBlock
            {
                Text = caption,
                Opacity = .72,
                FontSize = SliderPresentation.CaptionFontSize(presentation.TileScale),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 2, 0)
            });
            panel.Children.Add(new TextBlock
            {
                Text = value,
                FontWeight = FontWeights.Bold,
                FontSize = SliderPresentation.StatFontSize(presentation.TileScale),
                VerticalAlignment = VerticalAlignment.Center
            });
        }
        panel.ToolTip = (attack ? "Power " : "Health ") + value;
        System.Windows.Automation.AutomationProperties.SetName(panel, (attack ? "Power " : "Health ") + value);
        return panel;
    }

    private void RefreshTileIcons()
    {
        foreach (var button in grid.Children.OfType<Button>())
        {
            int row = Grid.GetRow(button) - 1, column = Grid.GetColumn(button) - 1;
            var tile = board.At(row, column);
            button.Content = TileContent(tile, tile is null ? null : InscryptionSliderBoard.Cards[tile.Id], row);
        }
        UpdateMoves();
    }

    private void OpenWorkshop()
    {
        var owner = Window.GetWindow(this);
        var workshop = new CabinetWorkshopWindow(board, updated => Load(updated, "Workshop board applied."), owner);
        WorkspaceDialog.Show(workshop, owner);
    }

    private void ShowCoverage()
    {
        var lines = InscryptionSliderBoard.CombatSigils.Concat(InscryptionSliderBoard.OutsidePhaseSigils).Concat(InscryptionSliderBoard.UnresolvedSigils)
            .OrderBy(name => name, StringComparer.Ordinal).Select(name => name + ": " + InscryptionSliderBoard.SigilCoverage(name));
        trace.Text = string.Join(Environment.NewLine, lines);
        status.Text = "Coverage reference: outside-phase effects are not invoked; unresolved combat abilities are not supported.";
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

    /// <summary>Explicitly overrides the automatic cache with a local vanilla texture export.</summary>
    private void ChooseIcons()
    {
        var picker = new Microsoft.Win32.OpenFolderDialog { Title = "Select locally exported vanilla Inscryption PNG textures" };
        if (picker.ShowDialog(Window.GetWindow(this)) != true) return;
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
        catch (Exception ex) { status.Text = "Icon folder not loaded: " + ex.Message; }
    }

    private void PasteLayout()
    {
        try
        {
            var candidate = InscryptionSliderBoard.Parse(Clipboard.GetText());
            if (candidate.FindSolution() is null) throw new FormatException("No reachable solution under local rules.");
            importedIndex = -1; original = candidate; sourceLabel.Text = "Source: clipboard"; Load(original, "Pasted layout.");
        }
        catch (Exception ex) { status.Text = "Paste rejected; board unchanged. " + ex.Message; }
    }

    private void SaveLayout()
    {
        var picker = new Microsoft.Win32.SaveFileDialog { Filter = "Slider puzzle (*.pdef)|*.pdef", DefaultExt = ".pdef", AddExtension = true };
        if (picker.ShowDialog(Window.GetWindow(this)) != true) return;
        try { File.WriteAllText(picker.FileName, board.Export()); status.Text = "Layout saved."; }
        catch (Exception ex) { status.Text = "Save failed: " + ex.Message; }
    }

    private void Render()
    {
        grid.Children.Clear();
        ApplyBoardSurfaceAppearance();

        void Add(UIElement element, int row, int col)
        {
            Grid.SetRow(element, row);
            Grid.SetColumn(element, col);
            grid.Children.Add(element);
        }

        for (int col = 0; col < InscryptionSliderBoard.Size; col++)
        {
            var header = new Border { Margin = new Thickness(2), Padding = new Thickness(2, 3, 2, 3), BorderThickness = new Thickness(1) };
            SetDynamicBrush(header, Border.BackgroundProperty, "WorkspaceToolbarBrush", SystemColors.ControlBrush);
            SetDynamicBrush(header, Border.BorderBrushProperty, "WorkspaceSeparatorBrush", SystemColors.ControlTextBrush);
            var laneLabel = new TextBlock
            {
                Text = $"LANE {col + 1}",
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                FontWeight = FontWeights.SemiBold,
                FontSize = 11,
                Margin = new Thickness(1, 0, 1, 1)
            };
            SetBoardText(laneLabel);
            header.Child = laneLabel;
            Add(header, 0, col + 1);
        }

        for (int row = 0; row < InscryptionSliderBoard.Size; row++)
        {
            var rowBorder = new Border { Margin = new Thickness(2), Padding = new Thickness(6, 3, 4, 3), BorderThickness = new Thickness(3, 0, 0, 0) };
            SetDynamicBrush(rowBorder, Border.BorderBrushProperty, row is 1 or 2 ? "WorkspaceConfigurationBrush" : "WorkspaceSeparatorBrush", row is 1 or 2 ? SystemColors.HighlightBrush : SystemColors.ControlTextBrush);
            var rowLabel = new TextBlock
            {
                Text = SliderPresentation.RowNames[row],
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = row is 1 or 2 ? FontWeights.SemiBold : FontWeights.Normal,
                FontSize = 12
            };
            SetBoardText(rowLabel);
            rowBorder.Child = rowLabel;
            Add(rowBorder, row + 1, 0);

            for (int col = 0; col < InscryptionSliderBoard.Size; col++)
            {
                int r = row, lane = col;
                var tile = board.At(r, lane);
                var card = tile is null ? null : InscryptionSliderBoard.Cards[tile.Id];
                string label = tile is null ? "Empty slot" :
                    $"{(tile.Locked ? "Locked · " : "")}{SliderPresentation.CardName(tile.Id)}; power {card!.PowerLabel}; health {card.Health}" +
                    (card.Ability.Length > 0 ? "; " + card.Ability : "; no printed sigils");
                bool selected = selectedRow == r && selectedColumn == lane;
                var button = new Button
                {
                    Content = TileContent(tile, card, r),
                    Height = presentation.TileHeight,
                    Margin = new Thickness(2),
                    Padding = new Thickness(0),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    VerticalContentAlignment = VerticalAlignment.Stretch,
                    BorderThickness = new Thickness(1),
                    TabIndex = r * InscryptionSliderBoard.Size + lane
                };
                SetDynamicBrush(button, Control.BackgroundProperty,
                    tile is null ? "WorkspaceHeaderBrush" : r is 1 or 2 ? "WorkspaceSelectionBrush" : "WorkspaceToolbarBrush",
                    SystemColors.WindowBrush);
                ApplyTileBorder(button, selected);
                System.Windows.Automation.AutomationProperties.SetName(button, $"Row {r + 1}, lane {lane + 1}: {label}");
                System.Windows.Automation.AutomationProperties.SetHelpText(button,
                    tile?.Locked == true ? "Locked card. It cannot move." :
                    "Click the middle to select. Click the upper or lower edge to slide when legal. Up and Down also slide a legal card.");
                button.ToolTip = label;
                button.Click += (_, _) =>
                {
                    if (button.IsMouseOver)
                    {
                        int direction = SliderPresentation.ClickDirection(Mouse.GetPosition(button).Y, button.ActualHeight);
                        if (direction != 0 && board.CanMove(r, lane, direction))
                        {
                            selectedRow = r;
                            selectedColumn = lane;
                            Move(direction);
                            return;
                        }
                    }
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
                        var targetButton = grid.Children.OfType<Button>().FirstOrDefault(item =>
                            Grid.GetRow(item) == r + 1 && Grid.GetColumn(item) == target + 1);
                        if (targetButton is not null)
                        {
                            selectedRow = r;
                            selectedColumn = target;
                            RenderSelection();
                            UpdateMoves();
                            targetButton.Focus();
                        }
                        args.Handled = true;
                        return;
                    }
                    if (args.Key is Key.Home or Key.End)
                    {
                        int target = args.Key == Key.Home ? 0 : InscryptionSliderBoard.Size - 1;
                        var targetButton = grid.Children.OfType<Button>().FirstOrDefault(item =>
                            Grid.GetRow(item) == r + 1 && Grid.GetColumn(item) == target + 1);
                        if (targetButton is not null)
                        {
                            selectedRow = r;
                            selectedColumn = target;
                            RenderSelection();
                            UpdateMoves();
                            targetButton.Focus();
                        }
                        args.Handled = true;
                        return;
                    }
                    if (args.Key is not (Key.Up or Key.Down))
                        return;
                    selectedRow = r;
                    selectedColumn = lane;
                    if ((args.Key is Key.Up or Key.Down) && board.CanMove(r, lane, args.Key == Key.Up ? -1 : 1))
                        Move(args.Key == Key.Up ? -1 : 1);
                    else
                    {
                        RenderSelection();
                        UpdateMoves();
                    }
                    args.Handled = true;
                };
                Add(button, r + 1, lane + 1);
            }
        }
        UpdateMoves();
        replayIndex = 0;
        RefreshReplay();
        if (pendingMoveRow >= 0 && pendingMoveRow == selectedRow && pendingMoveColumn == selectedColumn)
            AnimateMovedTile(pendingMoveDirection);
        pendingMoveRow = pendingMoveColumn = -1;
    }

    private void ApplyTileBorder(Button button, bool selected)
    {
        button.BorderThickness = new Thickness(selected ? (BoardHighContrast ? 3 : 2) : 1);
        SetDynamicBrush(button, Control.BorderBrushProperty,
            selected ? "WorkspaceConfigurationBrush" : "WorkspaceSeparatorBrush",
            selected ? SystemColors.HighlightBrush : SystemColors.ControlTextBrush);
    }

    private void AnimateMovedTile(int direction)
    {
        double duration = presentation.AnimationMilliseconds;
        if (duration <= 0)
            return;
        var moved = grid.Children.OfType<Button>().FirstOrDefault(button =>
            Grid.GetRow(button) == selectedRow + 1 && Grid.GetColumn(button) == selectedColumn + 1);
        if (moved is null)
            return;
        double offset = (direction > 0 ? -1 : 1) * Math.Max(8, presentation.TileHeight * 0.18);
        var transform = new TranslateTransform(0, offset);
        moved.RenderTransform = transform;
        var animation = new DoubleAnimation(offset, 0, TimeSpan.FromMilliseconds(duration))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        transform.BeginAnimation(TranslateTransform.YProperty, animation);
    }

    /// <summary>Updates selection emphasis without rebuilding card content.</summary>
    private void RenderSelection()
    {
        foreach (var button in grid.Children.OfType<Button>())
        {
            bool selected = Grid.GetRow(button) == selectedRow + 1 && Grid.GetColumn(button) == selectedColumn + 1;
            ApplyTileBorder(button, selected);
        }
    }

    private void RefreshReplay()
    {
        replaySteps = SliderReplay.Build(board);
        if (replaySteps.Count == 0)
        {
            replayStepLabel.Text = "No explanation available.";
            replayTitle.Text = "";
            replayDetail.Text = "";
            replayPrevious.IsEnabled = replayNext.IsEnabled = replayCopy.IsEnabled = false;
            return;
        }
        replayIndex = Math.Clamp(replayIndex, 0, replaySteps.Count - 1);
        var step = replaySteps[replayIndex];
        replayStepLabel.Text = $"Step {replayIndex + 1} of {replaySteps.Count}";
        replayTitle.Text = step.Title;
        replayDetail.Text = step.Detail;
        replayPrevious.IsEnabled = replayIndex > 0;
        replayNext.IsEnabled = replayIndex < replaySteps.Count - 1;
        replayCopy.IsEnabled = true;
    }

    private void StepReplay(int delta)
    {
        if (replaySteps.Count == 0)
            return;
        replayIndex = Math.Clamp(replayIndex + delta, 0, replaySteps.Count - 1);
        RefreshReplay();
    }

    private void UpdateMoves()
    {
        up.IsEnabled = !solved && board.CanMove(selectedRow, selectedColumn, -1);
        down.IsEnabled = !solved && board.CanMove(selectedRow, selectedColumn, 1);
        undoButton.IsEnabled = undo.Count > 0;
        copyTrace.IsEnabled = !string.IsNullOrWhiteSpace(trace.Text);
        nextHint.IsEnabled = !solved;
        iconStatus.Text = iconFetchStatus ?? (textOnlyIcons ? "Text-only mode." :
            $"{icons.Count} cached/local vanilla icons; missing icons use text.");
        if (presentation.LivePreview)
        {
            int damage = board.Evaluate().Damage;
            damagePreview.Text = $"Preview: {damage}/5";
            scale.Value = Math.Min(5, damage);
        }
        else
        {
            damagePreview.Text = "Live preview off.";
            if (!solved) scale.Value = 0;
        }
        moveCount.Text = $"{undo.Count} undoable board change(s)";
        previousFile.IsEnabled = importedIndex > 0;
        nextFile.IsEnabled = imported.Count > 0 && importedIndex < imported.Count - 1;
        traceExpander.Visibility = string.IsNullOrWhiteSpace(trace.Text) ? Visibility.Collapsed : Visibility.Visible;
        if (selectedRow < 0)
        {
            description.Text = "Select a card or empty slot. Left/Right changes lane; Up/Down slides a legal card. Click a card's upper or lower edge to slide it directly.";
        }
        else
        {
            var tile = board.At(selectedRow, selectedColumn);
            string identity = tile is null ? "Empty slot" : SliderPresentation.CardName(tile.Id) + (tile.Locked ? " · locked" : "");
            var directions = new List<string>();
            if (!solved && board.CanMove(selectedRow, selectedColumn, -1)) directions.Add("up");
            if (!solved && board.CanMove(selectedRow, selectedColumn, 1)) directions.Add("down");
            string movement = directions.Count == 0 ? "no legal vertical move" : "can move " + string.Join(" or ", directions);
            description.Text = $"Row {selectedRow + 1} ({SliderPresentation.RowSide(selectedRow)}), lane {selectedColumn + 1}: {identity} · {movement}.";
        }
        UpdatePresentationSummary();
    }

    private void Move(int direction)
    {
        if (solved || !board.CanMove(selectedRow, selectedColumn, direction)) return;
        importGeneration++;
        undo.Push(board.Export());
        board.Move(selectedRow, selectedColumn, direction);
        selectedRow += direction;
        pendingMoveRow = selectedRow;
        pendingMoveColumn = selectedColumn;
        pendingMoveDirection = direction;
        status.Text = "Slider moved.";
        trace.Text = "";
        Render();
        var focused = grid.Children.OfType<Button>().FirstOrDefault(b => Grid.GetRow(b) == selectedRow + 1 && Grid.GetColumn(b) == selectedColumn + 1);
        focused?.Focus();
    }

    private void Undo()
    {
        if (!undo.TryPop(out string? previous)) return;
        importGeneration++;
        board = InscryptionSliderBoard.Parse(previous); solved = false; proceed.Content = "Skip puzzle & continue"; selectedRow = selectedColumn = -1;
        status.Text = "Move undone."; trace.Text = ""; Render();
        AnnounceSignal("Move undone.");
    }

    /// <summary>Announces concise local puzzle feedback when the workspace verbosity policy allows it.</summary>
    /// <param name="message">Concise, non-private feedback text.</param>
    private void AnnounceSignal(string message)
    {
        if (announce is not null && !announce(StatusAnnouncementKind.PuzzleFeedback, message)) return;
        AutomationProperties.SetName(status, WorkspaceAnnouncements.Concise(message));
        if (status.IsLoaded && UIElementAutomationPeer.CreatePeerForElement(status) is { } peer)
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private void Load(InscryptionSliderBoard source, string message)
    {
        importGeneration++;
        board = source.Copy(); undo.Clear(); solved = false; parMoves = null; proceed.Content = "Skip puzzle & continue"; selectedRow = selectedColumn = -1;
        status.Text = message; trace.Text = ""; Render();
        AnnounceSignal(message);
    }

    private void Check()
    {
        var result = board.Evaluate();
        solved = result.Damage >= InscryptionSliderBoard.Goal;
        if (solved && parMoves is null)
        {
            _ = original.FindSolution(out int par);
            parMoves = par;
        }
        proceed.Content = solved ? continuationLabel : "Skip puzzle & continue";
        status.Text = $"{result.Damage}/{InscryptionSliderBoard.Goal} direct damage · " + (solved ? "Solved! Continue whenever ready." : "Try another arrangement, or skip.") +
            (solved && parMoves is >= 0 ? $" Shortest plan: {parMoves} move(s); you used {undo.Count}." : "");
        trace.Text = string.Join(Environment.NewLine, result.Trace);
        UpdateMoves();
        scale.Value = Math.Min(5, result.Damage);
        AnnounceSignal(solved ? "Cabinet solved." : "Cabinet not solved yet.");
    }

    private void Hint()
    {
        var solution = board.FindSolution(out int remaining);
        if (solution is null) { status.Text = "No reachable solution under the supported local rules. Reset or skip."; AnnounceSignal("No reachable solution. Reset or skip."); return; }
        if (remaining == 0)
        {
            status.Text = "This layout already meets the goal. Ring the bell.";
            AnnounceSignal("This layout already meets the goal. Ring the bell.");
            return;
        }
        for (int col = 0; col < 4; col++)
            if (Enumerable.Range(0, 4).Any(row => board.At(row, col) != solution.At(row, col)))
            {
                status.Text = $"Try adjusting lane {col + 1}. The shortest plan needs {remaining} more move(s); free space before moving the key attacker.";
                AnnounceSignal("Hint shown.");
                return;
            }
        status.Text = "This layout already meets the goal. Ring the bell.";
        AnnounceSignal("This layout already meets the goal. Ring the bell.");
    }

    private void ShowSolution()
    {
        var solution = board.FindSolution();
        if (solution is null) { status.Text = "No reachable solution under the supported local rules. Reset or skip."; AnnounceSignal("No reachable solution. Reset or skip."); return; }
        importGeneration++;
        undo.Push(board.Export()); board = solution; selectedRow = selectedColumn = -1; Render(); Check();
        status.Text = "Solution revealed · " + status.Text;
        AnnounceSignal("Solution revealed.");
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
                return (accepted, rejected);
            });
            if (!IsLoaded || generation != importGeneration) return;
            if (result.accepted.Count > 0)
            {
                imported.Clear(); imported.AddRange(result.accepted); SelectImported(0);
            }
            status.Text = $"{result.accepted.Count} accepted · {result.rejected.Count} rejected. " + (result.accepted.Count == 0 ? "Existing board unchanged." : "Use previous/next to browse.");
            trace.Text = string.Join(Environment.NewLine, result.rejected);
        }
        catch (Exception ex) { if (IsLoaded && generation == importGeneration) status.Text = "Folder import failed; existing board unchanged. " + ex.Message; }
    }

    private void SelectImported(int index)
    {
        if (index < 0 || index >= imported.Count) return;
        importGeneration++;
        importedIndex = index; original = imported[index].Board.Copy();
        sourceLabel.Text = $"Imported {index + 1}/{imported.Count}: {Path.GetFileName(imported[index].Path)}";
        Load(original, "Imported board ready.");
    }

    private void Import()
    {
        var picker = new Microsoft.Win32.OpenFileDialog { Filter = "SliderPuzzlesAPI puzzle (*.pdef)|*.pdef", CheckFileExists = true, Multiselect = false };
        if (picker.ShowDialog(Window.GetWindow(this)) != true) return;
        try
        {
            var candidate = InscryptionSliderBoard.LoadFile(picker.FileName);
            imported.Clear(); imported.Add((picker.FileName, candidate)); SelectImported(0);
        }
        catch (Exception exception) { status.Text = "Import failed; existing board unchanged. " + exception.Message; }
    }
}
