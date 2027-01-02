using Lockdown_and_Focus.Exit;
using Lockdown_and_Focus.Presentation;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus.Puzzles;

/// <summary>Standalone optional puzzle studio: collection, seeded replay, boss encounter, rulebook, fixtures and calibration.</summary>
internal sealed class PuzzleStudioWindow : Window
{
    private readonly string? taskName;

    /// <summary>Opens a session-only studio without task calibration persistence.</summary>
    /// <param name="owner">Optional owning window.</param>
    internal static void OpenStandalone(Window? owner)
    {
        var studio = new PuzzleStudioWindow(null, Array.Empty<PuzzleDifficultyEntry>(), null, PuzzleStudioTab.Collection);
        WorkspaceDialog.Show(studio, owner);
    }

    /// <summary>Builds the studio on one section with optional task-local calibration persistence.</summary>
    /// <param name="taskName">Current configured task name, or null for a session-only studio.</param>
    /// <param name="initialPreferences">Validated saved calibration preferences.</param>
    /// <param name="savePreferences">Optional explicit save callback returning null on success or an error message.</param>
    /// <param name="initialTab">Initial section.</param>
    internal PuzzleStudioWindow(string? taskName, PuzzleDifficultyEntry[] initialPreferences, Func<PuzzleDifficultyEntry[], string?>? savePreferences, PuzzleStudioTab initialTab)
    {
        if (!PuzzleDifficultyCalibration.ValidPreferences(initialPreferences))
            throw new ArgumentException("Invalid initial puzzle calibration preferences.", nameof(initialPreferences));
        this.taskName = taskName;
        Title = string.IsNullOrWhiteSpace(taskName) ? "Puzzle studio" : "Puzzle studio · " + taskName;
        Width = 980;
        Height = 740;
        MinWidth = 460;
        MinHeight = 380;
        MaxHeight = SystemParameters.WorkArea.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        AutomationProperties.SetName(root, "Puzzle studio window layout");
        AutomationProperties.SetHelpText(root, "Standalone optional puzzle studio with Collection, Seed challenge, Boss encounter, Rulebook, Fixtures and Calibration sections. Every activity is local and voluntary, writes nothing unless Save calibration is chosen, and never changes a session, launch or exit recovery.");
        var heading = WorkspaceDialog.Heading("Puzzle studio", "Note",
            "Optional local collection, seeded replay, short boss encounter, accessible rulebook, reviewed fixtures and difficulty calibration. Nothing starts a session, launches a resource, uses the network or gates exit.");
        AutomationProperties.SetName(heading, "Puzzle studio heading and scope");
        AutomationProperties.SetHelpText(heading, "Introduces the optional local puzzle studio and its six sections. Viewing, searching, replaying and closing this window never starts a session, launches a resource, uses the network or gates exit.");
        root.Children.Add(WorkspaceDialog.Band(heading, Dock.Top));

        var footer = new StackPanel();
        AutomationProperties.SetName(footer, "Puzzle studio feedback and close actions");
        AutomationProperties.SetHelpText(footer, "Shows puzzle studio feedback and the Close studio button. Closing is always available and Escape closes the studio without changing session, task progress or recovery state.");
        var operationStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(operationStatus, "Puzzle studio feedback");
        AutomationProperties.SetHelpText(operationStatus, "Feedback for explicit studio actions such as copying, saving calibration or closing. Reading or ignoring it never changes a session, puzzle availability or exit recovery.");
        AutomationProperties.SetLiveSetting(operationStatus, AutomationLiveSetting.Polite);
        footer.Children.Add(operationStatus);
        var footerActions = WorkspaceDialog.Actions();
        AutomationProperties.SetName(footerActions, "Puzzle studio close action");
        AutomationProperties.SetHelpText(footerActions, "Contains Close studio, which closes the optional studio immediately with Escape or explicit activation. Unsaved calibration drafts are discarded; session and recovery state stay unchanged.");
        var close = WorkspacePicker.Action(footerActions, "Close studio", "Close", () => DialogResult = true);
        close.IsCancel = true;
        close.ToolTip = "Close the optional puzzle studio without changing any session, task progress or recovery state (Escape).";
        footer.Children.Add(footerActions);
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));

        var tabs = WorkspaceDesign.Navigation();
        AutomationProperties.SetName(tabs, "Puzzle studio sections");
        AutomationProperties.SetHelpText(tabs, "Collection, Seed challenge, Boss encounter, Rulebook, Fixtures and Calibration. Use arrow keys or Alt+1 to Alt+6; pressing Escape closes the studio.");

        PuzzleDifficultyEntry[] accepted = initialPreferences.ToArray();
        var draft = new List<PuzzleDifficultyEntry>(initialPreferences);
        bool calibrationDirty = false;
        bool suppressCalibrationEvents = false;
        PuzzleFamilyInfo? calibrationSelected = null;
        PuzzleDifficulty calibrationPreviewTier = PuzzleDifficulty.Standard;
        var calibrationList = new ListBox();
        var calibrationSearch = new TextBox();
        var calibrationCategory = new ComboBox();
        var calibrationDifficulty = new ComboBox();
        var calibrationDirtyState = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        var calibrationStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        var calibrationPreview = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MinHeight = 220, MaxHeight = 300, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        AutomationProperties.SetName(calibrationStatus, "Calibration feedback");
        AutomationProperties.SetLiveSetting(calibrationStatus, AutomationLiveSetting.Polite);
        AutomationProperties.SetName(calibrationDirtyState, "Calibration draft state");
        AutomationProperties.SetLiveSetting(calibrationDirtyState, AutomationLiveSetting.Polite);

        var seedFamily = new ComboBox();
        var seedValue = new TextBox();
        var seedDifficulty = new ComboBox();
        var seedCode = new TextBox();
        var seedSummary = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MinHeight = 110, MaxHeight = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var seedPreview = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MinHeight = 190, MaxHeight = 240, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var seedStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        AutomationProperties.SetName(seedStatus, "Seed challenge feedback");
        AutomationProperties.SetLiveSetting(seedStatus, AutomationLiveSetting.Polite);

        var bossDifficulty = new ComboBox();
        var bossOptions = new ListBox();
        var bossPreview = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MinHeight = 210, MaxHeight = 260, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var bossState = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        var bossStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 4) };
        AutomationProperties.SetName(bossStatus, "Boss encounter feedback");
        AutomationProperties.SetLiveSetting(bossStatus, AutomationLiveSetting.Polite);

        var ruleList = new ListBox();
        var ruleSearch = new TextBox();
        var ruleCategory = new ComboBox();
        var ruleDetail = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MinHeight = 230, MaxHeight = 300, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var sigilSearch = new TextBox();
        var sigilList = new ListBox { MinHeight = 110, MaxHeight = 170 };
        var ruleStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        AutomationProperties.SetName(ruleStatus, "Rulebook feedback");
        AutomationProperties.SetLiveSetting(ruleStatus, AutomationLiveSetting.Polite);

        var fixtureList = new ListBox { MinHeight = 130, MaxHeight = 190 };
        var fixtureSummary = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4), FontWeight = FontWeights.SemiBold };
        var fixturePreview = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MinHeight = 220, MaxHeight = 300, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var fixtureStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        AutomationProperties.SetName(fixtureStatus, "Fixture feedback");
        AutomationProperties.SetLiveSetting(fixtureStatus, AutomationLiveSetting.Polite);

        var categories = new[] { "All categories" }.Concat(PuzzleCatalogue.Families.Select(info => info.Category).Distinct(StringComparer.Ordinal)).ToArray();

        // Collection tab: selectable families, filters, preview example and independent practice.
        var collectionPanel = new StackPanel();
        var summary = PuzzleCatalogue.Summary();
        var collectionIntro = new TextBlock
        {
            Text = $"{summary.TotalFamilies:N0} selectable families across {summary.Groups.Count:N0} categories. Each category has equal representation. Internal slider variant IDs (128-143 and 152) belong to one family and never count as separate families. Choose a family to preview an example before practising; nothing starts until you choose Practice.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        };
        AutomationProperties.SetName(collectionIntro, "Puzzle collection scope and equal categories");
        AutomationProperties.SetHelpText(collectionIntro, "Explains selectable family counts, equal category representation and why internal slider variant IDs count as one family. Selecting a family only previews an example and starts nothing.");
        collectionPanel.Children.Add(collectionIntro);
        var collectionFilters = new WrapPanel();
        AutomationProperties.SetName(collectionFilters, "Puzzle collection filters");
        AutomationProperties.SetHelpText(collectionFilters, "Filter the selectable family list by search text, category and baseline difficulty. Filtering changes only the visible list and previews nothing.");
        collectionPanel.Children.Add(collectionFilters);
        var collectionSearch = new TextBox { Width = 260, Margin = new Thickness(0, 0, 8, 4) };
        var collectionCategory = new ComboBox { ItemsSource = categories, SelectedIndex = 0, Width = 190, Margin = new Thickness(0, 0, 8, 4) };
        var collectionDifficulty = new ComboBox { ItemsSource = new[] { "All difficulties", "Gentle", "Standard", "Advanced" }, SelectedIndex = 0, Width = 170, Margin = new Thickness(0, 0, 8, 4) };
        AutomationProperties.SetName(collectionSearch, "Search puzzle families");
        AutomationProperties.SetHelpText(collectionSearch, "Filter selectable families by name, category or stable ID. Filtering previews nothing and starts nothing.");
        AutomationProperties.SetName(collectionCategory, "Puzzle category filter");
        AutomationProperties.SetHelpText(collectionCategory, "Choose All categories or one puzzle category. Changing this filter changes only the visible family list and starts nothing.");
        AutomationProperties.SetName(collectionDifficulty, "Puzzle baseline difficulty filter");
        AutomationProperties.SetHelpText(collectionDifficulty, "Choose All difficulties, Gentle, Standard or Advanced baseline filtering. This filters the visible catalogue only and never changes saved calibration.");
        collectionFilters.Children.Add(collectionSearch);
        collectionFilters.Children.Add(collectionCategory);
        collectionFilters.Children.Add(collectionDifficulty);
        var collectionCount = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        AutomationProperties.SetName(collectionCount, "Puzzle collection result count");
        AutomationProperties.SetHelpText(collectionCount, "Reports how many selectable families match the current search, category and difficulty filters. Filtering previews nothing and starts nothing.");
        AutomationProperties.SetLiveSetting(collectionCount, AutomationLiveSetting.Polite);
        collectionPanel.Children.Add(collectionCount);
        var familyList = new ListBox { MinHeight = 170, MaxHeight = 220 };
        WorkspacePicker.Describe(familyList, nameof(PuzzleFamilyInfo.Name), nameof(PuzzleFamilyInfo.Summary), nameof(PuzzleFamilyInfo.Parameters));
        AutomationProperties.SetName(familyList, "Selectable puzzle families");
        AutomationProperties.SetHelpText(familyList, "Select a family to preview one deterministic example. No session or puzzle starts from selection alone.");
        collectionPanel.Children.Add(familyList);
        var collectionActions = new WrapPanel { Margin = new Thickness(0, 6, 0, 6) };
        AutomationProperties.SetName(collectionActions, "Puzzle collection actions");
        AutomationProperties.SetHelpText(collectionActions, "Open an optional memory-only practice window for the selected family or copy its example seed code. Neither action changes task data, session state or exit recovery.");
        var practiceFamily = WorkspacePicker.ActionButton(collectionActions, "Practice selected family", "Play");
        var copyExample = WorkspacePicker.ActionButton(collectionActions, "Copy example seed code", "Copy");
        AutomationProperties.SetHelpText(practiceFamily, "Open an optional practice window for the selected family. Practice is independent of sessions and exit verification and saves nothing.");
        AutomationProperties.SetHelpText(copyExample, "Copy the versioned seed code for the previewed example. Copying changes nothing.");
        collectionPanel.Children.Add(collectionActions);
        var collectionPreviewHeading = new TextBlock { Text = "Example preview (nothing starts until you choose Practice)", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 4) };
        AutomationProperties.SetName(collectionPreviewHeading, "Selected family example preview heading");
        AutomationProperties.SetHelpText(collectionPreviewHeading, "Labels the read-only example preview below. Nothing starts until Practice selected family is chosen.");
        collectionPanel.Children.Add(collectionPreviewHeading);
        var collectionPreview = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MinHeight = 210, MaxHeight = 290, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        AutomationProperties.SetName(collectionPreview, "Selected family example preview");
        AutomationProperties.SetHelpText(collectionPreview, "Read-only preview of the family parameters and one deterministic example, shown before starting practice.");
        AutomationProperties.SetLabeledBy(collectionPreview, collectionPreviewHeading);
        collectionPanel.Children.Add(collectionPreview);
        var collectionStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        AutomationProperties.SetName(collectionStatus, "Puzzle collection feedback");
        AutomationProperties.SetHelpText(collectionStatus, "Reports preview availability and copy or practice feedback. Messages never start a session or change saved task data.");
        AutomationProperties.SetLiveSetting(collectionStatus, AutomationLiveSetting.Polite);
        collectionPanel.Children.Add(collectionStatus);

        // Seed tab: build, validate, copy and replay seeded challenges.
        var seedPanel = new StackPanel();
        seedPanel.Children.Add(new TextBlock
        {
            Text = "Seed codes embed generator version 1, a selectable family ID, a seed and a calibration level. Copy a code with its version to replay a question or board. Generator version 1 is fixed for this rulebook; changed generators need a new version or reviewed fixture and are not promised compatible.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        });
        var seedBuilder = new WrapPanel();
        seedPanel.Children.Add(seedBuilder);
        seedFamily.ItemsSource = PuzzleCatalogue.Families.Select(info => $"{info.Name} (#{info.FamilyId})").ToArray();
        seedFamily.SelectedIndex = 0;
        seedFamily.Width = 240;
        seedFamily.Margin = new Thickness(0, 0, 8, 4);
        seedDifficulty.ItemsSource = new[] { "Gentle", "Standard", "Advanced" };
        seedDifficulty.SelectedIndex = 1;
        seedDifficulty.Width = 130;
        seedDifficulty.Margin = new Thickness(0, 0, 8, 4);
        seedValue.Text = "7";
        seedValue.Width = 110;
        seedValue.Margin = new Thickness(0, 0, 8, 4);
        AutomationProperties.SetName(seedFamily, "Seed challenge family");
        AutomationProperties.SetName(seedValue, "Seed challenge seed");
        AutomationProperties.SetHelpText(seedValue, "Enter a nonnegative whole number up to 2147483647.");
        AutomationProperties.SetName(seedDifficulty, "Seed challenge difficulty");
        seedBuilder.Children.Add(seedFamily);
        seedBuilder.Children.Add(seedValue);
        seedBuilder.Children.Add(seedDifficulty);
        seedPanel.Children.Add(new Label { Content = "Challenge code (LDF-1-family-seed-difficulty)", Padding = new Thickness(0, 4, 0, 4) });
        seedCode.Text = PuzzleSeedCodec.Format(new PuzzleSeedChallenge(PuzzleSeedCodec.CurrentVersion, 0, 7, PuzzleDifficulty.Standard));
        seedCode.Margin = new Thickness(0, 0, 0, 4);
        AutomationProperties.SetName(seedCode, "Seed challenge code");
        seedPanel.Children.Add(seedCode);
        var seedActions = new WrapPanel { Margin = new Thickness(0, 4, 0, 6) };
        var buildSeed = WorkspacePicker.ActionButton(seedActions, "Build code from settings", "Edit");
        var replaySeed = WorkspacePicker.ActionButton(seedActions, "Replay code", "Play");
        var copySeed = WorkspacePicker.ActionButton(seedActions, "Copy code and version", "Copy");
        AutomationProperties.SetHelpText(buildSeed, "Build a versioned seed code from the selected family, seed and difficulty without starting a puzzle.");
        AutomationProperties.SetHelpText(replaySeed, "Validate and replay the seed code with the actual version 1 generator. Invalid or unsupported input is rejected without changes.");
        seedPanel.Children.Add(seedActions);
        seedStatus.Margin = new Thickness(0, 0, 0, 4);
        seedPanel.Children.Add(seedStatus);
        seedPanel.Children.Insert(seedPanel.Children.Count - 1, new TextBlock { Text = "Reproducible settings", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 4) });
        seedSummary.Margin = new Thickness(0, 0, 0, 6);
        AutomationProperties.SetName(seedSummary, "Seed challenge reproducible settings");
        seedPanel.Children.Add(seedSummary);
        seedPanel.Children.Add(new TextBlock { Text = "Replayed example", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        seedPreview.Margin = new Thickness(0, 0, 0, 4);
        AutomationProperties.SetName(seedPreview, "Seed challenge replayed example");
        seedPanel.Children.Add(seedPreview);
        seedPanel.Children.Remove(seedStatus);
        seedPanel.Children.Add(seedStatus);

        PuzzleSeedChallenge? parsedSeed = null;
        FocusExitPuzzleSpec? replayedSeedPuzzle = null;

        // Boss tab: optional short three-turn encounter with previews and immediate skip.
        var bossPanel = new StackPanel();
        bossPanel.Children.Add(new TextBlock
        {
            Text = "Optional three-turn cabinet encounter. Preview each plan's direct damage and lane trace before choosing. Difficulty changes only the direct-damage target (Gentle 8, Standard 12, Challenging 16). Skip encounter is always available immediately; no win is needed to close this studio and nothing here affects exit recovery.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        });
        var bossControls = new WrapPanel();
        bossPanel.Children.Add(bossControls);
        bossDifficulty.ItemsSource = Enum.GetValues<BossDifficulty>().Select(PuzzleBossEncounter.DifficultyLabel).ToArray();
        bossDifficulty.SelectedIndex = 1;
        bossDifficulty.Width = 260;
        bossDifficulty.Margin = new Thickness(0, 0, 8, 4);
        AutomationProperties.SetName(bossDifficulty, "Boss encounter difficulty");
        AutomationProperties.SetHelpText(bossDifficulty, "Choose Gentle, Standard or Challenging target damage. This never changes recovery, restrictions or exit.");
        bossControls.Children.Add(bossDifficulty);
        var startBoss = WorkspacePicker.ActionButton(bossControls, "Start new encounter", "Play");
        var resolveBoss = WorkspacePicker.ActionButton(bossControls, "Resolve selected plan", "Check");
        var skipBoss = WorkspacePicker.ActionButton(bossControls, "Skip encounter", "Close");
        AutomationProperties.SetHelpText(startBoss, "Start a fresh short encounter with the selected difficulty. Nothing else in the workspace changes.");
        AutomationProperties.SetHelpText(resolveBoss, "Apply the selected previewed plan and advance one turn. This never blocks closing or skipping.");
        AutomationProperties.SetHelpText(skipBoss, "Skip the encounter immediately without confirmation or further stages. Independent recovery is unchanged.");
        bossState.FontWeight = FontWeights.SemiBold;
        bossPanel.Children.Add(bossState);
        bossPanel.Children.Add(new Label { Content = "Previewed turn plans (select one to read the full text board)", Padding = new Thickness(0, 4, 0, 4) });
        WorkspacePicker.Describe(bossOptions, nameof(PuzzleBossOption.Title), nameof(PuzzleBossOption.Preview), nameof(PuzzleBossOption.BoardText));
        bossOptions.MinHeight = 110;
        bossOptions.MaxHeight = 150;
        AutomationProperties.SetName(bossOptions, "Previewed boss turn plans");
        bossPanel.Children.Add(bossOptions);
        bossPanel.Children.Add(new Label { Content = "Plan preview and accessible text board", Padding = new Thickness(0, 6, 0, 4) });
        bossPanel.Children.Add(bossPreview);
        bossPanel.Children.Add(bossStatus);

        PuzzleBossEncounter? bossEncounter = null;
        int bossRuns = 0;

        // Rulebook tab: searchable family rules, sigil coverage, keyboard controls and text boards.
        var rulePanel = new StackPanel();
        rulePanel.Children.Add(new TextBlock
        {
            Text = "Searchable rules tied to actual selectable families and the live generator. Recognized outside-phase sigils are labeled as not simulated; unresolved sigils are labeled and rejected on import. Every cabinet example has an accessible plain-text board alternative. " + PuzzleRulebook.KeyboardHelp,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        });
        var ruleFilters = new WrapPanel();
        rulePanel.Children.Add(ruleFilters);
        ruleSearch.Width = 260;
        ruleSearch.Margin = new Thickness(0, 0, 8, 4);
        ruleCategory.ItemsSource = categories;
        ruleCategory.SelectedIndex = 0;
        ruleCategory.Width = 190;
        ruleCategory.Margin = new Thickness(0, 0, 8, 4);
        AutomationProperties.SetName(ruleSearch, "Search rulebook families");
        AutomationProperties.SetName(ruleCategory, "Rulebook category filter");
        ruleFilters.Children.Add(ruleSearch);
        ruleFilters.Children.Add(ruleCategory);
        var ruleCount = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
        rulePanel.Children.Add(ruleCount);
        WorkspacePicker.Describe(ruleList, nameof(PuzzleFamilyInfo.Name), nameof(PuzzleFamilyInfo.Summary), nameof(PuzzleFamilyInfo.Parameters));
        ruleList.MinHeight = 160;
        ruleList.MaxHeight = 200;
        AutomationProperties.SetName(ruleList, "Rulebook family results");
        rulePanel.Children.Add(ruleList);
        rulePanel.Children.Add(new Label { Content = "Selected family rule, controls and worked example", Padding = new Thickness(0, 6, 0, 4) });
        rulePanel.Children.Add(ruleDetail);
        rulePanel.Children.Add(ruleStatus);
        var sigilPanel = new StackPanel();
        sigilPanel.Children.Add(new Label { Content = "Search sigils and variable power coverage", Padding = new Thickness(0, 8, 0, 4) });
        sigilSearch.Margin = new Thickness(0, 0, 0, 4);
        AutomationProperties.SetName(sigilSearch, "Search sigil coverage");
        sigilSearch.TextChanged += (_, _) => RefreshSigils();
        sigilPanel.Children.Add(sigilSearch);
        WorkspacePicker.Describe(sigilList, nameof(PuzzleSigilRule.Name), nameof(PuzzleSigilRule.Coverage), nameof(PuzzleSigilRule.Coverage));
        AutomationProperties.SetName(sigilList, "Sigil coverage results");
        sigilPanel.Children.Add(sigilList);
        rulePanel.Children.Add(new Expander { Header = "Supported and recognized sigils", Content = sigilPanel, IsExpanded = false, Margin = new Thickness(0, 8, 0, 0) });

        // Fixture sandbox tab: reviewed local fixtures with expected/actual step replay.
        var fixturePanel = new StackPanel();
        fixturePanel.Children.Add(new TextBlock
        {
            Text = "Reviewed local fixtures run the same deterministic cabinet model as checking. Step through expected setup, lane resolution and actual outcome, or replay counterexamples where a claim is rejected. " + PuzzleFixtureResult.Boundary,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        });
        WorkspacePicker.Describe(fixtureList, nameof(PuzzleFixture.Title), nameof(PuzzleFixture.Id), nameof(PuzzleFixture.Claim));
        fixtureList.ItemsSource = PuzzleSandbox.Fixtures;
        AutomationProperties.SetName(fixtureList, "Reviewed local puzzle fixtures");
        AutomationProperties.SetHelpText(fixtureList, "Select a reviewed local fixture to set the expected and actual comparison and reset the step index.");
        fixturePanel.Children.Add(fixtureList);
        fixturePanel.Children.Add(fixtureSummary);
        var fixtureActions = new WrapPanel { Margin = new Thickness(0, 4, 0, 6) };
        var previousStep = WorkspacePicker.ActionButton(fixtureActions, "Previous step", "Back");
        var nextStep = WorkspacePicker.ActionButton(fixtureActions, "Next step", "Forward");
        var replayCounterexample = WorkspacePicker.ActionButton(fixtureActions, "Replay a counterexample", "Refresh");
        var replayFixture = WorkspacePicker.ActionButton(fixtureActions, "Reset selected fixture", "Undo");
        AutomationProperties.SetHelpText(previousStep, "Move one step backward in the expected, setup, resolution and actual replay.");
        AutomationProperties.SetHelpText(nextStep, "Move one step forward in the expected, setup, resolution and actual replay.");
        AutomationProperties.SetHelpText(replayCounterexample, "Select the first reviewed counterexample and restart its step-by-step replay.");
        fixturePanel.Children.Add(fixtureActions);
        fixturePanel.Children.Add(fixturePreview);
        fixturePanel.Children.Add(fixtureStatus);

        PuzzleFixtureResult? fixtureResult = null;
        int fixtureStep = 0;

        // Calibration tab: optional per-family difficulty preferences and examples.
        var calibrationPanel = new StackPanel();
        var calibrationTask = string.IsNullOrWhiteSpace(taskName)
            ? "Session-only studio: changes apply in this window only and are not saved."
            : $"Task-local preferences for: {taskName}. Save is explicit; closing without Save discards the draft.";
        calibrationPanel.Children.Add(new TextBlock { Text = calibrationTask, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) });
        calibrationPanel.Children.Add(new TextBlock
        {
            Text = "Optional per-family calibration draws three candidate seeds from the documented seed parameter and ranks by prompt/choice complexity; Standard keeps the unmodified default draw. Category sampling stays balanced, nothing escalates from performance, and every practice puzzle stays optional.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        });
        var calibrationFilters = new WrapPanel();
        calibrationPanel.Children.Add(calibrationFilters);
        calibrationSearch.Width = 250;
        calibrationSearch.Margin = new Thickness(0, 0, 8, 4);
        calibrationCategory.ItemsSource = categories;
        calibrationCategory.SelectedIndex = 0;
        calibrationCategory.Width = 190;
        calibrationCategory.Margin = new Thickness(0, 0, 8, 4);
        AutomationProperties.SetName(calibrationSearch, "Search calibration families");
        AutomationProperties.SetName(calibrationCategory, "Calibration category filter");
        calibrationFilters.Children.Add(calibrationSearch);
        calibrationFilters.Children.Add(calibrationCategory);
        WorkspacePicker.Describe(calibrationList, nameof(PuzzleFamilyInfo.Name), nameof(PuzzleFamilyInfo.Summary), nameof(PuzzleFamilyInfo.Parameters));
        calibrationList.MinHeight = 140;
        calibrationList.MaxHeight = 180;
        AutomationProperties.SetName(calibrationList, "Calibration family list");
        calibrationPanel.Children.Add(calibrationList);
        var calibrationBuilder = new WrapPanel { Margin = new Thickness(0, 6, 0, 4) };
        calibrationPanel.Children.Add(calibrationBuilder);
        calibrationDifficulty.ItemsSource = new[] { "Gentle", "Standard", "Advanced" };
        calibrationDifficulty.SelectedIndex = 1;
        calibrationDifficulty.Width = 150;
        calibrationDifficulty.Margin = new Thickness(0, 0, 8, 4);
        AutomationProperties.SetName(calibrationDifficulty, "Calibration preview difficulty");
        AutomationProperties.SetHelpText(calibrationDifficulty, "Preview one example at this difficulty before applying it to the draft. Changing this list does not save or apply anything.");
        calibrationBuilder.Children.Add(calibrationDifficulty);
        var applyCalibration = WorkspacePicker.ActionButton(calibrationBuilder, "Apply to draft", "Check");
        var baselineCalibration = WorkspacePicker.ActionButton(calibrationBuilder, "Follow family baseline", "Undo");
        var saveCalibration = WorkspacePicker.ActionButton(calibrationBuilder, "Save calibration", "Save");
        AutomationProperties.SetHelpText(applyCalibration, "Store the previewed difficulty in the in-memory draft. Nothing changes on disk or in the session until Save calibration.");
        AutomationProperties.SetHelpText(baselineCalibration, "Remove any per-family preference from the draft so the family uses its documented baseline. Nothing is saved until Save calibration.");
        AutomationProperties.SetHelpText(saveCalibration, "Explicitly save the draft preferences for the current task with a backup and stale-change check. Saved calibration never changes category balance.");
        calibrationPanel.Children.Add(calibrationDirtyState);
        calibrationPanel.Children.Add(calibrationStatus);
        calibrationPanel.Children.Add(new Label { Content = "Example preview for the selected family and preview difficulty", Padding = new Thickness(0, 4, 0, 4) });
        calibrationPanel.Children.Add(calibrationPreview);

        void UpdateCalibrationPreview()
        {
            if (calibrationSelected is null)
            {
                calibrationPreview.Text = "Choose a selectable family to preview an example before applying a preference.";
                return;
            }
            try
            {
                var example = PuzzleCatalogue.Example(calibrationSelected.FamilyId, calibrationPreviewTier);
                string current = PuzzleDifficultyCalibration.EffectiveDifficulty(draft, calibrationSelected.FamilyId) switch
                {
                    PuzzleDifficulty.Gentle => "Gentle",
                    PuzzleDifficulty.Advanced => "Advanced",
                    _ => "Standard"
                };
                calibrationPreview.Text = $"Draft preference: {current} · Baseline: {PuzzleCatalogue.DifficultyLabel(calibrationSelected.BaselineDifficulty)}\n" +
                    $"Preview difficulty: {PuzzleCatalogue.DifficultyLabel(calibrationPreviewTier)} (shown before applying)\n\n" +
                    FormatPuzzleExample(example);
            }
            catch (Exception exception)
            {
                calibrationPreview.Text = "Could not generate the example: " + exception.Message;
            }
        }

        void UpdateCalibrationState()
        {
            calibrationDirty = !PuzzleDifficultyCalibration.SamePreferences(accepted, draft.ToArray());
            string savedCount = accepted.Length == 0 ? "no saved overrides" : $"{accepted.Length:N0} saved override(s)";
            string draftCount = draft.Count == 0 ? "no draft overrides" : $"{draft.Count:N0} draft override(s)";
            calibrationDirtyState.Text = (calibrationDirty ? "Unsaved calibration draft. " : "Calibration draft matches saved values. ") + savedCount + " · " + draftCount + ".";
            WorkspacePicker.SetActionState(saveCalibration, savePreferences is not null && calibrationDirty,
                "Save the draft preferences for this task with backup and stale checks.",
                savePreferences is null ? "Session-only studio cannot save calibration." : "No calibration changes to save.");
        }

        void RefreshCalibrationFamilies()
        {
            string? category = calibrationCategory.SelectedIndex > 0 ? calibrationCategory.SelectedItem as string : null;
            var matches = PuzzleCatalogue.Filter(calibrationSearch.Text, category, null);
            suppressCalibrationEvents = true;
            try
            {
                calibrationList.ItemsSource = matches;
                calibrationList.SelectedIndex = matches.Length > 0 ? 0 : -1;
                calibrationSelected = enabledSelection(matches);
            }
            finally { suppressCalibrationEvents = false; }
            if (calibrationSelected is null)
            {
                calibrationPreview.Text = "No selectable family matches the current filters.";
                return;
            }
            calibrationPreviewTier = PuzzleDifficultyCalibration.EffectiveDifficulty(draft, calibrationSelected.FamilyId);
            suppressCalibrationEvents = true;
            try
            {
                calibrationDifficulty.SelectedIndex = calibrationPreviewTier switch
                {
                    PuzzleDifficulty.Gentle => 0,
                    PuzzleDifficulty.Advanced => 2,
                    _ => 1
                };
            }
            finally { suppressCalibrationEvents = false; }
            UpdateCalibrationPreview();
        }

        static PuzzleFamilyInfo? enabledSelection(PuzzleFamilyInfo[] matches) => matches.Length > 0 ? matches[0] : null;

        calibrationDifficulty.SelectionChanged += (_, _) =>
        {
            if (suppressCalibrationEvents || calibrationDifficulty.SelectedIndex < 0) return;
            calibrationPreviewTier = calibrationDifficulty.SelectedIndex switch
            {
                0 => PuzzleDifficulty.Gentle,
                2 => PuzzleDifficulty.Advanced,
                _ => PuzzleDifficulty.Standard
            };
            UpdateCalibrationPreview();
        };
        applyCalibration.Click += (_, _) =>
        {
            if (calibrationSelected is null)
            {
                calibrationStatus.Text = "Choose a selectable family first.";
                return;
            }
            var chosen = calibrationPreviewTier;
            var updated = PuzzleDifficultyCalibration.SetDifficulty(draft, calibrationSelected.FamilyId,
                chosen == calibrationSelected.BaselineDifficulty ? null : chosen);
            draft.Clear();
            draft.AddRange(updated);
            UpdateCalibrationState();
            calibrationStatus.Text = chosen == calibrationSelected.BaselineDifficulty
                ? $"Draft follows the {PuzzleCatalogue.DifficultyLabel(chosen)} baseline for {calibrationSelected.Name}. Save calibration to keep this change."
                : $"Draft stores {PuzzleCatalogue.DifficultyLabel(chosen)} for {calibrationSelected.Name}. Save calibration to keep this change.";
            UpdateCalibrationPreview();
        };
        baselineCalibration.Click += (_, _) =>
        {
            if (calibrationSelected is null)
            {
                calibrationStatus.Text = "Choose a selectable family first.";
                return;
            }
            var updated = PuzzleDifficultyCalibration.SetDifficulty(draft, calibrationSelected.FamilyId, null);
            draft.Clear();
            draft.AddRange(updated);
            calibrationPreviewTier = calibrationSelected.BaselineDifficulty;
            suppressCalibrationEvents = true;
            try
            {
                calibrationDifficulty.SelectedIndex = calibrationPreviewTier switch
                {
                    PuzzleDifficulty.Gentle => 0,
                    PuzzleDifficulty.Advanced => 2,
                    _ => 1
                };
            }
            finally { suppressCalibrationEvents = false; }
            UpdateCalibrationState();
            UpdateCalibrationPreview();
            calibrationStatus.Text = $"Draft follows the documented {PuzzleCatalogue.DifficultyLabel(calibrationPreviewTier)} baseline for {calibrationSelected.Name}. Save calibration to keep this change.";
        };
        saveCalibration.Click += (_, _) =>
        {
            if (savePreferences is null) return;
            string? error = savePreferences(draft.OrderBy(entry => entry.FamilyId).ToArray());
            if (error is not null)
            {
                calibrationStatus.Text = "Could not save calibration: " + error;
                return;
            }
            accepted = draft.OrderBy(entry => entry.FamilyId).ToArray();
            UpdateCalibrationState();
            UpdateCalibrationPreview();
            calibrationStatus.Text = $"Saved task-local puzzle calibration for {taskName}. Category sampling and session state are unchanged.";
            operationStatus.Text = "Puzzle calibration saved.";
        };

        void RefreshSigils()
        {
            string query = sigilSearch.Text.Trim();
            var matches = PuzzleRulebook.SigilReference().Where(rule =>
                query.Length == 0 || rule.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                rule.Coverage.Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
            sigilList.ItemsSource = matches;
        }

        void RefreshRules()
        {
            string? category = ruleCategory.SelectedIndex > 0 ? ruleCategory.SelectedItem as string : null;
            var matches = PuzzleCatalogue.Filter(ruleSearch.Text, category, null);
            var previous = ruleList.SelectedItem as PuzzleFamilyInfo;
            ruleList.ItemsSource = matches;
            ruleCount.Text = matches.Length == 0 ? "No rulebook family matches." : $"{matches.Length:N0} family rule reference(s).";
            if (matches.Length == 0)
            {
                ruleDetail.Text = "No family rule matches the current search.";
                return;
            }
            var target = previous is not null && matches.Any(item => item.FamilyId == previous.FamilyId)
                ? previous : matches[0];
            ruleList.SelectedItem = target;
        }

        void ShowRule(PuzzleFamilyInfo? info)
        {
            if (info is null)
            {
                ruleDetail.Text = "Choose a selectable family to read its rule, keyboard controls and worked example.";
                return;
            }
            try
            {
                var entry = PuzzleRulebook.Entry(info.FamilyId);
                ruleDetail.Text = $"{entry.FamilyName} · Stable ID {entry.FamilyId} · {entry.Category}\n" +
                    $"Answer mode: {entry.AnswerMode}\n\n" +
                    $"Rules: {entry.Rules}\n\n" +
                    $"Keyboard: {entry.Keyboard}\n\n" +
                    $"Worked example question (actual generator):\n{entry.ExampleQuestion}\n\n" +
                    $"Hint: {entry.ExampleHint}\nAnswer: {entry.ExampleAnswer}\nExplanation: {entry.ExampleExplanation}";
                ruleStatus.Text = "Rulebook entry tied to the live generator. Opening or reading it changes nothing.";
            }
            catch (Exception exception)
            {
                ruleDetail.Text = "Could not build this rulebook entry: " + exception.Message;
                ruleStatus.Text = "The rulebook could not generate this example.";
            }
        }

        void UpdateFixtureStep()
        {
            if (fixtureResult is null)
            {
                fixturePreview.Text = "Choose a reviewed local fixture to inspect its expected and actual outcome.";
                fixtureSummary.Text = "";
                previousStep.IsEnabled = false;
                nextStep.IsEnabled = false;
                return;
            }
            int count = fixtureResult.Steps.Count;
            fixtureStep = Math.Clamp(fixtureStep, 0, Math.Max(0, count - 1));
            var step = count == 0 ? null : fixtureResult.Steps[fixtureStep];
            var builder = new StringBuilder();
            if (step is not null)
                builder.AppendLine($"Step {fixtureStep + 1} of {count}: {step.Title}").AppendLine(step.Detail).AppendLine();
            builder.AppendLine("Expected: " + fixtureResult.Expected);
            builder.AppendLine("Actual: " + fixtureResult.Actual);
            builder.AppendLine(fixtureResult.Fixture.Counterexample
                ? $"Counterexample status: {(fixtureResult.Passed ? "reproduced (claim rejected by actual model)" : "not reproduced")}"
                : $"Fixture status: {(fixtureResult.Passed ? "matched" : "mismatch")}");
            builder.AppendLine(PuzzleFixtureResult.Boundary);
            fixturePreview.Text = builder.ToString().TrimEnd();
            fixtureSummary.Text = (fixtureResult.Fixture.Counterexample ? "Counterexample · " : "Fixture · ") + fixtureResult.Fixture.Title +
                " · " + (fixtureResult.Passed ? "documented behavior reproduced" : "unexpected mismatch");
            previousStep.IsEnabled = fixtureStep > 0;
            nextStep.IsEnabled = fixtureStep + 1 < count;
        }

        void RunFixture(PuzzleFixture? fixture)
        {
            if (fixture is null)
            {
                fixtureResult = null;
                fixtureStep = 0;
                UpdateFixtureStep();
                return;
            }
            try
            {
                fixtureResult = PuzzleSandbox.Run(fixture);
                fixtureStep = 0;
                fixtureStatus.Text = fixtureResult.Fixture.Counterexample
                    ? "Counterexample replay ready. Use Next step to follow the lane resolution and rejection."
                    : "Reviewed fixture replayed locally with the same model as checking.";
            }
            catch (Exception exception)
            {
                fixtureResult = null;
                fixtureStatus.Text = "Could not run this fixture: " + exception.Message;
            }
            UpdateFixtureStep();
        }

        fixtureList.SelectionChanged += (_, _) =>
        {
            if (fixtureList.SelectedItem is PuzzleFixture fixture) RunFixture(fixture);
            else RunFixture(null);
        };
        previousStep.Click += (_, _) =>
        {
            if (fixtureStep <= 0) return;
            fixtureStep--;
            UpdateFixtureStep();
        };
        nextStep.Click += (_, _) =>
        {
            if (fixtureResult is null || fixtureStep + 1 >= fixtureResult.Steps.Count) return;
            fixtureStep++;
            UpdateFixtureStep();
        };
        replayFixture.Click += (_, _) =>
        {
            if (fixtureList.SelectedItem is PuzzleFixture fixture) RunFixture(fixture);
        };
        replayCounterexample.Click += (_, _) =>
        {
            var counterexample = PuzzleSandbox.Fixtures.FirstOrDefault(fixture => fixture.Counterexample);
            if (counterexample is null)
            {
                fixtureStatus.Text = "No counterexample fixture is registered.";
                return;
            }
            fixtureList.SelectedItem = counterexample;
            if (!ReferenceEquals(fixtureList.SelectedItem, counterexample))
            {
                foreach (var item in fixtureList.Items)
                    if (ReferenceEquals(item, counterexample))
                    {
                        fixtureList.SelectedItem = item;
                        break;
                    }
            }
            RunFixture(counterexample);
            fixtureStep = 0;
            UpdateFixtureStep();
            fixtureStatus.Text = "Counterexample selected and replayed from step 1.";
        };

        void UpdateBossPreview()
        {
            if (bossOptions.SelectedItem is PuzzleBossOption option)
                bossPreview.Text = option.Title + "\n" + option.Preview + "\n\n" + option.BoardText;
            else
                bossPreview.Text = bossEncounter is null
                    ? "Choose a difficulty and start an optional encounter, or skip at any time."
                    : bossEncounter.Summary;
        }

        void UpdateBoss(string message)
        {
            bossState.Text = bossEncounter is null ? "No encounter is active." : bossEncounter.Summary;
            bossStatus.Text = message;
            var options = bossEncounter?.CurrentOptions ?? Array.Empty<PuzzleBossOption>();
            bossOptions.ItemsSource = options;
            bossOptions.IsEnabled = options.Length > 0;
            bossOptions.SelectedIndex = options.Length > 0 ? 0 : -1;
            resolveBoss.IsEnabled = options.Length > 0;
            skipBoss.IsEnabled = bossEncounter is not null && !bossEncounter.Finished;
            UpdateBossPreview();
        }

        bossOptions.SelectionChanged += (_, _) => UpdateBossPreview();
        startBoss.Click += (_, _) =>
        {
            var difficulty = bossDifficulty.SelectedIndex switch
            {
                0 => BossDifficulty.Gentle,
                2 => BossDifficulty.Challenging,
                _ => BossDifficulty.Standard
            };
            bossRuns++;
            bossEncounter = new PuzzleBossEncounter(difficulty, unchecked(1009 + bossRuns * 7919));
            UpdateBoss("Encounter started. Preview plans below; Skip encounter is always available.");
        };
        resolveBoss.Click += (_, _) =>
        {
            if (bossEncounter is null) return;
            int index = bossOptions.SelectedIndex;
            UpdateBoss(bossEncounter.Resolve(index));
        };
        skipBoss.Click += (_, _) =>
        {
            if (bossEncounter is null) return;
            bossEncounter.Skip();
            UpdateBoss("Encounter skipped immediately. You can close the studio or start another.");
        };

        void ShowReplayedSeed()
        {
            if (parsedSeed is null || replayedSeedPuzzle is null)
            {
                seedSummary.Text = "";
                seedPreview.Text = "";
                return;
            }
            seedSummary.Text = PuzzleSeedCodec.Describe(parsedSeed);
            seedPreview.Text = FormatPuzzleExample(new PuzzleExample(parsedSeed.FamilyId,
                PuzzleCatalogue.Find(parsedSeed.FamilyId).Name, PuzzleCatalogue.Find(parsedSeed.FamilyId).Category,
                parsedSeed.Difficulty, parsedSeed.Seed, replayedSeedPuzzle));
        }

        void ReplaySeedCode()
        {
            if (!PuzzleSeedCodec.TryParse(seedCode.Text, out var challenge, out string error) || challenge is null)
            {
                parsedSeed = null;
                replayedSeedPuzzle = null;
                seedStatus.Text = "Seed code rejected: " + error;
                seedSummary.Text = "";
                seedPreview.Text = "";
                return;
            }
            try
            {
                parsedSeed = challenge;
                replayedSeedPuzzle = PuzzleSeedCodec.Replay(challenge);
                seedStatus.Text = "Seed code validated and replayed with generator version " + PuzzleSeedCodec.CurrentVersion + ". Seed and difficulty are reproduced without changing the session.";
                ShowReplayedSeed();
            }
            catch (Exception exception)
            {
                parsedSeed = null;
                replayedSeedPuzzle = null;
                seedStatus.Text = "Seed code replay failed: " + exception.Message;
                seedSummary.Text = "";
                seedPreview.Text = "";
            }
        }

        buildSeed.Click += (_, _) =>
        {
            int familyIndex = seedFamily.SelectedIndex;
            if (familyIndex < 0 || familyIndex >= PuzzleCatalogue.Families.Count)
            {
                seedStatus.Text = "Choose a selectable family first.";
                return;
            }
            if (!int.TryParse(seedValue.Text.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int seed))
            {
                seedStatus.Text = "Seed must be a nonnegative whole number up to 2147483647.";
                return;
            }
            var difficulty = seedDifficulty.SelectedIndex switch
            {
                0 => PuzzleDifficulty.Gentle,
                2 => PuzzleDifficulty.Advanced,
                _ => PuzzleDifficulty.Standard
            };
            seedCode.Text = PuzzleSeedCodec.Format(new PuzzleSeedChallenge(PuzzleSeedCodec.CurrentVersion,
                PuzzleCatalogue.Families[familyIndex].FamilyId, seed, difficulty));
            seedStatus.Text = "Seed code built with generator version 1. Choose Replay code to validate and reproduce it.";
        };
        replaySeed.Click += (_, _) => ReplaySeedCode();
        copySeed.Click += (_, _) =>
        {
            if (!PuzzleSeedCodec.TryParse(seedCode.Text, out var challenge, out string error) || challenge is null)
            {
                seedStatus.Text = "Cannot copy: " + error;
                return;
            }
            string text = PuzzleSeedCodec.Describe(challenge);
            WorkspacePicker.CopyText(text, message => seedStatus.Text = message, "seed challenge");
        };

        void UpdateCollectionPreview(PuzzleFamilyInfo? info)
        {
            if (info is null)
            {
                collectionPreview.Text = "No selectable family matches the current filters.";
                return;
            }
            try
            {
                var tier = PuzzleDifficultyCalibration.EffectiveDifficulty(accepted, info.FamilyId);
                var example = PuzzleCatalogue.Example(info.FamilyId, tier);
                collectionPreview.Text = FormatPuzzleExample(example);
                collectionStatus.Text = "Example preview shown before Practice. Nothing started; choose Practice selected family to open an independent optional practice window.";
            }
            catch (Exception exception)
            {
                collectionPreview.Text = "Could not generate this example: " + exception.Message;
                collectionStatus.Text = "Example preview unavailable.";
            }
        }

        void RefreshCollection()
        {
            PuzzleDifficulty? difficulty = collectionDifficulty.SelectedIndex switch
            {
                1 => PuzzleDifficulty.Gentle,
                2 => PuzzleDifficulty.Standard,
                3 => PuzzleDifficulty.Advanced,
                _ => null
            };
            string? category = collectionCategory.SelectedIndex > 0 ? collectionCategory.SelectedItem as string : null;
            var previous = familyList.SelectedItem as PuzzleFamilyInfo;
            var matches = PuzzleCatalogue.Filter(collectionSearch.Text, category, difficulty);
            familyList.ItemsSource = matches;
            collectionCount.Text = matches.Length == 0 ? "No selectable families match the current filters." : $"{matches.Length:N0} of {PuzzleCatalogue.Families.Count:N0} selectable families.";
            if (matches.Length == 0)
            {
                familyList.SelectedIndex = -1;
                UpdateCollectionPreview(null);
                return;
            }
            var target = previous is not null && matches.Any(item => item.FamilyId == previous.FamilyId) ? previous : matches[0];
            familyList.SelectedItem = target;
            UpdateCollectionPreview(target);
        }

        familyList.SelectionChanged += (_, _) => UpdateCollectionPreview(familyList.SelectedItem as PuzzleFamilyInfo);
        collectionSearch.TextChanged += (_, _) => RefreshCollection();
        collectionCategory.SelectionChanged += (_, _) => RefreshCollection();
        collectionDifficulty.SelectionChanged += (_, _) => RefreshCollection();
        practiceFamily.Click += (_, _) =>
        {
            if (familyList.SelectedItem is not PuzzleFamilyInfo info)
            {
                collectionStatus.Text = "Choose a selectable family first.";
                return;
            }
            var tier = PuzzleDifficultyCalibration.EffectiveDifficulty(accepted, info.FamilyId);
            OpenPractice(info, tier);
        };
        copyExample.Click += (_, _) =>
        {
            if (familyList.SelectedItem is not PuzzleFamilyInfo info)
            {
                collectionStatus.Text = "Choose a selectable family first.";
                return;
            }
            var tier = PuzzleDifficultyCalibration.EffectiveDifficulty(accepted, info.FamilyId);
            var challenge = new PuzzleSeedChallenge(PuzzleSeedCodec.CurrentVersion, info.FamilyId,
                unchecked((1009 + info.FamilyId * 37) & int.MaxValue), tier);
            WorkspacePicker.CopyText(PuzzleSeedCodec.Describe(challenge), message => collectionStatus.Text = message, "example seed challenge");
        };

        ruleList.SelectionChanged += (_, _) => ShowRule(ruleList.SelectedItem as PuzzleFamilyInfo);
        ruleSearch.TextChanged += (_, _) => RefreshRules();
        ruleCategory.SelectionChanged += (_, _) => RefreshRules();

        calibrationList.SelectionChanged += (_, _) =>
        {
            if (suppressCalibrationEvents) return;
            calibrationSelected = calibrationList.SelectedItem as PuzzleFamilyInfo;
            if (calibrationSelected is null)
            {
                calibrationPreview.Text = "Choose a selectable family to preview an example before applying a preference.";
                return;
            }
            calibrationPreviewTier = PuzzleDifficultyCalibration.EffectiveDifficulty(draft, calibrationSelected.FamilyId);
            suppressCalibrationEvents = true;
            try
            {
                calibrationDifficulty.SelectedIndex = calibrationPreviewTier switch
                {
                    PuzzleDifficulty.Gentle => 0,
                    PuzzleDifficulty.Advanced => 2,
                    _ => 1
                };
            }
            finally { suppressCalibrationEvents = false; }
            UpdateCalibrationPreview();
        };
        calibrationSearch.TextChanged += (_, _) => RefreshCalibrationFamilies();
        calibrationCategory.SelectionChanged += (_, _) => RefreshCalibrationFamilies();

        tabs.Items.Add(WorkspaceDialog.Page("Collection", "Search", collectionPanel));
        tabs.Items.Add(WorkspaceDialog.Page("Seed challenge", "Copy", seedPanel));
        tabs.Items.Add(WorkspaceDialog.Page("Boss encounter", "Play", bossPanel));
        tabs.Items.Add(WorkspaceDialog.Page("Rulebook", "Info", rulePanel));
        tabs.Items.Add(WorkspaceDialog.Page("Fixtures", "Check", fixturePanel));
        tabs.Items.Add(WorkspaceDialog.Page("Calibration", "Settings", calibrationPanel));
        root.Children.Add(tabs);
        Content = root;

        tabs.SelectedIndex = Math.Clamp((int)initialTab, 0, tabs.Items.Count - 1);
        PreviewKeyDown += (_, args) =>
        {
            Key key = args.Key == Key.System ? args.SystemKey : args.Key;
            if (Keyboard.Modifiers == ModifierKeys.Alt && key is Key.D1 or Key.D2 or Key.D3 or Key.D4 or Key.D5 or Key.D6)
            {
                tabs.SelectedIndex = key switch
                {
                    Key.D1 => 0,
                    Key.D2 => 1,
                    Key.D3 => 2,
                    Key.D4 => 3,
                    Key.D5 => 4,
                    _ => 5
                };
                args.Handled = true;
            }
        };
        Loaded += (_, _) =>
        {
            RefreshCollection();
            RefreshRules();
            ShowRule(ruleList.SelectedItem as PuzzleFamilyInfo);
            RefreshSigils();
            RefreshCalibrationFamilies();
            UpdateCalibrationState();
            UpdateCalibrationPreview();
            UpdateBoss("No encounter is active. Start one or skip at any time.");
            fixtureList.SelectedIndex = 0;
            UpdateFixtureStep();
            ReplaySeedCode();
            tabs.Focus();
        };
    }

    private static string FormatPuzzleExample(PuzzleExample example)
    {
        var puzzle = example.Puzzle;
        var builder = new StringBuilder();
        builder.AppendLine($"{example.FamilyName} · Stable ID {example.FamilyId} · {example.Category}");
        builder.AppendLine($"Difficulty: {PuzzleCatalogue.DifficultyLabel(example.Difficulty)} · Example seed: {example.Seed}");
        builder.AppendLine("Parameters: " + PuzzleCatalogue.Find(example.FamilyId).Parameters);
        builder.AppendLine();
        builder.AppendLine("Example question:");
        builder.AppendLine(puzzle.Question);
        builder.AppendLine();
        builder.AppendLine("Hint: " + puzzle.Hint);
        builder.AppendLine("Answer: " + puzzle.Answer);
        builder.AppendLine("Explanation: " + puzzle.Explanation);
        if (puzzle.SliderLayout is { } layout)
        {
            builder.AppendLine();
            builder.AppendLine(PuzzleRulebook.DescribeBoard(InscryptionSliderBoard.Parse(layout)));
        }
        return builder.ToString().TrimEnd();
    }

    private void OpenPractice(PuzzleFamilyInfo info, PuzzleDifficulty difficulty)
    {
        var practice = new Window
        {
            Title = "Practice · " + info.Name,
            Width = 780,
            Height = 740,
            MinWidth = 400,
            MinHeight = 340,
            MaxHeight = SystemParameters.WorkArea.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            Owner = this
        };
        int seed = unchecked((1009 + info.FamilyId * 37) & int.MaxValue);
        var recap = new List<PuzzlePracticeAttempt>();
        void ClosePractice() => practice.Close();
        void ShowRecap()
        {
            var dialog = new Window
            {
                Title = "Practice recap · " + info.Name,
                Width = 760,
                Height = 600,
                MinWidth = 360,
                MinHeight = 300,
                MaxHeight = SystemParameters.WorkArea.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false,
                Owner = practice
            };
            var body = new StackPanel();
            var summary = new TextBlock { Text = PuzzlePracticeRecap.Summarize(recap).Text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
            AutomationProperties.SetName(summary, "Practice recap summary");
            AutomationProperties.SetLiveSetting(summary, AutomationLiveSetting.Polite);
            var list = new ListBox { ItemsSource = recap.ToArray(), DisplayMemberPath = nameof(PuzzlePracticeAttempt.Label), MaxHeight = 150, MinHeight = 60, Margin = new Thickness(0, 0, 0, 8) };
            AutomationProperties.SetName(list, "Recorded practice recap items");
            AutomationProperties.SetHelpText(list, "Select an item to read its question, answer and explanation. The recap is memory-only and never saved to task or history files.");
            var detail = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MinHeight = 180, MaxHeight = 260, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            AutomationProperties.SetName(detail, "Practice recap item detail");
            AutomationProperties.SetHelpText(detail, "Read-only detail for the selected recorded practice item.");
            list.SelectionChanged += (_, _) => detail.Text = list.SelectedItem is PuzzlePracticeAttempt item
                ? PuzzlePracticeRecap.Format(item)
                : recap.Count == 0 ? "No completed or skipped practice puzzles yet. Solve, reveal or skip a practice puzzle to add it." : "Select an item to read its question, answer and explanation.";
            var footer = new StackPanel();
            var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
            AutomationProperties.SetName(feedback, "Practice recap copy feedback");
            AutomationProperties.SetLiveSetting(feedback, AutomationLiveSetting.Polite);
            footer.Children.Add(feedback);
            var actions = WorkspaceDialog.Actions();
            WorkspacePicker.Action(actions, "Copy recap", "Copy", () => WorkspacePicker.CopyText(PuzzlePracticeRecap.CopyText(recap), message => feedback.Text = message, "practice recap"));
            WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
            footer.Children.Add(actions);
            body.Children.Add(summary);
            body.Children.Add(new Label { Content = "Recorded practice items", Target = list });
            body.Children.Add(list);
            body.Children.Add(new Label { Content = "Selected item", Target = detail });
            body.Children.Add(detail);
            dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(dialog.Title, "Note",
                "Memory-only recap for this practice window. Closing the window clears it; nothing is saved, and cabinet slider boards are not recorded here."), body, footer);
            dialog.Loaded += (_, _) => { if (recap.Count > 0) list.SelectedIndex = 0; list.Focus(); };
            WorkspaceDialog.Show(dialog, practice);
        }
        void LoadCurrent()
        {
            var spec = PuzzleDifficultyCalibration.Replay(info.FamilyId, seed, difficulty);
            if (spec.SliderLayout is { } layout)
            {
                practice.Content = new InscryptionSliderView(InscryptionSliderBoard.Parse(layout), NextPractice, ClosePractice, ClosePractice,
                    ClosePractice, heading: "Puzzle practice · " + info.Name, continuationLabel: "Next practice board", practiceMode: true);
            }
            else
            {
                practice.Content = new FocusExitPuzzle(spec, NextPractice, ClosePractice, ClosePractice,
                    "Next practice puzzle", ClosePractice, null, practiceMode: true,
                    recordPractice: attempt => recap.Add(attempt), showPracticeRecap: ShowRecap, practiceFamily: info.Name);
            }
        }
        void NextPractice()
        {
            seed = seed == int.MaxValue ? 0 : seed + 1;
            LoadCurrent();
        }
        LoadCurrent();
        WorkspaceDialog.Show(practice, this);
    }
}
