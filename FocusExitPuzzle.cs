using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

/// <summary>Optional brain teaser with immediate access to verification and independent emergency recovery.</summary>
internal sealed class FocusExitPuzzle : UserControl
{
    /// <summary>Shows a session puzzle with optional hints and a solution, never a requirement to answer.</summary>
    /// <param name="puzzle">Stable generated puzzle and canonical answer.</param>
    /// <param name="verify">Next ordinary exit stage, independent of answer.</param>
    /// <param name="resume">Cancel ordinary exit.</param>
    /// <param name="emergency">Independent emergency exit.</param>
    /// <param name="continuationLabel">Action label after completing or revealing the puzzle.</param>
    /// <param name="returnToCabinet">Optional return to the existing cabinet view.</param>
    /// <param name="announce">Optional callback that applies workspace announcement verbosity before a local live-region event.</param>
    /// <param name="practiceMode">True inside the standalone puzzle studio; removes exit-session actions and keeps practice voluntary.</param>
    /// <param name="recordPractice">Optional memory-only callback for completed or skipped practice puzzles.</param>
    /// <param name="showPracticeRecap">Optional practice-window callback that opens the memory-only recap.</param>
    /// <param name="practiceFamily">Optional family name shown in practice recap entries.</param>
    internal FocusExitPuzzle(FocusExitPuzzleSpec puzzle, Action verify, Action resume, Action emergency,
        string continuationLabel = "Continue", Action? returnToCabinet = null, Func<StatusAnnouncementKind, string, bool>? announce = null, bool practiceMode = false,
        Action<PuzzlePracticeAttempt>? recordPractice = null, Action? showPracticeRecap = null, string? practiceFamily = null)
    {
        if (puzzle.SliderLayout is { } sliderLayout)
        {
            Content = new InscryptionSliderView(InscryptionSliderBoard.Parse(sliderLayout), verify, resume, emergency, returnToCabinet,
                heading: practiceMode ? "Puzzle practice · cabinet sliders" : "Inscryption · cabinet sliders",
                continuationLabel: continuationLabel, announce: announce, practiceMode: practiceMode);
            return;
        }
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = string.IsNullOrEmpty(puzzle.Group) ? puzzle.Category : puzzle.Group + " · " + puzzle.Category, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) });
        var question = new TextBlock { Text = puzzle.Question, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
        var attemptLabel = new TextBlock { Text = "No attempts yet · unlimited attempts", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
        int attempts = 0;
        var answer = new TextBox { MinHeight = 32, UndoLimit = -1, Margin = new Thickness(0, 4, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(answer, "Puzzle answer");
        var choices = new ListBox { ItemsSource = puzzle.Choices, Margin = new Thickness(0, 4, 0, 8), MinHeight = 48, MaxHeight = 320 };
        WorkspaceDialog.WrapList(choices);
        System.Windows.Automation.AutomationProperties.SetName(choices, "Puzzle answer choices");
        void FocusAnswer()
        {
            if (puzzle.IsChoice)
            {
                choices.Focus();
                if (choices.SelectedIndex >= 0)
                    WorkspacePicker.FocusResults(choices);
            }
            else
                answer.Focus();
        }
        string Submission() => puzzle.IsChoice ? choices.SelectedItem as string ?? "" : answer.Text;
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        void AnnounceSignal(string message)
        {
            if (announce is not null && !announce(StatusAnnouncementKind.PuzzleFeedback, message)) return;
            AutomationProperties.SetName(feedback, WorkspaceAnnouncements.Concise(message));
            if (feedback.IsLoaded && UIElementAutomationPeer.CreatePeerForElement(feedback) is { } peer)
                peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        var hint = new TextBlock { Text = "Hints are available immediately. Take as much or as little time as you like.", TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(hint, System.Windows.Automation.AutomationLiveSetting.Polite);
        var copyStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(copyStatus, System.Windows.Automation.AutomationLiveSetting.Polite);
        var puzzleActions = new WrapPanel();
        var footer = WorkspaceDialog.Actions();
        bool finished = false;
        bool hintRevealed = false;
        var proceed = WorkspacePicker.Action(footer, practiceMode ? "Next practice puzzle" : "Skip puzzle & continue", "Check", () =>
        {
            if (!finished)
            {
                RecordAttempt(PuzzlePracticeOutcome.Skipped);
                AnnounceSignal(practiceMode ? "Practice puzzle skipped. Next practice puzzle." : "Puzzle skipped.");
            }
            else
                AnnounceSignal(practiceMode ? "Next practice puzzle." : "Puzzle skipped.");
            verify();
        });
        if (returnToCabinet is not null) WorkspacePicker.Action(footer, practiceMode ? "Back to collection" : "Return to cabinet", "Back", returnToCabinet);
        if (practiceMode && showPracticeRecap is not null)
            WorkspacePicker.Action(footer, "Practice recap…", "Note", showPracticeRecap);
        if (!practiceMode)
        {
            WorkspacePicker.Action(footer, "Return to task", "Back", resume).IsCancel = true;
            WorkspacePicker.Action(footer, "Emergency exit…", "Exit", emergency);
        }
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        Button? checkButton = null, hintButton = null, solutionButton = null, clearButton = null, copyHintButton = null, copySolutionButton = null;

        void RevealHint()
        {
            if (finished || hintRevealed)
                return;
            hintRevealed = true;
            if (copyHintButton is not null) copyHintButton.IsEnabled = true;
            hint.Text = "Hint: " + puzzle.Hint;
            if (hintButton is not null) hintButton.IsEnabled = false;
            timer.Stop();
            AnnounceSignal("Hint revealed.");
        }

        timer.Tick += (_, _) => RevealHint();

        void RecordAttempt(PuzzlePracticeOutcome outcome)
        {
            if (!practiceMode || recordPractice is null) return;
            var attempt = new PuzzlePracticeAttempt(practiceFamily ?? (string.IsNullOrWhiteSpace(puzzle.Group) ? puzzle.Category : puzzle.Group),
                puzzle.Group, puzzle.Category, puzzle.Question, puzzle.Answer, puzzle.Explanation, attempts, hintRevealed, outcome);
            if (PuzzlePracticeRecap.ValidAll(new[] { attempt })) recordPractice(attempt);
        }

        void Finish(string message, string status, PuzzlePracticeOutcome outcome)
        {
            finished = true;
            RecordAttempt(outcome);
            timer.Stop();
            feedback.Text = message;
            hint.Text = status;
            answer.IsReadOnly = true;
            choices.IsEnabled = false;
            foreach (Button? action in new[] { checkButton, hintButton, solutionButton, clearButton })
                if (action is not null) action.IsEnabled = false;
            if (copySolutionButton is not null) copySolutionButton.IsEnabled = true;
            attemptLabel.Text = $"{attempts} checked attempt(s) · {status}";
            AnnounceSignal(status);
            proceed.Content = continuationLabel;
            proceed.Focus();
        }

        void Check()
        {
            if (finished)
                return;
            string submission = Submission();
            if (!puzzle.IsValidSubmission(submission))
            {
                feedback.Text = puzzle.IsChoice ? "Select an answer, reveal the solution, or skip." :
                    puzzle.IsNumeric ? "Enter a whole number, reveal the solution, or skip." : "Enter an answer, reveal the solution, or skip.";
                AnnounceSignal("Enter or select an answer, or skip.");
                FocusAnswer();
                return;
            }
            attempts++;
            attemptLabel.Text = $"{attempts} checked attempt(s) · unlimited attempts";
            if (puzzle.Matches(submission))
                Finish("Correct! " + puzzle.Explanation, "Puzzle solved.", PuzzlePracticeOutcome.Solved);
            else
            {
                feedback.Text = "Not quite. Try again or skip.";
                AnnounceSignal("Not correct. Try again or skip.");
                FocusAnswer();
                if (!puzzle.IsChoice)
                    answer.SelectAll();
            }
        }

        body.Children.Add(question);
        if (puzzle.Group == "Wordle & minigames" && puzzle.Question.Contains("G = exact", StringComparison.Ordinal))
        {
            var legend = new WrapPanel { Margin = new Thickness(0, 8, 0, 4) };
            foreach (var (mark, label) in new[] { ("G", "Exact position"), ("Y", "Wrong position"), ("X", "Absent or exhausted") })
            {
                var tile = new Border { BorderBrush = SystemColors.ControlDarkBrush, BorderThickness = new Thickness(1), Padding = new Thickness(6), Margin = new Thickness(0, 0, 6, 4) };
                tile.Child = new TextBlock { Text = mark + " · " + label, TextWrapping = TextWrapping.Wrap };
                legend.Children.Add(tile);
            }
            body.Children.Add(legend);
        }
        body.Children.Add(attemptLabel);
        Control response = puzzle.IsChoice ? choices : answer;
        body.Children.Add(new Label { Content = puzzle.IsChoice ? "Choose your answer" : puzzle.IsNumeric ? "Your answer (whole number)" : "Your answer (text)", Target = response });
        body.Children.Add(response);
        checkButton = WorkspacePicker.Action(puzzleActions, "Check answer", "Check", Check);
        hintButton = WorkspacePicker.Action(puzzleActions, "Reveal hint", "List", RevealHint);
        solutionButton = WorkspacePicker.Action(puzzleActions, "Show solution", "Info", () =>
        {
            if (!finished)
                Finish($"Answer: {puzzle.Answer}. {puzzle.Explanation}", "Solution revealed.", PuzzlePracticeOutcome.SolutionRevealed);
        });
        clearButton = WorkspacePicker.Action(puzzleActions, "Clear answer", "Close", () =>
        {
            if (finished) return;
            answer.Clear();
            choices.SelectedIndex = -1;
            feedback.Text = "";
            FocusAnswer();
        });
        WorkspacePicker.Action(puzzleActions, "Copy question", "Copy", () => WorkspacePicker.CopyText(puzzle.Question, message => copyStatus.Text = message));
        copyHintButton = WorkspacePicker.Action(puzzleActions, "Copy revealed hint", "Copy", () => WorkspacePicker.CopyText(puzzle.Hint, message => copyStatus.Text = message));
        copyHintButton.IsEnabled = false;
        copySolutionButton = WorkspacePicker.Action(puzzleActions, "Copy solution", "Copy", () => WorkspacePicker.CopyText(puzzle.Answer + Environment.NewLine + puzzle.Explanation, message => copyStatus.Text = message));
        copySolutionButton.IsEnabled = false;
        WorkspacePicker.Action(puzzleActions, "Inscryption sliders…", "Note", () =>
        {
            var previous = Content;
            Content = new InscryptionSliderView(InscryptionSliderBoard.Practice(Random.Shared), verify, resume, emergency, () => Content = previous,
                continuationLabel: continuationLabel, announce: announce, practiceMode: practiceMode);
        });
        WorkspacePicker.Action(puzzleActions, "Expert cabinet sliders…", "Note", () =>
        {
            var previous = Content;
            Content = new InscryptionSliderView(InscryptionSliderBoard.ExpertPractice(Random.Shared), verify, resume, emergency, () => Content = previous,
                heading: "Expert cabinet sliders", continuationLabel: continuationLabel, announce: announce, practiceMode: practiceMode);
        });
        WorkspacePicker.Action(puzzleActions, "Master cabinet sliders…", "Note", () =>
        {
            var previous = Content;
            Content = new InscryptionSliderView(InscryptionSliderBoard.MasterPractice(Random.Shared), verify, resume, emergency, () => Content = previous,
                heading: "Master cabinet sliders", continuationLabel: continuationLabel, announce: announce, practiceMode: practiceMode);
        });
        WorkspacePicker.Action(puzzleActions, "Tactician cabinet sliders…", "Note", () =>
        {
            var previous = Content;
            Content = new InscryptionSliderView(InscryptionSliderBoard.TacticianPractice(Random.Shared), verify, resume, emergency, () => Content = previous,
                heading: "Tactician cabinet sliders", continuationLabel: continuationLabel, announce: announce, practiceMode: practiceMode);
        });
        WorkspacePicker.Action(puzzleActions, "Conductor cabinet sliders…", "Note", () =>
        {
            var previous = Content;
            Content = new InscryptionSliderView(InscryptionSliderBoard.ConductorPractice(Random.Shared), verify, resume, emergency, () => Content = previous,
                heading: "Conductor cabinet sliders", continuationLabel: continuationLabel, announce: announce, practiceMode: practiceMode);
        });
        WorkspacePicker.Action(puzzleActions, "Echo cabinet sliders…", "Note", () =>
        {
            var previous = Content;
            Content = new InscryptionSliderView(InscryptionSliderBoard.EchoPractice(Random.Shared), verify, resume, emergency, () => Content = previous,
                heading: "Echo cabinet sliders", continuationLabel: continuationLabel, announce: announce, practiceMode: practiceMode);
        });
        WorkspacePicker.Action(puzzleActions, "Relay cabinet sliders…", "Note", () =>
        {
            var previous = Content;
            Content = new InscryptionSliderView(InscryptionSliderBoard.RelayPractice(Random.Shared), verify, resume, emergency, () => Content = previous,
                heading: "Relay cabinet sliders", continuationLabel: continuationLabel, announce: announce, practiceMode: practiceMode);
        });
        WorkspacePicker.Action(puzzleActions, "Trident cabinet sliders…", "Note", () =>
        {
            var previous = Content;
            Content = new InscryptionSliderView(InscryptionSliderBoard.TridentPractice(Random.Shared), verify, resume, emergency, () => Content = previous,
                heading: "Trident cabinet sliders", continuationLabel: continuationLabel, announce: announce, practiceMode: practiceMode);
        });
        WorkspacePicker.Action(puzzleActions, "Circuit cabinet sliders…", "Note", () =>
        {
            var previous = Content;
            Content = new InscryptionSliderView(InscryptionSliderBoard.CircuitPractice(Random.Shared), verify, resume, emergency, () => Content = previous,
                heading: "Circuit cabinet sliders", continuationLabel: continuationLabel, announce: announce, practiceMode: practiceMode);
        });
        WorkspacePicker.Action(puzzleActions, "Chime cabinet sliders…", "Note", () =>
        {
            var previous = Content;
            Content = new InscryptionSliderView(InscryptionSliderBoard.ChimePractice(Random.Shared), verify, resume, emergency, () => Content = previous,
                heading: "Chime cabinet sliders", continuationLabel: continuationLabel, announce: announce, practiceMode: practiceMode);
        });
        WorkspacePicker.Action(puzzleActions, "Wing cabinet sliders…", "Note", () =>
        {
            var previous = Content;
            Content = new InscryptionSliderView(InscryptionSliderBoard.WingPractice(Random.Shared), verify, resume, emergency, () => Content = previous,
                heading: "Wing cabinet sliders", continuationLabel: continuationLabel, announce: announce, practiceMode: practiceMode);
        });
        if (!practiceMode)
            WorkspacePicker.Action(puzzleActions, "Puzzle collection & rulebook…", "Note", () => PuzzleStudioWindow.OpenStandalone(Window.GetWindow(this)));
        body.Children.Add(puzzleActions);
        body.Children.Add(copyStatus);
        body.Children.Add(feedback);
        body.Children.Add(hint);
        body.Children.Add(new TextBlock { Text = "You can continue immediately without answering. Emergency exit is also independent.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        answer.TextChanged += (_, _) => { if (!finished) feedback.Text = ""; };
        choices.SelectionChanged += (_, _) => { if (!finished) feedback.Text = ""; };
        response.PreviewKeyDown += (_, args) =>
        {
            if (!finished && args.Key == Key.Delete && Keyboard.Modifiers == ModifierKeys.None && puzzle.IsChoice)
            {
                choices.SelectedIndex = -1; feedback.Text = ""; args.Handled = true; return;
            }
            if (args.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None)
                return;
            args.Handled = true;
            Check();
        };
        var layout = WorkspaceDialog.Form(WorkspaceDialog.Heading(practiceMode ? "Optional puzzle practice" : "Optional brain teaser", "Note",
            practiceMode ? "Practice independently of any session or exit sequence. Nothing is saved or required." : "Try a puzzle, reveal the solution, or continue immediately."), body, footer);
        WorkspacePicker.EnableActionArrows(layout);
        Content = layout;
        Loaded += (_, _) =>
        {
            if (!finished && !hintRevealed)
                timer.Start();
            if (finished) proceed.Focus(); else FocusAnswer();
        };
        Unloaded += (_, _) => timer.Stop();
    }
}
