using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus.Exit;

/// <summary>Certainty checks between the optional puzzle and final typed declaration.</summary>
/// <remarks>Every action is explicit; no countdown, puzzle result or unfinished responsibility prevents leaving.</remarks>
internal sealed class FocusExitChallenge : UserControl
{
    /// <summary>Creates one certainty stage using the captured task state and voluntary alternatives.</summary>
    /// <param name="final">True for the final 10,000 percent check.</param>
    /// <param name="onBreak">Whether a break is currently active.</param>
    /// <param name="invitation">Stable reflection selected for this attempt.</param>
    /// <param name="sprint">Explicit short sprint action, or null when one already runs.</param>
    /// <param name="rest">Start or retain a break and cancel exit.</param>
    /// <param name="proceed">Advance to the next check or open the final typed declaration.</param>
    /// <param name="resume">Cancel exit without changing recorded state.</param>
    /// <param name="emergency">Independent emergency recovery.</param>
    /// <param name="resumePausedSprint">Explicitly resume an existing paused timer without resetting it, when available.</param>
    internal FocusExitChallenge(bool final, bool onBreak, string invitation, Action<int>? sprint,
        Action rest, Action proceed, Action resume, Action emergency, Action? resumePausedSprint)
    {
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = invitation, FontSize = 18, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) });
        body.Children.Add(new TextBlock { Text = onBreak ? "Your break is still available. You can keep resting without restarting work." :
            "You can choose a smaller next step instead of another full work session.", TextWrapping = TextWrapping.Wrap });
        var options = new WrapPanel { Margin = new Thickness(0, 8, 0, 8) };
        if (sprint is not null)
        {
            WorkspacePicker.Action(options, onBreak ? "Resume for 2 minutes" : "Just 2 more minutes", "Play", () => sprint(2));
            WorkspacePicker.Action(options, "One-minute quick win", "Play", () => sprint(1));
            WorkspacePicker.Action(options, "Five-minute encore", "Play", () => sprint(5));
        }
        if (resumePausedSprint is not null)
            WorkspacePicker.Action(options, "Resume paused sprint", "Play", resumePausedSprint);
        WorkspacePicker.Action(options, onBreak ? "Keep resting" : "Take a break instead", "Break", rest);
        body.Children.Add(options);
        body.Children.Add(new TextBlock { Text = "These are choices, not requirements. You can finish now without doing more work.", TextWrapping = TextWrapping.Wrap });
        var actions = WorkspaceDialog.Actions();
        var back = WorkspacePicker.Action(actions, onBreak ? "Return to break" : "Return to task", "Back", resume);
        back.IsCancel = true;
        WorkspacePicker.Action(actions, final ? "Yes, 10000% sure — type statement" : "Yes, 1000% sure — next check", "Check", proceed);
        WorkspacePicker.Action(actions, "Emergency exit…", "Exit", emergency);
        Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(final ? "4 of 5 · 10000% sure?" : "3 of 5 · 1000% sure?", "Note",
            final ? "The final step is a typed statement. You can still cancel there." : "Still choosing to leave?"), body, actions);
        WorkspacePicker.EnableActionArrows(this);
        Loaded += (_, _) => back.Focus();
    }
}
