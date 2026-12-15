using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

/// <summary>Offers a playful, voluntary focus detour before the independent puzzle stage.</summary>
internal sealed class FocusExitChallenge : UserControl
{
    private static readonly string[] Invitations =
    {
        "A tiny encore? Two minutes can be enough to get a thought onto the page.",
        "Plot twist: the next five minutes could make returning easier.",
        "One last checkpoint? Leave a breadcrumb for your future self.",
        "The next step need not be heroic. One small action is enough.",
        "You can finish here, or give the current thought a little room to breathe.",
        "Would a tiny victory make a more satisfying ending?",
        "The boss battle is optional. A single useful step might do.",
        "A change of pace might help. A short break is a valid choice, too."
    };

    /// <summary>Creates an optional menu without imposing a timer or progress requirement.</summary>
    internal FocusExitChallenge(FocusProgress progress, FocusCompanion companion, bool onBreak,
        Action<int>? sprint, Action? rest, Action nextStage, Action verify, Action resume, Action emergency)
    {
        var body = new StackPanel();
        string invitation = onBreak ? "Already taking a break? You can keep resting or leave." :
            progress.IsComplete && companion.NextStepIndex < 0 ? "Your recorded goal is reached. An encore is entirely optional." :
            Invitations[Random.Shared.Next(Invitations.Length)];
        body.Children.Add(new TextBlock { Text = invitation, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
        var options = new WrapPanel();
        if (sprint is not null)
        {
            WorkspacePicker.Action(options, "Just 2 more minutes", "Play", () => sprint(2));
            WorkspacePicker.Action(options, "Five-minute encore", "Play", () => sprint(5));
            WorkspacePicker.Action(options, "One-minute quick win", "Play", () => sprint(1));
        }
        WorkspacePicker.Action(options, "One more useful step", "Back", resume);
        if (rest is not null)
            WorkspacePicker.Action(options, "Take a break", "Break", rest);
        body.Children.Add(options);
        body.Children.Add(new TextBlock { Text = "No extra work is required. Continue whenever you are ready.", TextWrapping = TextWrapping.Wrap });
        var actions = WorkspaceDialog.Actions();
        WorkspacePicker.Action(actions, "Try a puzzle", "Note", nextStage);
        var skip = WorkspacePicker.Action(actions, "Skip to verification", "Check", verify);
        skip.IsDefault = true;
        WorkspacePicker.Action(actions, "Return to task", "Back", resume).IsCancel = true;
        WorkspacePicker.Action(actions, "Emergency exit…", "Exit", emergency);
        Content = WorkspaceDialog.Form(WorkspaceDialog.Heading("One more thing?", "Note", "A voluntary encore before leaving."), body, actions);
        WorkspacePicker.EnableActionArrows(this);
        Loaded += (_, _) => skip.Focus();
    }
}
