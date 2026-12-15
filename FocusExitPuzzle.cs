using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

/// <summary>Optional brain teaser with immediate access to verification and independent emergency recovery.</summary>
internal sealed class FocusExitPuzzle : UserControl
{
    /// <summary>Shows a session puzzle with optional hints and a solution, never a requirement to answer.</summary>
    internal FocusExitPuzzle(FocusExitPuzzleSpec puzzle, Action verify, Action resume, Action emergency)
    {
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = puzzle.Category, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) });
        var question = new TextBlock { Text = puzzle.Question, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
        var answer = new TextBox { MinHeight = 32, Margin = new Thickness(0, 4, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(answer, "Puzzle answer");
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        var hint = new TextBlock { Text = "Hints are available immediately. Take as much or as little time as you like.", TextWrapping = TextWrapping.Wrap };
        var puzzleActions = new WrapPanel();
        var footer = WorkspaceDialog.Actions();
        var proceed = WorkspacePicker.Action(footer, "Skip puzzle & continue", "Check", verify);
        WorkspacePicker.Action(footer, "Return to task", "Back", resume).IsCancel = true;
        WorkspacePicker.Action(footer, "Emergency exit…", "Exit", emergency);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        bool finished = false;
        bool hintRevealed = false;

        void RevealHint()
        {
            if (finished || hintRevealed)
                return;
            hintRevealed = true;
            hint.Text = "Hint: " + puzzle.Hint;
            timer.Stop();
        }

        timer.Tick += (_, _) => RevealHint();

        void Finish(string message, string status)
        {
            finished = true;
            timer.Stop();
            feedback.Text = message;
            hint.Text = status;
            proceed.Content = "Continue to verification";
            proceed.Focus();
        }

        void Check()
        {
            if (finished)
                return;
            if (!int.TryParse(answer.Text.Trim(), out _))
            {
                feedback.Text = "Enter a whole number, reveal the solution, or skip.";
                answer.Focus();
                return;
            }
            if (puzzle.Matches(answer.Text))
                Finish("Correct! " + puzzle.Explanation, "Puzzle solved.");
            else
            {
                feedback.Text = "Not quite. Try again or skip.";
                answer.Focus();
                answer.SelectAll();
            }
        }

        body.Children.Add(question);
        body.Children.Add(new Label { Content = "Your answer (whole number)", Target = answer });
        body.Children.Add(answer);
        WorkspacePicker.Action(puzzleActions, "Check answer", "Check", Check);
        WorkspacePicker.Action(puzzleActions, "Reveal hint", "List", RevealHint);
        WorkspacePicker.Action(puzzleActions, "Show solution", "Info", () =>
        {
            if (!finished)
                Finish($"Answer: {puzzle.Answer}. {puzzle.Explanation}", "Solution revealed.");
        });
        body.Children.Add(puzzleActions);
        body.Children.Add(feedback);
        body.Children.Add(hint);
        body.Children.Add(new TextBlock { Text = "You can continue immediately without answering. Emergency exit is also independent.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        answer.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None)
                return;
            args.Handled = true;
            Check();
        };
        Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("Optional brain teaser", "Note", "Try a puzzle, reveal the solution, or continue immediately."), body, footer);
        Loaded += (_, _) =>
        {
            if (!finished && !hintRevealed)
                timer.Start();
            answer.Focus();
        };
        Unloaded += (_, _) => timer.Stop();
    }
}
