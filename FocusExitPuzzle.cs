using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

/// <summary>A separate brain-teaser screen. Challenge timing is advisory and never gates exit.</summary>
internal sealed class FocusExitPuzzle : UserControl
{
    /// <summary>Shows the session's generated puzzle with timed encouragement and an always-available exit route.</summary>
    internal FocusExitPuzzle(FocusExitPuzzleSpec puzzle, Action verify, Action resume, Action emergency)
    {
        var body = new StackPanel();
        var question = new TextBlock { Text = puzzle.Question, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
        var answer = new TextBox { MaxLength = 32, Margin = new Thickness(0, 8, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(answer, "Puzzle answer");
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var hint = new TextBlock { Text = "Try the puzzle for 30 seconds if you want a challenge.", TextWrapping = TextWrapping.Wrap };
        var puzzleActions = new WrapPanel();
        var footer = WorkspaceDialog.Actions();
        var proceed = WorkspacePicker.Action(footer, "Continue to verification", "Check", verify);
        WorkspacePicker.Action(footer, "Return to task", "Back", resume).IsCancel = true;
        WorkspacePicker.Action(footer, "Emergency exit…", "Exit", emergency);
        var watch = new Stopwatch();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        bool solved = false;
        void Tick()
        {
            if (solved) return;
            double seconds = watch.Elapsed.TotalSeconds;
            if (seconds >= 30)
            {
                hint.Text = "Challenge window complete. Keep trying, or skip to verification.";
                proceed.Content = "Skip puzzle & continue";
                timer.Stop();
            }
            else if (seconds >= 15)
                hint.Text = "Hint: " + puzzle.Hint;
        }
        timer.Tick += (_, _) => Tick();
        void Check()
        {
            solved = puzzle.Matches(answer.Text);
            feedback.Text = solved ? "Correct! " + puzzle.Explanation : "Not quite. Try again or continue to verification.";
            if (solved)
            {
                timer.Stop();
                hint.Text = "Puzzle solved.";
                proceed.Content = "Continue to verification";
                proceed.Focus();
            }
        }
        body.Children.Add(question);
        body.Children.Add(answer);
        WorkspacePicker.Action(puzzleActions, "Check answer", "Check", Check);
        WorkspacePicker.Action(puzzleActions, "Reveal hint", "List", () => hint.Text = "Hint: " + puzzle.Hint);
        body.Children.Add(puzzleActions);
        body.Children.Add(feedback);
        body.Children.Add(hint);
        body.Children.Add(new TextBlock { Text = "You can continue immediately without answering. Emergency exit is also independent.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        answer.PreviewKeyDown += (_, args) =>
        {
            if (args.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None) return;
            args.Handled = true;
            Check();
        };
        Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("Solve a puzzle", "Note", "A fresh puzzle for your focus session."), body, footer);
        Loaded += (_, _) => { watch.Start(); timer.Start(); answer.Focus(); };
        Unloaded += (_, _) => { timer.Stop(); watch.Stop(); };
    }
}
