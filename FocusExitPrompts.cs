namespace Lockdown_and_Focus;

/// <summary>
/// Selects reflective, task-specific exit statements without repeating the last template.
/// </summary>
/// <remarks>Selection occurs only when opening an ordinary confirmation. The emergency statement remains predictable.</remarks>
internal sealed class FocusExitPrompts
{
    /// <summary>Original-style wording and reflective alternatives with quoted task titles; none are verified claims of completion.</summary>
    private static readonly string[] Templates =
    {
        "I, {0}, confirm that I have completed my task \"{1}\", as well as I am able, and confirm that I am ready to {2}.",
        "I have considered my goal for my task \"{1}\", and I deliberately choose to {2}.",
        "I know what I set out to accomplish with my task \"{1}\". I have considered my next step and choose to {2}.",
        "I have checked whether I need more time for my task \"{1}\", and I am ready to {2}.",
        "I can return to my task \"{1}\" later if I need to. Right now, I choose to {2}.",
        "I have considered doing one more useful step toward my task \"{1}\". I now choose to {2}.",
        "I remember why I started my task \"{1}\". Having considered that purpose, I choose to {2}.",
        "I have considered whether a short break would help me continue my task \"{1}\", and I choose to {2}.",
        "I am making a conscious decision about my task \"{1}\", rather than leaving on autopilot. I choose to {2}.",
        "I have considered the progress I made on my task \"{1}\", and I am ready to {2}.",
        "I have checked what remains to be done for my task \"{1}\". I choose to {2}.",
        "I can decide what is realistic for my task \"{1}\". After reflecting on that, I choose to {2}.",
        "I have given myself a moment to consider continuing my task \"{1}\", and I choose to {2}.",
        "I know that leaving my task \"{1}\" is a decision I can make deliberately. I am ready to {2}.",
        "I have considered my available time and energy for my task \"{1}\", and I choose to {2}.",
        "I have considered the smallest remaining step for my task \"{1}\". I choose to {2}.",
        "I have considered what I want to remember about my task \"{1}\" when I return. I choose to {2}.",
        "I have considered whether I am satisfied with today's progress on my task \"{1}\". I choose to {2}.",
        "I have considered whether this is a useful stopping point for my task \"{1}\". I am ready to {2}.",
        "I remember the intention I set for my task \"{1}\", and I choose to {2} after considering it.",
        "I have considered how to resume my task \"{1}\" later. I choose to {2}.",
        "I have considered whether I would benefit from finishing the current step of my task \"{1}\". I choose to {2}.",
        "I have considered whether my next action belongs to my task \"{1}\" or to another priority. I choose to {2}.",
        "I can acknowledge unfinished work on my task \"{1}\" without judgment. I choose to {2}.",
        "I have considered what would make my next session working on my task \"{1}\" easier. I choose to {2}.",
        "I have considered my reasons for leaving my task \"{1}\", and I am ready to {2}.",
        "I have considered what I have learned or achieved during my task \"{1}\". I choose to {2}.",
        "I have considered whether I need to rest or continue with my task \"{1}\". I choose to {2}.",
        "I have considered the goal I chose for my task \"{1}\", and I choose to {2} intentionally.",
        "I have considered whether I want to record my progress on my task \"{1}\" before I {2}. I am ready.",
        "I, {0}, have considered my intention for my task \"{1}\" and choose to {2}.",
        "I, {0}, am making an intentional choice about my task \"{1}\". I am ready to {2}.",
        "I have considered whether two more minutes on my task \"{1}\" would make returning easier. I choose to {2}.",
        "I have considered whether making my task \"{1}\" smaller would help. I choose to {2}.",
        "I have considered whether a brief rest would serve my task \"{1}\" better than stopping. I choose to {2}.",
        "I have considered what my future self would find useful when returning to my task \"{1}\". I choose to {2}.",
        "I can leave my task \"{1}\" unfinished and still recognize the progress I made. I choose to {2}.",
        "I have considered whether the current difficulty changes my plan for my task \"{1}\". I choose to {2}.",
        "I have considered whether I can finish just the current part of my task \"{1}\". I choose to {2}.",
        "I have considered what I would do next if I continued my task \"{1}\". I choose to {2}.",
        "I can choose a realistic stopping point for my task \"{1}\" rather than an automatic one. I choose to {2}.",
        "I have considered whether changing my approach to my task \"{1}\" would help. I choose to {2}.",
        "I have considered whether leaving my task \"{1}\" now fits my current priorities. I choose to {2}.",
        "I can decide that my task \"{1}\" has received enough time today. I choose to {2}.",
        "I have considered what one last useful action on my task \"{1}\" could be. I choose to {2}.",
        "I have considered both continuing and stopping my task \"{1}\". I deliberately choose to {2}.",
        "I have considered whether changing pace would help me with my task \"{1}\". I choose to {2}.",
        "I have considered a practical place to resume my task \"{1}\". I choose to {2}.",
        "I can leave a clear next action for my task \"{1}\". Having considered that option, I choose to {2}.",
        "I have considered whether my current plan for my task \"{1}\" still suits my needs. I choose to {2}.",
        "I have considered a useful next step for my task \"{1}\". I choose to {2}.",
        "I have considered whether my current task \"{1}\" needs a change of approach. I choose to {2}.",
        "I have considered whether to record a next step for my task \"{1}\". I choose to {2}.",
        "I have considered how my task \"{1}\" fits my current priorities. I choose to {2}.",
        "I may return to my task \"{1}\" at a later time. I choose to {2}.",
        "I recognize that completing my task \"{1}\" is not a condition of taking a break. I choose to {2}.",
        "I have decided how to pause \"{1}\". I choose to {2}.",
        "I can plan another session for \"{1}\" if needed. I choose to {2}.",
        "I can put aside \"{1}\". I choose to {2}.",
        "I have considered the next useful step for \"{1}\" if needed. I choose to {2}.",
        "I am setting down \"{1}\". I choose to {2}.",
        "I can leave a reminder for \"{1}\" if needed. I choose to {2}.",
        "I can revisit the next step of \"{1}\" when I am ready. I choose to {2}.",
        "I have considered where to pick up \"{1}\" next time. I choose to {2}.",
        "I can keep the current place in my task \"{1}\" for later. I choose to {2}.",
        "I have considered whether my next action for my task \"{1}\" is clear. I choose to {2}.",
        "I can choose a different time for my task \"{1}\" if needed. I choose to {2}.",
        "I have checked what remains unfinished in my task \"{1}\". I choose to {2}.",
        "I have chosen a stopping point for my task \"{1}\". I choose to {2}.",
        "I can return to my task \"{1}\" when I am ready. I choose to {2}.",
        "I can choose a stopping point for my task \"{1}\" without pretending it is complete. I choose to {2}.",
        "I have considered a one-minute step on my task \"{1}\". I choose to {2}.",
        "I have considered a short, deliberate rest from my task \"{1}\". I choose to {2}.",
        "I can change course on my task \"{1}\" when needed. I choose to {2}.",
        "I have considered the most useful part of my task \"{1}\" to revisit. I choose to {2}.",
        "I can leave my task \"{1}\" at this checkpoint and return with a fresh plan. I choose to {2}.",
        "I have considered whether another small action on my task \"{1}\" is worthwhile. I choose to {2}.",
        "I can decide to rest even when my task \"{1}\" has unfinished steps. I choose to {2}.",
        "I have considered what would make my task \"{1}\" easier next time. I choose to {2}.",
        "I have considered the difference between pausing and finishing my task \"{1}\". I choose to {2}.",
        "I can keep my intention for my task \"{1}\" while choosing to stop now. I choose to {2}.",
        "I have considered whether to resume my task \"{1}\" for a short interval. I choose to {2}.",
        "I have chosen whether to continue or pause my task \"{1}\" today. I choose to {2}.",
        "I have considered the resources and attention I have available for my task \"{1}\". I choose to {2}.",
        "I can revisit my task \"{1}\" without making any promise about when it will be finished. I choose to {2}.",
        "I, {0}, choose a deliberate stopping point for my task \"{1}\" and am ready to {2}.",
        "I have considered whether another approach to my task \"{1}\" would make the next session easier. I choose to {2}.",
        "I can acknowledge the next step on my task \"{1}\" without taking it now. I choose to {2}.",
        "I can pick up my work on {1} from this point. I choose to {2}.",
        "I can leave a reminder for my next session with {1}. I choose to {2}.",
        "I have decided where to pause my work on {1}. I choose to {2}.",
        "I have considered how to resume {1} later. I choose to {2}.",
        "I know where to pick up my work on {1}. I choose to {2}.",
        "I know my next step for {1} can wait. I choose to {2}.",
        "I have reviewed what remains on {1} and choose to {2}.",
        "I can return to {1} another time. I choose to {2}.",
        "I have chosen a stopping point for {1}. I will {2}.",
        "I can leave {1} here for now. I choose to {2}.",
        "I have taken a moment to review {1}. I choose to {2}.",
        "I have considered the time I spent on {1}. I choose to {2}.",
        "I have considered which part of my task \"{1}\" I want to revisit first. I choose to {2}.",
        "I can acknowledge the work remaining on my task \"{1}\" and still choose a stopping point. I choose to {2}.",
        "I have considered whether changing the next step of my task \"{1}\" would help. I choose to {2}.",
        "I can decide whether the next part of my task \"{1}\" belongs in this session. I choose to {2}.",
        "I have considered what would make returning to my task \"{1}\" easier. I choose to {2}.",
        "I can leave a clear next step for my task \"{1}\" and still choose to {2}.",
        "I have considered whether this is a useful stopping point for my task \"{1}\". I choose to {2}.",
        "I can preserve my place in my task \"{1}\" without extending this session. I choose to {2}.",
        "I have considered how much time and attention my task \"{1}\" still needs. I choose to {2}.",
        "I can return to the work I set aside in \"{1}\". Right now, I choose to {2}.",
        "I have considered what I want to finish before leaving my task \"{1}\". I choose to {2}.",
        "I can leave my task \"{1}\" at a clear point and return later. I choose to {2}.",
        "I have considered what would make my next session on \"{1}\" easier. I choose to {2}.",
        "I can set down my task \"{1}\" at a clear checkpoint. I choose to {2}.",
        "I have considered how to pause \"{1}\" deliberately. I choose to {2}.",
        "I can leave \"{1}\" at a clear stopping point. I choose to {2}.",
        "I have considered what would make pausing \"{1}\" feel deliberate. I choose to {2}.",
        "I can set aside \"{1}\" at a sensible point and return later. I choose to {2}.",
        "I have reviewed the next useful check-in for \"{1}\". I choose to {2}.",
        "I can keep \"{1}\" clear in my notes and still choose to {2}.",
        "I have considered what would make leaving my task \"{1}\" feel clear and deliberate. I choose to {2}.",
        "I can close this session after reviewing my task \"{1}\". I choose to {2}.",
        "I have considered the next useful step for my task \"{1}\" and am ready to {2}.",
        "I can leave my task \"{1}\" at a point I can easily find again. I choose to {2}.",
        "I have considered the scope of my task \"{1}\" and choose to {2} with a clear plan for returning.",
        "I can set down my task \"{1}\" after checking what feels useful to finish today. I choose to {2}.",
        "I can set down my task \"{1}\" with a clear note for later. I choose to {2}.",
        "I have reviewed the stopping point for my task \"{1}\" and choose to {2}.",
        "I have considered how I want to leave my task \"{1}\" before I choose to {2}.",
        "I have set a clear stopping point for my task \"{1}\". I choose to {2}.",
        "I have considered what would make leaving my task \"{1}\" feel like a clear choice. I choose to {2}.",
        "I have considered how I want to pause my task \"{1}\" today. I choose to {2}.",
        "I have considered how my task \"{1}\" fits the time I have today. I choose to {2}.",
        "I have considered what would make stopping my task \"{1}\" feel intentional. I choose to {2}."
    };

    /// <summary>Shuffled indices remaining in the current cycle.</summary>
    private readonly Queue<int> remaining = new();
    /// <summary>Most recently selected template index.</summary>
    private int previous = -1;

    /// <summary>Number of available ordinary exit templates.</summary>
    internal static int Count => Templates.Length;

    /// <summary>Offers context-sensitive reflection without treating recorded progress as verified activity.</summary>
    internal static string Reflection(FocusProgress progress, FocusCompanion companion, bool onBreak)
    {
        if (onBreak)
            return "You're already taking a break. Would continuing that break be useful, or is now the right stopping point?";
        if (progress.IsComplete && companion.NextStepIndex < 0)
            return "Your recorded goal is reached. Is this a natural stopping point, or is there something else you want to do?";
        if (companion.Steps.Length > 0 && companion.NextStepIndex < 0 && progress.Target == 0)
            return "Your recorded checklist is complete. You can finish here, or choose another useful action.";
        if (progress.Target > 0 && progress.Remaining == 1)
            return "Your recorded goal has one unit remaining. Would a smaller final step help, or would stopping be more useful?";
        if (!string.IsNullOrWhiteSpace(progress.NextAction) || companion.NextStepIndex >= 0)
            return "You don't have to finish everything right now. Would two minutes on the next action make a difference, or is this a good stopping point?";
        return "What would be more useful right now: one small action, a voluntary break, or leaving intentionally?";
    }

    /// <summary>Chooses a playful reflection for one certainty check, without judging completion or effort.</summary>
    /// <param name="progress">User-reported numerical goal and next action.</param>
    /// <param name="companion">User-reported checklist and intention.</param>
    /// <param name="onBreak">Whether the voluntary break is active.</param>
    /// <param name="final">True for the last certainty check.</param>
    /// <param name="random">Seedable selection source.</param>
    /// <returns>A contextual invitation; the percentage is theatrical, not a measurement.</returns>
    internal static string Certainty(FocusProgress progress, FocusCompanion companion, bool onBreak, bool final, Random random)
    {
        string[] invitations = (onBreak, final) switch
        {
            (true, false) => new[]
            {
                "Would you like to take the rest of your pause?", "Need a little more time to rest?",
                "Is this a good moment to finish your pause?", "Would you like another minute away from the task?",
                "Would you like to keep this break available?", "Does another quiet moment sound useful?",
                "Would you prefer to leave the break open for a little longer?",
                "What would help more now, a longer pause or signing off?",
                "Would you like to keep this pause open while you decide?",
                "You can finish here or let the rest of your break unfold.",
                "Plot twist: you already chose a break. Is there any reason to end it now?",
                "A break can be the whole plan. Keep resting, or decide to stop here.",
                "Would another little interval of rest make returning easier?",
                "No need to turn a pause into a full session. Which choice suits you now?",
                "Would another two quiet minutes make the rest of the day easier?",
                "The pause can stay a pause. Keep it, resume briefly, or finish intentionally.",
                "Would leaving the workspace ready for your return be useful right now?",
                "Is there anything your future self needs before this break becomes a stopping point?",
                "Would a little more rest make the next step easier?",
                "You can keep resting; is there a reason to stop now?",
                "Would a few more quiet moments make the pause feel complete?",
                "You can keep resting as long as it still helps.",
                "Would another quiet interval help your break feel complete?",
                "Keeping this pause available is still your choice.",
                "Would a little more rest make this pause feel finished?",
                "This break remains yours for as long as it helps.",
                "Would a few more restful minutes make this pause easier to leave?",
                "The break is still available if more rest would help.",
                "Would a short, easy pause help you decide when to return?",
                "You can keep this break open or close it when you are ready.",
                "Would one more restful minute make the next choice feel easier?",
                "You can decide when this pause has served its purpose.",
                "Would another quiet moment help this break feel complete?",
                "This pause can stay open while you choose your next step.",
                "The pause is still yours; would one more quiet minute help before you choose?",
                "You can let this break continue or close it whenever that feels right.",
                "Would a final quiet moment make the end of this break feel clear?",
                "You can keep resting or begin again when that feels right.",
                "Would one more relaxed minute make this pause feel complete?", "You can keep this break open until you feel ready to choose.",
                "Would one more gentle pause help you decide when to return?", "You can keep this break open or finish when ready.", "Would a slower pause make the next decision easier?", "You can stay in this break while you settle the next choice."},
            (true, true) => new[]
            {
                "You can keep your break open while you decide.", "Would staying on break help?",
                "Your break can continue if you prefer.", "Want to leave this session paused for now?",
                "You can still keep your break running.", "Prefer to leave the pause in place?",
                "Still on a break. Would you like to leave your place here?",
                "Keep resting if you want the workspace ready when you return.",
                "Your break can carry on from this screen. Is that useful today?",
                "Still resting? Choose whether to leave or keep the break.",
                "The final checkpoint! Keeping your break is still a perfectly useful option.",
                "One last fork in the road: keep resting, resume briefly, or finish here.",
                "The cabinet has no authority over your break. What would you choose now?",
                "The last confirmation is yours. Is continuing your break more useful than leaving?",
                "If the break is doing its job, you can keep it. Otherwise, this can be the ending.",
                "One last choice: preserve the pause, resume for a moment, or close the session.",
                "Would keeping your exact place make returning gentler than ending the session?",
                "The break remains yours at 10000%. Is it still the useful option?",
                "You can let this break continue if it still helps.",
                "Would leaving the session paused serve you better than finishing now?",
                "Your break can remain exactly as it is while you decide.",
                "Would one last comfortable pause help before you choose?",
                "Would a little more quiet time before you choose help?",
                "Your pause can stay open for as long as it remains useful.",
                "Would one more quiet moment make ending the pause feel easier?",
                "You can keep this pause in place for now if it still helps.",
                "Would another quiet minute help before you choose?",
                "This pause can stay open while you think it over.",
                "Would one more calm moment help before you choose?",
                "The pause is still yours to keep or finish.",
                "Would leaving the pause open a little longer help you decide?",
                "You can finish the break when it feels right.",
                "Would keeping the pause a little longer feel useful?",
                "You can leave the break open while you decide.",
                "Your break can stay open while you make the final choice.",
                "Would keeping your pause available make the next step easier?",
                "You can keep this pause in place or close it with a clear mind.",
                "Would a little more rest make the final choice feel simpler?",
                "Would keeping this pause open a little longer help you decide?", "You can finish or keep resting; either choice remains yours.",
                "Would a final quiet moment help you settle the next choice?", "You can keep resting or finish; the next move is yours.", "Would a quiet closing minute make the break feel complete?", "You can keep resting until stopping feels like a clear choice."},
            (false, false) => new[]
            {
                "Is there a detail you want to jot down first?", "Want to finish a thought before leaving?",
                "Would one glance at your notes help you decide?", "Do you want to keep the workspace open a little longer?",
                "Would a fresh look at the task help?", "Would you like to keep your place and return?",
                "Would you rather finish here or take a short pause to think?",
                "A final small edit is optional. Is this a good place to stop?",
                "Would one note for tomorrow help, or is this a good stopping point?",
                "Do you want to continue where you left off or close for now?",
                "The next chapter could be just two minutes long. Interested in an encore?",
                "The sequel need not be a full session. One useful step would do.",
                "You have reached the theatrical 1000% checkpoint. A tiny change of plan is still allowed.",
                "What if the next action were deliberately smaller than the one you planned?",
                "Is there a natural checkpoint just ahead, or is this the right one?",
                "The cabinet is behind you. Would a quick win be useful before you go?",
                "Would leaving one sentence for your return make tomorrow easier?",
                "Is there a smaller next action worth doing, or is this already the right checkpoint?",
                "Would two focused minutes change anything meaningful, or merely delay a good stopping point?",
                "Your place can stay ready. Continue briefly, pause, or finish here.",
                "Would a short pause help you decide whether to continue?",
                "Is there one small note that would make returning easier?",
                "Would a quick glance at your next step make the decision easier?",
                "Is there one small thing worth noting before you stop?",
                "Would a short pause make the next choice easier?",
                "Is there one last detail worth checking first?",
                "Would a short break help you settle the next choice?",
                "You can leave one useful note before choosing to stop.",
                "Would one more short check make your next choice feel clearer?",
                "You can still decide to keep working after a brief pause.",
                "Would a quick pause help you settle on the next choice?",
                "You can pause briefly or continue if that still helps.",
                "Would one small note make returning to the task easier?",
                "You can choose the stopping point that suits you now.",
                "Would a brief review of your stopping point help?",
                "You can return to the task or finish when ready.",
                "Would one small note make returning to this task easier?",
                "You can stop here or take a brief pause to think it over.",
                "Would a short pause help you choose the next step?",
                "You can return to the task or finish from a clear stopping point.",
                "Would a final quiet pause make your next step clearer?", "You can still choose a short break before deciding.",
                "Would a last small note make returning easier?", "You can pause for a moment or finish when ready.", "Would a short note make returning to the task easier later?", "You can keep your place in the task and choose your next step."},
            _ => new[]
            {
                "You may return to your work before typing.", "Would another look at your stopping point help?",
                "Would you prefer to keep working before you type?", "You can still return to the task from here.",
                "Want to return before the typed step?", "Is this a comfortable stopping point for now?",
                "The statement comes next. Would you prefer to return instead?",
                "Ready to type your decision or want to revisit the task?",
                "The curtain call is yours. Finish here or take another turn?",
                "Is the next step for today or another session?",
                "Final boss: choosing a stopping point. No additional battle is required.",
                "10000% is a delightfully ridiculous number. The real choice is yours.",
                "The credits are ready. Would a one-minute post-credit scene actually help?",
                "One more opportunity to change the ending. Continue briefly, rest, or finish.",
                "The next session can begin with a small step. Is there a reason to do it now instead?",
                "You can still choose a different route. No extra task is owed to this screen.",
                "The declaration is next, but returning for one deliberate action remains available.",
                "Would a tiny checkpoint improve the handoff to your next session, or is this enough?",
                "The final screen can wait while you decide whether one more minute has a purpose.",
                "Nothing here requires an encore. Continue only if it would actually help.",
                "You can return to the task if the stopping point does not feel right.",
                "Would one more useful minute change your decision?",
                "Would a brief pause make the next choice clearer?",
                "You can still continue for one small step if that feels useful.",
                "Would a brief return to your task make the decision clearer?",
                "One small action remains optional before you type.",
                "Would one last quick check help you decide whether to continue?",
                "You can still set down your task after one more useful step.",
                "Would a final quick glance at your task help you decide?",
                "You can return to your task or type your decision when ready.",
                "Would one small pause make the final choice clearer?",
                "You can keep working briefly or finish when it feels right.",
                "Would one last thoughtful look at your task help?",
                "You can decide without adding another obligation to this screen.",
                "Would one last check make the typed step feel clearer?",
                "You can finish here or return to the task one more time.",
                "Would one more quick look at your task help before you type?",
                "You can return to the task if you want one more useful step.",
                "Would a short review of your stopping point help before you type?",
                "You can choose a clear stopping point and then finish when ready.",
                "Would one last brief look at your task help before you type?", "You can still return to your task if you want one more check.",
                "Would one final check help you choose the next step?", "You can still return for one small step before typing.", "Would one last calm look at the task help before you type?", "You can still return for one small step before the declaration."}
        };
        string context = onBreak ? "" : progress.IsComplete && companion.NextStepIndex < 0 ?
            " Your recorded goal is reached." : progress.Target > 0 && progress.Remaining == 1 ?
            " Your recorded goal has one unit remaining." : companion.NextStepIndex >= 0 ?
            " Your recorded checklist has unchecked steps." : "";
        return invitations[random.Next(invitations.Length)] + context;
    }

    /// <summary>Chooses a fresh statement, retaining the existing action and task identity.</summary>
    /// <param name="name">Display name.</param>
    /// <param name="task">Task name.</param>
    /// <param name="action">Exit or end-session action.</param>
    /// <returns>One fixed statement for the lifetime of the prompt.</returns>
    internal string Next(string name, string task, string action)
    {
        if (remaining.Count == 0)
        {
            int[] order = Enumerable.Range(0, Templates.Length).ToArray();
            Random.Shared.Shuffle(order.AsSpan());
            if (order[0] == previous)
                (order[0], order[1]) = (order[1], order[0]);
            foreach (int candidate in order)
                remaining.Enqueue(candidate);
        }
        int index = remaining.Dequeue();
        previous = index;
        string template = Templates[index];
        string title = template.Contains("\"{1}\"", StringComparison.Ordinal) ? task : $"\"{task}\"";
        return string.Format(template, name, title, action);
    }
}

/// <summary>An optional brain teaser with numeric, written or choice-based answers.</summary>
internal sealed record FocusExitPuzzleSpec(string Question, string Answer, string Hint, string Explanation)
{
    /// <summary>Preserves integer matching for the original arithmetic puzzles.</summary>
    internal FocusExitPuzzleSpec(string question, int answer, string hint, string explanation)
        : this(question, answer.ToString(System.Globalization.CultureInfo.InvariantCulture), hint, explanation)
    {
        IsNumeric = true;
    }

    /// <summary>Whether the answer is an integer rather than a word or selection.</summary>
    internal bool IsNumeric { get; init; }

    /// <summary>Optional portable board instead of the standard answer control.</summary>
    internal string? SliderLayout { get; init; }

    /// <summary>Shuffled choices; empty for typed puzzles.</summary>
    internal IReadOnlyList<string> Choices { get; init; } = Array.Empty<string>();

    /// <summary>Explicitly accepted equivalent written answers.</summary>
    internal IReadOnlyList<string> Alternatives { get; init; } = Array.Empty<string>();

    /// <summary>Whether the puzzle uses a selection control rather than text input.</summary>
    internal bool IsChoice => Choices.Count > 0;

    /// <summary>Human-readable family label, independent of the submitted answer.</summary>
    internal string Category { get; init; } = "Number puzzle";

    /// <summary>Stable generator names in ID order, including legacy internal variants. Use <see cref="SelectableFamilyCount"/> for the number of independently selectable puzzle families.</summary>
    internal static IReadOnlyList<string> Families { get; } = Array.AsReadOnly(new[]
    {
        "Growing differences", "Algebra", "Sum and difference", "Token grouping", "Percentages",
        "Geometric sequence", "Alternating pattern", "Clock arithmetic", "Binary decoding", "Digit reasoning",
        "Grid navigation", "Set overlap", "Ordering logic", "Remainders", "Counting possibilities",
        "Anagrams", "Reverse words", "Caesar ciphers", "Acrostics", "Hidden words", "Symbol patterns", "Riddles", "Synonyms", "Antonyms", "Word analogies", "Odd one out", "Compound words", "Word ladders", "Spelling", "Deductive ordering", "Logical conclusions", "Truth and lies", "Spatial orientation", "Reading comprehension", "Semantic connections", "Atbash cipher", "Mirror directions", "Rail fence cipher", "Missing grid tile", "Morse decoding", "Object assignment", "Vowel substitution", "Grid route tracing", "Interrupted word", "Category elimination", "Word definitions", "Coordinate reflection", "Prefix meaning", "Tile parity pattern", "Adjacent pair cipher", "Conditional chain", "Column reading cipher", "Exclusive choice inference", "Suffix meaning", "Tile edge rotation", "Alphabetical neighbours", "Mirror row completion",
        "Terminal letters", "Alphabet number code", "Contrapositive inference", "Vowel extraction", "Affine alphabet cipher", "Coordinate translation", "Contextual homophones", "Necessary condition", "Consonant extraction", "Keyword substitution", "Diagonal reflection", "Irregular past tense", "Inclusive disjunction", "Shared letters", "Consonant shift cipher", "Reverse route", "Idiomatic meaning", "Counterexample recognition", "Repeated letters", "Circular letter rotation", "Grid transpose", "Irregular plurals", "Biconditional reasoning", "Word length comparison", "Five-bit letter code", "Spatial adjacency", "Contraction expansion", "Quantifier negation", "Inner letter deletion", "Polybius coordinates", "Symbol frequency balance", "Collective nouns", "Schedule exclusion",
        "Greatest common divisor", "Alphabetical letter sorting", "Alternating alphabet shifts", "Grid quarter turn", "Contextual word sense", "Set inclusion chain",
        "Rank succession", "Wordle feedback deduction", "Suit tally", "Wordle duplicate scoring", "Highest rank", "Wordle missing guess", "Color majority", "Wordle green position", "Pair completion", "Codebreaker feedback", "Straight gap", "Mini Sudoku", "Flush completion", "Lights out toggle", "Rank frequency", "Nim last token", "Trick winner", "Sliding tile move", "Card memory removal", "Tic-tac-toe winning square", "Deck complement", "Connect-four drop", "Suit rotation", "Minesweeper count", "Card exchange", "Memory matching pairs", "Hand comparison", "Mastermind exact matches", "Card grid intersection", "Mini maze direction", "Card stack reversal", "2048 merge",
        "Cabinet sliders", "Direct damage", "Airborne bypass", "Mighty Leap interception", "Bifurcated lanes", "Ant colony power", "Sharp Quills retaliation", "Loose Tail positioning", "Sacrifice cost", "Bone accounting", "Energy recharge", "Gem requirement", "Hand draw accounting", "Scale difference", "Conduit interval", "Deck copy count",
        "Modular addition", "Middle-letter swap", "Rotated alphabet coordinates", "Exclusion seating", "Grid quarter-turn inverse", "Contextual definition recall", "Card rank distance", "Wordle repeated-letter audit", "Armored strike sequence",
        "Fraction of a quantity", "Vowel-only reversal", "Hex alphabet indices", "Disjoint set cardinality", "Half-turn grid mapping", "Instrument terminology", "Suit complement count", "Exact feedback count", "Misplaced feedback count", "Absent feedback count", "First exact position", "Last exact position", "Exact-position mask", "Remaining guess letters", "Remaining answer letters", "Maximum matched multiplicity", "Two-guess exact intersection", "Two-guess exact union", "Feedback consistency", "Candidate filtering by two rows", "Domino end matching", "Othello line capture", "Tower of Hanoi minimum moves", "Peg solitaire jump", "Dots and boxes completion",
        "Median of an odd sample", "Two-word initial exchange", "Run-length message decoding", "Shared availability interval", "Knight legal destination", "Part of speech in context", "Blackjack soft ace valuation", "Hangman candidate inference", "Sokoban single-box push",
        "Weighted mean", "Alternating letter extraction", "Binary ASCII decoding", "Two-set union membership", "Manhattan distance", "Adjective degree comparison", "Card rank interval count", "Excluded-letter candidate deduction", "Tents adjacent-cell deduction",
        "Arithmetic sequence sum", "Outer letter exchange", "Vigenere key stream", "Symmetric difference membership", "Grid line of sight", "Verb tense identification", "Card color and rank removal", "Required-letter candidate deduction", "Nonogram row minimum length",
        "Euclidean remainder", "Alphabetical letter rank", "Shifted mirror cipher", "Inclusive overlap days", "Rectangle border tiles", "Alphabetical guide words", "Deck index lookup", "Deducing a missing letter from a sum", "Circular token elimination",
        "Least common multiple of intervals", "Interleaved pairs", "Rail split decoding", "Only feasible appointment", "Clockwise quarter turn", "Dictionary insertion position", "Hand point substitution", "Adjacent letter clue", "Nim winning removal",
        "Missing mean term", "Paired letter cancellation", "Reverse alphabet indices", "Meeting buffer", "Interior lattice points", "Ordinal endings", "Suit depletion", "Overlapping edge clues", "Bounce track",
        "Partial packs", "Reversed prefix transfer", "Six column coordinates", "Reading overlap", "Fold partners", "Analysis agreement", "Clockwise deal", "Missing pair equations", "Slippery ascent",
        "Combined discount and fee", "Center insertion", "Five-bit XOR decoding", "Exactly two statements", "Diagonal crossing count", "Possessive punctuation", "Alternating suit deal", "Masked position elimination", "Domino train open end",
        "Weighted remainder allocation", "Remove every occurrence", "Affine modular decoding", "Exactly one permitted pair", "Rectangle overlap cells", "Collective agreement by dialect", "Rank product count", "Distinct-letter intersection", "Connect four landing cell",
        "Interquartile range", "Alphabetical run length", "Indexed permutation decoding", "Exception override", "Joined rectangle perimeter", "Compound adjective hyphenation", "Ordered red-black draw", "Vowel and terminal clue", "Unblocked ship placements",
        "Compound ratio sharing", "Repeated bigram count", "Rotating key transposition", "Necessary schedule intersection", "Diagonal travel to boundary", "Negative prefix transformation", "Card rank sum replacement", "Repeated-letter structure clue", "Nonogram forced overlap",
        "Successive percentage growth", "Interleaved vowel positions", "Alphabet complement and reversal", "Strict ordering ranks", "Grid diagonal step count", "Combining-element base extraction", "Circular rank distance", "Reverse blank-pair clue", "Reversi two-direction capture",
        "Weighted checksum digit", "Alternating end weave", "Paired base six", "Seats between guests", "Border tiles removed", "Article before spoken letter", "Cut deck tracking", "Offset twin clue", "Recharge jumps",
        "Square difference recovery", "Center out reading", "Gray alphabet pairs", "Shared locker residue", "Painted cube edges", "Distractor agreement", "Deal to alternating teams", "Missing letter total", "Charge gate race",
        "Sum and gap", "Growing echo blocks", "Sevenfold message", "Lost label sum", "Shared cell edges", "Count and mass comparison", "Perfect out shuffle", "Sorted index word", "Halve or take",
        "Fraction addition with shared unit", "Vowel position total", "Ternary alphabet indices", "Weighted vote threshold", "Blocked corner route count", "Comparative adverb choice", "Five-card median rank", "Vowel signature candidate", "Misere takeaway",
        "Missing box dimension", "First occurrence extraction", "Paired digit substitution", "Unique compatible inventory", "Interior lattice points on a diagonal", "Pronoun agreement in context", "Rank parity transitions", "Repeated letter position signature", "Heap parent traversal",
        "Split till rounding", "Mirror strands", "Scaled alphabet labels", "Archived flags", "Sheet partitions", "Fortnightly diary", "Deal depth", "Neighbor checksum", "Rest turn score",
        "Odd stair landing", "Folded ends", "Alphabet coordinate grid", "Alternating duty count", "Window frame tiles", "Gross inventory", "First full rank set", "Neighbor leap word", "Falling token payoffs",
        "Crate fees", "Odd letter stencil", "Progressive shift", "Lost ticket", "Crease punches", "Paper quires", "Matched suit pairs", "Remainder gap", "Stone clearance",
        "Stepped invoice total", "Bookend splice", "Rotating Caesar pair", "Two-clue shelf order", "Corner walk count", "Register match", "Rank window tally", "Double-position filter", "Pebble race parity",
        "Alternating rate total", "Syllable seam", "Indexed rail weave", "Mutual exclusion desk", "Layered tile symmetry", "Definition pair", "Suit interval removal", "Vowel-pattern exclusion", "Three-pile take-away",
        "Divisor exclusion count", "Rotate then reverse word", "Three-rail fence cipher", "Blocked pair ordering", "Turn and move grid trace", "Greek and Latin root meaning", "Deck suit guarantee", "Remove-and-sort letter", "Nim zero reduction",
        "Digit sum of product", "Pairwise letter swap", "Baconian A/B decode", "Eligibility rule check", "Clockwise border walk", "Syllable count choice", "Even rank count", "Present-letter feedback count", "Tic-tac-toe blocking square",
        "Valid triangle side count", "Distinct letter count", "Morse dot tally", "Weekday offset deduction", "Diagonal edge endpoint", "Opposite prefix formation", "Higher rank suit exclusion", "Wordle misplaced letter sequence", "Connect-four placement row",
        "Reversed-digit difference", "Word insertion transform", "Phone keypad code", "Stack instruction trace", "Grid rectangle count", "Literary device term", "High-card point tally", "Hangman miss tally", "Tower of Hanoi disk position",
        "Consecutive range sum", "Cyclic letter rotation", "Alphabet half code", "Relative order last", "Grid rotation coordinate", "Classical root meaning", "Rank interval size", "Hangman missing letter", "Lights Out corner press",
        "Arithmetic progression step", "Consonant mirror word", "Alternating letter code", "Circular seating order", "Grid path intersection count", "Portmanteau source word", "Card rank midpoint", "Wordle exact-position count", "Mancala stone remainder",
        "Consecutive even product", "Middle letter removal", "Alternating neighbour cipher", "Relative height second", "Diagonal neighbour count", "Collective animal noun", "Below-rank suit count", "Alphabetical cut count", "Chomp bite remainder",
        "Adjacent difference total", "Vowel rotation transform", "Keyboard-right cipher", "Queue position total", "King distance on grid", "Young animal noun", "Black-red balance after removals", "Endpoint alphabet gap", "One-to-three take-away",
        "Weighted pair total", "First-letter anagram clue", "Cumulative backward cipher", "Median tally person", "Same row or column count", "Animal home noun", "Red face-card count", "Letter removal remainder", "Misere one-or-two take-away",
        "Daily page quotient", "Adjacent alphabet pairs in word", "Odd-even position cipher", "Two-day workshop total", "Diagonally adjacent cell count", "Three-of-a-kind word group", "Heart fraction after removals", "Unique-letter alphabetical pick", "Adjacent swap sorting moves",
        "Three-day study average", "Middle-three reversal", "NATO spelling alphabet decode", "Four-step study sequence", "Adjacent study desk pairs", "Study strategy term", "Black even-rank card count", "Single-letter correction", "Rook shortest move count",
        "Practice test unanswered count", "Cloze middle reversal", "Study note position cipher", "Study tool matching deduction", "Study board border cards", "Study tool term match", "Above-rank three-suit count", "Cloze unique-letter removal", "Study board loop landing", "Research pages remaining", "Notebook initial swap", "Library shelf shift decode", "Evidence card rotation", "Study board corner union", "Research method term match", "Study deck odd black count", "Word puzzle misplaced tally", "Board game die threshold"
    });

    /// <summary>Original family count before the recurring two-family tax.</summary>
    internal const int TaxBaseline = 35;

    /// <summary>Recorded batch boundaries after the owner introduced the additive balance tax.</summary>
    internal static IReadOnlyList<int> BalanceTaxBatchEnds { get; } = Array.AsReadOnly(new[] { 49, 53, 57, 90, 96, 128, 144, 153, 178, 187, 196, 205, 214, 223, 232, 241, 250, 259, 268, 277, 286, 295, 304, 313, 322, 331, 340, 349, 358, 367, 376, 385, 394, 403, 412, 421, 430, 439, 448, 457, 466, 475, 484, 492 });

    /// <summary>Historical variant count before the slider-family and word-deduction migration.</summary>
    internal const int TaxMigrationBaseline = 153;

    /// <summary>Checks base and balance tax sizes at each recorded batch boundary.</summary>
    internal static bool BalanceTaxPaid()
    {
        int start = 45;
        foreach (int end in BalanceTaxBatchEnds)
        {
            if (end > Families.Count || end <= start) return false;
            if (start >= TaxMigrationBaseline)
            {
                var beforeMigration = EffectiveGroups(start);
                var afterMigration = EffectiveGroups(end);
                if (afterMigration.Count != 9 || afterMigration.Values.Distinct().Count() != 1 || afterMigration.Any(group => group.Value <= beforeMigration.GetValueOrDefault(group.Key))) return false;
                start = end;
                continue;
            }
            var before = HistoricalFamilyGroups.Take(start).GroupBy(group => group).Select(group => group.Count()).ToArray();
            int minimum = before.Max() == before.Min() ? 2 : 4;
            // Exact six-category equalization requires one odd-sized migration.
            if (end - start < minimum || ((end - start) % 2 != 0 && !(start == 57 && end == 90) && !(start >= 144 && end - start == 9 && HistoricalFamilyGroups.Take(end).GroupBy(group => group).All(group => group.Count() == end / 9)))) return false;
            start = end;
        }
        return start == Families.Count;
    }

    /// <summary>Broad category membership in stable family order. New categories may be introduced.</summary>
    internal static IReadOnlyList<string> HistoricalFamilyGroups { get; } = Array.AsReadOnly(new[]
    {
        "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical", "Numerical",
        "Wordplay", "Wordplay", "Ciphers", "Wordplay", "Wordplay", "Patterns & spatial", "Wordplay", "Vocabulary", "Vocabulary", "Vocabulary", "Vocabulary", "Wordplay", "Wordplay",
        "Vocabulary", "Deduction & comprehension", "Deduction & comprehension", "Deduction & comprehension", "Patterns & spatial", "Deduction & comprehension", "Wordplay", "Ciphers", "Patterns & spatial", "Ciphers", "Patterns & spatial", "Ciphers", "Deduction & comprehension", "Ciphers", "Patterns & spatial", "Ciphers", "Deduction & comprehension", "Vocabulary", "Patterns & spatial", "Vocabulary", "Patterns & spatial", "Ciphers", "Deduction & comprehension", "Ciphers", "Deduction & comprehension", "Vocabulary", "Patterns & spatial", "Vocabulary", "Patterns & spatial",
        "Wordplay", "Ciphers", "Deduction & comprehension", "Wordplay", "Ciphers", "Patterns & spatial", "Vocabulary", "Deduction & comprehension", "Wordplay", "Ciphers", "Patterns & spatial", "Vocabulary", "Deduction & comprehension", "Wordplay", "Ciphers", "Patterns & spatial", "Vocabulary", "Deduction & comprehension", "Wordplay", "Ciphers", "Patterns & spatial", "Vocabulary", "Deduction & comprehension", "Wordplay", "Ciphers", "Patterns & spatial", "Vocabulary", "Deduction & comprehension", "Wordplay", "Ciphers", "Patterns & spatial", "Vocabulary", "Deduction & comprehension",
        "Numerical", "Wordplay", "Ciphers", "Patterns & spatial", "Vocabulary", "Deduction & comprehension",
        "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames", "Card puzzles", "Wordle & minigames",
        "Inscryption", "Inscryption", "Inscryption", "Inscryption", "Inscryption", "Inscryption", "Inscryption", "Inscryption", "Inscryption", "Inscryption", "Inscryption", "Inscryption", "Inscryption", "Inscryption", "Inscryption", "Inscryption",
        "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Wordle & minigames", "Inscryption"
    });

    /// <summary>Current group by stable variant ID, preserving historical checkpoint membership separately.</summary>
    internal static IReadOnlyList<string> FamilyGroups { get; } = Array.AsReadOnly(HistoricalFamilyGroups.Select((group, index) =>
        group == "Inscryption" ? "Minigames" : group == "Wordle & minigames" ? (Families[index].StartsWith("Wordle", StringComparison.Ordinal) ? "Word deduction" : "Minigames") : group)
        .Concat(new[] { "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Word deduction", "Word deduction", "Word deduction", "Word deduction", "Word deduction", "Word deduction", "Word deduction", "Word deduction", "Word deduction", "Word deduction", "Word deduction", "Word deduction", "Minigames", "Minigames", "Minigames", "Minigames", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",             "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames",
            "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames", "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Minigames" }).ToArray());

    /// <summary>Whether a stable variant ID belongs to the single Inscryption slider family, including legacy combat-rule snapshots.</summary>
    /// <param name="id">Stable generator ID.</param>
    /// <returns>True for cabinet board or a historical Inscryption rule snapshot.</returns>
    internal static bool IsSliderVariant(int id) => id is >= 128 and <= 143 or 152;

    /// <summary>Maps each retained variant to its selectable family identity.</summary>
    /// <param name="id">Stable generator ID.</param>
    /// <returns>The independent family ID; every Inscryption ID maps to the cabinet family at 128.</returns>
    internal static int FamilyIdentity(int id) => IsSliderVariant(id) ? 128 : id;

    /// <summary>Counts selectable families rather than internal variant IDs, for a given historical boundary.</summary>
    /// <param name="end">Exclusive variant ID boundary.</param>
    /// <returns>Current-taxonomy category counts through that boundary.</returns>
    private static Dictionary<string, int> EffectiveGroups(int end) => Enumerable.Range(0, end).Where(id => FamilyIdentity(id) == id)
        .GroupBy(id => FamilyGroups[id], StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

    /// <summary>Number of distinct selectable families; the legacy catalogue retains all variant IDs.</summary>
    internal static int SelectableFamilyCount => Groups.Sum(group => group.Count());

    /// <summary>Broad category, independent of the existing family label.</summary>
    internal string Group { get; init; } = "";

    /// <summary>Category catalogue derived from family membership rather than fixed selection weights.</summary>
    internal static IReadOnlyList<IGrouping<string, int>> Groups { get; } =
        Array.AsReadOnly(Enumerable.Range(0, FamilyGroups.Count).Where(id => FamilyIdentity(id) == id).GroupBy(index => FamilyGroups[index], StringComparer.Ordinal).ToArray());

    /// <summary>Selects a broad category uniformly, then a family uniformly within it. The single slider family opens a playable cabinet board, not a separate text question.</summary>
    /// <param name="random">Random source for category, family and board selection.</param>
    /// <returns>An optional puzzle from the current selectable catalogue.</returns>
    internal static FocusExitPuzzleSpec Generate(Random random)
    {
        var group = Groups[random.Next(Groups.Count)];
        int family = group.ElementAt(random.Next(group.Count()));
        if (family == 128)
        {
            return Generate(random, family) with { Category = "Inscryption cabinet sliders" };
        }
        return Generate(random, family);
    }

    /// <summary>Checks each tax addition against the least represented existing category.
    /// New categories are eligible on first introduction; reclassification requires a documented baseline.</summary>
    internal static bool TaxIsBalanced()
    {
        if (FamilyGroups.Count != Families.Count || Families.Count < TaxBaseline || (Families.Count < 144 && (Families.Count - TaxBaseline - (Families.Count >= 90 ? 33 : 0)) % 2 != 0))
            return false;
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int index = 0; index < FamilyGroups.Count; index++)
        {
            if (index >= TaxMigrationBaseline) break;
            string group = HistoricalFamilyGroups[index];
            if (string.IsNullOrWhiteSpace(group)) return false;
            int count = counts.GetValueOrDefault(group);
            if (index >= TaxBaseline && counts.ContainsKey(group) && count != counts.Values.Min())
                return false;
            counts[group] = count + 1;
        }
        if (Families.Count < TaxMigrationBaseline || HistoricalFamilyGroups.Count != TaxMigrationBaseline) return false;
        var migrated = EffectiveGroups(TaxMigrationBaseline);
        for (int index = TaxMigrationBaseline; index < FamilyGroups.Count; index++)
        {
            string group = FamilyGroups[index];
            if (!migrated.TryGetValue(group, out int count)) return false;
            migrated[group] = count + 1;
        }
        return migrated.Count == 9 && migrated.Values.Distinct().Count() == 1;
    }

    /// <summary>Generates a specified family for deterministic family-by-family regression tests.</summary>
    /// <param name="random">Random source for puzzle parameters.</param>
    /// <param name="family">Index into the stable family catalogue.</param>
    /// <returns>A generated question with a typed or selectable answer and explanation.</returns>
    internal static FocusExitPuzzleSpec Generate(Random random, int family)
    {
        if (family < 0 || family >= Families.Count)
            throw new ArgumentOutOfRangeException(nameof(family));
        return GenerateCore(random, family) with { Category = Families[family], Group = FamilyGroups[family] };
    }

    /// <summary>Constructs a question and its answer from the same parameters.</summary>
    /// <param name="random">Seedable random source for content generation.</param>
    /// <param name="family">Stable variant ID.</param>
    /// <returns>The generated question without catalogue metadata.</returns>
    private static FocusExitPuzzleSpec GenerateCore(Random random, int family)
    {
        if (family >= 484)
            return GenerateSynthesisBatch(random, family);
        if (family >= 475)
            return GenerateStudyToolsBatch(random, family);
        if (family >= 466)
            return GenerateStudyCardsBatch(random, family);
        if (family >= 457)
            return GenerateHandoffBatch(random, family);
        if (family >= 448)
            return GeneratePlanningPassBatch(random, family);
        if (family >= 439)
            return GenerateFeedbackPassBatch(random, family);
        if (family >= 430)
            return GenerateSettingsPassBatch(random, family);
        if (family >= 421)
            return GenerateWritingAidsPassBatch(random, family);
        if (family >= 412)
            return GenerateReferencesPassBatch(random, family);
        if (family >= 403)
            return GenerateStructurePassBatch(random, family);
        if (family >= 394)
            return GenerateCabinetPassBatch(random, family);
        if (family >= 385)
            return GenerateMinimapTaxBatch(random, family);
        if (family >= 376)
            return GenerateWorkloadTaxBatch(random, family);
        if (family >= 358)
            return GenerateDoubleTaxBatch(random, family);
        if (family >= 349)
            return GenerateCheckpointPractice(random, family);
        if (family >= 340)
            return GenerateWritingReview(random, family);
        if (family >= 331)
            return GenerateDialogBatch(random, family);
        if (family >= 313)
            return GenerateCatalogueTaxBatch(random, family);
        if (family >= 304)
            return GenerateSourceBatch(random, family);
        if (family >= 295)
            return GenerateQueueBatch(random, family);
        if (family >= 286)
            return GenerateCaptureBatch(random, family);
        if (family >= 277)
            return GenerateMorningBatch(random, family);
        if (family >= 268)
            return GenerateExitBatch(random, family);
        if (family >= 259)
            return GenerateNavigationBatch(random, family);
        if (family >= 250)
            return GenerateDocumentationBatch(random, family);
        if (family >= 241)
            return GenerateRepairBatch(random, family);
        if (family >= 232)
            return GenerateResearchBatch(random, family);
        if (family >= 223)
            return GenerateJournalBatch(random, family);
        if (family >= 214)
            return GenerateAgendaBatch(random, family);
        if (family >= 205)
            return GenerateReturnBatch(random, family);
        if (family >= 196)
            return GenerateWritingBatch(random, family);
        if (family >= 187)
            return GenerateStudyBatch(random, family);
        if (family >= 178)
            return GenerateEqualizedBatch(random, family);
        if (family >= TaxMigrationBaseline)
            return GenerateMigrationPuzzle(random, family);
        if (family is >= 144 and < 153)
            return GenerateNineCategoryBatch(random, family);
        if (family is >= 128 and < 144)
            return GenerateInscryptionPuzzle(random, family);
        if (family is >= 96 and < 128)
            return GenerateGamePuzzle(random, family);
        if (family >= 15)
            return GenerateNonNumeric(random, family);
        int a = random.Next(6, 70), b = random.Next(3, 25), c = random.Next(2, 17);
        switch (family)
        {
            case 0:
                int[] terms = Enumerable.Range(0, 6).Select(n => a + n * b + c * n * (n - 1) / 2).ToArray();
                return new("Complete the sequence: " + string.Join(", ", terms.Take(5)) + ", ?",
                    terms[5], "Look at the differences between consecutive terms.",
                    $"The differences increase by {c}. The next difference is {b + 4 * c}.");
            case 1:
                int right = b * (a + c) - c;
                return new($"Find x: {b} × (x + {c}) − {c} = {right}.", a,
                    "Undo subtraction, then division, then addition.",
                    $"Add {c}, divide by {b}, then subtract {c}.");
            case 2:
                int larger = a + b + c, smaller = a;
                return new($"Two positive integers add to {larger + smaller}. Their difference is {larger - smaller}. What is the larger integer?",
                    larger, "Combine the sum and the difference.",
                    $"({larger + smaller} + {larger - smaller}) ÷ 2 = {larger}.");
            case 3:
                int total = a * b + c;
                return new($"A box contains {total} tokens. Remove {c}, divide the rest into {b} equal groups, then add {b} tokens to each group. How many tokens are in one group?",
                    a + b, "Calculate one group before adding the extra tokens.",
                    $"({total} − {c}) ÷ {b} + {b} = {a + b}.");
            case 4:
                int units = a * 10;
                int percent = (b % 8 + 1) * 10;
                int discounted = units * (100 - percent) / 100;
                return new($"A value starts at {units}. Reduce it by {percent}%, then add {c}. What is the result?",
                    discounted + c, "First calculate the percentage reduction.",
                    $"{units} × {(100 - percent) / 10}/10 + {c} = {discounted + c}.");
            case 5:
                int ratio = c % 3 + 2;
                int[] geometric = Enumerable.Range(0, 5).Select(index => a * (int)Math.Pow(ratio, index)).ToArray();
                return new("Complete the sequence: " + string.Join(", ", geometric.Take(4)) + ", ?",
                    geometric[4], "Each term is multiplied by the same integer.", $"Multiply {geometric[3]} by {ratio}.");
            case 6:
                int[] alternating = { a, a + b, a + b - c, a + 2 * b - c, a + 2 * b - 2 * c };
                return new("Complete the alternating sequence: " + string.Join(", ", alternating) + ", ?",
                    alternating[4] + b, "The operations alternate between addition and subtraction.", $"Alternate adding {b} and subtracting {c}; the next operation is +{b}.");
            case 7:
                int hour = a % 12 + 1;
                int elapsed = b + c;
                int clockAnswer = (hour - 1 + elapsed) % 12 + 1;
                return new($"A 12-hour clock shows {hour}:00. What hour will it show {elapsed} hours later? Use 1–12.",
                    clockAnswer, "Wrap from 12 back to 1.", $"Advance {elapsed} hours around a 12-hour clock to {clockAnswer}:00.");
            case 8:
                int number = a + b * c;
                return new($"Convert binary {Convert.ToString(number, 2)} into decimal.",
                    number, "Binary places are powers of two, starting with 1 on the right.", $"Add the powers of two represented by the 1 digits to get {number}.");
            case 9:
                int digits = (a % 9 + 1) * 100 + (b % 10) * 10 + c % 10;
                int digitSum = digits / 100 + digits / 10 % 10 + digits % 10;
                return new($"Add all three digits of {digits}. What is their sum?",
                    digitSum, "Separate the hundreds, tens and ones.", $"{digits / 100} + {digits / 10 % 10} + {digits % 10} = {digitSum}.");
            case 10:
                int east = a + b, north = c + b;
                return new($"On a square grid, walk {east} blocks east, {north} north, then {b} west. How many blocks are needed to return to the start by the shortest grid route?",
                    a + north, "Only horizontal and vertical moves are allowed. Add the remaining distances.", $"{east} − {b} = {a} blocks east of the start, plus {north} blocks north.");
            case 11:
                int groupA = a + c, groupB = b + c;
                return new($"A club has {groupA} readers and {groupB} writers. Exactly {c} are both. How many distinct members are readers or writers?",
                    a + b + c, "Members in both groups must not be counted twice.", $"{groupA} + {groupB} − {c} = {a + b + c}.");
            case 12:
                int before = a, after = b, rank = before + 1;
                return new($"In a queue, Mira has {before} people ahead of her and {after} behind her. What is her position counting from the front, starting at 1?",
                    rank, "Count the people ahead, then include Mira.", $"{before} people ahead plus Mira gives position {rank}.");
            case 13:
                int divisor = b + c, remainder = a % divisor, dividend = divisor * c + remainder;
                return new($"What is the remainder when {dividend} is divided by {divisor}?",
                    remainder, "Subtract the largest multiple of the divisor not exceeding the dividend.", $"{dividend} = {divisor} × {c} + {remainder}.");
            case 14:
                int shirts = c, trousers = b;
                return new($"A wardrobe contains {shirts} distinct shirts and {trousers} distinct pairs of trousers. How many different outfits use exactly one of each?",
                    shirts * trousers, "Every shirt can be paired with every pair of trousers.", $"{shirts} × {trousers} = {shirts * trousers}.");
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Shared five-letter vocabulary for word manipulation and deduction; every historical entry is retained.</summary>
    private static readonly string[] FiveLetterWords = { "CRANE", "SLATE", "PLANT", "SHORE", "BRICK", "MANGO", "CLOUD", "FROST", "BERRY", "APPLE", "SHEEP", "LEVEL", "LEMON", "PEACH", "GRAPE", "STONE", "TRACE", "FRAME", "FLAME", "CHAIR", "WATER", "EARTH", "SPOON", "BLOOM", "GREEN", "SWEET", "WHEAT", "THORN", "SPICE", "ROAST", "ROBIN", "TIGER", "CEDAR", "PLUME", "FLINT", "CRESS", "BIRCH", "CLOVE", "CROWN", "QUILL", "AMBER", "TWINE", "IVORY", "FABLE", "QUEST", "OCEAN", "BLADE", "GLASS", "SHELF", "QUILT", "VIXEN", "DRIFT", "DWARF", "FJORD", "GLINT", "LILAC", "HAVEN", "MAPLE", "PLUMB", "REEDY", "TULIP", "ACORN", "OPERA", "LARCH", "BASIL", "CIDER", "PARCH", "PERCH", "SWIRL", "GLYPH", "TRUCE", "CHIRP", "SPADE", "FLASK", "BROOK", "CHANT", "DUSKY", "BUOYS", "BADGE", "PRONG", "WHARF", "BLURB", "BISON" , "CLASP", "ROTOR", "NERVE", "MIRTH", "GLOSS", "PRAWN", "ZEBRA", "QUIRK", "VOTER", "WALTZ", "LUMEN", "RIVET", "VIGOR", "BEVEL", "SABLE", "TAPER", "AMBLE", "DROVE", "JOUST", "KNEEL" , "VAPOR", "ZESTY", "QUART", "NOMAD" , "TUTOR", "STUDY", "MOTIF", "PRISM", "BRAVE", "QUOTA"};

    /// <summary>Shared visual-symbol vocabulary. Generators that shuffle must use an independent copy.</summary>
    private static readonly string[] VisualSymbols = { "▲", "●", "■", "◆", "★", "○", "□", "◇", "△", "☆", "◉", "⬟", "⬢", "⬡", "✦", "✧", "✚", "✿", "✪", "✸", "✜", "✵", "☀", "☾", "✶", "☁", "☂", "☘", "☼", "✳", "♣", "♠", "♬", "♫", "☯", "☷", "☲", "☵", "♮", "♭", "☽", "☄", "☉", "☊", "♜", "♞", "♝", "♟", "♔", "♕", "♯", "♩", "♪", "♖", "♘", "♗", "♙", "♛", "♚", "⚑", "☗", "☖", "☍", "☋", "♆", "♅" , "♁", "⚶", "⌘", "⌬", "⚡", "❄", "♈", "♉", "♊", "♋", "♌", "♍", "❖", "⟡", "⚓", "⚔", "⚙", "⚖", "♻", "⌛" , "⚛", "✹", "♎", "♏" , "✤", "❂", "✺", "❉", "✂", "☎"};

    /// <summary>Number of distinct five-letter vocabulary entries available to every compatible generator.</summary>
    internal static int FiveLetterPoolCount => FiveLetterWords.Length;

    /// <summary>Classification inventory retained in stable source order; complete finite domains retain their true sizes.</summary>
    private static readonly string[][] ClassificationCategories = { new[] { "oak", "birch", "maple", "willow", "cedar", "pine", "beech", "elm", "aspen", "fir", "larch", "spruce", "hemlock", "cypress", "redwood", "sycamore", "ash", "poplar", "baobab", "ginkgo", "chestnut", "dogwood", "hazel", "hornbeam", "acacia", "walnut", "linden", "yew", "katsura", "tamarack", "zelkova", "sourwood", "tulip poplar", "hackberry", "kauri", "rowan tree", "madrone", "blackthorn", "breadfruit", "kapok", "catalpa", "tulip tree", "mangrove", "locust tree", "serviceberry tree", "joshua tree", "kahikatea", "totara", "silk floss tree", "baobab tree", "monkey puzzle tree", "kauri tree", "black walnut", "European larch", "silver birch", "cork oak", "balsam poplar", "subalpine fir", "eastern larch", "Japanese zelkova", "paper birch tree", "Aleppo pine" , "Douglas fir", "Norway spruce", "Scots pine", "sugar maple", "Turkish hazel", "Amur maple", "black tupelo", "Japanese larch", "sassafras", "tamarind", "bigleaf maple", "white fir" , "cockspur hawthorn", "Turkish filbert", "shagbark hickory", "pond cypress", "loblolly pine", "bristlecone pine", "sweetgum", "yellow birch", "sweetbay magnolia", "cucumbertree magnolia", "boxelder", "basswood", "paperbark maple", "river birch", "whitebeam", "quaking aspen", "tamarind tree", "pawpaw tree"},
                    new[] { "salmon", "trout", "cod", "tuna", "perch", "herring", "haddock", "carp", "pike", "sole", "mullet", "anchovy", "pollock", "bream", "sardine", "halibut", "mackerel", "bass", "hake", "grouper", "tilapia", "swordfish", "catfish", "lamprey", "gar", "sturgeon", "goby", "wrasse", "arapaima", "mudskipper", "tench", "ide", "burbot", "archerfish", "coelacanth", "red gurnard", "bluefish", "monkfish", "sailfish", "barracuda", "lingcod", "pompano", "mola mola", "sculpin", "garfish", "blenny", "opah", "eelpout", "lanternfish", "oarfish", "goliath grouper", "haddock fish", "turbot", "wolffish", "moray eel", "zander", "Arctic grayling", "chain pickerel", "green sunfish", "yellow bullhead", "pumpkinseed sunfish", "redbreast sunfish" , "mahi-mahi", "wahoo", "tarpon", "bonefish", "clown loach", "yellow tang", "blue tang", "giant trevally", "pufferfish", "anglerfish", "koi", "goldfish" , "pomfret", "barramundi", "sablefish", "hoki", "lungfish", "sawfish", "triggerfish", "angelfish", "mandarinfish", "lionfish", "paddlefish", "arowana", "walleye", "yellowtail snapper", "tetra", "guppy", "weever", "snakehead"},
                    new[] { "violin", "cello", "harp", "guitar", "viola", "mandolin", "banjo", "lute", "ukulele", "zither", "sitar", "dulcimer", "mandola", "balalaika", "bouzouki", "erhu", "koto", "cavaquinho", "oud", "charango", "theorbo", "rebec", "psaltery", "cittern", "nyckelharpa", "vielle", "saz", "sarangi", "kora", "shamisen", "hardanger fiddle", "qanun", "bandura", "morin khuur", "rubab", "komuz", "santur", "tambura", "kamancheh", "viol", "huqin", "rebab", "sarod", "tar", "surbahar", "kinnor", "kobyz", "khim", "octobass", "viola da braccio", "viola d’amore", "archlute", "viola da gamba", "guitarrón", "setar", "dotara", "baritone ukulele", "tenor banjo", "octave mandolin", "bass balalaika", "piccolo banjo", "octave violin" , "viola pomposa", "mandocello", "archtop guitar", "gayageum", "domra", "banjolele", "baryton", "hurdy-gurdy", "cuatro", "bandurria", "tres cubano", "mandobass" , "arpeggione", "tromba marina", "ghaychak", "kamāncheh", "guzheng", "veena", "violone", "pochette", "taus", "esraj", "mandora", "tamburica", "electric guitar", "lap steel guitar", "tiple", "hardingfele", "santoor", "kantele"},
                    new[] { "ruby", "opal", "diamond", "emerald", "sapphire", "garnet", "amethyst", "topaz", "peridot", "tourmaline", "zircon", "spinel", "iolite", "tanzanite", "aquamarine", "citrine", "moonstone", "agate", "malachite", "sodalite", "labradorite", "chrysoberyl", "kunzite", "rhodonite", "jasper", "fluorite", "lapis lazuli", "chrysocolla", "charoite", "sugilite", "dioptase", "alexandrite", "benitoite", "tanzanite crystal", "rhodochrosite", "ammolite", "chrysoprase", "sunstone", "danburite", "hiddenite", "seraphinite", "prehnite", "spodumene", "andalusite", "hackmanite", "lepidolite", "red beryl", "pietersite", "grandidierite", "painite", "demantoid garnet", "paraiba tourmaline", "jeremejevite", "taaffeite", "scapolite", "kornerupine", "spessartine garnet", "pink spinel", "imperial topaz", "pink sapphire", "yellow beryl", "black spinel" , "morganite", "tsavorite garnet", "fire opal", "blue zircon", "axinite", "euclase", "demantoid", "serendibite", "azurite", "variscite", "tsavorite", "sphene" , "diaspore", "sinhalite", "ametrine", "unakite", "onyx", "turquoise", "tugtupite", "poudretteite", "spessartine", "rhodolite", "nephrite", "larimar", "cavansite", "clinohumite", "petalite", "phenakite", "musgravite", "cordierite"},
                    new[] { "flute", "clarinet", "oboe", "bassoon", "piccolo", "recorder", "saxophone", "cor anglais", "ocarina", "bass clarinet", "shawm", "dizi", "fife", "shakuhachi", "panpipes", "heckelphone", "contrabassoon", "bansuri", "duduk", "zurna", "quena", "bombarde", "bass flute", "oboe d'amore", "tin whistle", "xiao", "chalumeau", "sopranino recorder", "suona", "sarrusophone", "basset horn", "contrabass clarinet", "tarogato", "crumhorn", "dulcian", "rackett", "bass ocarina", "soprano saxophone", "contrabass flute", "tenor saxophone", "bass saxophone", "piccolo clarinet", "bawu", "xun", "suling", "sodina", "tenoroon", "contraforte", "bass oboe", "subcontrabass flute", "bass recorder", "great bass recorder", "alto flute", "alto clarinet", "sopranino saxophone", "alto recorder", "tenor crumhorn", "bass crumhorn", "great bass crumhorn", "soprano crumhorn", "alto shawm", "tenor shawm" , "sopranissimo saxophone", "subcontrabass saxophone", "tenor recorder", "renaissance flute", "launeddas", "sorna", "rothophone", "xaphoon", "dulzaina", "piffero", "flabiol", "flageolet" , "contrabass sarrusophone", "sopranino clarinet", "cromorne", "mizmar", "bagpipe", "rauschpfeife", "zampogna", "pibgorn", "hulusi", "bombard", "zhaleika", "sopila", "tubax", "reed contrabass", "bassethorn", "cornamuse", "tárogató", "manzello"},
                    new[] { "wrench", "hammer", "pliers", "saw", "chisel", "file", "screwdriver", "mallet", "plane", "rasp", "trowel", "hacksaw", "awl", "vise", "clamp", "pruning shears", "crowbar", "punch", "caliper", "socket wrench", "spanner", "screw extractor", "wire cutters", "nut driver", "spokeshave", "brace", "drawknife", "hand drill", "bradawl", "gimlet", "nail set", "coping saw", "block plane", "fret saw", "combination square", "pin vise", "miter box", "scraper", "hand reamer", "pipe wrench", "mortise chisel", "froe", "surform rasp", "brick bolster", "jeweller saw", "cabinet scraper", "keyhole saw", "gimlet drill", "flush cut saw", "carving gouge", "wheel brace", "panel saw", "bolt cutters", "tin snips", "bastard file", "needle-nose pliers", "veneer saw", "sash clamp", "marking awl", "dovetail marker", "dovetail chisel", "mitre box" , "hand adze", "bow saw", "crosscut saw", "try square", "rabbet plane", "marking gauge", "adze", "auger", "glass cutter", "wire stripper", "card scraper", "dovetail saw" , "beading tool", "burnisher", "hook scraper", "slick chisel", "axe", "pulaski", "croze", "bevel gauge", "moulding plane", "shoulder plane", "riffler", "float", "mortise gauge", "miter square", "reamer", "machete", "hawk", "bolster"},
                    new[] { "robin", "sparrow", "eagle", "owl", "crow", "wren", "finch", "falcon", "heron", "magpie", "kingfisher", "kestrel", "swallow", "starling", "pelican", "ibis", "albatross", "tern", "gannet", "puffin", "jay", "oriole", "woodpecker", "kinglet", "nuthatch", "chaffinch", "swallow-tailed kite", "waxwing", "kakapo", "hoopoe", "bee eater", "lapwing", "wheatear", "redstart", "goosander", "fieldfare", "ptarmigan", "chough", "cassowary", "emu", "secretarybird", "shoebill", "hoatzin", "turaco", "kea", "takahe", "whinchat", "linnet", "razorbill", "black guillemot", "northern fulmar", "great skua", "avocet", "bittern", "crane bird", "sandpiper", "northern shrike", "western meadowlark", "American bittern", "Pacific loon", "little auk", "brown skua" , "barn owl", "common raven", "grey heron", "peregrine falcon", "kagu", "sunbittern", "bee-eater", "roller", "kookaburra", "lyrebird", "potoo", "oilbird" , "motmot", "honeyguide", "capuchinbird", "torrent duck", "cuckoo", "egret", "corncrake", "oystercatcher", "ibisbill", "crab plover", "hihi", "stitchbird", "snowy owl", "scarlet macaw", "curlew", "skua", "hamerkop", "harpy eagle"},
                    new[] { "carrot", "parsnip", "beetroot", "radish", "turnip", "rutabaga", "cassava", "salsify", "daikon", "celeriac", "jicama", "burdock", "yam", "taro", "sweet potato", "arracacha", "lotus root", "ginger", "horseradish", "kohlrabi", "skirret", "kudzu root", "oca", "tiger nut", "jerusalem artichoke", "malanga", "Chinese artichoke", "yacon", "parsley root", "black salsify", "maca root", "wasabi rhizome", "turmeric rhizome", "water chestnut", "crosne", "salsify root", "konjac", "elephant foot yam", "ulluco", "mauka root", "jicama root", "oca tuber", "lotus rhizome", "celtuce stem", "yautia corm", "water chestnut corm", "malanga root", "Hamburg parsley root", "mashua tuber", "yacon root", "burdock taproot", "Chinese artichoke tuber", "potato", "arrowroot", "American groundnut tuber", "asparagus spear", "golden beetroot", "daikon radish", "purple carrot", "red daikon", "golden beet", "French breakfast radish" , "purple sweet potato", "yellow yam", "white radish", "canna rhizome", "mashua", "bamboo shoot", "arrowhead", "tigernut", "ube", "purple-top turnip", "fennel bulb", "fiddlehead" , "scorzonera", "lupin root", "earthnut pea", "prairie turnip", "garlic", "leek", "palm hearts", "sugarcane stalk", "chicory root", "sugar beet", "yacón", "chufa", "chervil root", "camas bulb", "burdock root", "arrowhead tuber", "hamburg parsley", "wasabi root"},
                    new[] { "rose", "tulip", "daisy", "orchid", "iris", "lily", "poppy", "peony", "dahlia", "carnation", "zinnia", "aster", "geranium", "azalea", "freesia", "snapdragon", "lavender", "chrysanthemum", "cosmos", "anemone", "hollyhock", "begonia", "columbine", "foxglove", "gardenia", "camellia", "dandelion", "sweet pea", "nerine", "fritillary", "ixia", "agapanthus", "candytuft", "scabiosa", "larkspur", "gloxinia", "marigold", "verbena", "calendula", "nasturtium", "osteospermum", "nemesia", "lobelia", "amaryllis", "fuchsia", "hellebore", "nigella", "diascia", "cosmos blossom", "strawflower", "cowslip flower", "sea thrift", "petunia", "impatiens", "phlox", "primrose", "scarlet pimpernel", "wood anemone", "blue vervain", "marsh marigold", "blue flax", "red campion" , "cornflower", "delphinium", "hyacinth", "ranunculus", "ageratum", "alstroemeria", "stock", "gazania", "gladiolus", "protea", "snowdrop", "bleeding heart" , "echinacea", "rudbeckia", "lisianthus", "foxtail lily", "bluebell", "daffodil", "plumeria", "portulaca", "schizanthus", "clarkia", "rafflesia", "titan arum", "cleome", "catmint", "tweedia", "vanilla orchid", "lupine", "nicotiana"},
                    new[] { "shirt", "coat", "skirt", "trousers", "dress", "scarf", "glove", "sock", "vest", "jacket", "cape", "waistcoat", "poncho", "tunic", "cardigan", "blazer", "sweater", "overalls", "parka", "cloak", "apron", "sash", "haori", "kaftan", "tuxedo", "sarong", "pinafore", "anorak", "doublet", "dirndl", "tabard", "surcoat", "jerkin", "frock coat", "peacoat", "camisole", "kimono", "duffle coat", "chiton", "himation", "pelisse", "banyan robe", "stola", "hakama", "sari", "mantilla", "gilet", "burnous", "double breasted blazer", "tailcoat", "chesterfield coat", "morning coat", "bolero jacket", "sailor blouse", "jumpsuit", "raincoat", "duffel coat", "pea coat", "lab coat", "pea jacket", "donkey jacket", "field jacket" , "hoodie", "culottes", "breeches", "windbreaker", "duster coat", "sarafan", "abaya", "peplos", "kilt", "dhoti", "hanbok", "ao dai" , "caftan", "serape", "huipil", "kebaya", "jeans", "jumper", "cassock", "jodhpurs", "salwar kameez", "cheongsam", "lungi", "kurta", "djellaba", "peplum", "dashiki", "cagoule", "lederhosen", "pareo"},
                    new[] { "cumin", "coriander", "nutmeg", "clove", "cinnamon", "turmeric", "cardamom", "paprika", "anise", "fenugreek", "allspice", "sumac", "mace", "saffron", "caraway", "star anise", "celery seed", "white pepper", "black pepper", "juniper berry", "ajwain", "asafoetida", "galangal", "dill seed", "grains of paradise", "fennel seed", "annatto", "long pepper", "mahleb", "cubeb", "urfa biber", "fenugreek seed", "mastic resin", "ground galangal", "sumac powder", "black cardamom", "amchur", "kala jeera", "anardana", "pink peppercorn", "wasabi powder", "sansho pepper", "black mustard seed", "Sichuan pepper", "dried ginger", "dried orange peel", "ajwain seed", "black lime", "cubeb pepper", "alligator pepper", "cassia bark", "grains of Selim", "brown mustard seed", "dried lemon peel", "calabash nutmeg", "black cumin", "korarima", "Malabar tamarind", "black cumin seed", "wild allspice", "white mustard seed", "ground mace" , "nigella seed", "green cardamom", "smoked paprika", "cassia cinnamon", "mahlab", "aleppo pepper", "tonka bean", "kokum", "cayenne pepper", "espelette pepper", "gochugaru", "chipotle" , "elderflower", "rue", "spikenard", "zedoary", "cayenne", "curry leaf", "poppy seed", "sesame seed", "bergamot peel", "dried mint", "carom seed", "radhuni", "epazote", "filé powder", "panch phoron", "za'atar", "wasabi", "mastic"},
                    new[] { "canoe", "kayak", "dinghy", "barge", "ferry", "yacht", "schooner", "sloop", "tugboat", "catamaran", "gondola", "raft", "punt", "coracle", "trimaran", "skiff", "outrigger", "lifeboat", "ketch", "barque", "dory", "pram", "clipper", "junk", "felucca", "dhoni", "catboat", "coble", "xebec", "umiak", "pinnace", "wherry", "galleass", "pirogue", "knarr", "buccaneer sloop", "longship", "brigantine", "proa", "galleon", "caique", "dhow", "cutter", "sampan", "tall ship", "pedalo", "shallop", "batel", "landing craft", "paddle steamer", "hydrofoil ferry", "cabin cruiser", "dragon boat", "gillnetter", "pontoon boat", "hovercraft", "pilot boat", "fishing smack", "roll-on ferry", "pocket cruiser", "canal narrowboat", "pilot cutter" , "caravel", "frigate", "bateau", "curragh", "jukung", "balsa raft", "waka", "dugout", "windjammer", "submarine", "scow", "corvette" , "hydrofoil", "outrigger canoe", "trireme", "bireme", "rowboat", "sailboat", "trawler", "junk boat", "currach", "baidarka", "cog", "carrack", "jet ski", "bathyscaphe", "narrowboat", "longboat", "prahu", "tongkang"},
                    new[] { "screw", "bolt", "nut", "washer", "rivet", "nail", "pin", "clip", "staple", "anchor bolt", "cotter pin", "dowel", "eye bolt", "clevis pin", "split pin", "threaded rod", "hex bolt", "lock washer", "screw eye", "snap ring", "carriage bolt", "retaining clip", "dowel pin", "spring pin", "circlip", "wing nut", "castle nut", "locknut", "linchpin", "toggle bolt", "shoulder bolt", "grub screw", "eye screw", "set screw", "split ring fastener", "barrel bolt", "lockbolt", "flange nut", "thumb screw", "blind rivet", "spiral retaining ring", "machine screw", "cap screw", "tapping screw", "flange bolt", "thread-forming screw", "T slot nut", "acorn nut", "barrel nut", "split rivet", "dowel screw", "blind rivet nut", "compression rivet", "hammer drive anchor", "spiral spring pin", "captive screw", "coach bolt", "shoulder screw", "lag screw", "elevator bolt", "carriage screw", "thumb nut" , "wood screw", "lag bolt", "nylon locknut", "U-bolt", "jam nut", "cap nut", "self-tapping screw", "molly bolt", "hose clamp", "speed nut", "carabiner", "turnbuckle" , "sex bolt", "hanger bolt", "T-nut", "spring nut", "stud bolt", "zip tie", "lock nut", "paper clip", "jack nut", "rivet nut", "r-clip", "hook bolt", "spring cotter", "hasp", "escutcheon pin", "hairpin cotter", "banjo bolt", "sleeve nut"},
                    new[] { "Mercury", "Venus", "Earth", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune", "Ceres", "Pluto", "Haumea", "Makemake", "Eris", "Sedna", "Vesta", "Pallas", "Charon", "Europa", "Io", "Triton", "Titan", "Ganymede", "Callisto", "Enceladus", "Dione", "Rhea", "Mimas", "Iapetus", "Ariel", "Quaoar", "Miranda", "Umbriel", "Tethys", "Oberon", "Despina", "Larissa", "Nereid", "Proteus", "Hyperion", "Phoebe", "Dysnomia", "Hiʻiaka", "Gonggong", "Orcus", "Varuna", "Salacia", "Neso", "Galatea", "Hippocamp", "Psamathe", "Metis moon", "Lysithea", "Amalthea", "Himalia", "Elara", "Carme", "Carme moon", "Ananke moon", "Sinope moon", "Pasiphae moon", "Harpalyke moon", "Iocaste moon" , "Phobos", "Deimos", "Titania", "Aegaeon", "Telesto", "Calypso", "Arrokoth", "Varda", "Eros", "Bennu", "Ixion", "Albion" , "Vanth", "Praamzius", "Ida", "Mathilde", "Puck", "Portia", "Janus", "Epimetheus", "Helene", "Polydeuces", "Pasiphae", "Ananke", "Kerberos", "Styx", "Comet Encke", "Comet Halley", "Juno", "Psyche"},
                    new[] { "soccer", "rugby", "cricket", "tennis", "badminton", "squash", "volleyball", "basketball", "hockey", "baseball", "softball", "handball", "table tennis", "lacrosse", "water polo", "netball", "bowling", "fencing", "archery", "biathlon", "curling", "rowing", "judo", "swimming", "skiing", "gymnastics", "triathlon", "skateboarding", "korfball", "kabaddi", "padel", "sepak takraw", "hurling", "bobsleigh", "pickleball", "floorball", "skeleton racing", "orienteering", "racquetball", "discus throw", "speed skating", "futsal", "long jump", "shot put", "pole vault", "javelin throw", "shinty", "bandy", "underwater hockey", "canoe slalom", "freestyle skiing", "sprint canoeing", "trampoline gymnastics", "sport climbing", "modern pentathlon", "hammer throw", "race walking", "competitive diving", "indoor rowing", "team pursuit cycling", "track cycling sprint", "canoe sprint doubles" , "snowboarding", "surfing", "sailing", "weightlifting", "pelota", "luge", "kitesurfing", "parkour", "taekwondo", "bouldering", "jai alai", "ringette" , "sepaktakraw", "tchoukball", "kin-ball", "bossaball", "boxing", "golf", "rounders", "broomball", "kendo", "sumo", "ulama", "buzkashi", "fistball", "pato", "bocce", "kho kho", "camogie", "bando"},
                    new[] { "granite", "basalt", "sandstone", "limestone", "slate", "marble", "shale", "obsidian", "pumice", "gneiss", "quartzite", "schist", "diorite", "gabbro", "rhyolite", "conglomerate", "chalk", "andesite", "peridotite", "tuff", "dacite", "phonolite", "breccia", "serpentinite", "dunite", "arkose", "anorthosite", "tonalite", "charnockite", "komatiite", "syenite", "migmatite", "phyllite", "hornfels", "norite", "troctolite", "pegmatite", "dolerite", "eclogite", "amphibolite", "ignimbrite", "mudstone", "travertine", "siltstone", "monzonite", "granodiorite", "mylonite", "wehrlite", "enderbite", "larvikite", "trachyandesite", "quartz diorite", "wacke", "latite", "trachyte", "scoria", "lherzolite", "harzburgite", "websterite", "kimberlite", "melilitite", "syenogranite" , "granulite", "skarn", "greywacke", "quartz monzonite", "lamprophyre", "carbonatite", "lamproite", "ijolite", "hawaiite", "benmoreite", "soapstone", "blueschist" , "trondhjemite", "gneissose granite", "sovite", "nephelinite", "greenschist", "nephelinite syenite", "pyroxenite", "greisen", "urtite", "borolanite", "tephrite", "tillite", "basanite", "theralite", "teschenite", "crinanite", "boninite", "picrite"},
                    new[] { "mercury oxide", "sodium chloride", "calcium carbonate", "potassium nitrate", "magnesium sulfate", "copper sulfate", "sodium bicarbonate", "calcium chloride", "potassium chloride", "sodium acetate", "calcium sulfate", "zinc oxide", "iron oxide", "silicon dioxide", "aluminum oxide", "sodium carbonate", "potassium carbonate", "magnesium oxide", "ammonium chloride", "calcium hydroxide", "potassium iodide", "sodium fluoride", "barium sulfate", "sodium phosphate", "calcium phosphate", "potassium bromide", "sodium bromide", "magnesium chloride", "acetonitrile", "benzaldehyde", "ammonium bromide", "sodium iodide", "calcium iodide", "lithium fluoride", "zinc iodide", "magnesium bromide", "calcium fluoride", "potassium sulfate", "lithium chloride", "sodium sulfite", "zinc sulfate", "silver bromide", "copper carbonate", "sodium nitrite", "sodium thiosulfate", "potassium permanganate", "zinc bromide", "barium iodide", "cobalt chloride", "rubidium fluoride", "potassium iodate", "lithium bromide", "ammonium sulfate", "lithium carbonate", "sodium benzoate", "potassium acetate", "rubidium chloride", "cesium fluoride", "potassium selenate", "sodium molybdate", "lithium sulfate", "potassium perbromate" , "sodium sulfate", "calcium nitrate", "ammonium nitrate", "copper chloride", "silver nitrate", "magnesium hydroxide", "nitric acid", "sulfuric acid", "ethanol", "acetone", "calcium oxide", "hydrogen peroxide" , "sodium silicate", "calcium chlorate", "sodium perborate", "calcium hypochlorite", "acetic acid", "ammonia", "urea", "glycerol", "strontium carbonate", "aluminium oxide", "lead acetate", "barium chloride", "citric acid", "boric acid", "potassium bicarbonate", "copper nitrate", "titanium dioxide", "methane"},
                    new[] { "circle", "square", "triangle", "rectangle", "pentagon", "hexagon", "heptagon", "octagon", "nonagon", "decagon", "ellipse", "trapezoid", "rhombus", "parallelogram", "semicircle", "crescent", "dodecagon", "hendecagon", "tridecagon", "icosagon", "tetradecagon", "pentadecagon", "hexadecagon", "heptadecagon", "deltoid", "enneadecagon", "hendecagram", "tetradecagram", "hectogon", "icosikaihenagon", "pentacontagon", "hexacontagon", "heptacontagon", "octacontagon", "nonacontagon", "chiliagon", "triacontagon", "tetracontagon", "kite quadrilateral", "octagram", "octadecagon", "triheptagon", "enneagram", "hexagram", "dodecagram", "pentagram", "regular 31 gon", "regular 37 gon", "regular 41 gon", "regular 43 gon", "regular 47 gon", "regular 53 gon", "regular 59 gon", "regular 61 gon", "regular 67 gon", "regular 71 gon", "regular 101 gon", "regular 103 gon", "regular 107 gon", "regular 109 gon", "regular 113 gon", "regular 127 gon" , "regular 131 gon", "regular 137 gon", "regular 139 gon", "regular 149 gon", "regular 151 gon", "regular 157 gon", "regular 163 gon", "regular 167 gon", "regular 173 gon", "regular 179 gon", "lune", "annulus" , "regular 181 gon", "regular 191 gon", "arbelos", "reuleaux triangle", "kite", "sector", "hypocycloid", "quatrefoil", "vesica piscis", "squircle", "superellipse", "epitrochoid", "cross", "chevron", "trapezium", "rhomboid", "cardioid", "segment"},
                    new[] { "cirrus", "cumulus", "stratus", "cirrocumulus", "cirrostratus", "altocumulus", "altostratus", "nimbostratus", "stratocumulus", "cumulonimbus", "lenticular cloud", "mammatus cloud", "pileus cloud", "wall cloud", "shelf cloud", "roll cloud", "noctilucent cloud", "polar stratospheric cloud", "contrail", "funnel cloud", "cap cloud", "wave cloud", "scud cloud", "fluctus cloud", "virga cloud", "horseshoe vortex cloud", "asperitas cloud", "cumulus congestus", "cumulus humilis", "cirrus uncinus", "altocumulus lenticularis", "cirrus fibratus", "cirrus castellanus", "stratus nebulosus", "cumulus fractus", "cirrus spissatus", "cumulus mediocris", "altocumulus castellanus", "cirrocumulus floccus", "altostratus translucidus", "cirrostratus fibratus", "stratocumulus castellanus", "cirrus floccus", "altocumulus floccus", "cirrus vertebratus", "stratocumulus lenticularis", "cirrus intortus", "stratocumulus stratiformis", "cirrocumulus castellanus", "cirrus radiatus", "altocumulus lenticularis duplicatus", "cirrocumulus stratiformis undulatus", "altocumulus stratiformis", "cirrocumulus lenticularis", "stratocumulus floccus", "cumulonimbus capillatus", "cirrus fibratus radiatus", "cirrocumulus stratiformis lacunosus", "cirrus fibratus duplicatus", "cirrocumulus stratiformis undulatus lacunosus", "cirrus fibratus vertebratus", "altocumulus stratiformis translucidus undulatus" , "cirrus uncinus radiatus", "altocumulus stratiformis undulatus", "stratus fractus", "cumulonimbus calvus", "cirrostratus nebulosus", "stratocumulus undulatus", "cumulonimbus incus", "altostratus undulatus", "altocumulus duplicatus", "cirrostratus duplicatus", "cirrocumulus lacunosus", "altocumulus lacunosus" , "stratocumulus opacus", "altostratus opacus", "cirrostratus undulatus", "cirrocumulus undulatus", "fog", "virga", "asperitas", "volutus", "pannus", "nacreous cloud", "homogenitus", "cataractagenitus", "cirrocumulus stratiformis", "nimbostratus praecipitatio", "stratus opacus", "nimbostratus virga", "cumulus pileus", "cumulus velum"},
                    new[] { "Finnish", "Swedish", "Norwegian", "Danish", "Icelandic", "Estonian", "Latvian", "Lithuanian", "Polish", "Czech", "Slovak", "Slovenian", "Greek", "Albanian", "Romanian", "Hungarian", "Welsh", "Irish", "Basque", "Maltese", "Portuguese", "Catalan", "Ukrainian", "Serbian", "Croatian", "Bulgarian", "Armenian", "Macedonian", "Wolof", "Quechua", "Khmer", "Aymara", "Xhosa", "Samoan", "Sindhi", "Lao", "Tagalog", "Gujarati", "Tamil", "Telugu", "Kannada", "Marathi", "Zulu", "Swahili", "Amharic", "Somali", "Dogri", "Tigrinya", "Bislama", "Inuktitut", "Faroese", "Kalaallisut", "Mongolian", "Nepali", "Burmese", "Hausa", "Livonian", "Romansh", "Manx Gaelic", "Võro", "Upper Sorbian", "Lower Sorbian" , "Cornish", "Breton", "Galician", "Georgian", "Sicilian", "Manx", "Scottish Gaelic", "Frisian", "Sardinian", "Asturian", "Luxembourgish", "Māori" , "Yoruba", "Shona", "Ojibwe", "Tlingit", "Arabic", "Bengali", "Malagasy", "Maori", "Bhojpuri", "Maithili", "Bambara", "Wolaytta", "Sundanese", "Sinhala", "Sorbian", "Kashubian", "Tetum", "Dzongkha"},
                    new[] { "helium", "neon", "argon", "krypton", "xenon", "radon", "oxygen", "nitrogen", "hydrogen", "carbon", "sulfur", "phosphorus", "boron", "silicon", "fluorine", "chlorine", "bromine", "iodine", "selenium", "tellurium", "astatine", "lithium", "beryllium", "sodium", "potassium", "calcium", "magnesium", "aluminium", "rutherfordium", "meitnerium", "darmstadtium", "roentgenium", "livermorium", "tennessine", "oganesson", "nihonium", "copper", "silver", "bismuth", "antimony", "thallium", "technetium", "hafnium", "tantalum", "niobium", "zirconium", "berkelium", "seaborgium", "moscovium", "promethium", "californium", "praseodymium", "rhenium", "osmium", "iridium", "ruthenium", "copernicium", "bohrium", "hassium", "dubnium", "gallium", "erbium" , "scandium", "titanium", "vanadium", "chromium", "yttrium", "strontium", "molybdenum", "rhodium", "germanium", "polonium", "flerovium", "neodymium" , "ytterbium", "terbium", "manganese", "iron", "gold", "lead", "radium", "actinium", "uranium", "plutonium", "rubidium", "palladium", "gadolinium", "holmium", "lawrencium", "nobelium", "fermium", "einsteinium"},
                    new[] { "teacup", "saucer", "plate", "bowl", "mug", "pitcher", "teapot", "sugar bowl", "creamer", "serving platter", "egg cup", "gravy boat", "ramekin", "tureen", "butter dish", "salad bowl", "soup cup", "dessert plate", "dinner plate", "side plate", "tea strainer", "toast rack", "napkin ring", "salt cellar", "sauce dish", "chopstick rest", "chopstick", "demitasse", "bread plate", "finger bowl", "fruit bowl", "pickle fork", "soup plate", "butter knife", "fish fork", "gravy ladle", "charger plate", "bouillon cup", "dessert fork", "cake server", "fish knife", "mustard spoon", "soup ladle", "dessert spoon", "sugar tongs", "salad server", "porcelain creamer", "oyster fork", "bouillon spoon", "sauce ladle", "demitasse spoon", "butter spreader", "tasting spoon", "salad fork", "steak knife", "serving spoon", "marrow spoon", "egg spoon", "olive fork", "grapefruit spoon", "snail fork", "mango fork" , "soup spoon", "dinner fork", "coffee spoon", "pastry fork", "charger", "platter", "trencher", "porringer", "salt shaker", "pepper mill", "chalice", "salver" , "celery vase", "mote spoon", "sauce boat", "tea cup", "cup", "fork", "samovar", "cezve", "chopsticks", "fish slice", "gravy separator", "grape scissors", "cruet", "cake stand", "cake fork", "cheese knife", "slotted spoon", "pie server"},
                    new[] { "Orion", "Andromeda", "Cassiopeia", "Cepheus", "Draco", "Lyra", "Cygnus", "Aquila", "Pegasus", "Perseus", "Taurus", "Gemini", "Leo", "Virgo", "Libra", "Scorpius", "Sagittarius", "Capricornus", "Aquarius", "Pisces", "Aries", "Auriga", "Bootes", "Hercules", "Canis Major", "Canis Minor", "Lepus", "Corvus", "Caelum", "Antlia", "Musca", "Horologium", "Vulpecula", "Lynx", "Reticulum", "Apus", "Ara", "Grus", "Equuleus", "Sextans", "Pyxis", "Pictor", "Volans", "Hydrus", "Cetus", "Ophiuchus", "Delphinus", "Microscopium", "Lacerta", "Telescopium", "Fornax", "Norma", "Crux", "Carina", "Vela", "Puppis", "Circinus", "Crater", "Lupus", "Pavo", "Triangulum Australe", "Canes Venatici" , "Corona Borealis", "Corona Australis", "Piscis Austrinus", "Triangulum", "Octans", "Mensa", "Chamaeleon", "Columba", "Sagitta", "Scutum", "Camelopardalis", "Cancer" , "Sculptor", "Dorado", "Boötes", "Centaurus", "Ursa Major", "Ursa Minor", "Eridanus", "Hydra", "Serpens", "Coma Berenices", "Indus", "Leo Minor", "Monoceros", "Tucana", "Argo Navis", "Quadrans Muralis", "Serpens Caput", "Serpens Cauda"},
                    new[] { "denim", "velvet", "corduroy", "tweed", "chiffon", "organza", "satin", "taffeta", "muslin", "calico", "burlap", "gabardine", "poplin", "flannel", "damask", "brocade", "tulle", "georgette", "canvas", "seersucker", "jersey", "chambray", "voile", "sateen", "crepe", "terrycloth", "gingham", "fustian", "duvetyn", "faille", "broadcloth", "moleskin", "cretonne", "matelasse", "ottoman cloth", "organdy", "huckaback", "tarlatan", "barkcloth", "lawn fabric", "bunting fabric", "nainsook", "batiste", "piqué", "chintz", "buckram", "panne velvet", "cambric", "matelassé", "worsted flannel", "cotton batiste", "silk habotai", "ripstop nylon", "interlock knit", "twill", "suiting serge", "silk organza", "cotton poplin", "wool gabardine", "linen damask", "cotton drill", "silk faille" , "rayon", "linen", "wool crepe", "cotton lawn", "needlecord", "dungaree", "cheesecloth", "chenille", "jacquard", "hessian", "velveteen", "duchesse satin" , "barathea", "felt", "pongee", "oxford cloth", "cotton", "lace", "ramie", "hemp cloth", "baize", "dimity", "loden", "melton", "grosgrain", "dupioni", "crepe de chine", "birdseye", "bouclé", "velour"},
                    new[] { "granary", "barn", "lighthouse", "windmill", "observatory", "library", "hospital", "schoolhouse", "courthouse", "fire station", "train station", "museum", "theatre", "opera house", "stadium", "airport terminal", "greenhouse", "warehouse", "factory", "town hall", "post office", "chapel", "mosque", "synagogue", "cathedral", "monastery", "aquarium", "planetarium", "caravanserai", "campanile", "orangerie", "boathouse", "clocktower", "infirmary", "conservatory", "aviary", "customs house", "sugar mill", "lumber mill", "icehouse", "bell foundry", "brewery", "dormitory", "public bathhouse", "carriage house", "tannery", "gatehouse", "smokehouse", "creamery", "almshouse", "glasshouse", "lighthouse tower", "bank branch building", "police station", "assembly hall", "railway engine shed", "planetarium building", "watermill", "railway roundhouse", "bell tower", "railway signal box", "covered market hall" , "fort", "mausoleum", "ziggurat", "hangar", "rotunda", "belvedere", "pagoda", "amphitheatre", "capitol building", "skyscraper", "armory", "silo" , "orangery", "cloister", "yurt", "stupa", "castle", "church", "foundry", "pavilion", "gazebo", "kiosk", "chateau", "citadel", "clock tower", "manor house", "colosseum", "basilica", "atrium", "crypt"},
                    new[] { "Mercator projection", "Robinson projection", "Mollweide projection", "Winkel tripel projection", "Albers projection", "Lambert conformal conic projection", "Lambert azimuthal equal-area projection", "gnomonic projection", "stereographic projection", "orthographic projection", "sinusoidal projection", "equirectangular projection", "cylindrical equal-area projection", "azimuthal equidistant projection", "Bonne projection", "Cassini projection", "Gall-Peters projection", "Eckert IV projection", "Eckert VI projection", "Goode homolosine projection", "Kavrayskiy VII projection", "van der Grinten projection", "Hammer projection", "Aitoff projection", "Polyconic projection", "Equal Earth projection", "Miller cylindrical projection", "Natural Earth projection", "Peirce quincuncial projection", "Wagner VII projection", "Van der Grinten IV projection", "Hobo Dyer projection", "Winkel II projection", "Wagner IV projection", "Eckert V projection", "Wagner II projection", "Bertin 1953 projection", "Natural Earth II projection", "Eckert II projection", "Wagner I projection", "Wagner III projection", "Eckert III projection", "Winkel I projection", "Werner projection", "Boggs eumorphic projection", "Loximuthal projection", "Wagner V projection", "Eckert I projection", "Adams world in a square projection", "Guyou hemisphere projection", "Eisenlohr projection", "Lagrange projection", "Baker dinomic projection", "August epicycloidal projection", "Collignon projection", "Foucaut sinusoidal projection", "Bottomley projection", "Craig retroazimuthal projection", "Littrow projection", "Cahill butterfly projection", "Wagner IX projection", "Tobler hyperelliptical projection" , "Sanson-Flamsteed projection", "Behrmann projection", "Kavrayskiy V projection", "Nell-Hammer projection", "Transverse Mercator projection", "Krovak projection", "Albers equal-area conic projection", "HEALPix projection", "Two-point equidistant projection", "Chamberlin trimetric projection", "Nicolosi globular projection", "Wiechel projection" , "Waterman butterfly projection", "Quincuncial projection", "Plate carrée projection", "Bonnes projection", "Conic equidistant projection", "AuthaGraph projection", "Braun stereographic projection", "Armadillo projection", "Pierce quincuncial projection", "Guyou hemisphere-in-a-square projection", "berghaus star projection", "donnay projection", "ginzburg projection", "patterson projection", "Craster parabolic projection", "Putnins P4 projection", "Versine projection", "Myriahedral projection"},
                    new[] { "spaghetti", "linguine", "fettuccine", "tagliatelle", "pappardelle", "bucatini", "vermicelli", "capellini", "penne", "rigatoni", "ziti", "fusilli", "rotini", "farfalle", "conchiglie", "orecchiette", "cavatappi", "ditalini", "orzo", "ravioli", "tortellini", "cannelloni", "lasagne", "gemelli", "trofie", "strozzapreti", "radiatori", "campanelle", "casarecce", "malloreddus", "calamarata", "paccheri", "reginette", "lumaconi", "conchiglioni", "mafaldine", "anelli", "rotelle", "pastina", "pici", "cencioni", "fregola", "agnolotti", "corzetti", "tortiglioni", "mezze maniche", "gigli", "cavatappi rigati", "lorighittas", "casunziei", "culurgiones", "garganelli", "cavatelli", "acini di pepe", "bavette", "trenette", "fileja", "pizzoccheri", "busiate", "malloreddus pasta", "casarecce pasta", "paccheri pasta" , "bucatini rigati", "mezzi rigatoni", "fagottini", "sagnarelli", "manicotti", "ruote", "lasagna", "gnocchi", "tagliolini", "scialatielli", "dischi volanti", "fazzoletti" , "strascinati", "sagne e fagioli", "vedi", "fregula", "macaroni", "spaghettini", "mostaccioli", "stelline", "stivaletti", "lasagnette", "troccoli", "torchio", "fideo", "lasagna sheets", "manfrigoli", "tripoline", "capunti", "curzul"},
                    new[] { "period", "comma", "semicolon", "colon", "question mark", "exclamation mark", "hyphen", "en dash", "em dash", "apostrophe", "ellipsis", "left parenthesis", "right parenthesis", "left square bracket", "right square bracket", "left curly bracket", "right curly bracket", "left angle bracket", "right angle bracket", "opening double quotation mark", "closing double quotation mark", "opening single quotation mark", "closing single quotation mark", "inverted question mark", "inverted exclamation mark", "interrobang", "solidus", "reverse solidus", "pilcrow", "asterism", "section sign", "swung dash", "double dagger", "horizontal ellipsis", "reversed question mark", "double prime", "dagger", "bullet point", "figure dash", "reference mark", "interpunct", "per mille sign", "prime mark", "hyphenation point", "vertical ellipsis", "low double quotation mark", "double hyphen", "quotation dash", "triple prime", "double oblique hyphen", "double question mark", "inverted interrobang", "double exclamation mark", "question exclamation mark", "exclamation question mark", "Arabic question mark", "low asterisk", "double low line", "wavy dash", "vertical four dots", "reversed pilcrow sign", "dotted cross" , "asterisk", "caret", "obelos", "tie mark", "fleuron", "dinkus", "ampersand", "parenthesis", "underscore", "tilde", "guillemet", "diple" , "octothorpe", "manicule", "tironian notes", "hedera", "bracket", "dash", "paragraph sign", "therefore sign", "lozenge", "breve", "irony mark", "certitude point", "cedilla", "diaeresis", "vertical bar", "ditto mark", "obelus", "numero sign"},
                    new[] { "largo", "lento", "grave", "adagio", "andante", "andantino", "moderato", "allegretto", "allegro", "vivace", "presto", "prestissimo", "larghetto", "adagietto", "larghissimo", "vivacissimo", "allegrissimo", "sostenuto", "maestoso", "animato", "agitato", "tranquillo", "commodo", "mosso", "con brio", "con moto", "largamente", "allegro moderato", "andante moderato", "molto adagio", "morendo", "rinforzando", "smorzando", "incalzando", "scherzando", "perdendosi", "rubato", "giocoso", "accelerando", "ritardando", "dolcissimo", "marcato", "con fuoco", "con spirito", "calando", "dolente", "affrettando", "stringendo", "leggierissimo", "pesante", "alla marcia", "con anima", "poco a poco", "subito piano", "sempre legato", "tempo giusto", "molto vivace", "sotto voce", "senza sordino", "a piacere", "con tenerezza", "senza tempo" , "dolce", "cantabile", "espressivo", "cantando", "tenuto", "staccatissimo", "fortissimo", "pianissimo", "sforzando", "mezzo piano", "grazioso", "con amore" , "allargando", "slargando", "crescendo", "decrescendo", "da capo", "diminuendo", "legato", "staccato", "glissando", "tremolo", "ritenuto", "affettuoso", "fermata", "con sordino", "misterioso", "appassionato", "perdendo", "brillante"},
                    new[] { "metre", "centimetre", "millimetre", "kilometre", "micrometre", "nanometre", "picometre", "femtometre", "decimetre", "dekametre", "hectometre", "megametre", "gigametre", "terametre", "inch", "foot", "yard", "mile", "furlong", "chain", "rod", "fathom", "league", "hand", "cubit", "parsec", "light year", "angstrom", "astronomical unit", "nautical mile", "picoparsec", "attometre", "zeptometre", "yoctometre", "rontometre", "quectometre", "petametre", "exametre", "kiloparsec", "megaparsec", "decametre", "gigaparsec", "zettametre", "yottametre", "ronnametre", "quettametre", "Scandinavian mile", "cable length", "light minute", "light hour", "light second", "nautical league", "mil (thousandth inch)", "typographic point", "typographic pica", "milliparsec", "light millisecond", "light microsecond", "light nanosecond", "light picosecond", "light femtosecond", "light attosecond" , "barleycorn", "link", "arpent", "vara", "li", "ken", "light-year", "span", "ell", "verst", "pace", "palm" , "micron", "myriametre", "rack unit", "twip", "decimeter", "kilometer", "pica", "pole", "light-day", "light-week", "light-hour", "light-minute", "line", "ramsden's chain", "finger", "digit", "rope", "cicero"},
                    new[] { "title page", "endpaper", "frontispiece", "colophon", "imprint page", "contents page", "dedication", "foreword", "preface", "introduction", "chapter", "section", "appendix", "index", "glossary", "bibliography", "epilogue", "prologue", "endnote", "footnote", "afterword", "binding", "spine", "dust jacket", "flyleaf", "half title", "copyright page", "acknowledgments", "errata page", "back cover", "front cover", "gutter", "half binding", "headband", "endleaf", "fore edge", "bookplate", "front matter", "tailband", "running head", "book flap", "back matter", "list of illustrations", "errata leaf", "chapter title", "appendix leaf", "half title page", "limitation page", "half title leaf", "printer imprint page", "front cover flap", "publisher colophon page", "list of tables", "list of abbreviations", "author biography page", "series title page", "front pastedown", "rear flyleaf", "front flyleaf", "rear pastedown", "printer’s imprint", "rear endleaf" , "folio number", "catchword", "signature mark", "guard leaf", "prelims", "half-title", "acknowledgements", "body text", "title leaf", "book block", "verso", "recto" , "impressum", "epigraph", "table of contents", "slipcase", "cover", "marginalia", "verse", "illustration", "title verso", "author's note", "dedication page", "errata", "bastard title", "list of figures", "conclusion", "postscript", "tailpiece", "divider"},
                    new[] { "dollar", "euro", "yen", "pound", "rupee", "peso", "franc", "yuan", "rouble", "won", "baht", "dong", "ringgit", "rupiah", "dinar", "dirham", "krona", "krone", "shekel", "lira", "rand", "forint", "zloty", "leu", "rial", "taka", "som", "tenge", "cedi", "naira", "birr", "quetzal", "pataca", "guarani", "lempira", "metical", "lari", "dram", "lek", "denar", "ariary", "somoni", "dalasi", "nakfa", "tugrik", "kwacha", "loti", "pula", "quetzal currency", "Omani rial", "Kuwaiti dinar", "Swiss franc", "colón", "balboa currency", "ngultrum", "rufiyaa", "Qatari riyal", "Kyrgyz som", "Jordanian dinar", "Maldivian rufiyaa", "Gambian dalasi", "Seychellois rupee" , "Bhutanese ngultrum", "Botswana pula", "Tongan paʻanga", "Samoan tālā", "Mauritian rupee", "Aruban florin", "Icelandic króna", "Czech koruna", "Croatian kuna", "Lithuanian litas", "Polish złoty", "Hungarian forint" , "kyat", "riel", "afghani", "kwanza", "mark", "real", "hryvnia", "riyal", "cordoba", "boliviano", "kip", "lilangeni", "vietnamese dong", "indonesian rupiah", "kuna", "lev", "ouguiya", "leone"},
                    new[] { "pencil", "mechanical pencil", "clutch pencil", "carpenter pencil", "grease pencil", "colored pencil", "charcoal pencil", "copying pencil", "watercolour pencil", "fountain pen", "rollerball", "ballpoint pen", "dip pen", "reed pen", "quill", "felt tip pen", "gel pen", "brush pen", "marker", "highlighter", "fineliner", "technical pen", "ruling pen", "calligraphy pen", "space pen", "glass pen", "chalk stick", "slate pencil", "stylus", "crayon", "paint pen", "ink brush", "chalk marker", "grease crayon", "dipping quill", "ruling marker", "reed stylus", "wax pencil", "bamboo pen", "silverpoint stylus", "broad nib pen", "chalk holder", "crayon pencil", "glass dip pen", "flex nib pen", "porous-point pen", "leadpoint stylus", "ruling pencil", "ink brush pen", "broad edge nib pen", "technical drawing pen", "porcelain marker", "dry erase marker", "permanent marker", "brush-tip marker", "bamboo dip pen", "brush marker", "porcelain pencil", "lithographic crayon", "ceramic pencil", "vine charcoal", "pastel stick" , "metalpoint stylus", "graphite stick", "lithographic pencil", "chalk pencil", "rollerball pen", "felt-tip pen", "quill pen", "pastel", "calligraphy brush", "mapping pen", "oil pastel", "woodless pencil" , "fude brush", "digitizer stylus", "crowquill pen", "marker pen", "erasable pen", "charcoal", "whiteboard marker", "plotter pen", "smart pen", "digital stylus", "lead holder", "china marker", "pastel pencil", "soapstone pencil", "rapidograph", "bow pen", "crow quill", "speedball pen"},
                    new[] { "bowline", "sheet bend", "clove hitch", "rolling hitch", "timber hitch", "cow hitch", "constrictor knot", "square knot", "granny knot", "figure eight knot", "overhand knot", "double overhand knot", "alpine butterfly", "water knot", "carrick bend", "zeppelin bend", "double fisherman knot", "prusik knot", "taut line hitch", "munter hitch", "trucker hitch", "half hitch", "anchor bend", "buntline hitch", "marlinspike hitch", "slip knot", "running bowline", "bowline on a bight", "diamond knot", "stopper knot", "stevedore knot", "ashley stopper knot", "two half hitches", "double sheet bend", "sheepshank", "reef bend", "double figure eight knot", "double bowline", "heaving line knot", "klemheist knot", "alpine butterfly knot", "taut-line hitch", "harness bend", "midshipman hitch", "bimini twist", "surgeon knot", "icicle hitch", "clove hitch on a bight", "water bowline", "alpine butterfly bend", "double carrick bend", "double overhand stopper", "figure nine knot", "diamond hitch", "distel hitch", "cowboy bowline", "figure nine loop", "double fisherman's knot", "zeppelin loop", "double figure eight loop", "farmer's loop", "directional figure eight" , "perfection loop", "Yosemite bowline", "butterfly bend", "double dragon loop", "alpine butterfly loop", "figure-eight loop", "figure-eight knot", "midshipman's hitch", "handcuff knot", "tumble hitch", "round turn and two half hitches", "cleat hitch" , "overhand loop", "bight hitch", "mooring hitch", "lark's head", "bend knot", "reef knot", "trucker's hitch", "prusik", "italian hitch", "palomar knot", "flemish bend", "blake's hitch", "barrel hitch", "cat's paw hitch", "guyline hitch", "siberian hitch", "spanish bowline", "monkey's fist"},
                    new[] { "Sicilian Defence", "French Defence", "Caro Kann Defence", "Scandinavian Defence", "Alekhine Defence", "Modern Defence", "Pirc Defence", "Italian Game", "Scotch Game", "Vienna Game", "Ruy Lopez", "English Opening", "Polish Opening", "Dutch Defence", "London System", "Catalan Opening", "Colle System", "Reti Opening", "Nimzo Indian Defence", "Grunfeld Defence", "Benoni Defence", "Benko Gambit", "Budapest Gambit", "Evans Gambit", "Danish Gambit", "Latvian Gambit", "Elephant Gambit", "Stafford Gambit", "Philidor Defence", "Petrov Defence", "Two Knights Defence", "Four Knights Game", "Three Knights Game", "Centre Game", "Bishops Opening", "Grob Opening", "Bird Opening", "Kings Indian Defence", "Nimzowitsch Defence", "Trompowsky Attack", "Ponziani Opening", "Scotch Gambit", "Queens Gambit", "Blackmar Diemer Gambit", "Albin Countergambit", "Tarrasch Defence", "Barnes Opening", "Vienna Gambit", "Englund Gambit", "Polish Defence", "Nimzo Larsen Attack", "Anderssen Opening", "English Defence", "Chigorin Defence", "Marshall Attack", "Taimanov Sicilian", "Van Geet Opening", "Saragossa Opening", "Durkin Opening", "Clemenz Opening", "Dunst Opening", "Van Kruijs Opening" , "Ware Opening", "Amar Opening", "Desprez Opening", "Mieses Opening", "Caro-Kann Defence", "King's Indian Defence", "Queen's Gambit", "King's Gambit", "Berlin Defence", "King's Indian Attack", "Nimzo-Indian Defence", "Queen's Indian Defence" , "Alekhine's Defence", "Bird's Opening", "Grünfeld Defence", "Slav Defence", "Spanish Opening", "Bishop's Opening", "Giuoco Piano", "Queen's Gambit Declined", "Torre Attack", "Semi-Slav Defence", "blumenfeld gambit", "owen defence", "bogo-indian defence", "sokolsky opening", "Réti Opening", "Queen's Pawn Game", "Bongcloud Attack", "Portuguese Opening"},
                    new[] { "waltz", "foxtrot", "tango", "quickstep", "samba", "rumba", "cha cha cha", "jive", "paso doble", "polka", "mazurka", "minuet", "gavotte", "gigue", "sarabande", "allemande", "courante", "pavane", "galliard", "bolero", "mambo", "salsa", "merengue", "bachata", "swing", "lindy hop", "charleston", "balboa", "jitterbug", "flamenco", "ballet", "tap dance", "breakdance", "tarantella", "fandango", "quadrille", "schottische", "reel", "cumbia", "beguine", "seguidilla", "saltarello", "tinikling", "sardana", "bossa nova dance", "zouk", "garba", "kuchipudi", "bhangra", "kathak", "kathakali", "odissi", "hula", "bharatanatyam", "kizomba", "krump", "mohiniyattam", "sattriya", "yakshagana dance", "manipuri dance", "odissi dance", "kuchipudi dance" , "polonaise", "hornpipe", "contra dance", "ceilidh dance", "farandole", "branle", "ballroom dance", "bossa nova", "Morris dance", "Highland fling", "cakewalk", "black bottom" , "dabke", "lavani", "jazz dance", "modern dance", "ballroom", "cha-cha", "capoeira", "swing dance", "dandiya raas", "kalbelia", "krakowiak", "oberek", "hip-hop dance", "contemporary dance", "manipuri", "reggaeton", "yakshagana", "butoh"},
                    new[] { "Everest", "K2", "Kangchenjunga", "Lhotse", "Makalu", "Cho Oyu", "Dhaulagiri", "Manaslu", "Nanga Parbat", "Annapurna I", "Gasherbrum I", "Broad Peak", "Gasherbrum II", "Shishapangma", "Denali", "Aconcagua", "Kilimanjaro", "Elbrus", "Mont Blanc", "Matterhorn", "Mount Rainier", "Mount Hood", "Mount Shasta", "Mount Whitney", "Pico de Orizaba", "Popocatepetl", "Iztaccihuatl", "Chimborazo", "Cotopaxi", "Huascaran", "Illimani", "Mount Cook", "Mount Kosciuszko", "Mount Fuji", "Mount Taranaki", "Mount Kinabalu", "Mount Kenya", "Puncak Jaya", "Mount Erebus", "Mount Logan", "Mount Elbrus", "Mount Vinson", "Mount Adams", "Mount Olympus", "Mount Etna", "Mount St Helens", "Aiguille Verte", "Mount Damavand", "Mount Meru", "Mount Ararat", "Mount Roraima", "Mount Logan East Peak", "Mount Toubkal", "Mount Cameroon", "Mount Stanley", "Mount Aspiring", "Mount Elbert", "Mount Massive", "Mount Antero", "Mount Harvard", "Mount Shavano", "Mount Yale" , "Mount Sneffels", "Mount Sherman", "Mount Democrat", "Mount Princeton", "Mount Kilimanjaro", "Mount Denali", "Mount Aconcagua", "Mount Vesuvius", "Mount Mitchell", "Mount Shuksan", "Annapurna II", "Annapurna III" , "Nuptse", "Pumori", "Gasherbrum IV", "Masherbrum", "Annapurna", "Eiger", "Nanda Devi", "Trisul", "Ama Dablam", "Island Peak", "mount saint elias", "mount foraker", "mount everest", "kanchenjunga", "Vinson Massif", "Kosciuszko", "Monte Rosa", "Dufourspitze"},
                    new[] { "tetrahedron", "cube", "octahedron", "icosahedron", "dodecahedron", "cylinder", "cone", "sphere", "torus", "ellipsoid", "triangular prism", "pentagonal prism", "hexagonal prism", "square pyramid", "triangular bipyramid", "pentagonal bipyramid", "truncated tetrahedron", "truncated cube", "truncated octahedron", "cuboctahedron", "icosidodecahedron", "rhombicuboctahedron", "rhombicosidodecahedron", "truncated icosahedron", "truncated dodecahedron", "snub cube", "snub dodecahedron", "rhombic dodecahedron", "rhombic triacontahedron", "pentagonal trapezohedron", "hexagonal trapezohedron", "square antiprism", "pentagonal antiprism", "hexagonal antiprism", "elongated square pyramid", "gyrobifastigium", "sphenocorona", "disphenoid", "elongated pentagonal pyramid", "triangular cupola", "pentagonal rotunda", "square cupola", "triangular gyrobicupola", "elongated triangular pyramid", "elongated pentagonal bipyramid", "pentagonal cupola", "heptagonal antiprism", "octagonal antiprism", "enneagonal antiprism", "decagonal antiprism", "dodecagonal prism", "decagonal prism", "truncated cuboctahedron", "truncated icosidodecahedron", "elongated square bipyramid", "elongated triangular cupola", "nonagonal antiprism", "hendecagonal antiprism", "tridecagonal prism", "tetradecagonal prism", "pentadecagonal prism", "hexadecagonal prism" , "heptadecagonal prism", "octadecagonal prism", "enneadecagonal prism", "icosagonal prism", "henicosagonal prism", "docosagonal prism", "triangular pyramid", "pentagonal pyramid", "heptagonal pyramid", "octagonal pyramid", "rhombohedron", "frustum" , "tetrahemihexahedron", "pentagonal dipyramid", "prism", "pyramid", "parallelepiped", "hemisphere", "sphenoid", "antiprism", "paraboloid", "hyperboloid", "great rhombicuboctahedron", "deltoidal icositetrahedron", "octagonal prism", "trapezoidal prism", "triaugmented triangular prism", "gyroelongated square bipyramid", "small stellated dodecahedron", "great rhombicosidodecahedron"},
                    new[] { "Pacific Ocean", "Atlantic Ocean", "Indian Ocean", "Arctic Ocean", "Southern Ocean", "Baltic Sea", "North Sea", "Norwegian Sea", "Barents Sea", "Kara Sea", "Laptev Sea", "East Siberian Sea", "Chukchi Sea", "Beaufort Sea", "Bering Sea", "Sea of Okhotsk", "Sea of Japan", "Yellow Sea", "East China Sea", "South China Sea", "Philippine Sea", "Sulu Sea", "Celebes Sea", "Banda Sea", "Arafura Sea", "Timor Sea", "Coral Sea", "Tasman Sea", "Solomon Sea", "Bismarck Sea", "Red Sea", "Arabian Sea", "Andaman Sea", "Mediterranean Sea", "Adriatic Sea", "Ionian Sea", "Aegean Sea", "Black Sea", "Caribbean Sea", "Labrador Sea", "Weddell Sea", "Ross Sea", "Amundsen Sea", "Bellingshausen Sea", "Sargasso Sea", "Ligurian Sea", "Savu Sea", "Seram Sea", "Flores Sea", "Bali Sea", "Koro Sea", "Bohol Sea", "Sea of Marmara", "Tyrrhenian Sea", "Sea of Crete", "Sea of Azov", "Halmahera Sea", "Sibuyan Sea", "Balearic Sea", "Laccadive Sea", "Lincoln Sea", "Irminger Sea" , "Greenland Sea", "Celtic Sea", "Java Sea", "White Sea", "Caspian Sea", "Scotia Sea", "Aral Sea", "Bohai Sea", "Myrtoan Sea", "Icarian Sea", "Davis Sea", "Mawson Sea" , "D'Urville Sea", "Cosmonauts Sea", "Ceram Sea", "Molucca Sea", "Dead Sea", "King Haakon VII Sea", "Okhotsk Sea", "Irish Sea", "Alboran Sea", "Bothnian Sea", "thracian sea", "sea of the hebrides", "pechora sea", "lazarev sea", "Sardinian Sea", "Sicilian Sea", "Libyan Sea", "Levantine Sea"},
                    new[] { "frontal bone", "parietal bone", "temporal bone", "occipital bone", "sphenoid bone", "ethmoid bone", "nasal bone", "lacrimal bone", "zygomatic bone", "palatine bone", "inferior nasal concha", "maxilla", "mandible", "vomer", "hyoid bone", "malleus", "incus", "stapes", "clavicle", "scapula", "sternum", "humerus", "radius bone", "ulna", "scaphoid", "lunate", "triquetrum", "pisiform", "trapezium bone", "trapezoid bone", "capitate", "hamate", "femur", "patella", "tibia", "fibula", "talus", "calcaneus", "navicular bone", "cuboid bone", "sacrum", "coccyx", "third metacarpal", "first metatarsal", "first metacarpal", "second metatarsal", "third metatarsal", "fourth metatarsal", "second metacarpal", "fourth metacarpal", "fifth metatarsal", "fifth metacarpal", "first cervical vertebra", "second cervical vertebra", "first thoracic vertebra", "fifth lumbar vertebra", "right medial cuneiform", "left lateral cuneiform", "left intermediate cuneiform", "right lateral cuneiform", "left second metatarsal", "right intermediate cuneiform" , "left pisiform", "right pisiform", "left trapezium", "right trapezium", "navicular", "cuboid", "radius", "rib", "first rib", "twelfth rib", "medial cuneiform", "lateral cuneiform" , "sutural bone", "sesamoid bone", "lunate bone", "triquetral bone", "cranium", "pelvis", "vertebra", "carpal", "second rib", "third rib", "fourth rib", "fifth rib", "left clavicle", "right clavicle", "proximal phalanx", "middle phalanx", "metacarpal", "tarsal"},
                    new[] { "Albania", "Algeria", "Angola", "Argentina", "Armenia", "Australia", "Austria", "Bahamas", "Bahrain", "Bangladesh", "Barbados", "Belgium", "Belize", "Benin", "Bhutan", "Bolivia", "Botswana", "Brazil", "Brunei", "Bulgaria", "Burundi", "Cambodia", "Cameroon", "Canada", "Chad", "Chile", "Colombia", "Comoros", "Croatia", "Cuba", "Cyprus", "Denmark", "Djibouti", "Dominica", "Ecuador", "Egypt", "Eritrea", "Estonia", "Eswatini", "Ethiopia", "Finland", "Gabon", "Gambia", "Ghana", "Guatemala", "Honduras", "Iceland", "India", "Ireland", "Japan", "Italy", "Portugal", "Kenya", "Morocco", "Peru", "Uruguay", "Kiribati", "Tuvalu", "Lesotho", "Vanuatu", "Timor-Leste", "Suriname" , "France", "Germany", "Mexico", "New Zealand", "Nepal", "Mongolia", "Norway", "Sweden", "Spain", "Greece", "Andorra", "Liechtenstein" , "Fiji", "Samoa", "Saint Kitts and Nevis", "Palau", "China", "Indonesia", "Namibia", "Zambia", "Laos", "Myanmar", "Thailand", "Malaysia", "Nauru", "Monaco", "Slovenia", "Latvia", "Malawi", "Tonga"},
                    new[] { "Tirana", "Algiers", "Luanda", "Buenos Aires", "Yerevan", "Canberra", "Vienna", "Nassau", "Manama", "Dhaka", "Bridgetown", "Brussels", "Belmopan", "Porto-Novo", "Thimphu", "Sucre", "Gaborone", "Brasília", "Bandar Seri Begawan", "Sofia", "Gitega", "Phnom Penh", "Yaoundé", "Ottawa", "N’Djamena", "Santiago", "Bogotá", "Moroni", "Zagreb", "Havana", "Nicosia", "Copenhagen", "Djibouti City", "Roseau", "Quito", "Cairo", "Asmara", "Tallinn", "Mbabane", "Addis Ababa", "Helsinki", "Libreville", "Banjul", "Accra", "Guatemala City", "Tegucigalpa", "Reykjavik", "New Delhi", "Dublin", "Tokyo", "Rome", "Lisbon", "Nairobi", "Rabat", "Lima", "Montevideo", "Ngerulmud", "Funafuti", "Maseru", "Port Vila", "Dili", "Paramaribo" , "Paris", "Berlin", "Mexico City", "Wellington", "Kathmandu", "Ulaanbaatar", "Oslo", "Stockholm", "Madrid", "Athens", "Andorra la Vella", "Vaduz" , "Suva", "Apia", "London", "Prague", "Bern", "Seoul", "Windhoek", "Lusaka", "Vientiane", "Naypyidaw", "Hanoi", "Bangkok", "Bishkek", "Tashkent", "Ankara", "Dakar", "Ljubljana", "Bratislava"},
                    new[] { "River Nile", "River Amazon", "River Danube", "River Rhine", "River Thames", "River Seine", "River Loire", "River Rhone", "River Po", "River Tiber", "River Tagus", "River Douro", "River Ebro", "River Elbe", "River Oder", "River Vistula", "River Volga", "River Don", "River Dnieper", "River Dniester", "River Ural", "River Ob", "River Irtysh", "River Yenisei", "River Lena", "River Amur", "River Mekong", "River Yangtze", "River Yellow", "River Ganges", "River Brahmaputra", "River Indus", "River Tigris", "River Euphrates", "River Jordan", "River Niger", "River Congo", "River Zambezi", "River Orange", "River Limpopo", "River Mississippi", "River Missouri", "River Colorado", "River Columbia", "River Ucayali", "River Beni", "River Exe", "River Wye", "River Trent", "River Avon", "River Derwent", "River Ouse", "River Dordogne", "River Garonne", "River Shannon", "River Spey", "River Tyne", "River Tees", "River Itchen", "River Test", "River Avon in Hampshire", "River Wye in Wales" , "River Nene", "River Tweed", "River Mersey", "River Clyde", "River Yukon", "River Mackenzie", "River Guadiana", "River Guadalquivir", "River Severn", "River Forth", "River Godavari", "River Krishna" , "River Meuse", "River Tisza", "River Amu Darya", "River Syr Darya", "River Orinoco", "River Paraná", "River Uruguay", "River Vaal", "River Vltava", "River Kizilirmak", "river volta", "river benue", "river oka", "river kama", "River Senegal", "River Gambia", "River Okavango", "River São Francisco"},
                    new[] { "Lake Superior", "Lake Michigan", "Lake Huron", "Lake Erie", "Lake Ontario", "Lake Baikal", "Lake Tanganyika", "Lake Victoria", "Lake Malawi", "Lake Chad", "Lake Turkana", "Lake Albert", "Lake Edward", "Lake Kivu", "Lake Tana", "Lake Titicaca", "Lake Maracaibo", "Lake Nicaragua", "Lake Managua", "Lake Geneva", "Lake Constance", "Lake Zurich", "Lake Lucerne", "Lake Bled", "Lake Como", "Lake Garda", "Lake Maggiore", "Lake Balaton", "Lake Ladoga", "Lake Onega", "Lake Peipus", "Lake Saimaa", "Lake Van", "Lake Sevan", "Lake Balkhash", "Lake Issyk-Kul", "Lake Okeechobee", "Lake Tahoe", "Lake Great Bear", "Lake Great Slave", "Lake Winnipeg", "Lake Athabasca", "Lake Mistassini", "Lake Champlain", "Lake Prespa", "Lake Ohrid", "Lake Tekapo", "Lake Wanaka", "Lake Taupo", "Lake Rotorua", "Lake Vostok", "Lake Natron", "Lake Inari", "Lake Mjøsa", "Lake Mälaren", "Lake Päijänne", "Lake Argyle", "Lake Nipigon", "Lake Eyre", "Lake Eucumbene", "Lake Kariba", "Lake Volta" , "Lake Toba", "Lake Biwa", "Lake Annecy", "Lake Trasimeno", "Lake Bolsena", "Lake Bracciano", "Lake Urmia", "Lake Qinghai", "Lake Vänern", "Lake Vättern", "Lake Rukwa", "Lake Manyara" , "Lake Nasser", "Lake Khövsgöl", "Lake Mweru", "Lake Bangweulu", "Lake Manitoba", "Lake Mead", "Lake Poyang", "Lake Dongting", "Lake Vanern", "Great Bear Lake", "lake torrens", "lake gairdner", "lake kyoga", "lake poopo", "Lake Khanka", "Lake Tai", "Lake Neusiedl", "Lake Nettilling"},
                    new[] { "Alabama", "Alaska", "Arizona", "Arkansas", "California", "Colorado", "Connecticut", "Delaware", "Florida", "Wisconsin", "Hawaii", "Idaho", "Illinois", "Indiana", "Iowa", "Kansas", "Kentucky", "Louisiana", "Maine", "Maryland", "Massachusetts", "Michigan", "Minnesota", "Mississippi", "Missouri", "Montana", "Nebraska", "Nevada", "New Hampshire", "New Jersey", "New Mexico", "New York", "North Carolina", "North Dakota", "Ohio", "Oklahoma", "Oregon", "Pennsylvania", "Rhode Island", "South Carolina", "South Dakota", "Tennessee", "Texas", "Utah", "Vermont", "Virginia", "Washington", "Wyoming", "Georgia", "West Virginia" },
                    new[] { "Montgomery", "Juneau", "Phoenix", "Little Rock", "Sacramento", "Denver", "Hartford", "Dover", "Tallahassee", "Madison", "Honolulu", "Boise", "Springfield", "Indianapolis", "Des Moines", "Topeka", "Frankfort", "Baton Rouge", "Augusta", "Annapolis", "Boston", "Lansing", "Saint Paul", "Jackson", "Jefferson City", "Helena", "Lincoln", "Carson City", "Concord", "Trenton", "Santa Fe", "Albany", "Raleigh", "Bismarck", "Columbus", "Oklahoma City", "Salem", "Harrisburg", "Providence", "Columbia", "Pierre", "Nashville", "Austin", "Salt Lake City", "Montpelier", "Richmond", "Olympia", "Cheyenne", "Atlanta", "Charleston WV" },
                    new[] { "albite", "anorthite", "orthoclase", "microcline", "hedenbergite", "diopside", "aegirine", "jadeite", "crocoite", "enstatite", "ferrosilite", "wollastonite", "talc", "brucite", "periclase", "sylvite", "galena", "sphalerite", "cinnabar", "covellite", "bornite", "chalcopyrite", "arsenopyrite", "marcasite", "pyrrhotite", "stibnite", "molybdenite", "magnetite", "hematite", "goethite", "ilmenite", "rutile", "anatase", "brookite", "cassiterite", "chromite", "barite", "celestine", "anglesite", "aragonite", "siderite", "magnesite", "smithsonite", "cerussite", "witherite", "fluorapatite", "kaolinite", "gibbsite", "wulfenite", "vanadinite", "monazite-(Ce)", "xenotime-(Y)", "scolecite", "natrolite", "heulandite-Ca", "stilbite-Ca", "clinozoisite", "schorl", "elbaite", "bastnäsite-(Ce)", "uvarovite garnet", "grossular garnet" , "staurolite", "epidote", "kyanite", "sillimanite", "wavellite", "boracite", "dolomite", "calcite", "gypsum", "halite", "apatite", "olivine" , "beryl", "leucite", "quartz", "feldspar", "alabaster", "chalcedony", "vesuvianite", "pyrite", "realgar", "orpiment", "pyromorphite", "erythrite", "ulexite", "pyrope", "aurichalcite", "adamite", "corundum", "anhydrite"},
                    new[] { "Allosaurus", "Apatosaurus", "Brachiosaurus", "Diplodocus", "Stegosaurus", "Triceratops", "Tyrannosaurus", "Velociraptor", "Deinonychus", "Spinosaurus", "Ankylosaurus", "Parasaurolophus", "Iguanodon", "Carnotaurus", "Megalosaurus", "Compsognathus", "Coelophysis", "Plateosaurus", "Maiasaura", "Edmontosaurus", "Pachycephalosaurus", "Therizinosaurus", "Oviraptor", "Gallimimus", "Ornithomimus", "Dilophosaurus", "Ceratosaurus", "Giganotosaurus", "Argentinosaurus", "Dreadnoughtus", "Camarasaurus", "Brontosaurus", "Kentrosaurus", "Euoplocephalus", "Styracosaurus", "Protoceratops", "Psittacosaurus", "Corythosaurus", "Lambeosaurus", "Utahraptor", "Microraptor", "Troodon", "Acrocanthosaurus", "Baryonyx", "Suchomimus", "Albertosaurus", "Tarbosaurus", "Daspletosaurus", "Pachyrhinosaurus", "Nigersaurus", "Eoraptor", "Irritator", "Mamenchisaurus", "Shunosaurus", "Dryosaurus", "Scelidosaurus", "Monolophosaurus", "Einiosaurus", "Deinocheirus", "Minmi", "Achelousaurus", "Miragaia" , "Herrerasaurus", "Saurolophus", "Gorgosaurus", "Mapusaurus", "Sauroposeidon", "Patagotitan", "Hadrosaurus", "Archaeopteryx", "Amargasaurus", "Citipati", "Lesothosaurus", "Hypsilophodon" , "Sinosauropteryx", "Brachylophosaurus", "Carcharodontosaurus", "Sauropelta", "Camptosaurus", "Dromaeosaurus", "Centrosaurus", "Nodosaurus", "Cryolophosaurus", "Bambiraptor", "abelisaurus", "majungasaurus", "Tenontosaurus", "Heterodontosaurus", "Struthiomimus", "Stegoceras", "Sinornithosaurus", "Saltasaurus"},
                    new[] { "Akita", "Basenji", "Beagle", "Borzoi", "Boxer dog", "Bulldog", "Bullmastiff", "Chihuahua", "Chow Chow", "Dachshund", "Dalmatian", "Doberman Pinscher", "Greyhound", "Havanese", "Keeshond", "Komondor", "Kuvasz", "Leonberger", "Maltese dog", "Newfoundland dog", "Papillon dog", "Pekingese", "Pomeranian", "Pug", "Rottweiler", "Saluki", "Samoyed dog", "Schipperke", "Shiba Inu", "Shih Tzu", "Vizsla", "Weimaraner", "Whippet", "Yorkshire Terrier", "Golden Retriever", "Labrador Retriever", "Flat Coated Retriever", "Irish Setter", "English Setter", "Gordon Setter", "German Shepherd", "Australian Shepherd", "Great Dane", "Border Collie", "Siberian Husky", "Basset Hound", "Bloodhound dog", "Irish Wolfhound", "Cairn Terrier", "Boston Terrier", "English Springer Spaniel", "Welsh Springer Spaniel", "Norfolk Terrier", "Scottish Terrier", "Airedale Terrier", "Finnish Spitz", "Otterhound", "Field Spaniel", "Clumber Spaniel", "Sussex Spaniel", "Picardy Spaniel", "Boykin Spaniel" , "Lagotto Romagnolo", "Kooikerhondje", "Mudi", "Pumi", "Belgian Laekenois", "Bouvier des Flandres", "French Bulldog", "Poodle", "Bernese Mountain Dog", "Cavalier King Charles Spaniel", "Afghan Hound", "Ibizan Hound" , "Papillon", "Bichon Frise", "Shikoku", "Tibetan Mastiff", "Boxer", "Collie", "Xoloitzcuintli", "Catahoula Leopard Dog", "Newfoundland", "Samoyed", "sloughi", "azawakh", "bergamasco", "jindo", "Great Pyrenees", "Saint Bernard", "Mastiff", "Rhodesian Ridgeback"},
                    new[] { "Abyssinian cat", "American Bobtail", "American Curl", "American Shorthair", "American Wirehair", "Balinese cat", "Bengal cat", "Birman", "Bombay cat", "British Shorthair", "Burmese cat", "Burmilla", "Chartreux", "Cornish Rex", "Devon Rex", "Egyptian Mau", "European Burmese", "Exotic Shorthair", "Havana Brown", "Japanese Bobtail", "Korat", "LaPerm", "Lykoi", "Maine Coon", "Manx cat", "Norwegian Forest Cat", "Ocicat", "Oriental Shorthair", "Persian cat", "Peterbald", "Pixiebob", "Ragamuffin cat", "Ragdoll cat", "Russian Blue", "Savannah cat", "Scottish Fold", "Selkirk Rex", "Siamese cat", "Siberian cat", "Singapura", "Snowshoe cat", "Somali cat", "Sphynx cat", "Tonkinese cat", "Toyger", "Turkish Angora", "Turkish Van", "British Longhair", "Khao Manee", "Kurilian Bobtail", "Selkirk Straight", "Australian Mist", "Chausie", "Nebelung", "Thai cat", "Bambino cat", "Donskoy", "Ukrainian Levkoy", "Brazilian Shorthair", "Korat cat", "Havana Brown cat", "Toyger cat" , "Lykoi cat", "Serengeti cat", "Australian Mist cat", "German Rex cat", "LaPerm cat", "Selkirk Rex cat", "Ragdoll", "Himalayan cat", "Munchkin cat", "Highlander cat", "Abyssinian", "Persian" , "Chantilly-Tiffany", "Tonkinese", "Balinese", "Bengal", "Savannah", "Siberian", "Bombay", "Munchkin", "Colorpoint Shorthair", "Cymric", "siamese", "sphynx", "sokoke", "arabian mau", "Himalayan", "Ragamuffin", "Thai", "Ojos Azules"},
                    new[] { "Ace of hearts", "Ace of spades", "Ace of diamonds", "Ace of clubs", "Two of hearts", "Two of spades", "Two of diamonds", "Two of clubs", "Three of hearts", "Three of spades", "Three of diamonds", "Three of clubs", "Four of hearts", "Four of spades", "Four of diamonds", "Four of clubs", "Five of hearts", "Five of spades", "Five of diamonds", "Five of clubs", "Six of hearts", "Six of spades", "Six of diamonds", "Six of clubs", "Seven of hearts", "Seven of spades", "Seven of diamonds", "Seven of clubs", "Eight of hearts", "Eight of spades", "Eight of diamonds", "Eight of clubs", "Nine of hearts", "Nine of spades", "Nine of diamonds", "Nine of clubs", "Ten of hearts", "Ten of spades", "Ten of diamonds", "Ten of clubs", "Jack of hearts", "Jack of spades", "Jack of diamonds", "Jack of clubs", "Queen of hearts", "Queen of spades", "Queen of diamonds", "Queen of clubs", "King of hearts", "King of spades", "King of diamonds", "King of clubs" },
                    new[] { "A0", "B0", "C1", "D1", "E1", "F1", "G1", "A1", "B1", "C2", "D2", "E2", "F2", "G2", "A2", "B2", "C3", "D3", "E3", "F3", "G3", "A3", "B3", "C4", "D4", "E4", "F4", "G4", "A4", "B4", "C5", "D5", "E5", "F5", "G5", "A5", "B5", "C6", "D6", "E6", "F6", "G6", "A6", "B6", "C7", "D7", "E7", "F7", "G7", "A7", "B7", "C8" },
                    new[] { "Johann Sebastian Bach", "George Frideric Handel", "Antonio Vivaldi", "Domenico Scarlatti", "Henry Purcell", "Claudio Monteverdi", "Jean-Philippe Rameau", "François Couperin", "Joseph Haydn", "Wolfgang Amadeus Mozart", "Ludwig van Beethoven", "Franz Schubert", "Frédéric Chopin", "Robert Schumann", "Clara Schumann", "Felix Mendelssohn", "Fanny Mendelssohn", "Franz Liszt", "Johannes Brahms", "Anton Bruckner", "Gustav Mahler", "Richard Wagner", "Giuseppe Verdi", "Giacomo Puccini", "Gioachino Rossini", "Gaetano Donizetti", "Vincenzo Bellini", "Hector Berlioz", "Camille Saint-Saëns", "Gabriel Fauré", "Claude Debussy", "Maurice Ravel", "Erik Satie", "César Franck", "Jules Massenet", "Georges Bizet", "Bedřich Smetana", "Antonín Dvořák", "Leoš Janáček", "Jean Sibelius", "Edvard Grieg", "Carl Nielsen", "Pyotr Ilyich Tchaikovsky", "Modest Mussorgsky", "Nikolai Rimsky-Korsakov", "Alexander Borodin", "Sergei Rachmaninoff", "Igor Stravinsky", "Sergei Prokofiev", "Dmitri Shostakovich", "Béla Bartók", "Zoltán Kodály", "Benjamin Britten", "Ralph Vaughan Williams", "Edward Elgar", "Florence Price", "Amy Beach", "Ethel Smyth", "Lili Boulanger", "Ruth Crawford Seeger", "Germaine Tailleferre", "Rebecca Clarke" , "Caroline Shaw", "Kaija Saariaho", "Unsuk Chin", "Jennifer Higdon", "Jessie Montgomery", "William Grant Still", "Francis Poulenc", "Mily Balakirev", "Scott Joplin", "George Gershwin", "Duke Ellington", "Leonard Bernstein" , "Richard Strauss", "Carl Maria von Weber", "Charles Gounod", "Jean-Baptiste Lully", "Aaron Copland", "Georg Philipp Telemann", "Hildegard von Bingen", "Barbara Strozzi", "Érik Satie", "Gustav Holst", "guillaume de machaut", "josquin des prez", "Thomas Tallis", "William Byrd", "Giovanni Pierluigi da Palestrina", "Orlande de Lassus", "Johann Pachelbel", "Christoph Willibald Gluck"},
                    new[] { "Leonardo da Vinci", "Sandro Botticelli", "Michelangelo Buonarroti", "Raphael Sanzio", "Titian", "Tintoretto", "Paolo Veronese", "Caravaggio", "Artemisia Gentileschi", "Sofonisba Anguissola", "Peter Paul Rubens", "Anthony van Dyck", "Rembrandt van Rijn", "Johannes Vermeer", "Frans Hals", "Judith Leyster", "Jan Steen", "Diego Velázquez", "Francisco de Zurbarán", "Bartolomé Esteban Murillo", "Francisco Goya", "Jean-Honoré Fragonard", "Antoine Watteau", "Jean-Baptiste-Siméon Chardin", "Jacques-Louis David", "Jean-Auguste-Dominique Ingres", "Eugène Delacroix", "Théodore Géricault", "Caspar David Friedrich", "John Constable", "J. M. W. Turner", "Gustave Courbet", "Jean-François Millet", "Édouard Manet", "Claude Monet", "Pierre-Auguste Renoir", "Edgar Degas", "Camille Pissarro", "Alfred Sisley", "Berthe Morisot", "Mary Cassatt", "Paul Cézanne", "Paul Gauguin", "Vincent van Gogh", "Georges Seurat", "Paul Signac", "Henri de Toulouse-Lautrec", "Henri Matisse", "Pablo Picasso", "Georges Braque", "Wassily Kandinsky", "Piet Mondrian", "Georgia O'Keeffe", "Frida Kahlo", "Jacob Lawrence", "Faith Ringgold", "Alma Thomas", "Loïs Mailou Jones", "Helen Frankenthaler", "Sonia Delaunay", "Suzanne Valadon", "Rosa Bonheur" , "Hilma af Klint", "Paula Modersohn-Becker", "Gwen John", "Lee Krasner", "Joan Mitchell", "Agnes Martin", "Henri Rousseau", "Kazimir Malevich", "Diego Rivera", "Andrew Wyeth", "Yayoi Kusama", "David Hockney" , "Gerhard Richter", "Bridget Riley", "John Singer Sargent", "Katsushika Hokusai", "Jackson Pollock", "Michelangelo", "Amedeo Modigliani", "Louise Bourgeois", "Rembrandt", "Winslow Homer", "Salvador Dali", "Georgia O’Keeffe", "vermeer", "el greco", "Raphael", "Salvador Dalí", "Masaccio", "Fra Angelico"},
                    new[] { "biceps brachii", "triceps brachii", "brachialis", "brachioradialis", "extensor carpi radialis longus", "supraspinatus", "infraspinatus", "teres minor", "teres major", "subscapularis", "pectoralis major", "pectoralis minor", "serratus anterior", "latissimus dorsi", "trapezius", "rhomboid major", "rhomboid minor", "levator scapulae", "sternocleidomastoid", "masseter", "temporalis", "buccinator", "orbicularis oculi", "orbicularis oris", "zygomaticus major", "zygomaticus minor", "mentalis", "platysma", "rectus abdominis", "external abdominal oblique", "internal abdominal oblique", "transversus abdominis", "quadratus lumborum", "psoas major", "iliacus", "gluteus maximus", "gluteus medius", "gluteus minimus", "tensor fasciae latae", "sartorius", "rectus femoris", "vastus lateralis", "vastus medialis", "vastus intermedius", "biceps femoris", "semitendinosus", "semimembranosus", "gracilis", "adductor longus", "adductor brevis", "adductor magnus", "gastrocnemius", "soleus muscle", "tibialis anterior", "tibialis posterior", "fibularis longus", "extensor indicis", "flexor pollicis brevis", "anconeus", "palmaris brevis", "pronator quadratus", "flexor digiti minimi brevis" , "plantaris", "popliteus", "flexor carpi radialis", "extensor hallucis longus", "palmaris longus", "soleus", "external oblique", "internal oblique", "risorius", "splenius capitis", "iliopsoas", "piriformis" , "coracobrachialis", "splenius cervicis", "obliquus capitis superior", "diaphragm", "quadriceps femoris", "hamstrings", "frontalis", "intercostal", "occipitalis", "peroneus longus", "genioglossus", "hyoglossus", "pectineus", "spinalis", "extensor digitorum", "flexor carpi ulnaris", "scalenus anterior", "iliocostalis"},
                    new[] { "Pythagorean theorem", "Euclid's theorem on primes", "Fermat's little theorem", "Fermat's last theorem", "Chinese remainder theorem", "Wilson's theorem", "Lagrange's four-square theorem", "Euler's theorem on modular arithmetic", "Fundamental theorem of arithmetic", "Fundamental theorem of algebra", "Fundamental theorem of calculus", "Mean value theorem", "Rolle's theorem", "Intermediate value theorem", "Extreme value theorem", "Bolzano-Weierstrass theorem", "Heine-Borel theorem", "Taylor's theorem", "Green's theorem", "Stokes' theorem", "Divergence theorem", "Fubini's theorem", "Tonelli's theorem", "Monotone convergence theorem", "Dominated convergence theorem", "Radon-Nikodym theorem", "Bayes' theorem", "Central limit theorem", "Law of large numbers", "Borel-Cantelli lemma", "Cauchy integral theorem", "Cauchy integral formula", "Liouville's theorem on entire functions", "Residue theorem", "Rouché's theorem", "Maximum modulus principle", "Open mapping theorem", "Hahn-Banach theorem", "Banach fixed-point theorem", "Brouwer fixed-point theorem", "Borsuk-Ulam theorem", "Jordan curve theorem", "Four color theorem", "Kuratowski's theorem", "Hall's marriage theorem", "Menger's theorem", "Ramsey's theorem", "Cayley-Hamilton theorem", "Spectral theorem", "Rank-nullity theorem", "Sylow's theorems", "Lagrange's theorem on finite groups", "Noether's normalization lemma", "Hilbert's basis theorem", "Cantor's theorem", "Gödel's first incompleteness theorem", "Zorn's lemma", "Banach fixed point theorem", "Tychonoff's theorem", "Fatou's lemma", "Lusin theorem", "Baire category theorem" , "Stone-Weierstrass theorem", "Arzelà-Ascoli theorem", "Riesz representation theorem", "Lebesgue differentiation theorem", "Bolzano–Weierstrass theorem", "Cayley–Hamilton theorem", "Binomial theorem", "Prime number theorem", "Pigeonhole principle", "Bézout's identity", "L'Hôpital's rule", "Ceva's theorem" , "Minkowski's theorem", "Cauchy–Schwarz inequality", "Euclidean algorithm", "Lucas' theorem", "Gödel incompleteness theorem", "Euler's formula", "Euler's identity", "De Moivre's theorem", "Pick's theorem", "Menelaus's theorem", "Desargues's theorem", "Pappus's theorem", "cantor-bernstein theorem", "birkhoff's theorem", "Zorn lemma", "Lagrange theorem", "Gödel's incompleteness theorem", "Cauchy-Schwarz inequality"},
                    new[] { "1 May 2026", "2 May 2026", "3 May 2026", "4 May 2026", "5 May 2026", "6 May 2026", "7 May 2026", "8 May 2026", "9 May 2026", "10 May 2026", "11 May 2026", "12 May 2026", "13 May 2026", "14 May 2026", "15 May 2026", "16 May 2026", "17 May 2026", "18 May 2026", "19 May 2026", "20 May 2026", "21 May 2026", "22 May 2026", "23 May 2026", "24 May 2026", "25 May 2026", "26 May 2026", "27 May 2026", "28 May 2026", "29 May 2026", "1 May 2027", "2 May 2027", "3 May 2027", "4 May 2027", "5 May 2027", "6 May 2027", "7 May 2027", "8 May 2027", "9 May 2027", "10 May 2027", "11 May 2027", "12 May 2027", "13 May 2027", "14 May 2027", "15 May 2027", "16 May 2027", "17 May 2027", "18 May 2027", "19 May 2027", "20 May 2027", "21 May 2027", "22 May 2027", "23 May 2027", "24 May 2027", "25 May 2027", "26 May 2027", "27 May 2027", "28 May 2027", "29 May 2027", "30 May 2026", "30 May 2027", "1 May 2028", "2 May 2028" , "3 May 2028", "4 May 2028", "5 May 2028", "6 May 2028", "7 May 2028", "8 May 2028", "9 May 2028", "10 May 2028", "1 May 2029", "2 May 2029", "3 May 2029", "4 May 2029" , "5 May 2029", "6 May 2029", "7 May 2029", "8 May 2029", "9 May 2029", "10 May 2029", "11 May 2029", "12 May 2029", "13 May 2029", "14 May 2029", "15 May 2029", "16 May 2029", "17 May 2029", "18 May 2029", "19 May 2029", "20 May 2029", "21 May 2029", "22 May 2029"},
                    new[] { "1 June 2026", "2 June 2026", "3 June 2026", "4 June 2026", "5 June 2026", "6 June 2026", "7 June 2026", "8 June 2026", "9 June 2026", "10 June 2026", "11 June 2026", "12 June 2026", "13 June 2026", "14 June 2026", "15 June 2026", "16 June 2026", "17 June 2026", "18 June 2026", "19 June 2026", "20 June 2026", "21 June 2026", "22 June 2026", "23 June 2026", "24 June 2026", "25 June 2026", "26 June 2026", "27 June 2026", "28 June 2026", "29 June 2026", "1 June 2027", "2 June 2027", "3 June 2027", "4 June 2027", "5 June 2027", "6 June 2027", "7 June 2027", "8 June 2027", "9 June 2027", "10 June 2027", "11 June 2027", "12 June 2027", "13 June 2027", "14 June 2027", "15 June 2027", "16 June 2027", "17 June 2027", "18 June 2027", "19 June 2027", "20 June 2027", "21 June 2027", "22 June 2027", "23 June 2027", "24 June 2027", "25 June 2027", "26 June 2027", "27 June 2027", "28 June 2027", "29 June 2027", "30 June 2026", "30 June 2027", "1 June 2028", "2 June 2028" , "3 June 2028", "4 June 2028", "5 June 2028", "6 June 2028", "7 June 2028", "8 June 2028", "9 June 2028", "10 June 2028", "1 June 2029", "2 June 2029", "3 June 2029", "4 June 2029" , "5 June 2029", "6 June 2029", "7 June 2029", "8 June 2029", "9 June 2029", "10 June 2029", "11 June 2029", "12 June 2029", "13 June 2029", "14 June 2029", "15 June 2029", "16 June 2029", "17 June 2029", "18 June 2029", "19 June 2029", "20 June 2029", "21 June 2029", "22 June 2029"},
                    new[] { "1 July 2026", "2 July 2026", "3 July 2026", "4 July 2026", "5 July 2026", "6 July 2026", "7 July 2026", "8 July 2026", "9 July 2026", "10 July 2026", "11 July 2026", "12 July 2026", "13 July 2026", "14 July 2026", "15 July 2026", "16 July 2026", "17 July 2026", "18 July 2026", "19 July 2026", "20 July 2026", "21 July 2026", "22 July 2026", "23 July 2026", "24 July 2026", "25 July 2026", "26 July 2026", "27 July 2026", "28 July 2026", "29 July 2026", "30 July 2026", "1 July 2027", "2 July 2027", "3 July 2027", "4 July 2027", "5 July 2027", "6 July 2027", "7 July 2027", "8 July 2027", "9 July 2027", "10 July 2027", "11 July 2027", "12 July 2027", "13 July 2027", "14 July 2027", "15 July 2027", "16 July 2027", "17 July 2027", "18 July 2027", "19 July 2027", "20 July 2027", "21 July 2027", "22 July 2027", "23 July 2027", "24 July 2027", "25 July 2027", "26 July 2027", "27 July 2027", "28 July 2027", "29 July 2027", "30 July 2027", "1 July 2028", "2 July 2028" , "3 July 2028", "4 July 2028", "5 July 2028", "6 July 2028", "7 July 2028", "8 July 2028", "9 July 2028", "10 July 2028", "1 July 2029", "2 July 2029", "3 July 2029", "4 July 2029" , "5 July 2029", "6 July 2029", "7 July 2029", "8 July 2029", "9 July 2029", "10 July 2029", "11 July 2029", "12 July 2029", "13 July 2029", "14 July 2029", "15 July 2029", "16 July 2029", "17 July 2029", "18 July 2029", "19 July 2029", "20 July 2029", "21 July 2029", "22 July 2029"},
                    new[] { "1 August 2026", "2 August 2026", "3 August 2026", "4 August 2026", "5 August 2026", "6 August 2026", "7 August 2026", "8 August 2026", "9 August 2026", "10 August 2026", "11 August 2026", "12 August 2026", "13 August 2026", "14 August 2026", "15 August 2026", "16 August 2026", "17 August 2026", "18 August 2026", "19 August 2026", "20 August 2026", "21 August 2026", "22 August 2026", "23 August 2026", "24 August 2026", "25 August 2026", "26 August 2026", "27 August 2026", "28 August 2026", "29 August 2026", "30 August 2026", "1 August 2027", "2 August 2027", "3 August 2027", "4 August 2027", "5 August 2027", "6 August 2027", "7 August 2027", "8 August 2027", "9 August 2027", "10 August 2027", "11 August 2027", "12 August 2027", "13 August 2027", "14 August 2027", "15 August 2027", "16 August 2027", "17 August 2027", "18 August 2027", "19 August 2027", "20 August 2027", "21 August 2027", "22 August 2027", "23 August 2027", "24 August 2027", "25 August 2027", "26 August 2027", "27 August 2027", "28 August 2027", "29 August 2027", "30 August 2027", "1 August 2028", "2 August 2028" , "3 August 2028", "4 August 2028", "5 August 2028", "6 August 2028", "7 August 2028", "8 August 2028", "9 August 2028", "10 August 2028", "1 August 2029", "2 August 2029", "3 August 2029", "4 August 2029" , "5 August 2029", "6 August 2029", "7 August 2029", "8 August 2029", "9 August 2029", "10 August 2029", "11 August 2029", "12 August 2029", "13 August 2029", "14 August 2029", "15 August 2029", "16 August 2029", "17 August 2029", "18 August 2029", "19 August 2029", "20 August 2029", "21 August 2029", "22 August 2029"},
                    new[] { "1 September 2026", "2 September 2026", "3 September 2026", "4 September 2026", "5 September 2026", "6 September 2026", "7 September 2026", "8 September 2026", "9 September 2026", "10 September 2026", "11 September 2026", "12 September 2026", "13 September 2026", "14 September 2026", "15 September 2026", "16 September 2026", "17 September 2026", "18 September 2026", "19 September 2026", "20 September 2026", "21 September 2026", "22 September 2026", "23 September 2026", "24 September 2026", "25 September 2026", "26 September 2026", "27 September 2026", "28 September 2026", "29 September 2026", "30 September 2026", "1 September 2027", "2 September 2027", "3 September 2027", "4 September 2027", "5 September 2027", "6 September 2027", "7 September 2027", "8 September 2027", "9 September 2027", "10 September 2027", "11 September 2027", "12 September 2027", "13 September 2027", "14 September 2027", "15 September 2027", "16 September 2027", "17 September 2027", "18 September 2027", "19 September 2027", "20 September 2027", "21 September 2027", "22 September 2027", "23 September 2027", "24 September 2027", "25 September 2027", "26 September 2027", "27 September 2027", "28 September 2027", "29 September 2027", "30 September 2027", "1 September 2028", "2 September 2028" , "3 September 2028", "4 September 2028", "5 September 2028", "6 September 2028", "7 September 2028", "8 September 2028", "9 September 2028", "10 September 2028", "1 September 2029", "2 September 2029", "3 September 2029", "4 September 2029" , "5 September 2029", "6 September 2029", "7 September 2029", "8 September 2029", "9 September 2029", "10 September 2029", "11 September 2029", "12 September 2029", "13 September 2029", "14 September 2029", "15 September 2029", "16 September 2029", "17 September 2029", "18 September 2029", "19 September 2029", "20 September 2029", "21 September 2029", "22 September 2029"},
                    new[] { "1 October 2026", "2 October 2026", "3 October 2026", "4 October 2026", "5 October 2026", "6 October 2026", "7 October 2026", "8 October 2026", "9 October 2026", "10 October 2026", "11 October 2026", "12 October 2026", "13 October 2026", "14 October 2026", "15 October 2026", "16 October 2026", "17 October 2026", "18 October 2026", "19 October 2026", "20 October 2026", "21 October 2026", "22 October 2026", "23 October 2026", "24 October 2026", "25 October 2026", "26 October 2026", "27 October 2026", "28 October 2026", "29 October 2026", "30 October 2026", "1 October 2027", "2 October 2027", "3 October 2027", "4 October 2027", "5 October 2027", "6 October 2027", "7 October 2027", "8 October 2027", "9 October 2027", "10 October 2027", "11 October 2027", "12 October 2027", "13 October 2027", "14 October 2027", "15 October 2027", "16 October 2027", "17 October 2027", "18 October 2027", "19 October 2027", "20 October 2027", "21 October 2027", "22 October 2027", "23 October 2027", "24 October 2027", "25 October 2027", "26 October 2027", "27 October 2027", "28 October 2027", "29 October 2027", "30 October 2027", "1 October 2028", "2 October 2028" , "3 October 2028", "4 October 2028", "5 October 2028", "6 October 2028", "7 October 2028", "8 October 2028", "9 October 2028", "10 October 2028", "1 October 2029", "2 October 2029", "3 October 2029", "4 October 2029" , "5 October 2029", "6 October 2029", "7 October 2029", "8 October 2029", "9 October 2029", "10 October 2029", "11 October 2029", "12 October 2029", "13 October 2029", "14 October 2029", "15 October 2029", "16 October 2029", "17 October 2029", "18 October 2029", "19 October 2029", "20 October 2029", "21 October 2029", "22 October 2029"}};

    private static readonly string[] ClassificationCategoryNames = { "tree", "fish", "string instrument", "gemstone", "woodwind instrument", "hand tool", "bird", "culinary root or stem vegetable", "flower", "garment", "spice", "watercraft", "fastener", "named solar-system body", "sport", "rock type", "chemical compound", "plane shape", "cloud type", "language", "chemical element", "tableware", "constellation", "textile fabric", "type of building", "map projection", "pasta shape", "punctuation mark", "musical expression or tempo marking", "unit of length", "book part", "currency unit", "writing implement", "type of knot", "chess opening", "dance form", "named mountain peak", "geometric solid", "named ocean or sea", "named bone of the human body", "named sovereign country", "named national capital city", "named river", "named lake", "named US state", "named US state capital", "named chemical mineral species", "named dinosaur genus", "dog breed", "cat breed", "standard playing card", "white piano key in scientific pitch notation", "named musical composer", "named painter", "named human skeletal muscle", "named mathematical result", "Gregorian date in May", "Gregorian date in June", "Gregorian date in July", "Gregorian date in August", "Gregorian date in September", "Gregorian date in October" };

    /// <summary>Detached category sizes for source regression assertions.</summary>
    internal static int[] ClassificationCategorySizes => ClassificationCategories.Select(category => category.Length).ToArray();

    /// <summary>Checks literal identities and category pairing without depending on random sampling.</summary>
    internal static bool ClassificationInventoryValid =>
        ClassificationCategoryNames.Length == ClassificationCategories.Length &&
        ClassificationCategoryNames.Distinct(StringComparer.OrdinalIgnoreCase).Count() == ClassificationCategories.Length &&
        ClassificationCategories.SelectMany(category => category).Distinct(StringComparer.OrdinalIgnoreCase).Count() ==
            ClassificationCategories.Sum(category => category.Length);


    /// <summary>Number of distinct visual symbols available to every compatible generator.</summary>
    internal static int VisualSymbolPoolCount => VisualSymbols.Length;

    /// <summary>Builds language, deduction and symbol puzzles without requiring numerical answers.</summary>
    private static FocusExitPuzzleSpec GenerateNonNumeric(Random random, int family)
    {
        string[] words = { "LANTERN", "ORCHID", "CASTLE", "COMPASS", "BISCUIT", "JOURNAL", "VELVET", "FALCON", "ANCHOR", "PENCIL", "MARBLE", "THUNDER", "TELESCOPE", "SEAHORSE", "QUARTZ", "MONARCH", "PARCHMENT", "HARMONICA", "WATERFALL", "SUNDIAL", "BLUEBERRY", "PELICAN", "CROCHET", "MOSAIC", "OBSIDIAN", "FIREFLY", "GARGOYLE", "RAINBOW", "SAPPHIRE", "TURTLE", "CELLO", "WHISPER", "PENDULUM", "MAGNOLIA", "CAROUSEL", "TAPESTRY", "FOSSIL", "PENGUIN", "CINNAMON", "VOLCANO", "STARDUST", "KEYBOARD", "DRAGONFLY", "HOURGLASS", "WALRUS", "LAVENDER", "SNOWFLAKE", "WILLOW", "CHAMELEON", "AMETHYST", "OCTOPUS", "HONEYCOMB", "DRIFTWOOD", "MUSHROOM", "ORIGAMI", "MEADOW", "PEPPERMINT", "SANDSTONE", "LIGHTHOUSE", "WISTERIA", "ACORN", "BANYAN", "CARNATION", "DOLPHIN", "ECLIPSE", "FJORD", "GLACIER", "HEDGEHOG", "JASMINE", "KETTLE", "LAGOON", "NUTMEG", "OLIVE", "PAPYRUS", "QUILL", "ROSEMARY", "SATURN", "THIMBLE", "URCHIN", "VIOLIN", "WREN", "YARROW", "ZEBRA", "BAMBOO", "CORAL", "DIAMOND", "FERN", "GOBLET", "HIBISCUS", "ICICLE", "JIGSAW", "KOALA", "LUTE", "MARMOT", "NARWHAL", "OYSTER", "CORMORANT", "XYLOPHONE", "TAMARIND", "BASALT", "ARMADILLO", "NAUTILUS", "LIMESTONE", "MARIGOLD", "PENDANT", "CENTAUR", "PAPRIKA", "ABACUS", "SAXOPHONE", "BISON", "OCTAHEDRON", "MANGROVE", "TURQUOISE", "TULIP", "SUNDOWNER", "SEXTANT", "DAMSELFLY", "PERISCOPE", "IGUANA", "TERRARIUM", "CICADA", "LODESTONE", "TESSERACT", "CATKIN", "ASTROLABE", "KINGFISHER", "KALEIDOSCOPE", "BAROMETER", "CORKSCREW", "MANGOSTEEN", "METRONOME", "SQUIRREL", "HARPSICHORD", "INKWELL", "QUADRANT", "BOBBIN", "PALIMPSEST", "FERRULE", "TRANSOM", "WICKER", "PUMICE", "GIMLET", "WATERMARK", "CUPOLA", "BELLTOWER", "SPYGLASS", "TAMBOURINE", "CHALICE", "CAMEO", "TURNTABLE", "RIVULET", "PILASTER", "CALIPER", "TRESTLE", "PAGODA", "TURNSTILE", "GABLE", "MARQUETRY", "CROZIER", "CENSER", "PLUMBLINE", "SPOOL", "BOLLARD", "GIMBAL", "CLEAT", "CAPSTAN" , "CARTOUCHE", "AWL", "SPOKESHAVE", "REAMER", "BURR", "FID", "OBELISK", "TAPIR", "OCELOT", "AXOLOTL", "PLINTH", "TURBINE", "MILLSTONE", "CHRONOMETER" , "MANDOLIN", "VERDIGRIS", "THICKET", "QUIVER", "FILIGREE", "ZEPHYR" , "ACANTHUS", "QUARTZITE", "ESCARPMENT", "LACQUER", "PADDOCK", "GANTRY", "LECTERN", "COMPENDIUM", "VENEER", "MULLION"};
        string[] clues = { "a portable light", "a flowering plant", "a fortified building", "a navigation instrument", "a baked snack", "a book for personal notes", "a soft fabric", "a bird of prey", "holds a ship in place", "a writing instrument", "a polished stone or small glass ball", "sound heard during a storm", "an instrument for viewing distant objects", "a marine fish with a horse-shaped head", "a common crystalline mineral", "a sovereign or a butterfly", "a traditional writing material", "a small free-reed mouth instrument", "water flowing over a steep drop", "a timepiece using a shadow", "a small blue edible berry", "a bird with a large throat pouch", "making fabric with a hooked needle", "a picture made from small pieces", "dark volcanic glass", "an insect that produces light", "a carved architectural water spout", "a coloured arc in the sky", "a precious variety of corundum", "a reptile with a shell", "a large bowed string instrument", "very quiet speech", "a suspended swinging weight", "a tree with large flowers", "a rotating amusement ride", "a woven wall hanging", "preserved remains of ancient life", "a flightless aquatic bird", "a fragrant spice from bark", "a mountain that can erupt", "dust from stars", "a device with keys for typing", "an insect with two pairs of long wings", "a sand-filled timekeeper", "a marine mammal with tusks", "a fragrant purple flowering herb", "a single snow crystal", "a tree often associated with drooping branches", "a lizard known for changing colour", "a purple variety of quartz", "a marine animal with eight arms", "a wax structure made by bees", "wood washed ashore", "the fruiting body of a fungus", "the art of paper folding", "a grassy field", "a mint with a strong cool flavour", "a rock formed from sand grains", "a tower guiding ships with light", "a climbing plant with hanging flower clusters", "the nut of an oak", "a fig tree with aerial roots", "a fragrant flowering plant", "a marine mammal with a streamlined body", "one celestial body blocking light from another", "a long narrow inlet with steep sides", "a slowly moving mass of ice", "a small spiny mammal", "a plant with fragrant flowers", "a vessel for boiling water", "a shallow body of water separated from the sea", "a spice made from a seed", "a small fruit often pressed for oil", "an ancient writing material made from a reed", "a feather used as a pen", "an aromatic evergreen culinary herb", "a planet famous for its prominent rings", "a protective cap worn on a finger while sewing", "a spiny marine invertebrate", "a small bowed four-string instrument", "a small songbird", "a flowering herb with flat clusters of small blooms", "a striped African equid", "a tall woody grass", "a marine colonial animal that often forms reefs", "a crystalline form of carbon", "a plant with fronds and spores", "a drinking vessel with a stem", "a flowering plant with large trumpet-shaped blooms", "a hanging spike of frozen water", "a puzzle of interlocking pieces", "an Australian tree-dwelling marsupial", "a plucked string instrument with a rounded back", "a large ground squirrel", "an Arctic whale with a long tusk", "a bivalve mollusc often associated with pearls", "a long-necked diving seabird", "a percussion instrument with wooden bars", "a tropical fruit with sour pulp", "a dark fine-grained volcanic rock", "a mammal with protective armour", "a marine mollusc with a spiral chambered shell", "a sedimentary rock rich in calcium carbonate", "a flowering plant with orange or yellow blooms", "an ornament hanging from a necklace", "a mythical half-human half-horse creature", "a spice made from dried ground peppers", "a counting frame with sliding beads", "a single-reed instrument usually made of brass", "a large shaggy bovine", "a polyhedron with eight faces", "a salt-tolerant coastal tree", "a blue-green mineral", "a spring flower with a cup-shaped bloom", "a drink taken around sunset", "an instrument for measuring angles at sea", "a slender insect related to dragonflies that usually folds its wings at rest", "an instrument for seeing over obstacles", "a large tropical lizard with a prominent dewlap", "a glass enclosure for growing plants", "an insect known for its loud summer calls", "a naturally magnetized mineral", "a four-dimensional analogue of a cube", "a hanging cluster of small flowers", "a historical instrument for measuring the positions of celestial bodies", "a bird often found near water that dives for fish", "an optical tube producing shifting symmetrical patterns", "an instrument that measures atmospheric pressure", "a device for extracting a cork", "a tropical fruit with a purple rind and white segments", "a device that marks musical beats at regular intervals", "a bushy-tailed rodent that often climbs trees", "a plucked keyboard instrument", "a small reservoir for writing fluid", "one fourth of a circle", "a spool used in sewing machines", "a reused manuscript bearing earlier writing", "a metal band reinforcing a handle", "a horizontal bar above a door", "woven pliable twigs used for furniture", "light porous volcanic rock", "small hand tool for boring holes", "a design impressed into paper during manufacture", "a small dome on a roof", "a tower containing bells", "a small handheld telescope", "a circular percussion instrument with jingles", "a ceremonial drinking cup", "a small relief carving of a profile on a contrasting background", "a rotating platform for playing records", "a small stream of water", "a shallow column projecting from a wall", "a tool with jaws for measuring thickness", "a supporting frame with sloping legs", "a tiered tower with projecting roofs", "a rotating barrier admitting one person at a time", "triangular wall section beneath the slopes of a roof", "decorative pattern made from thin pieces of veneer", "staff carried by a bishop or abbot", "vessel for burning incense", "a cord and weight for checking vertical alignment", "a cylinder that holds wound thread", "a short post for securing boats", "a pivoted support for a compass", "a fitting to secure a rope", "a rotating drum for hauling rope" , "an ornamental scroll or oval panel", "a pointed tool for piercing material", "a hand tool for shaping curved wood", "a tool for accurately enlarging a drilled hole", "a small rotary cutting tool used in carving or shaping", "a tapered pin for separating strands of rope", "a tall stone monument with a pointed top", "a hoofed mammal with a short flexible snout", "a spotted wild cat of the Americas", "an aquatic salamander with external gills", "a square stone base supporting a column", "a machine spun by fluid flow to generate power", "a heavy stone for grinding grain", "a highly accurate timepiece" , "a plucked string instrument with paired courses", "a green patina formed on copper", "a dense group of bushes", "a case for holding arrows", "delicate ornamental metalwork made from fine wires", "a gentle light breeze" , "a plant with spiny leaves", "a metamorphic rock formed from sandstone", "a long steep slope at the edge of a plateau", "a glossy resinous coating for wood or metal", "a small enclosed field for horses", "a framework spanning an open space", "a stand for holding an open book during a reading", "a concise collection of facts or writings", "a thin decorative layer of wood", "a vertical window divider"};
        if (family is >= 57 and < 90)
            return GenerateEqualization(random, family, words);
        if (family is >= 90 and < 96)
            return GenerateBalancedBatch(random, family, words);
        switch (family)
        {
            case 15:
                int index = random.Next(words.Length);
                string word = words[index];
                char[] letters = word.ToCharArray();
                random.Shuffle(letters.AsSpan());
                if (new string(letters) == word)
                    Array.Reverse(letters);
                return new($"Unscramble {new string(letters)}. Clue: {clues[index]}.", word,
                    $"The word begins with {word[0]}.", $"The letters rearrange to {word}.");
            case 16:
                string reversed = words[random.Next(words.Length)];
                return new($"Read this backwards: {new string(reversed.Reverse().ToArray())}.", reversed,
                    "Start with the final letter.", $"Reversing the letters gives {reversed}.");
            case 17:
                string plain = words[random.Next(words.Length)];
                int shift = random.Next(1, 26);
                string cipher = new(plain.Select(letter => (char)('A' + (letter - 'A' + shift) % 26)).ToArray());
                return new($"Decode {cipher}. Each letter was shifted {shift} places forward through the alphabet, wrapping Z to A.",
                    plain, $"Move each letter {shift} places backwards.", $"Undo the Caesar shift to obtain {plain}.");
            case 18:
                return Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Read the first letter of each word: Soft Tides Arrive Rapidly.", "STAR", "Read initials.", "S, T, A, R spell STAR."),
                    new("Read the first letter of each word: Gentle Owls Leap Daily.", "GOLD", "Read initials.", "G, O, L, D spell GOLD."),
                    new("Read the first letter of each word: Silver Owls Find Trees.", "SOFT", "Read the initials in order.", "S, O, F, T spell SOFT."),
                    new("Read the first letter of each word: Calm Owls Dream Easily.", "CODE", "Read the initials in order.", "C, O, D, E spell CODE."),
                    new("Read the first letter of each word: Tiny Ink Desks Echo.", "TIDE", "Read the initials in order.", "T, I, D, E spell TIDE."),
                    new("Read the first letter of each word: Warm Ink Never Dries.", "WIND", "Read the initials in order.", "W, I, N, D spell WIND."),
                    new("Read the first letter of each word: Gentle Owls Light Dusk.", "GOLD", "Read initials.", "G, O, L, D spell GOLD."),
                    new("Read the first letter of each word: Pale Ink Notes Echo.", "PINE", "Read initials.", "P, I, N, E spell PINE."),
                    new("Read the first letter of each word: Blue Lanterns Under Eaves.", "BLUE", "Read initials.", "B, L, U, E spell BLUE."),
                    new("Read the first letter of each word: Quiet Umbrellas In Evening Twilight.", "QUIET", "Read initials.", "Q, U, I, E, T spell QUIET."),
                    new("Read the first letter of each word: Cold Owls Rest Early.", "CORE", "Read initials.", "C, O, R, E spell CORE."),
                    new("Read the first letter of each word: Birds Rest Above Narrow Canals Here.", "BRANCH", "Read initials.", "B, R, A, N, C, H spell BRANCH."),
                    new("Read the first letter of each word: Brave Owls Observe Kings.", "BOOK", "Read the initials.", "B, O, O, K spell BOOK."),
                    new("Read the first letter of each word: Red Owls Sing Early.", "ROSE", "Read the initials.", "R, O, S, E spell ROSE."),
                    new("Read the first letter of each word: Wild Owls Observe Deer.", "WOOD", "Read initials.", "W O O D."),
                    new("Read the first letter of each word: Soft Tides Overlap Nights Easily.", "STONE", "Read initials.", "S T O N E."),
                    new("Read the first letter of each word: Bright Owls Navigate Evening.", "BONE", "Read initials.", "B O N E."),
                    new("Read the first letter of each word: Quiet Underwater Eels Swim Together.", "QUEST", "Read initials.", "Q U E S T."),
                    new("Read the first letter of each word: Tall Reeds Echo Evening.", "TREE", "Read initials.", "T R E E."),
                    new("Read the first letter of each word: Gentle Rivers Invite Ducks.", "GRID", "Read initials.", "G R I D."),
                    new("Read the first letter of each word: Lanterns Illuminate Misty Estuaries.", "LIME", "Consider the clue carefully.", "Answer: LIME."),
                    new("Read the first letter of each word: Blue Rivers Invite Gentle Hikers Tonight.", "BRIGHT", "Consider the clue carefully.", "Answer: BRIGHT."),
                    new("Read the first letter of each word: Amber Reeds Catch Hail.", "ARCH", "Think about the stated relationship.", "The initials are A R C H."),
                    new("Read the first letter of each word: Gentle Owls Listen Deeply.", "GOLD", "Think about the stated relationship.", "The initials are G O L D."),
                    new("Read the first letter of each word: Quiet Underwater Explorers Examine Nests.", "QUEEN", "Use the stated clue.", "Q U E E N."),
                    new("Read the first letter of each word: Wild Ibises Nest Gracefully.", "WING", "Use the stated clue.", "W I N G."),
                    new("Read the initials: Tiny Owls Observe Lanterns.", "TOOL", "Use the stated clue.", "The initials spell TOOL."),
                    new("Read the initials: Small Ants Navigate Dunes.", "SAND", "Use the stated clue.", "The initials spell SAND."),
                    new("Read the initials: Bright Eagles Explore Cliffs Here.", "BEECH", "Use the stated clue.", "The initials are B E E C H."),
                    new("Read the initials: Lanterns Illuminate Forest Trails.", "LIFT", "Use the stated clue.", "The initials are L I F T."),
                    new("Read the initials: Mist Obscures Old Northern Stars.", "MOONS", "Use the stated clue.", "M O O N S"),
                    new("Read the initials: Quiet Underwater Islands Vanish Early Regularly.", "QUIVER", "Use the stated clue.", "Q U I V E R"),
                    new("Read the initials: Papers Rest In Neat Towers.", "PRINT", "Use the stated clue.", "P R I N T"),
                    new("Read the initials: Deep Rivers Always Flow Together.", "DRAFT", "Use the stated clue.", "D R A F T"),
                    new("Read the initials: Summer Hail Interrupts Pale Skies.", "SHIPS", "Use the stated clue.", "S H I P S"),
                    new("Read the initials: Tall Reeds Attract Insect Life.", "TRAIL", "Use the stated clue.", "T R A I L"),
                    new("Read the initials: Bright Owls Often Keep Still.", "BOOKS", "Use the stated clue.", "B O O K S"),
                    new("Read the initials: Misty Autumn Rivers Carry Herons.", "MARCH", "Use the stated clue.", "M A R C H"),
                    new("Read the initials: Distant Egrets Wander Silently.", "DEWS", "Use the stated clue.", "D E W S"),
                    new("Read the initials: Scribes Ink Ledger Tabs.", "SILT", "Use the stated clue.", "S I L T"),
                     new("Read the initials: Careful Owls Verify Evidence.", "COVE", "Use the stated clue.", "C O V E"),
                    new("Read the initials: Maps Await Patient Scribes.", "MAPS", "Use the stated clue.", "M A P S"),
                     new("Read the initials: Lanterns Illuminate Narrow Galleries.", "LING", "Use the stated clue.", "L I N G."),
                    new("Read the initials: Distant Islands Shelter Terns.", "DIST", "Use the stated clue.", "D I S T."),
                     new("Read the initials: Brass Owls Observe Nightfall.", "BOON", "Use the stated clue.", "B O O N."),
                    new("Read the initials: Mist Envelops Ancient Doors.", "MEAD", "Use the stated clue.", "M E A D."),
                     new("Read the initials: Quiet Lanterns Illuminate Rooms.", "QLIR", "Use the stated clue.", "Q L I R."),
                    new("Read the initials: Small Owls Roost Together.", "SORT", "Use the stated clue.", "S O R T."),
                    new("Read the initials of Soft Winds Alter Navigation.", "SWAN", "Use the stated clue.", "S W A N"),
                    new("Read the initials of Three Otters Await Dawn.", "TOAD", "Use the stated clue.", "T O A D"),
                    new("Read initials: Owls Rest Beside Ivy Trees.", "ORBIT", "Begin with O.", "O R B I T."),
                    new("Read initials: Purple Irises Adorn Narrow Offices.", "PIANO", "Begin with P.", "P I A N O."),
                    new("Read initials from: Foxes Inspect Rocky Slopes Today.", "FIRST", "Begin with F.", "F I R S T."),
                    new("Read initials from: Quiet Unicorns Enjoy Sunny Trails.", "QUEST", "Begin with Q.", "Q U E S T."),
                    new("Read initials from: Lanterns Illuminate Little Yards.", "LILY", "Apply the stated clue.", "L I L Y."),
                    new("Read initials from: Rabbits Explore Ancient Dens.", "READ", "Apply the stated clue.", "R E A D."),
                    new("Read initials from: Crows Arrange Round Trinkets.", "CART", "Apply the stated clue.", "C A R T."),
                    new("Read initials from: Foxes Rest On Silent Trails.", "FROST", "Apply the stated clue.", "F R O S T."),
                    new("Read initials from: Owls Fly Through Evening Noise.", "OFTEN", "Begin with O.", "O F T E N."),
                    new("Read initials from: Many Otters Visit Estuary Shores.", "MOVES", "Begin with M.", "M O V E S."),
                    new("Read initials from: Sailors Trace Old River Maps.", "STORM", "Begin with S.", "S T O R M."),
                    new("Read initials from: Bright Lamps Under Every Sky.", "BLUES", "Start at Bright.", "B L U E S."),
                    new("Take initials: New Otters Visit Every Lake.", "NOVEL", "Start at New.", "N O V E L."),
                    new("Take initials: Five Robins Await Morning Eggs.", "FRAME", "Five words.", "F R A M E."),
            
                    new("Read the first letter of each word: Gentle Lanterns Await Silent Shelves.", "GLASS", "Read the initials.", "G, L, A, S, S spell GLASS."),
                    new("Read the first letter of each word: Foxes Rest Amid Mossy Eaves.", "FRAME", "Read the initials.", "F, R, A, M, E spell FRAME."),
                    new("Read the first letter of each word: Calm Lanterns Overlook Upper Docks.", "CLOUD", "Read the initials.", "C, L, O, U, D spell CLOUD."),
                    new("Read the first letter of each word: Bright Ravens Inspect Copper Kettles.", "BRICK", "Read the initials.", "B, R, I, C, K spell BRICK."),
                    new("Read the first letter of each word: Paper Lanterns Alight Near Twilight.", "PLANT", "Read the initials.", "P, L, A, N, T spell PLANT."),
                    new("Read the first letter of each word: Fresh Rivers Open Still Trails.", "FROST", "Read the initials.", "F, R, O, S, T spell FROST."),
                    new("Read the first letter of each word: Lanterns Illuminate Green Hills Tonight.", "LIGHT", "Read the initials in order.", "L, I, G, H, T spell LIGHT."),
                    new("Read the first letter of each word: Calm Rivers Always Navigate Easily.", "CRANE", "Read the initials in order.", "C, R, A, N, E spell CRANE."),
                    new("Read the first letter of each word: Tiny Owls Sing Softly.", "TOSS", "Read the initials in order.", "T, O, S, S spell TOSS."),
                    new("Read the first letter of each word: Many Insects Sit Together.", "MIST", "Read the initials in order.", "M, I, S, T spell MIST."),
                    new("Read the first letter of each word: Wise Owls Read Nightly.", "WORN", "Read the initials in order.", "W, O, R, N spell WORN."),
                    new("Read the first letter of each word: Cats Always Rest Peacefully.", "CARP", "Read the initials in order.", "C, A, R, P spell CARP."),
                    new("Read the first letter of each word: Cats Hug Owls Politely.", "CHOP", "Read the initials in order.", "C, H, O, P spell CHOP."),
                    new("Read the first letter of each word: Bears Eat Apples Regularly.", "BEAR", "Read the initials in order.", "B, E, A, R spell BEAR."),
                    new("Read the first letter of each word: Dogs In Nice Gardens.", "DING", "Read the initials in order.", "D, I, N, G spell DING."),
                    new("Read the first letter of each word: Lions In Mud Everywhere.", "LIME", "Read the initials in order.", "L, I, M, E spell LIME."),
                    new("Read the first letter of each word: Bright Ink Restores Detail.", "BIRD", "Read the initials in order.", "B, I, R, D spell BIRD."),
                    new("Read the first letter of each word: Friendly Robins Often Gather.", "FROG", "Read the initials in order.", "F, R, O, G spell FROG."),
                    new("Read the first letter of each word: Bright Owls Sing Softly.", "BOSS", "Read initials.", "B, O, S, S spell BOSS."),
                    new("Read the first letter of each word: Calm Rivers Offer Peace.", "CROP", "Read initials.", "C, R, O, P spell CROP."),
                    new("Read the first letter of each word: Wise Owls Read Daily.", "WORD", "Read initials.", "W, O, R, D spell WORD."),
                    new("Read the first letter of each word: Glad Owls Offer Dances.", "GOOD", "Read initials.", "G, O, O, D spell GOOD."),
                    new("Read the first letter of each word: Friendly Owls Catch Up Slowly.", "FOCUS", "Read initials.", "F, O, C, U, S spell FOCUS."),
                    new("Read the first letter of each word: New Owls Take Every Step.", "NOTES", "Read initials.", "N, O, T, E, S spell NOTES."),
                    new("Read the first letter of each word: Bright Owls Open Maps.", "BOOM", "Read initials.", "B, O, O, M spell BOOM."),
                    new("Read the first letter of each word: Cats Leap Around Yards.", "CLAY", "Read initials.", "C, L, A, Y spell CLAY.")
                });
            case 19:
                return Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Find the animal hidden across words in 'the sun S KIT TEN ran'. Ignore spaces and capitalisation.", "KITTEN", "Look across the word boundaries.", "the sun SKITTEN contains KITTEN."),
                    new("Find the animal hidden across words in 'the odd O CEL OT stared'. Ignore spaces and capitalisation.", "OCELOT", "Look across the word boundaries.", "the odd OCELOT stared contains OCELOT."),
                    new("Find the animal hidden across words in 'the caT IG ERed fabric'. Ignore spaces and capitalisation.", "TIGER", "A striped big cat.", "caT IG ERed contains TIGER."),
                    new("Find the animal hidden across words in 'a slow lorry'. Ignore spaces and capitalisation.", "OWL", "A nocturnal bird.", "slOW Lorry contains OWL."),
                    new("Find the animal hidden across words in 'the cliff oxide'. Ignore spaces and capitalisation.", "FOX", "A small canid.", "clifF OXide contains FOX."),
                    new("Find the animal hidden across words in 'a pilot termed it unusual'. Ignore spaces and capitalisation.", "OTTER", "A river-dwelling mammal.", "pilOT TERmed contains OTTER."),
                    new("Find the animal hidden across words in 'a music atelier'. Ignore spaces and capitalisation.", "CAT", "A domesticated feline.", "musiC ATelier contains CAT."),
                    new("Find the animal hidden across words in 'a grand eerie tale'. Ignore spaces and capitalisation.", "DEER", "A hoofed woodland animal.", "granD EERie contains DEER."),
                    new("Find the animal hidden across words in 'the sleep ignored the noise'. Ignore spaces and capitalisation.", "PIG", "A farm animal.", "sleeP IGnored contains PIG."),
                    new("Find the animal hidden across words in 'a big oatcake'. Ignore spaces and capitalisation.", "GOAT", "A hoofed farm animal.", "biG OATcake contains GOAT."),
                    new("Find the animal hidden across words in 'a new take'. Ignore spaces and capitalisation.", "NEWT", "A small amphibian.", "a NEW Take contains NEWT."),
                    new("Find the animal hidden across words in 'the blue elk'. Ignore spaces and capitalisation.", "EEL", "An elongated fish.", "bluE ELk contains EEL."),
                    new("Find the animal hidden across words in 'a climB EARly'. Ignore spaces and capitalisation.", "BEAR", "A large mammal.", "climB EARly contains BEAR."),
                    new("Find the animal hidden across words in 'a blaCK IT Enameled bowl'. Ignore spaces and capitalisation.", "KITE", "A bird of prey.", "blacK IT Enameled contains KITE."),
                    new("Find the animal hidden across words in 'a sharP UMAmi flavour'. Ignore spaces and capitalisation.", "PUMA", "A big cat.", "sharP UMAmi contains PUMA."),
                    new("Find the animal hidden across words in 'a largE MUral'. Ignore spaces and capitalisation.", "EMU", "A flightless bird.", "largE MUral contains EMU."),
                    new("Find the animal hidden across words in 'a publiC OWnership plan'. Ignore spaces and case.", "COW", "A bovine.", "publiC OWnership contains COW."),
                    new("Find the animal hidden across words in 'a cleaR AMber stone'. Ignore spaces and case.", "RAM", "A male sheep.", "cleaR AMber contains RAM."),
                    new("Find the animal hidden across words in 'a pinK OIl painting'. Ignore spaces and case.", "KOI", "A fish.", "pinK OIl contains KOI."),
                    new("Find the animal hidden across words in 'the cluB ATlas'. Ignore spaces and case.", "BAT", "A flying mammal.", "cluB ATlas contains BAT."),
                    new("Find the animal hidden across words in 'a chiC ATelier'. Ignore spaces and case.", "CAT", "Consider the clue carefully.", "Answer: CAT."),
                    new("Find the animal hidden across words in 'the browN EW Travel bag'. Ignore spaces and case.", "NEWT", "Consider the clue carefully.", "Answer: NEWT."),
                    new("Find the animal hidden across words in 'a musiC OWner'. Ignore spaces and case.", "COW", "Think about the stated relationship.", "musiC OWner contains COW."),
                    new("Find the animal hidden across words in 'a graSS WANderer'. Ignore spaces and case.", "SWAN", "Think about the stated relationship.", "grasS WANderer contains SWAN."),
                    new("Find the animal hidden across words in 'a firM INK line'. Ignore spaces and case.", "MINK", "Use the stated clue.", "M INK spans words."),
                    new("Find the animal hidden across words in 'a sliM OLEander'. Ignore spaces and case.", "MOLE", "Use the stated clue.", "M OLE spans words."),
                    new("Find the animal hidden across words in 'a palE MUsical score'. Ignore spaces and case.", "EMU", "Use the stated clue.", "The E of pale and MU of musical form EMU."),
                    new("Find the animal hidden across words in 'lonG NUmbers'. Ignore spaces and case.", "GNU", "Use the stated clue.", "The G of long and NU of numbers form GNU."),
                    new("Find the animal spelled by the uppercase letters across 'sloW RENdering'.", "WREN", "Use the stated clue.", "W REN forms WREN."),
                    new("Find the animal spelled by the uppercase letters across 'a warM OTHer room'.", "MOTH", "Use the stated clue.", "M OTH forms MOTH."),
                    new("Find the animal in the capitals of 'a caLM OX' after removing L and M.", "OX", "Use the stated clue.", "Only O and X remain."),
                    new("Find the animal in the capitals of 'a shY AKeeper'.", "YAK", "Use the stated clue.", "Y followed by AK."),
                    new("Find the animal in the capitals of 'an eagER MINEr'.", "ERMINE", "Use the stated clue.", "ER followed by MINE."),
                    new("Find the animal in the capitals of 'sLY NeXt'.", "LYNX", "Use the stated clue.", "LY followed by N and X."),
                    new("Find the animal in the capitals of 'the bIG Umbrellas ANd Asters'.", "IGUANA", "Use the stated clue.", "IG then U then AN then A."),
                    new("Find the animal in the capitals of 'a CAMera ELsewhere'.", "CAMEL", "Use the stated clue.", "CAM followed by EL."),
                    new("Find the animal in the capitals of 'faST AGain'.", "STAG", "Use the stated clue.", "ST then AG."),
                    new("Find the animal in the capitals of 'saFE Ropes RETurn'.", "FERRET", "Use the stated clue.", "FE, R and RET."),
                    new("Find the animal in the capitals of \"a CAP YB ARAid\".", "CAPYBARA", "Use the stated clue.", "CAP YB ARA"),
                    new("Find the animal in the capitals of \"the BE AV ERything\".", "BEAVER", "Use the stated clue.", "BE AV ER"),
                     new("Find the animal in the capitals of \"the TAP IRidescent\".", "TAPIR", "Use the stated clue.", "TAP IR"),
                    new("Find the animal in the capitals of \"a WOM BATtery\".", "WOMBAT", "Use the stated clue.", "WOM BAT"),
                     new("Find the animal in the capitals of \"a KO ALAmp\".", "KOALA", "Use the stated clue.", "KO ALA."),
                    new("Find the animal in the capitals of \"a PU MAchine\".", "PUMA", "Use the stated clue.", "PU MA."),
                     new("Find the animal hidden in the uppercase letters of \"a H A REad\".", "HARE", "Use the stated clue.", "The uppercase letters are H A R E."),
                    new("Find the animal hidden in the uppercase letters of \"a W R ENtry\".", "WREN", "Use the stated clue.", "The uppercase letters are W R E N."),
                     new("Find the animal hidden in the uppercase letters of \"a FA L CONduit\".", "FALCON", "Use the stated clue.", "The capitals are F A L C O N."),
                    new("Find the animal in the capitals of \"a MO L Emblem\".", "MOLE", "Use the stated clue.", "The capitals are M O L E."),
                    new("Find the animal in the capitals of a PAntry aNDAisies.", "PANDA", "Use the stated clue.", "PA NDA"),
                    new("Find the animal in the capitals of MOonlight Under SEas.", "MOUSE", "Use the stated clue.", "MO U SE"),
                    new("Find the animal across the gap in glasS NAILs.", "snail", "A slow mollusc.", "Join S to NAIL."),
                    new("Find the animal across the gap in rooF OXford.", "fox", "A wild canine.", "F joins OX."),
                    new("Animal in capital letters of the caB ATtic?", "bat", "A flying mammal.", "B joins AT."),
                    new("Animal across words in spaRK IT Ends, using the capitals after R?", "kite", "A bird of prey.", "K IT E."),
                    new("Read the capitals in: DUst from a CK-shaped sign.", "DUCK", "Apply the stated clue.", "DU and CK."),
                    new("Read the capitals in: a SLow OTHerwise quiet afternoon.", "SLOTH", "Apply the stated clue.", "SL and OTH."),
                    new("Find the animal in the capitals: a CRacked ABacus.", "CRAB", "Apply the stated clue.", "CR and AB."),
                    new("Read only capitals: DOor LPH INlet.", "DOLPHIN", "Apply the stated clue.", "DO LPH IN."),
                    new("Animal hidden in capitals in griM OLEander?", "mole", "Digs tunnels.", "M joins OLE."),
                    new("Animal hidden in capitals in neW ASPen?", "wasp", "Can sting.", "W joins ASP."),
                    new("Find the animal in capitals in fiSH REWrites.", "shrew", "Tiny mammal.", "SH joins REW."),
                    new("Find the animal in capitals in stoNE WaTer.", "newt", "Small amphibian.", "NE joins WT."),
                    new("Find the animal in capitals in fiSH ARK.", "shark", "Ocean predator.", "SH joins ARK."),
                    new("Find the animal in capitals in gloBE ARchive.", "bear", "Large mammal.", "BE joins AR."),
            
                    new("Find the animal hidden across words in 'the marSH ARK rested'. Ignore spaces and capitalisation.", "SHARK", "Look across the word boundary.", "marSH ARK contains SHARK."),
                    new("Find the animal hidden across words in 'the sliC A MELon rind'. Ignore spaces and capitalisation.", "CAMEL", "Look across several word boundaries.", "sliC A MELon contains CAMEL."),
                    new("Find the animal hidden across words in 'repaiR A VENt carefully'. Ignore spaces and capitalisation.", "RAVEN", "Join the marked boundary.", "repaiR A VENt contains RAVEN."),
                    new("Find the animal hidden across words in 'the olD OGle faded'. Ignore spaces and capitalisation.", "DOG", "Look across two words.", "olD OGle contains DOG."),
                    new("Find the animal hidden across words in 'the shOT TErribly aimed camera'. Ignore spaces and capitalisation.", "OTTER", "Look across two words.", "shOT TErribly contains OTTER."),
                    new("Find the animal hidden across words in 'the cuB EARly rose'. Ignore spaces and capitalisation.", "BEAR", "Look across two words.", "cuB EARly contains BEAR."),
                    new("Find the animal hidden across words in 'the crOWL ETter glowed'. Ignore spaces and capitalisation.", "OWLET", "Look across the word boundary.", "crOWL ETter contains OWLET."),
                    new("Find the animal hidden across words in 'the fOX ENter waited'. Ignore spaces and capitalisation.", "OXEN", "Look across the word boundary.", "fOX ENter contains OXEN."),
                    new("Find the animal hidden across words in 'the miC RABbit hopped'. Ignore spaces and capitalisation.", "CRAB", "Look across the word boundary.", "miC RABbit contains CRAB."),
                    new("Find the animal hidden across words in 'the kiD EERily stared'. Ignore spaces and capitalisation.", "DEER", "Look across the word boundary.", "kiD EERily contains DEER."),
                    new("Find the animal hidden across words in 'a giANT ELOPE story'. Ignore spaces and capitalisation.", "ANTELOPE", "Look across the word boundary.", "giANT ELOPE contains ANTELOPE."),
                    new("Find the animal hidden across words in 'near the hOT TERrace'. Ignore spaces and capitalisation.", "OTTER", "Look across the word boundary.", "hOT TERrace contains OTTER."),
                    new("Find the animal hidden across words in 'a warm sLOTH er'. Ignore spaces and capitalisation.", "SLOTH", "A slow tree-dwelling mammal.", "warm sLOTH er contains SLOTH."),
                    new("Find the animal hidden across words in 'the sNAIL boat'. Ignore spaces and capitalisation.", "SNAIL", "A shelled mollusk.", "the sNAIL boat contains SNAIL."),
                    new("Find the animal hidden across words in 'the GO ATE oats'. Ignore spaces and capitalisation.", "GOAT", "Look across the word boundary.", "GO ATE contains GOAT."),
                    new("Find the animal hidden across words in 'a TO ADored song'. Ignore spaces and capitalisation.", "TOAD", "Look across the word boundary.", "TO ADored contains TOAD."),
                    new("Find the animal hidden across words in 'a peN GU In waddles'. Ignore spaces and capitalisation.", "PENGUIN", "A black-and-white seabird.", "peN GU In contains PENGUIN."),
                    new("Find the bird hidden across words in 'a sWAL Low flew'. Ignore spaces and capitalisation.", "SWALLOW", "A bird with pointed wings and a forked tail.", "sWAL Low contains SWALLOW."),
                    new("Find the animal hidden across words in 'a sha RK swiMS'. Ignore spaces and capitalisation.", "SHARK", "A cartilaginous fish.", "sha RK swiMS contains SHARK."),
                    new("Find the animal hidden across words in 'the ca M EL rests'. Ignore spaces and capitalisation.", "CAMEL", "A desert mammal with humps.", "ca M EL contains CAMEL."),
                    new("Find the animal hidden across words in 'we saw a be AR near the trees'. Ignore spaces and capitalisation.", "BEAR", "Look across the word boundaries.", "be AR contains BEAR."),
                    new("Find the animal hidden across words in 'the old PAN DA slept'. Ignore spaces and capitalisation.", "PANDA", "Look across the word boundaries.", "PAN DA contains PANDA."),
                    new("Find the animal hidden across words in 'the greaT OAD was dusty'. Ignore spaces and capitalisation.", "TOAD", "Look across the word boundaries.", "greaT OAD contains TOAD."),
                    new("Find the animal hidden across words in 'a smalL AMBer glowed'. Ignore spaces and capitalisation.", "LAMB", "Look across the word boundaries.", "smalL AMBer contains LAMB."),
                    new("Find the animal hidden across words in 'the smalL ION roared'. Ignore spaces and capitalisation.", "LION", "Look across the word boundaries.", "smalL ION contains LION."),
                    new("Find the animal hidden across words in 'a greaT IGER paced'. Ignore spaces and capitalisation.", "TIGER", "Look across the word boundaries.", "greaT IGER contains TIGER.")
                });
            case 20:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Continue the repeating pattern: ★ ◆ ● ★ ◆ ● ★ ?", "◆", "Find the three-symbol block.", "The block repeats ★ ◆ ●.") { Choices = new[] { "★", "◆", "●", "▲" } },
                    new("Continue the repeating pattern: ♣ ♠ ♣ ♠ ♣ ?", "♠", "Find the two-symbol block.", "The block repeats ♣ ♠.") { Choices = new[] { "♣", "♠", "♥", "♦" } },
                    new("Continue the repeating pattern: ▲ ● ■ ▲ ● ■ ▲ ?", "●", "Find the three-symbol block.", "The block repeats ▲ ● ■.") { Choices = new[] { "●", "■", "▲", "◆" } },
                    new("Continue the repeating pattern: ◇ ◇ ★ ◇ ◇ ★ ◇ ?", "◇", "The block has two diamonds.", "The block repeats ◇ ◇ ★.") { Choices = new[] { "◇", "★", "○", "■" } },
                    new("Continue the rotating pattern: ↑ → ↓ ← ↑ → ↓ ?", "←", "Each arrow rotates clockwise.", "After ↓ comes ←.") { Choices = new[] { "←", "↑", "→", "↓" } },
                    new("Continue the repeating pattern: A B B C A B B C A ?", "B", "Find the four-letter block.", "The block repeats A B B C.") { Choices = new[] { "B", "A", "C", "D" } },
                    new("Continue the repeating pattern: ○ ◆ ◆ ○ ◆ ◆ ○ ?", "◆", "Find the three-symbol block.", "The block is ○ ◆ ◆.") { Choices = new[] { "◆", "○", "▲", "★" } },
                    new("Continue the repeating pattern: A C D A C D A C ?", "D", "Find the block.", "The block is A C D.") { Choices = new[] { "D", "A", "B", "C" } },
                    new("Continue the repeating pattern: ★ ■ ■ ★ ■ ■ ★ ?", "■", "Find the repeated block.", "The block is ★ ■ ■.") { Choices = new[] { "■", "★", "◆", "○" } },
                    new("Continue the alternating pattern: X Y X Y X ?", "Y", "Alternate the two letters.", "X alternates with Y.") { Choices = new[] { "Y", "X", "Z", "W" } },
                    new("Continue the repeating pattern: ○ ■ ▲ ○ ■ ▲ ○ ■ ?", "▲", "Find the three-symbol block.", "The block repeats ○ ■ ▲.") { Choices = new[] { "▲", "○", "■", "★" } },
                    new("Continue the repeating pattern: ★ □ □ ○ ★ □ □ ○ ★ ?", "□", "Look for four symbols.", "The block repeats ★ □ □ ○.") { Choices = new[] { "□", "★", "○", "▲" } },
                    new("Continue the repeating pattern: ● ▲ ● ◆ ● ▲ ● ◆ ● ?", "▲", "Look for a four-symbol block.", "The block repeats ● ▲ ● ◆.") { Choices = new[] { "▲", "◆", "●", "■" } },
                    new("Continue the repeating pattern: A B C C A B C C A B ?", "C", "Look for a four-letter block.", "The block repeats A B C C.") { Choices = new[] { "C", "A", "B", "D" } },
                    new("Continue the repeating pattern: ◆ ○ ○ ★ ◆ ○ ○ ★ ◆ ?", "○", "Find the block of four.", "◆ ○ ○ ★ repeats.") { Choices = new[] { "○", "◆", "★", "▲" } },
                    new("Continue the repeating pattern: A A B C A A B C A A ?", "B", "Find the block of four.", "A A B C repeats.") { Choices = new[] { "B", "A", "C", "D" } },
                    new("Continue: A D A D A ?", "D", "Alternate A and D.", "D follows A.") { Choices = new[] { "D", "A", "B", "C" } },
                    new("Continue: ◆ ◆ ○ ★ ◆ ◆ ○ ★ ◆ ◆ ?", "○", "Find the four-symbol block.", "◆ ◆ ○ ★ repeats.") { Choices = new[] { "○", "◆", "★", "▲" } },
                    new("Continue: △ ○ △ ○ △ ?", "○", "Alternate triangle and circle.", "Circle follows triangle.") { Choices = new[] { "○", "△", "◆", "★" } },
                    new("Continue: A B C D A B C D A B ?", "C", "Repeat the four letters.", "A B C D repeats.") { Choices = new[] { "C", "A", "B", "D" } },
                    new("Continue: A C C A C C A ?", "C", "Consider the clue carefully.", "Answer: C.") { Choices = new[] { "C", "A", "B", "D" } },
                    new("Continue: ○ ◆ ◆ ○ ◆ ◆ ○ ?", "◆", "Consider the clue carefully.", "Answer: ◆.") { Choices = new[] { "◆", "○", "△", "★" } },
                    new("Continue: ✦ ○ □ ✦ ○ □ ✦ ○ ?", "□", "Think about the stated relationship.", "Repeat the three-symbol block.") { Choices = new[] { "□", "○", "✦", "◆" } },
                    new("Continue: B B D C B B D C B B D ?", "C", "Think about the stated relationship.", "Repeat B B D C.") { Choices = new[] { "C", "D", "B", "A" } },
                    new("Continue: ☀ ☾ ☾ ★ ☀ ☾ ☾ ★ ☀ ☾ ?", "☾", "Use the stated clue.", "Repeat the four-symbol block.") { Choices = new[] { "☾", "☀", "★", "◆" } },
                    new("Continue: P Q R S P Q R S P Q R ?", "S", "Use the stated clue.", "Repeat P Q R S.") { Choices = new[] { "S", "P", "Q", "R" } },
                    new("Continue: R R T R R T R R ?", "T", "Use the stated clue.", "Repeat R R T.") { Choices = new[] { "T", "R", "S", "U" } },
                    new("Continue: ◇ ☆ △ ◇ ☆ △ ◇ ?", "☆", "Use the stated clue.", "Repeat the three-symbol block.") { Choices = new[] { "☆", "◇", "△", "○" } },
                    new("Continue the repeating block: L M M N L M M N L ?", "M", "Use the stated clue.", "Repeat L M M N.") { Choices = new[] { "M", "L", "N", "O" } },
                    new("Continue the alternating groups: ♣ ♠ ♣ ♠ ♣ ?", "♠", "Use the stated clue.", "The two symbols alternate.") { Choices = new[] { "♠", "♣", "♦", "♥" } },
                    new("Repeat H J K K: H J K K H J ?", "K", "Use the stated clue.", "Third in the block.") { Choices = new[] { "K", "H", "J", "L" } },
                    new("Repeat ▲ ● ● □: ▲ ● ● □ ▲ ?", "●", "Use the stated clue.", "Second in the block.") { Choices = new[] { "●", "▲", "□", "◆" } },
                    new("Repeat P Q Q R R R: P Q Q R R R P Q ?", "Q", "Use the stated clue.", "The third position repeats Q.") { Choices = new[] { "Q", "P", "R", "S" } },
                    new("Repeat ♥ ♥ ♣ ♦: ♥ ♥ ♣ ♦ ♥ ♥ ?", "♣", "Use the stated clue.", "Position three is a club.") { Choices = new[] { "♣", "♥", "♦", "♠" } },
                    new("Repeat F G H G: F G H G F G H ?", "G", "Use the stated clue.", "The fourth letter is G.") { Choices = new[] { "G", "F", "H", "I" } },
                    new("Repeat 2 3 5 7: 2 3 5 7 2 3 ?", "5", "Use the stated clue.", "The third entry is five.") { Choices = new[] { "5", "2", "3", "7" } },
                    new("Repeat T V S W: T V S W T V ?", "S", "Use the stated clue.", "S occupies slot three.") { Choices = new[] { "S", "T", "V", "W" } },
                    new("Repeat 8 1 4 6: 8 1 4 6 8 ?", "1", "Use the stated clue.", "The second slot is one.") { Choices = new[] { "1", "4", "6", "8" } },
                    new("Repeat the block 2 9 5 2: 2 9 5 2 2 9 5 ?", "2", "Use the stated clue.", "The last slot is 2.") { Choices = new[] { "2", "9", "5", "7" } },
                    new("Repeat the block △ △ ◇ ○: △ △ ◇ ○ △ △ ?", "◇", "Use the stated clue.", "The third slot is ◇.") { Choices = new[] { "◇", "△", "○", "□" } },
                     new("Repeat the block 8 3 3 6: 8 3 3 6 8 ?", "3", "Use the stated clue.", "The second slot is 3.") { Choices = new[] { "3", "6", "8", "2" } },
                    new("Repeat the block ♠ ○ ♠ □: ♠ ○ ♠ □ ♠ ○ ♠ ?", "□", "Use the stated clue.", "The fourth slot is □.") { Choices = new[] { "□", "♠", "○", "△" } },
                     new("Repeat 4 1 7 2: 4 1 7 2 4 1 ?", "7", "Use the stated clue.", "The third position is 7.") { Choices = new[] { "7", "2", "4", "1" } },
                    new("Repeat 6 9 0: 6 9 0 6 9 0 6 ?", "9", "Use the stated clue.", "The second position is 9.") { Choices = new[] { "9", "6", "0", "3" } },
                     new("Repeat 8 3 5 1: 8 3 5 1 8 3 5 1 8 ?", "3", "Use the stated clue.", "The second term of the repeated block is 3.") { Choices = new[] { "3", "1", "5", "8" } },
                    new("Repeat 2 7 4: 2 7 4 2 7 4 2 7 ?", "4", "Use the stated clue.", "The third term is 4.") { Choices = new[] { "4", "2", "7", "9" } },
                     new("Repeat 4 0 6 2 9: 4 0 6 2 9 4 0 6 2 9 4 0 ?", "6", "Use the stated clue.", "The third position is 6.") { Choices = new[] { "6", "0", "2", "9" } },
                    new("Repeat 7 1 8 3: 7 1 8 3 7 1 8 3 7 1 8 ?", "3", "Use the stated clue.", "The fourth position is 3.") { Choices = new[] { "3", "7", "1", "8" } },
                    new("Repeat V Q M P twice. V Q M P V Q M ?", "P", "Use the stated clue.", "Fourth is P.") { Choices = new[] { "P", "V", "Q", "M" } },
                    new("Repeat 9 4 2 6 twice. 9 4 2 6 9 ?", "4", "Use the stated clue.", "Second is four.") { Choices = new[] { "4", "9", "2", "6" } },
                    new("Repeat ♬ ★ ★ ▲. After ♬ ★ ★ ▲ ♬ ★ what follows?", "★", "Count to four.", "Third position is a star.") { Choices = new[] { "★", "♬", "▲" } },
                    new("Repeat □ ◉ ◉ ◉. After □ ◉ ◉ ◉ what follows?", "□", "Restart the block.", "First position is a square.") { Choices = new[] { "□", "◉", "○" } },
                    new("Repeat ☂ ♖ ♖. After ☂ ♖ ♖ ☂ what follows?", "♖", "Start the pair.", "The second symbol is a rook.") { Choices = new[] { "♖", "☂", "♘" } },
                    new("Repeat ☾ ♦ ♩. After ☾ ♦ ♩ ☾ ♦ ♩ ☾ ♦ what follows?", "♩", "Complete the triple.", "The third item is the note.") { Choices = new[] { "♩", "♦", "☾" } },
                    new("Repeat ♙ ● ♛ ♙. After ♙ ● ♛ ♙ ♙ ● what follows?", "♛", "Apply the stated clue.", "Third element of the repeating block.") { Choices = new[] { "♛", "●", "♙", "♚" } },
                    new("Repeat A F K F. After A F K F A F K what follows?", "F", "Apply the stated clue.", "Complete the block.") { Choices = new[] { "F", "A", "K", "B" } },
                    new("Repeat ⚑ ◇ ◉. After ⚑ ◇ ◉ ⚑ ◇ ◉ ⚑ what follows?", "◇", "Apply the stated clue.", "Second element of the block.") { Choices = new[] { "◇", "⚑", "◉", "□" } },
                    new("Repeat 6 2 8 4. After 6 2 8 4 6 2 8 what follows?", "4", "Apply the stated clue.", "Finish the block.") { Choices = new[] { "4", "2", "6", "8" } },
                    new("Loop ♣ ○ △ △. After ♣ ○ △ △ ♣ ○ what follows?", "△", "Third place.", "Third is a triangle.") { Choices = new[] { "△", "○", "♣" } },
                    new("Cycle □ ● ● ♧. After □ ● ● ♧ □ ● ● what follows?", "♧", "Fourth place.", "The club ends the group.") { Choices = new[] { "♧", "□", "●" } },
                    new("Cycle ☆ ☂ ☆ ♧. After ☆ ☂ ☆ what comes next?", "♧", "Complete the unit.", "The fourth mark is a club.") { Choices = new[] { "♧", "☆", "☂" } },
                    new("Cycle ♟ ☀ ☀ ♬. After ♟ ☀ ☀ ♬ ♟ what follows?", "☀", "Find position two.", "The second mark is a sun.") { Choices = new[] { "☀", "♟", "♬" } },
                    new("Repeat ♠ ♡ ○ ○. After ♠ ♡ ○ ○ ♠ what follows?", "♡", "Position two.", "The second symbol is a heart.") { Choices = new[] { "♡", "○", "♠" } },
                    new("Repeat △ △ ♢ ♣. After △ △ ♢ ♣ △ △ what follows?", "♢", "Position three.", "A diamond follows both triangles.") { Choices = new[] { "♢", "♣", "△" } },
            
                    new("Continue the repeating pattern: ◆ ○ ▲ ◆ ○ ▲ ◆ ?", "○", "Find the three-symbol block.", "The block repeats ◆ ○ ▲.") { Choices = new[] { "○", "▲", "◆", "■" } },
                    new("Continue the rotation: ↗ ↘ ↙ ↖ ↗ ↘ ?", "↙", "Each arrow turns a quarter turn clockwise.", "After ↘ comes ↙.") { Choices = new[] { "↙", "↖", "↗", "↘" } },
                    new("Continue the repeating pattern: A D D B A D D B A ?", "D", "Find the four-letter block.", "The block repeats A D D B.") { Choices = new[] { "D", "A", "B", "C" } },
                    new("Continue the repeating pattern: □ ● ● □ ● ● □ ?", "●", "Find the three-symbol block.", "The block repeats □ ● ●.") { Choices = new[] { "●", "□", "▲", "◆" } },
                    new("Continue the repeating pattern: ◆ ★ ◆ ★ ◆ ?", "★", "Find the two-symbol block.", "The block repeats ◆ ★.") { Choices = new[] { "★", "◆", "●", "▲" } },
                    new("Continue the repeating pattern: X Y Z X Y Z X ?", "Y", "Find the three-letter block.", "The block repeats X Y Z.") { Choices = new[] { "Y", "X", "Z", "W" } },
                    new("Continue the repeating pattern: ▲ ■ ★ ▲ ■ ★ ▲ ?", "■", "Find the three-symbol block.", "The block repeats ▲ ■ ★.") { Choices = new[] { "■", "▲", "★", "◆" } },
                    new("Continue the repeating pattern: A B A C A B A C A ?", "B", "Find the four-letter block.", "The block repeats A B A C.") { Choices = new[] { "B", "A", "C", "D" } },
                    new("Continue the repeating pattern: ● ▲ ● ▲ ● ?", "▲", "Find the two-symbol block.", "The block repeats ● ▲.") { Choices = new[] { "▲", "●", "■", "◆" } },
                    new("Continue the repeating pattern: M N M O M N M O M ?", "N", "Find the four-letter block.", "The block repeats M N M O.") { Choices = new[] { "N", "M", "O", "P" } },
                    new("Continue the repeating pattern: ★ ○ ★ ○ ★ ?", "○", "Find the two-symbol block.", "The block repeats ★ ○.") { Choices = new[] { "○", "★", "◇", "△" } },
                    new("Continue the repeating pattern: R S R T R S R T R ?", "S", "Find the four-letter block.", "The block repeats R S R T.") { Choices = new[] { "S", "R", "T", "U" } },
                    new("Continue the repeating pattern: ▲ ● ▲ ● ▲ ?", "●", "Find the two-symbol block.", "The block repeats ▲ ●.") { Choices = new[] { "●", "▲", "■", "◆" } },
                    new("Continue the repeating pattern: L M N L M N L ?", "M", "Find the three-letter block.", "The block repeats L M N.") { Choices = new[] { "M", "L", "N", "O" } },
                    new("Continue the repeating pattern: ▲ ■ ▲ ■ ▲ ?", "■", "Find the two-symbol block.", "The block repeats ▲ ■.") { Choices = new[] { "■", "▲", "◆", "●" } },
                    new("Continue the repeating pattern: D E F D E F D ?", "E", "Find the three-letter block.", "The block repeats D E F.") { Choices = new[] { "E", "D", "F", "G" } },
                    new("Continue the repeating pattern: ★ ■ ● ★ ■ ● ★ ?", "■", "Find the three-symbol block.", "The block repeats ★ ■ ●.") { Choices = new[] { "■", "●", "★", "◆" } },
                    new("Continue the repeating pattern: H I J H I J H ?", "I", "Find the three-letter block.", "The block repeats H I J.") { Choices = new[] { "I", "H", "J", "K" } },
                    new("Continue the repeating pattern: A C E A C E A ?", "C", "Find the three-letter block.", "The block repeats A C E.") { Choices = new[] { "A", "C", "E", "G" } },
                    new("Continue the repeating pattern: D F G D F G D ?", "F", "Find the three-letter block.", "The block repeats D F G.") { Choices = new[] { "D", "F", "G", "H" } },
                    new("Continue the repeating pattern: A B D A B D A ?", "B", "Find the three-letter block.", "The block repeats A B D.") { Choices = new[] { "A", "B", "D", "C" } },
                    new("Continue the repeating pattern: ★ ○ ▲ ★ ○ ▲ ★ ?", "○", "Find the three-symbol block.", "The block repeats ★ ○ ▲.") { Choices = new[] { "★", "○", "▲", "◆" } },
                    new("Continue the repeating pattern: ◆ ● ● ◆ ● ● ◆ ?", "●", "Find the three-symbol block.", "The block repeats ◆ ● ●.") { Choices = new[] { "●", "◆", "▲", "○" } },
                    new("Continue the alternating pattern: □ ○ □ ○ □ ?", "○", "Alternate the two symbols.", "□ alternates with ○.") { Choices = new[] { "○", "□", "◆", "★" } },
                    new("Continue the repeating pattern: ◇ △ ★ ◇ △ ★ ◇ ?", "△", "Find the three-symbol block.", "The block repeats ◇ △ ★.") { Choices = new[] { "△", "◇", "★", "○" } },
                    new("Continue the repeating pattern: ● ○ ▲ ● ○ ▲ ● ?", "○", "Find the three-symbol block.", "The block repeats ● ○ ▲.") { Choices = new[] { "○", "●", "▲", "◆" } }
                }));
            case 21:
                return Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("I am full of holes but still hold water. What am I?", "sponge", "Think of washing.", "A sponge has holes and absorbs water."),
                    new("I am taken from a mine and shut in a wooden case, never released, yet used by almost everyone. What am I?", "pencil lead", "Think of writing.", "Pencil lead comes from graphite and sits inside a pencil."),
                    new("I have a neck but no head, and I often hold water. What am I?", "bottle", "Think of a container.", "A bottle has a neck and can hold water.") { Alternatives = new[] { "a bottle" } },
                    new("I have keys but no locks, and a space but no room. What am I?", "keyboard", "Think of typing.", "A keyboard has keys and a space bar.") { Alternatives = new[] { "a keyboard", "computer keyboard" } },
                    new("I have pages and a spine but no bones. What am I?", "book", "You can read me.", "A book has pages and a spine.") { Alternatives = new[] { "a book" } },
                    new("I can be cracked, told, or shared to make people laugh. What am I?", "joke", "Think of humour.", "A joke can be cracked, told or shared.") { Alternatives = new[] { "a joke" } },
                    new("I tell the time and have hands but no fingers. What am I?", "clock", "Think of a wall timepiece.", "An analogue clock has hands.") { Alternatives = new[] { "a clock", "analogue clock", "analog clock" } },
                    new("I have teeth but cannot bite, and I tidy hair. What am I?", "comb", "Think of grooming.", "A comb has teeth.") { Alternatives = new[] { "a comb" } },
                    new("I have a ring of bristles and a handle, and remove dust from surfaces. What am I?", "brush", "Think of cleaning.", "A brush has bristles.") { Alternatives = new[] { "a brush", "dust brush" } },
                    new("I have a head and a tail, but no legs; you can toss me to decide something.", "coin", "Think of small change.", "A coin has heads and tails.") { Alternatives = new[] { "a coin" } },
                    new("I have an eye but cannot see, and pull thread through cloth. What am I?", "needle", "Think of sewing.", "A needle has an eye for thread.") { Alternatives = new[] { "a needle", "sewing needle" } },
                    new("I get wetter as I dry you. What am I?", "towel", "Think of drying after washing.", "A towel absorbs water.") { Alternatives = new[] { "a towel" } },
                    new("I have a tongue and laces, but I cannot speak. What am I?", "shoe", "Think of footwear.", "A shoe has a tongue and laces.") { Alternatives = new[] { "a shoe" } },
                    new("I have a handle and a spout, and I pour tea. What am I?", "teapot", "Think of a vessel.", "A teapot pours tea.") { Alternatives = new[] { "a teapot" } },
                    new("I have a brim and a crown but I am not royalty. What am I?", "hat", "Think of clothing.", "A hat has a crown and brim.") { Alternatives = new[] { "a hat", "the hat" } },
                    new("I have a blade and a handle and cut paper when paired with another blade. What am I?", "scissors", "Think of a cutting tool.", "Scissors have two blades and handles.") { Alternatives = new[] { "a pair of scissors", "the scissors", "pair of scissors" } },
                    new("I have a dial and a needle that points north. What am I?", "compass", "Think of navigation.", "A compass indicates direction.") { Alternatives = new[] { "a compass", "the compass" } },
                    new("I have a zipper and straps and carry your books on your back. What am I?", "backpack", "Think of a bag.", "A backpack has straps.") { Alternatives = new[] { "a backpack", "the backpack" } },
                    new("I have rungs and let you climb to a higher shelf. What am I?", "ladder", "Think of climbing.", "A ladder has rungs.") { Alternatives = new[] { "a ladder", "the ladder" } },
                    new("I have a frame and glass and show your reflection. What am I?", "mirror", "Think of reflection.", "A mirror reflects light.") { Alternatives = new[] { "a mirror", "the mirror" } },
                    new("I have a handle and a lid and boil water. What am I?", "kettle", "Consider the clue carefully.", "Answer: kettle.") { Alternatives = new[] { "a kettle", "the kettle" } },
                    new("I have keys and pedals but no lock. What am I?", "piano", "Consider the clue carefully.", "Answer: piano.") { Alternatives = new[] { "a piano", "the piano" } },
                    new("I have two hands and a face, but no fingers or eyes. I can tell the hour. What am I?", "clock", "Think about the stated relationship.", "A clock can have hands and a face.") { Alternatives = new[] { "a clock", "the clock" } },
                    new("I have a spine and pages but no bones or skin. What am I?", "book", "Think about the stated relationship.", "A book has a spine and pages.") { Alternatives = new[] { "a book", "the book" } },
                    new("I have a mouth and a bed, yet I flow instead of speaking or sleeping. What am I?", "river", "Use the stated clue.", "A river has a mouth and bed.") { Alternatives = new[] { "a river", "the river" } },
                    new("I have teeth and a blade, but I cut wood instead of chewing food. What am I?", "saw", "Use the stated clue.", "A saw has a toothed blade.") { Alternatives = new[] { "a saw", "the saw" } },
                    new("What has a neck and shoulders but no head, and is worn over the torso?", "shirt", "Use the stated clue.", "These are parts of a shirt.") { Alternatives = new[] { "a shirt", "the shirt" } },
                    new("What has pedals, handlebars and two wheels, and is powered by a rider?", "bicycle", "Use the stated clue.", "These are characteristic parts of a bicycle.") { Alternatives = new[] { "a bicycle", "the bicycle" } },
                    new("I have a toothed edge and turn with another wheel to transmit motion. What am I?", "gear", "Use the stated clue.", "A gear has teeth that mesh with another gear.") { Alternatives = new[] { "a gear", "the gear" } },
                    new("I have a handle and bristles and can sweep a floor. What am I?", "broom", "Use the stated clue.", "A broom is a sweeping tool.") { Alternatives = new[] { "a broom", "the broom" } },
                    new("I attach to a jacket and slide to join two rows of teeth. What am I?", "zipper", "Use the stated clue.", "A zipper joins two toothed strips."),
                    new("I am a metal finger cap that protects you when sewing. What am I?", "thimble", "Use the stated clue.", "A thimble shields a fingertip."),
                    new("I fasten pages with a metal strip bent underneath. What desk tool am I?", "stapler", "Use the stated clue.", "A stapler bends the legs of a staple."),
                    new("I sit between book pages to mark where you paused. What am I?", "bookmark", "Use the stated clue.", "A bookmark holds a reading position."),
                    new("I have rows of moving beads on rods for counting. What am I?", "abacus", "Use the stated clue.", "An abacus represents numbers with beads."),
                    new("I am a portable clock worn around the wrist. What am I?", "wristwatch", "Use the stated clue.", "A wristwatch straps around the wrist."),
                    new("I shade a window with adjustable horizontal slats. What am I? (two words)", "venetian blind", "Use the stated clue.", "A Venetian blind uses slats."),
                    new("I collect rain above a building and lead it to a downpipe. What am I?", "gutter", "Use the stated clue.", "A gutter runs along the roof edge."),
                    new("I hold a door open with a wedge against the floor. What am I?", "doorstop", "Use the stated clue.", "A doorstop keeps a door open."),
                    new("I press an inked design onto paper when pushed down. What am I?", "rubber stamp", "Use the stated clue.", "A rubber stamp transfers ink."),
                     new("I display a map’s distance in relation to actual distance, using a marked bar. What am I?", "scale bar", "Use the stated clue.", "A scale bar shows the map scale."),
                    new("I hold a stack of loose sheets between two hinged jaws, without piercing the paper. What am I?", "binder clip", "Use the stated clue.", "A binder clip grips paper."),
                     new("I am a movable piece of wood used to hold a door open by wedging beneath it. What am I?", "doorstop", "Use the stated clue.", "A doorstop prevents the door swinging shut."),
                    new("I fit over a finger to protect it when pushing a sewing needle. What am I?", "thimble", "Use the stated clue.", "A thimble protects a finger."),
                     new("What weighted object hangs from a string to establish a vertical line?", "plumb bob", "Think of a builder checking vertical alignment.", "A plumb bob hangs vertically under gravity."),
                    new("What handheld tool uses a blade and a right-angled stock to check 90-degree angles in carpentry?", "try square", "Use the stated clue.", "A try square checks perpendicular edges."),
                     new("I am a small pointed metal tool used to make holes in leather before stitching. What am I?", "awl", "Use the stated clue.", "An awl pierces leather."),
                    new("I am a shallow vessel with a spout for pouring molten metal into a mold. What am I?", "ladle", "Use the stated clue.", "A foundry ladle carries molten metal."),
                    new("I have a thimble on one end of a finger to help push me through fabric. I have an eye for thread. What am I?", "needle", "Use the stated clue.", "A sewing needle has an eye."),
                    new("I mark north, east, south and west on a map. What rose am I? Give both words.", "compass rose", "Use the stated clue.", "A compass rose marks directions."),
                    new("I have a spine, an index and many roads but no traffic. What book am I?", "atlas", "Maps.", "An atlas collects maps."),
                    new("I use mirrors to let a submerged crew see above the waves. What instrument am I?", "periscope", "Think of submarines.", "A periscope redirects light from above the water."),
                    new("I rotate above a roof to show the direction of the wind. Name me in two words.", "weather vane", "A rooster often sits on top.", "A weather vane points into the wind."),
                    new("I keep an hour by letting sand fall through my narrow waist. What am I?", "hourglass", "Two glass bulbs.", "An hourglass measures passing time with sand."),
                    new("What hand saw holds a thin replaceable blade under tension for cutting metal?", "hacksaw", "Apply the stated clue.", "A hacksaw uses a tensioned blade."),
                    new("What musical instrument consists of a row of graduated open pipes blown across the top?", "pan flute", "Apply the stated clue.", "A pan flute uses graduated pipes."),
                    new("What tool has a spiral screw for removing a bottle cork?", "corkscrew", "Apply the stated clue.", "It draws the cork out."),
                    new("What tool uses two fine opposing arms to grasp a splinter?", "tweezers", "Apply the stated clue.", "Tweezers grasp small items."),
                    new("I have a mesh belly and drain cooked pasta. What am I?", "colander", "A perforated bowl.", "A colander strains pasta."),
                    new("I turn yarn into cloth with warp and weft. Name the device.", "loom", "A weaver works here.", "A loom holds the warp."),
                    new("I hold a painting upright on three legs in a studio. What am I?", "easel", "An artist uses me.", "An easel supports a canvas."),
                    new("I have a swinging weight and tick to help musicians practise. What am I?", "metronome", "Keep time.", "A metronome sets tempo."),
                    new("I have a glass bulb and a wick, and burn oil to light a desk. What am I?", "oil lamp", "Two words.", "The wick draws up the oil."),
                    new("I am a small metal cap worn on a finger to push a sewing needle. What am I?", "thimble", "A sewing aid.", "A thimble shields a finger."),
            
                    new("I travel around the world while staying in one corner. What am I?", "stamp", "Think of posted letters.", "A postage stamp stays on an envelope corner while travelling.") { Alternatives = new[] { "a stamp", "postage stamp" } },
                    new("I am tall when new and short when old, and light appears while I shrink. What am I?", "candle", "Think of wax and a flame.", "A candle becomes shorter as it burns.") { Alternatives = new[] { "a candle" } },
                    new("I open what is locked, but I am not a door. What am I?", "key", "Think of a lock.", "A key opens a lock.") { Alternatives = new[] { "a key" } },
                    new("I am full of holes but can still hold water. What am I?", "sponge", "Think of washing.", "A sponge has pores yet retains water.") { Alternatives = new[] { "a sponge" } },
                    new("I have cities but no houses, forests but no trees, and water but no fish. What am I?", "map", "Think of a drawing of a place.", "A map shows cities, forests and water without the real objects.") { Alternatives = new[] { "a map" } },
                    new("I get wetter the more I dry. What am I?", "towel", "Think of a bathroom item.", "A towel absorbs water as it dries something.") { Alternatives = new[] { "a towel" } },
                    new("What has keys but cannot open a single lock?", "keyboard", "Think of typing.", "A keyboard has keys but opens no locks.") { Alternatives = new[] { "a keyboard" } },
                    new("What has hands but cannot clap?", "clock", "Think of telling time.", "A clock has hands but cannot clap.") { Alternatives = new[] { "a clock" } },
                    new("I have a tail and a head but no body. What am I?", "coin", "Think of currency.", "A coin has a head and a tail.") { Alternatives = new[] { "a coin" } },
                    new("I fly without wings and cry without eyes. What am I?", "cloud", "Think of the sky.", "Clouds drift in the air and release rain.") { Alternatives = new[] { "a cloud" } },
                    new("I have a bed but never sleep, and I run through the hills without feet. What am I?", "river", "Think of flowing water.", "A river has a bed and flows through the landscape.") { Alternatives = new[] { "a river" } },
                    new("What has many keys but cannot open a single lock?", "piano", "Think of a musical instrument.", "A piano has many keys but no lock.") { Alternatives = new[] { "a piano" } },
                    new("What has hands but cannot clap? What am I?", "clock", "Think of a timekeeper.", "A clock has hands but cannot clap.") { Alternatives = new[] { "a clock" } },
                    new("What has a head and a tail but no body? What am I?", "coin", "Think of money.", "A coin has a head and a tail but no body.") { Alternatives = new[] { "a coin" } },
                    new("What has to be broken before you can use it? What am I?", "egg", "Think of breakfast.", "An egg must be broken before it can be used.") { Alternatives = new[] { "an egg" } },
                    new("What gets wetter the more it dries? What am I?", "towel", "Think of drying after a wash.", "A towel absorbs water and becomes wetter as it dries things.") { Alternatives = new[] { "a towel" } },
                    new("What has four legs in the morning, two in the afternoon, and three in the evening? What am I?", "human", "Think of a person's life from infancy to old age.", "A person crawls as a baby, walks as an adult and uses a cane in old age.") { Alternatives = new[] { "a human", "a person" } },
                    new("What has a head and a tail but no body?", "coin", "Think of money.", "A coin has a head side and a tail side.") { Alternatives = new[] { "a coin" } },
                    new("I have lettered keys but no locks, and I help you type. What am I?", "keyboard", "Think of typing.", "A keyboard has lettered keys and no lock."),
                    new("I have a face and two hands but no arms, and I show the time. What am I?", "clock", "Think of telling time.", "A clock has a face and hands that show time."),
                    new("I have pages and a cover, and I hold notes for class. What am I?", "notebook", "Think of writing notes.", "A notebook has pages and a cover."),
                    new("I mark a place in a book and can be made of ribbon or paper. What am I?", "bookmark", "Think of saving a page.", "A bookmark marks a place in a book."),
                    new("I have a screen and a keyboard, but I cannot see or type by myself. What am I?", "laptop", "Think of a portable computer.", "A laptop has a screen and keyboard for a user."),
                    new("I have four legs but cannot walk, and I hold your books upright. What am I?", "bookshelf", "Think of storing books.", "A bookshelf holds books upright."),
                    new("I have pages but no voice, and I hold your notes and sketches. What am I?", "notebook", "Think of writing notes.", "A notebook has pages for notes and sketches."),
                    new("I measure time with hands but have no arms. What am I?", "clock", "Think of a wall or desk timepiece.", "A clock shows time with hands.")
                });
            case 22:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Which word is closest in meaning to 'tenacious'?", "persistent", "Think of not giving up.", "Tenacious means persistent.") { Choices = new[] { "persistent", "fragile", "generous", "hesitant" } },
                    new("Which word is closest in meaning to 'eloquent'?", "articulate", "Think of clear speech.", "Eloquent means articulate in speech or writing.") { Choices = new[] { "articulate", "silent", "clumsy", "hostile" } },
                    new("Which word is closest in meaning to 'tranquil'?", "calm", "Think of stillness.", "Tranquil means calm or peaceful.") { Choices = new[] { "calm", "noisy", "fragile", "swift" } },
                    new("Which word is closest in meaning to 'brief'?", "short", "Think of duration.", "Brief means short in duration.") { Choices = new[] { "short", "bright", "lengthy", "heavy" } },
                    new("Which word is closest in meaning to 'enormous'?", "huge", "Think of size.", "Enormous means very large.") { Choices = new[] { "huge", "tiny", "narrow", "hollow" } },
                    new("Which word is closest in meaning to 'reluctant'?", "hesitant", "Think of willingness.", "Reluctant means unwilling or hesitant.") { Choices = new[] { "hesitant", "eager", "certain", "joyful" } },
                    new("Which word is closest in meaning to 'vivid'?", "bright", "Think of strong colour.", "Vivid can mean bright.") { Choices = new[] { "bright", "dull", "silent", "weak" } },
                    new("Which word is closest in meaning to 'sturdy'?", "strong", "Think of resistance to damage.", "Sturdy means strong.") { Choices = new[] { "strong", "fragile", "tiny", "empty" } },
                    new("Which word is closest in meaning to 'swift'?", "fast", "Think of speed.", "Swift means fast.") { Choices = new[] { "fast", "slow", "soft", "deep" } },
                    new("Which word is closest in meaning to 'fragile'?", "delicate", "Think of something easily broken.", "Fragile means delicate.") { Choices = new[] { "delicate", "sturdy", "heavy", "loud" } },
                    new("Which word is closest in meaning to 'silent'?", "quiet", "Think of sound.", "Silent means quiet.") { Choices = new[] { "quiet", "loud", "swift", "deep" } },
                    new("Which word is closest in meaning to 'drowsy'?", "sleepy", "Think of rest.", "Drowsy means sleepy.") { Choices = new[] { "sleepy", "alert", "angry", "bright" } },
                    new("Which word is closest in meaning to 'meticulous'?", "careful", "Think of attention to detail.", "Meticulous means very careful.") { Choices = new[] { "careful", "reckless", "silent", "brief" } },
                    new("Which word is closest in meaning to 'resilient'?", "adaptable", "Think of recovery.", "Resilient things adapt and recover.") { Choices = new[] { "adaptable", "brittle", "invisible", "stationary" } },
                    new("Which word is closest in meaning to 'lucid'?", "clear", "Think of understandable expression.", "Lucid means clear.") { Choices = new[] { "clear", "muddy", "silent", "heavy" } },
                    new("Which word is closest in meaning to 'diligent'?", "industrious", "Think of careful work.", "Diligent means industrious.") { Choices = new[] { "industrious", "lazy", "fragile", "brief" } },
                    new("Which word is closest in meaning to 'prudent'?", "wise", "Think of good judgment.", "Prudent means wise and cautious.") { Choices = new[] { "wise", "reckless", "loud", "tiny" } },
                    new("Which word is closest in meaning to 'obsolete'?", "outdated", "Think of age.", "Obsolete means no longer current.") { Choices = new[] { "outdated", "new", "bright", "strong" } },
                    new("Which word is closest in meaning to 'ample'?", "plentiful", "Think of enough supply.", "Ample means plentiful.") { Choices = new[] { "plentiful", "scarce", "quiet", "narrow" } },
                    new("Which word is closest in meaning to 'weary'?", "tired", "Think of fatigue.", "Weary means tired.") { Choices = new[] { "tired", "eager", "awake", "swift" } },
                    new("Which word is closest in meaning to 'serene'?", "calm", "Consider the clue carefully.", "Answer: calm.") { Choices = new[] { "calm", "noisy", "rough", "swift" } },
                    new("Which word is closest in meaning to 'nimble'?", "agile", "Consider the clue carefully.", "Answer: agile.") { Choices = new[] { "agile", "heavy", "late", "dull" } },
                    new("Which word best matches 'assiduous'?", "diligent", "Think about the stated relationship.", "Assiduous means diligent and persistent.") { Choices = new[] { "diligent", "careless", "sleepy", "fragile" } },
                    new("Which word best matches 'laconic'?", "terse", "Think about the stated relationship.", "Laconic means using few words.") { Choices = new[] { "terse", "verbose", "noisy", "generous" } },
                    new("Which word is closest in meaning to 'benevolent'?", "kind", "Use the stated clue.", "Benevolent means well-meaning or kind.") { Choices = new[] { "kind", "cruel", "weary", "rigid" } },
                    new("Which word is closest in meaning to 'impartial'?", "unbiased", "Use the stated clue.", "Impartial means not favoring one side.") { Choices = new[] { "unbiased", "hostile", "careless", "fragile" } },
                    new("Which word is closest in meaning to 'meticulous'?", "thorough", "Use the stated clue.", "Meticulous means attentive to detail.") { Choices = new[] { "thorough", "reckless", "hasty", "vague" } },
                    new("Which word is closest in meaning to 'frugal'?", "economical", "Use the stated clue.", "Frugal means economical with resources.") { Choices = new[] { "economical", "lavish", "hostile", "reckless" } },
                    new("Which word most closely matches 'taciturn'?", "reticent", "Use the stated clue.", "Both describe someone inclined to speak little.") { Choices = new[] { "reticent", "talkative", "noisy", "verbose" } },
                    new("Which word most closely matches 'arduous'?", "strenuous", "Use the stated clue.", "Both mean requiring substantial effort.") { Choices = new[] { "strenuous", "effortless", "trivial", "relaxing" } },
                    new("Which word means pellucid when describing water?", "clear", "Use the stated clue.", "Light passes through it.") { Choices = new[] { "clear", "murky", "opaque", "cloudy" } },
                    new("Which word means perfunctory?", "cursory", "Use the stated clue.", "Both suggest little care.") { Choices = new[] { "cursory", "exhaustive", "thorough", "painstaking" } },
                    new("Which word means succinct?", "concise", "Use the stated clue.", "Both describe brief expression.") { Choices = new[] { "concise", "lengthy", "rambling", "verbose" } },
                    new("Which word means meticulous?", "thorough", "Use the stated clue.", "Both suggest close attention.") { Choices = new[] { "thorough", "hasty", "careless", "casual" } },
                    new("Which word means loquacious?", "talkative", "Use the stated clue.", "Both suggest speaking at length.") { Choices = new[] { "talkative", "quiet", "reserved", "silent" } },
                    new("Which word means frugal?", "thrifty", "Use the stated clue.", "Both suggest economy.") { Choices = new[] { "thrifty", "wasteful", "lavish", "extravagant" } },
                    new("Which word means terse?", "brief", "Use the stated clue.", "Terse writing uses few words.") { Choices = new[] { "brief", "lengthy", "verbose", "rambling" } },
                    new("Which word means furtive?", "secretive", "Use the stated clue.", "A furtive act avoids attention.") { Choices = new[] { "secretive", "obvious", "open", "public" } },
                    new("Which word is closest in meaning to cautious?", "careful", "Use the stated clue.", "Cautious people take care.") { Choices = new[] { "careful", "careless", "hasty", "vague" } },
                    new("Which word is closest in meaning to frugal?", "thrifty", "Use the stated clue.", "Frugal means economical.") { Choices = new[] { "thrifty", "lavish", "wasteful", "reckless" } },
                     new("Which word is closest in meaning to reticent?", "reserved", "Use the stated clue.", "Reticent people are reserved in speech.") { Choices = new[] { "reserved", "talkative", "loud", "eager" } },
                    new("Which word is closest in meaning to tenacious?", "persistent", "Use the stated clue.", "A tenacious person persists in an effort.") { Choices = new[] { "persistent", "indifferent", "fragile", "fleeting" } },
                     new("Which word is closest in meaning to abstemious?", "temperate", "Use the stated clue.", "Abstemious means moderate in consumption.") { Choices = new[] { "temperate", "gluttonous", "extravagant", "reckless" } },
                    new("Which word is closest in meaning to punctilious?", "meticulous", "Use the stated clue.", "Punctilious means attentive to exact details.") { Choices = new[] { "meticulous", "careless", "hasty", "indifferent" } },
                     new("Which word is closest in meaning to pellucid?", "transparent", "Use the stated clue.", "Pellucid means clear or transparent.") { Choices = new[] { "transparent", "opaque", "murky", "coarse" } },
                    new("Which word is closest in meaning to indefatigable?", "untiring", "Use the stated clue.", "Indefatigable means not easily tired.") { Choices = new[] { "untiring", "lethargic", "fragile", "forgetful" } },
                     new("Which word is closest in meaning to parsimonious?", "stingy", "Use the stated clue.", "Parsimonious means excessively frugal.") { Choices = new[] { "stingy", "generous", "brisk", "patient" } },
                    new("Which word is closest in meaning to placid?", "calm", "Use the stated clue.", "Placid means peaceful or calm.") { Choices = new[] { "calm", "furious", "noisy", "urgent" } },
                    new("Which means pellucid when describing prose?", "clear", "Use the stated clue.", "The meaning comes through clearly.") { Choices = new[] { "clear", "murky", "obscure", "confused" } },
                    new("Which means assiduous?", "diligent", "Use the stated clue.", "Both describe sustained care.") { Choices = new[] { "diligent", "lazy", "idle", "careless" } },
                    new("Closest meaning of gregarious?", "sociable", "Enjoying company.", "Gregarious people enjoy gatherings.") { Choices = new[] { "sociable", "aloof", "silent" } },
                    new("Closest meaning of pliable?", "flexible", "Think of bending.", "Pliable materials bend easily.") { Choices = new[] { "flexible", "rigid", "fragile" } },
                    new("Closest meaning of meticulous?", "painstaking", "Careful attention.", "Meticulous work takes care with small details.") { Choices = new[] { "painstaking", "hasty", "untidy" } },
                    new("Closest meaning of luminous?", "glowing", "Light.", "Luminous objects give off light.") { Choices = new[] { "glowing", "brittle", "massive" } },
                    new("Which word is closest in meaning to parsimonious?", "miserly", "Apply the stated clue.", "Both describe reluctance to spend.") { Choices = new[] { "miserly", "lavish", "noisy", "swift" } },
                    new("Which word is closest in meaning to lucid?", "intelligible", "Apply the stated clue.", "Both mean clear and understandable.") { Choices = new[] { "intelligible", "opaque", "sleepy", "fragile" } },
                    new("Which word is closest in meaning to tenacious?", "resolute", "Apply the stated clue.", "Both describe holding firmly to a purpose.") { Choices = new[] { "resolute", "indifferent", "careless", "timid" } },
                    new("Which word is closest in meaning to ephemeral?", "transient", "Apply the stated clue.", "Both mean short-lived.") { Choices = new[] { "transient", "perpetual", "heavy", "visible" } },
                    new("Closest meaning of taciturn?", "reserved", "Says little.", "Taciturn means habitually quiet.") { Choices = new[] { "reserved", "restless", "chatty" } },
                    new("Closest meaning of pellucid water?", "clear", "You see through it.", "Pellucid means transparent.") { Choices = new[] { "clear", "cloudy", "salty" } },
                    new("Which means unusually generous in victory?", "magnanimous", "Grace to opponents.", "Magnanimous implies generosity.") { Choices = new[] { "magnanimous", "spiteful", "indifferent" } },
                    new("What does a terse note sound like?", "brief", "Few words.", "Terse means concise.") { Choices = new[] { "brief", "wordy", "endless" } },
                    new("Which means easily broken into pieces?", "friable", "Crumbles.", "Friable material crumbles readily.") { Choices = new[] { "friable", "elastic", "liquid" } },
                    new("Which means unusually talkative?", "loquacious", "Think speech.", "Loquacious people talk a lot.") { Choices = new[] { "loquacious", "taciturn", "solitary" } },
            
                    new("Which word is closest in meaning to 'arduous'?", "difficult", "Think of effort.", "Arduous means difficult or demanding.") { Choices = new[] { "difficult", "effortless", "brief", "silent" } },
                    new("Which word is closest in meaning to 'obstinate'?", "stubborn", "Think of refusing to change.", "Obstinate means stubborn.") { Choices = new[] { "stubborn", "flexible", "generous", "brief" } },
                    new("Which word is closest in meaning to 'frugal'?", "thrifty", "Think of careful spending.", "Frugal means thrifty.") { Choices = new[] { "thrifty", "lavish", "reckless", "noisy" } },
                    new("Which word is closest in meaning to 'rapid'?", "fast", "Think of speed.", "Rapid means fast.") { Choices = new[] { "fast", "slow", "fragile", "narrow" } },
                    new("Which word is closest in meaning to 'candid'?", "honest", "Think of speaking openly.", "Candid means honest and direct.") { Choices = new[] { "honest", "hidden", "cheerful", "slow" } },
                    new("Which word is closest in meaning to 'astute'?", "shrewd", "Think of quick judgement.", "Astute means shrewd and perceptive.") { Choices = new[] { "shrewd", "careless", "noisy", "timid" } },
                    new("Which word is closest in meaning to 'brisk'?", "lively", "Think of quick energy.", "Brisk means lively and quick.") { Choices = new[] { "lively", "slow", "heavy", "muted" } },
                    new("Which word is closest in meaning to 'concise'?", "brief", "Think of short wording.", "Concise means brief.") { Choices = new[] { "brief", "lengthy", "noisy", "narrow" } },
                    new("Which word is closest in meaning to 'exuberant'?", "enthusiastic", "Think of high energy.", "Exuberant means lively and enthusiastic.") { Choices = new[] { "enthusiastic", "apathetic", "gloomy", "slow" } },
                    new("Which word is closest in meaning to 'verbose'?", "wordy", "Think of too many words.", "Verbose means wordy.") { Choices = new[] { "wordy", "brief", "silent", "narrow" } },
                    new("Which word is closest in meaning to 'clandestine'?", "secret", "Think of something kept hidden.", "Clandestine means secret or concealed.") { Choices = new[] { "secret", "public", "cheerful", "brief" } },
                    new("Which word is closest in meaning to 'ubiquitous'?", "widespread", "Think of being everywhere.", "Ubiquitous means present everywhere.") { Choices = new[] { "widespread", "rare", "tiny", "fragile" } },
                    new("Which word is closest in meaning to 'candid'?", "honest", "Think of being open and truthful.", "Candid means honest and direct.") { Choices = new[] { "honest", "hidden", "angry", "slow" } },
                    new("Which word is closest in meaning to 'scarce'?", "rare", "Think of something in short supply.", "Scarce means rare or limited.") { Choices = new[] { "rare", "plenty", "heavy", "bright" } },
                    new("Which word is closest in meaning to 'brisk'?", "quick", "Think of a lively pace.", "Brisk means quick and energetic.") { Choices = new[] { "quick", "slow", "heavy", "soft" } },
                    new("Which word is closest in meaning to 'weary'?", "tired", "Think of needing rest.", "Weary means tired.") { Choices = new[] { "tired", "alert", "cheerful", "swift" } },
                    new("Which word is closest in meaning to 'pragmatic'?", "practical", "Think of dealing with things as they are.", "Pragmatic means practical rather than theoretical.") { Choices = new[] { "practical", "hidden", "brittle", "dreamy" } },
                    new("Which word is closest in meaning to 'ephemeral'?", "short-lived", "Think of something lasting a very short time.", "Ephemeral means lasting for a very short time.") { Choices = new[] { "short-lived", "endless", "solid", "noisy" } },
                    new("Which word is closest in meaning to 'laconic'?", "brief", "Think of using few words.", "Laconic means brief in speech.") { Choices = new[] { "brief", "lengthy", "angry", "cheerful" } },
                    new("Which word is closest in meaning to 'garrulous'?", "talkative", "Think of talking a lot.", "Garrulous means very talkative.") { Choices = new[] { "talkative", "silent", "generous", "careful" } },
                    new("Which word is closest in meaning to 'obdurate'?", "unyielding", "Think of refusing to change.", "Obdurate means stubborn or unyielding.") { Choices = new[] { "unyielding", "flexible", "cheerful", "hesitant" } },
                    new("Which word means brief and clear?", "succinct", "Think of using few words.", "Succinct means brief and clear.") { Choices = new[] { "succinct", "rambling", "vague", "ornate" } },
                    new("Which word means very careful about detail?", "meticulous", "Think of close attention.", "Meticulous means very careful about detail.") { Choices = new[] { "meticulous", "reckless", "casual", "swift" } },
                    new("Which word means able to recover quickly?", "resilient", "Think of bouncing back.", "Resilient means able to recover quickly.") { Choices = new[] { "resilient", "fragile", "rigid", "silent" } },
                    new("Which word means very tired?", "weary", "Think of needing rest.", "Weary means very tired.") { Choices = new[] { "weary", "brisk", "cheerful", "alert" } },
                    new("Which word means happening at the same time?", "simultaneous", "Think of events at one moment.", "Simultaneous means happening at the same time.") { Choices = new[] { "simultaneous", "sequential", "solitary", "spacious" } }
                }));
            case 23:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Which is the opposite of 'meticulous'?", "careless", "Think of attention to detail.", "Careless contrasts with meticulous.") { Choices = new[] { "careless", "precise", "thorough", "cautious" } },
                    new("Which is the opposite of 'candid'?", "evasive", "Think of honesty.", "Evasive contrasts with candid.") { Choices = new[] { "evasive", "honest", "open", "direct" } },
                    new("Which is the opposite of 'scarce'?", "abundant", "Think of supply.", "Abundant means plentiful.") { Choices = new[] { "abundant", "rare", "limited", "missing" } },
                    new("Which is the opposite of 'opaque'?", "transparent", "Think of light passing through.", "Transparent materials let light pass through clearly.") { Choices = new[] { "transparent", "solid", "cloudy", "dark" } },
                    new("Which is the opposite of 'expand'?", "contract", "Think of size decreasing.", "Contract means become smaller.") { Choices = new[] { "contract", "stretch", "extend", "unfold" } },
                    new("Which is the opposite of 'temporary'?", "permanent", "Think of duration.", "Permanent means intended to last indefinitely.") { Choices = new[] { "permanent", "brief", "fleeting", "momentary" } },
                    new("Which is the opposite of 'rigid'?", "flexible", "Think of bending.", "Flexible means able to bend.") { Choices = new[] { "flexible", "stiff", "solid", "fixed" } },
                    new("Which is the opposite of 'ancient'?", "modern", "Think of age.", "Modern contrasts with ancient.") { Choices = new[] { "modern", "old", "historic", "aged" } },
                    new("Which is the opposite of 'generous'?", "stingy", "Think of unwillingness to give.", "Stingy contrasts with generous.") { Choices = new[] { "stingy", "kind", "giving", "helpful" } },
                    new("Which is the opposite of 'shallow'?", "deep", "Think of depth.", "Deep is the opposite of shallow.") { Choices = new[] { "deep", "flat", "wide", "thin" } },
                    new("Which is the opposite of 'arrival'?", "departure", "Think of leaving.", "Departure is the opposite of arrival.") { Choices = new[] { "departure", "entrance", "visit", "meeting" } },
                    new("Which is the opposite of 'visible'?", "invisible", "Think of being seen.", "Invisible means not visible.") { Choices = new[] { "invisible", "bright", "clear", "obvious" } },
                    new("Which is the opposite of 'frequent'?", "rare", "Think of how often.", "Rare means infrequent.") { Choices = new[] { "rare", "regular", "common", "repeated" } },
                    new("Which is the opposite of 'include'?", "exclude", "Think of membership.", "Exclude means leave out.") { Choices = new[] { "exclude", "contain", "embrace", "admit" } },
                    new("Which is the opposite of 'hostile'?", "friendly", "Think of attitude.", "Friendly contrasts with hostile.") { Choices = new[] { "friendly", "angry", "unwelcoming", "aggressive" } },
                    new("Which is the opposite of 'conceal'?", "reveal", "Think of making visible.", "Reveal means make known.") { Choices = new[] { "reveal", "hide", "cover", "bury" } },
                    new("Which is the opposite of 'victory'?", "defeat", "Think of a contest.", "Defeat contrasts with victory.") { Choices = new[] { "defeat", "success", "triumph", "win" } },
                    new("Which is the opposite of 'maximum'?", "minimum", "Think of bounds.", "Minimum is the smallest.") { Choices = new[] { "minimum", "greatest", "highest", "largest" } },
                    new("Which is the opposite of 'assemble'?", "dismantle", "Think of taking apart.", "Dismantle means take apart.") { Choices = new[] { "dismantle", "build", "join", "combine" } },
                    new("Which is the opposite of 'ascent'?", "descent", "Think of direction.", "Descent means going down.") { Choices = new[] { "descent", "rise", "climb", "elevation" } },

                    new("A flexible material bends readily. What is the opposite of flexible here?", "rigid", "Consider the meaning.", "Answer: rigid.") { Choices = new[] { "rigid", "supple", "pliable", "elastic" } },
                    new("A room may be occupied or ___. Which word contrasts with occupied?", "vacant", "Consider the meaning.", "Answer: vacant.") { Choices = new[] { "vacant", "crowded", "busy", "filled" } },
                    new("Which contrasts with 'parsimonious' in spending?", "generous", "Think about the stated relationship.", "Parsimonious means excessively unwilling to spend.") { Choices = new[] { "generous", "stingy", "frugal", "miserly" } },
                    new("Which is the opposite of 'dormant' in a volcano?", "active", "Think about the stated relationship.", "Dormant contrasts with active.") { Choices = new[] { "active", "sleeping", "inactive", "latent" } },
                    new("Which is the opposite of 'concave'?", "convex", "Use the stated clue.", "Concave curves inward; convex outward.") { Choices = new[] { "convex", "hollow", "sunken", "recessed" } },
                    new("Which is the opposite of 'explicit'?", "implicit", "Use the stated clue.", "Implicit means implied rather than directly stated.") { Choices = new[] { "implicit", "direct", "plain", "express" } },
                    new("Which is the opposite of 'nocturnal' in animal activity?", "diurnal", "Use the stated clue.", "Diurnal animals are active in daylight.") { Choices = new[] { "diurnal", "nightly", "dark", "crepuscular" } },
                    new("Which is the opposite of 'sporadic'?", "regular", "Use the stated clue.", "Regular events recur predictably.") { Choices = new[] { "regular", "occasional", "erratic", "random" } },
                    new("Which word is the opposite of 'scarce'?", "plentiful", "Use the stated clue.", "Plentiful means available in abundance.") { Choices = new[] { "plentiful", "rare", "limited", "insufficient" } },
                    new("Which is the opposite of brittle in a materials test?", "ductile", "Use the stated clue.", "Ductile materials deform before breaking.") { Choices = new[] { "ductile", "fragile", "friable", "breakable" } },
                    new("Which is the opposite of dormant?", "active", "Use the stated clue.", "Dormant means inactive.") { Choices = new[] { "active", "idle", "asleep", "resting" } },
                    new("Which word is the opposite of 'voluntary'?", "compulsory", "Use the stated clue.", "Compulsory means required rather than chosen.") { Choices = new[] { "compulsory", "optional", "willing", "elective" } },
                    new("Which is the opposite of ephemeral?", "permanent", "Use the stated clue.", "Ephemeral things last briefly.") { Choices = new[] { "permanent", "brief", "fleeting", "temporary" } },
                    new("Which is the opposite of unanimous in a vote?", "divided", "Use the stated clue.", "A divided vote includes disagreement.") { Choices = new[] { "divided", "united", "agreed", "undivided" } },
                    new("Which is the opposite of opaque to light?", "transparent", "Use the stated clue.", "Light passes through a transparent object.") { Choices = new[] { "transparent", "cloudy", "murky", "impenetrable" } },
                    new("Which is the opposite of meticulous?", "careless", "Use the stated clue.", "Careless work lacks attention to detail.") { Choices = new[] { "careless", "precise", "thorough", "painstaking" } },
                    new("Which word contrasts with scarce?", "abundant", "Use the stated clue.", "Abundance implies plenty.") { Choices = new[] { "abundant", "rare", "limited", "insufficient" } },
                    new("Which is the opposite of reversible?", "irreversible", "Use the stated clue.", "It cannot be reversed.") { Choices = new[] { "irreversible", "undoable", "temporary", "changeable" } },
                    new("Which is the opposite of secretive in public decision making?", "transparent", "Use the stated clue.", "Transparent decisions are made openly.") { Choices = new[] { "transparent", "cloudy", "obscure", "solid" } },
                    new("Which is the opposite of obsolete?", "current", "Use the stated clue.", "Obsolete things are no longer current.") { Choices = new[] { "current", "outdated", "antiquated", "superseded" } },
                     new("Which is the opposite of abundant?", "scarce", "Use the stated clue.", "Scarce means in short supply.") { Choices = new[] { "scarce", "plentiful", "copious", "ample" } },
                    new("Which is the opposite of transient?", "lasting", "Use the stated clue.", "Something lasting is not transient.") { Choices = new[] { "lasting", "fleeting", "brief", "momentary" } },
                     new("Which is the opposite of transient?", "permanent", "Use the stated clue.", "Permanent means enduring.") { Choices = new[] { "permanent", "fleeting", "brief", "temporary" } },
                    new("Which is the opposite of parsimonious?", "generous", "Use the stated clue.", "Parsimonious means excessively sparing.") { Choices = new[] { "generous", "stingy", "miserly", "frugal" } },
                     new("Which is the opposite of lucid?", "obscure", "Use the stated clue.", "Lucid means clear; obscure means unclear.") { Choices = new[] { "obscure", "clear", "intelligible", "coherent" } },
                    new("Which is the opposite of benevolent?", "malevolent", "Use the stated clue.", "Malevolent means wishing harm rather than good.") { Choices = new[] { "malevolent", "kind", "charitable", "generous" } },
                     new("Which is the opposite of garrulous?", "taciturn", "Use the stated clue.", "Garrulous means talkative.") { Choices = new[] { "taciturn", "chatty", "verbose", "loquacious" } },
                    new("Which is the opposite of malleable?", "rigid", "Use the stated clue.", "Malleable means easily shaped.") { Choices = new[] { "rigid", "pliable", "flexible", "ductile" } },
                    new("Which contrasts with ebullient?", "subdued", "Use the stated clue.", "Ebullience is lively enthusiasm.") { Choices = new[] { "subdued", "joyful", "animated", "excited" } },
                    new("Which contrasts with taciturn?", "chatty", "Use the stated clue.", "A taciturn person says little.") { Choices = new[] { "chatty", "silent", "quiet", "reserved" } },
                    new("Opposite of convex in lens shapes?", "concave", "Think of a hollow.", "Concave surfaces curve inward.") { Choices = new[] { "concave", "rounded", "opaque" } },
                    new("Opposite of dormant for a volcano currently erupting?", "active", "Look for present activity.", "An erupting volcano is active.") { Choices = new[] { "active", "asleep", "extinct" } },
                    new("Which word contrasts with jagged edges?", "smooth", "Think of polished wood.", "Smooth edges have no rough points.") { Choices = new[] { "smooth", "notched", "serrated" } },
                    new("Which word contrasts with an ephemeral event?", "lasting", "Duration matters.", "Ephemeral means short-lived.") { Choices = new[] { "lasting", "brief", "fleeting" } },
                    new("Which word is the opposite of candid?", "evasive", "Apply the stated clue.", "Candid means frank; evasive avoids direct answers.") { Choices = new[] { "evasive", "frank", "direct", "honest" } },
                    new("Which word is the opposite of pliant?", "inflexible", "Apply the stated clue.", "A pliant object bends readily.") { Choices = new[] { "inflexible", "supple", "bendable", "elastic" } },
                    new("Which word is the opposite of benevolent?", "malicious", "Apply the stated clue.", "Benevolence is goodwill, malice is ill will.") { Choices = new[] { "malicious", "kindly", "helpful", "charitable" } },
                    new("Which word is the opposite of audible?", "inaudible", "Apply the stated clue.", "Inaudible means unable to be heard.") { Choices = new[] { "inaudible", "loud", "clear", "resonant" } },
                    new("Opposite of a brittle stem in terms of bending?", "flexible", "It bends easily.", "Flexible stems bend without breaking.") { Choices = new[] { "flexible", "fragile", "dry" } },
                    new("Opposite of an opaque pane?", "transparent", "Look through it.", "Transparent panes let you see through.") { Choices = new[] { "transparent", "frosted", "milky" } },
                    new("Opposite of a dormant volcano in terms of present activity?", "active", "Erupting now.", "Active contrasts with dormant.") { Choices = new[] { "active", "sleeping", "quiet" } },
                    new("Which contrasts with sparse vegetation?", "dense", "Many plants.", "Dense vegetation grows close together.") { Choices = new[] { "dense", "scant", "thin" } },
                    new("Opposite of a supple leather strap in flexibility?", "stiff", "Cannot bend.", "Stiff means rigid.") { Choices = new[] { "stiff", "limber", "pliable" } },
                    new("Opposite of a lavish budget in size?", "meagre", "Very little.", "Meagre implies scant resources.") { Choices = new[] { "meagre", "ample", "generous" } },
            
                    new("Which is the opposite of 'vacant'?", "occupied", "Think of an empty seat.", "Occupied contrasts with vacant.") { Choices = new[] { "occupied", "empty", "open", "spare" } },
                    new("Which is the opposite of 'humble'?", "arrogant", "Think of pride.", "Arrogant contrasts with humble.") { Choices = new[] { "arrogant", "modest", "quiet", "timid" } },
                    new("Which is the opposite of 'scatter'?", "gather", "Think of bringing together.", "Gather contrasts with scatter.") { Choices = new[] { "gather", "spread", "throw", "divide" } },
                    new("Which is the opposite of 'brittle'?", "flexible", "Think of bending without breaking.", "Flexible contrasts with brittle.") { Choices = new[] { "flexible", "fragile", "rigid", "crisp" } },
                    new("Which is the opposite of 'praise'?", "criticize", "Think of negative feedback.", "Criticize contrasts with praise.") { Choices = new[] { "criticize", "applaud", "compliment", "approve" } },
                    new("Which is the opposite of 'tighten'?", "loosen", "Think of making less tight.", "Loosen contrasts with tighten.") { Choices = new[] { "loosen", "fasten", "secure", "narrow" } },
                    new("Which is the opposite of 'transparent'?", "opaque", "Think of blocking light.", "Opaque contrasts with transparent.") { Choices = new[] { "opaque", "clear", "glassy", "bright" } },
                    new("Which is the opposite of 'humble'?", "proud", "Think of feeling superior.", "Proud contrasts with humble.") { Choices = new[] { "proud", "modest", "quiet", "gentle" } },
                    new("Which is the opposite of 'permit'?", "forbid", "Think of refusing permission.", "Forbid contrasts with permit.") { Choices = new[] { "forbid", "allow", "approve", "welcome" } },
                    new("Which is the opposite of 'cautious'?", "reckless", "Think of ignoring risk.", "Reckless contrasts with cautious.") { Choices = new[] { "reckless", "careful", "wary", "guarded" } },
                    new("Which is the opposite of 'depart'?", "arrive", "Think of reaching a place.", "Arrive contrasts with depart.") { Choices = new[] { "arrive", "leave", "go", "exit" } },
                    new("Which is the opposite of 'turbulent'?", "calm", "Think of still air or water.", "Calm contrasts with turbulent.") { Choices = new[] { "calm", "stormy", "noisy", "rough" } },
                    new("Which is the opposite of 'expand'?", "contract", "Think of becoming smaller.", "Contract contrasts with expand.") { Choices = new[] { "contract", "grow", "stretch", "widen" } },
                    new("Which is the opposite of 'humble'?", "arrogant", "Think of someone who boasts.", "Arrogant contrasts with humble.") { Choices = new[] { "arrogant", "modest", "quiet", "gentle" } },
                    new("Which is the opposite of 'scarce'?", "plentiful", "Think of a large supply.", "Plentiful contrasts with scarce.") { Choices = new[] { "plentiful", "rare", "limited", "empty" } },
                    new("Which is the opposite of 'ancient'?", "modern", "Think of recent times.", "Modern contrasts with ancient.") { Choices = new[] { "modern", "old", "historic", "aged" } },
                    new("Which is the opposite of 'frugal'?", "wasteful", "Think about careful use of resources.", "Wasteful contrasts with frugal, which means economical.") { Choices = new[] { "wasteful", "thrifty", "careful", "saving" } },
                    new("Which is the opposite of 'courageous'?", "cowardly", "Think about facing danger.", "Cowardly contrasts with courageous.") { Choices = new[] { "cowardly", "brave", "bold", "fearless" } },
                    new("Which is the opposite of 'lenient'?", "strict", "Think about enforcing rules.", "Strict contrasts with lenient.") { Choices = new[] { "strict", "gentle", "kind", "patient" } },
                    new("Which is the opposite of 'verbose'?", "concise", "Think about using few words.", "Concise contrasts with verbose.") { Choices = new[] { "concise", "wordy", "lengthy", "rambling" } },
                    new("Which is the opposite of 'loquacious'?", "taciturn", "Think of using few words.", "Taciturn contrasts with loquacious.") { Choices = new[] { "taciturn", "talkative", "verbose", "outgoing" } },
                    new("Which is the opposite of 'prodigal'?", "frugal", "Think of spending carefully.", "Frugal contrasts with prodigal.") { Choices = new[] { "frugal", "wasteful", "generous", "extravagant" } },
                    new("Which is the opposite of 'abundant'?", "scarce", "Think of supply.", "Scarce contrasts with abundant.") { Choices = new[] { "scarce", "plentiful", "generous", "wide" } },
                    new("Which is the opposite of 'persistent'?", "yielding", "Think of giving way.", "Yielding contrasts with persistent.") { Choices = new[] { "yielding", "steady", "stubborn", "eager" } },
                    new("Which is the opposite of 'voluntary'?", "compulsory", "Think of something required.", "Compulsory contrasts with voluntary.") { Choices = new[] { "compulsory", "optional", "free", "casual" } },
                    new("Which is the opposite of 'artificial'?", "natural", "Think of something from nature.", "Natural contrasts with artificial.") { Choices = new[] { "natural", "fake", "plastic", "copied" } }
                }));
            case 24:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Teacher is to classroom as surgeon is to what?", "operating room", "Where the work happens.", "A teacher works in a classroom and a surgeon works in an operating room.") { Choices = new[] { "operating room", "library", "studio", "courtroom" } },
                    new("Library is to books as orchard is to what?", "trees", "What grows there.", "A library holds books and an orchard holds trees.") { Choices = new[] { "trees", "shelves", "farmers", "harvest" } },
                    new("Bird is to nest as bee is to what?", "hive", "Think of a home.", "A bee lives in a hive.") { Choices = new[] { "hive", "web", "den", "burrow" } },
                    new("Author is to novel as composer is to what?", "symphony", "Think of created works.", "A composer writes music, including symphonies.") { Choices = new[] { "symphony", "canvas", "sculpture", "recipe" } },
                    new("Glove is to hand as sock is to what?", "foot", "What does the garment cover?", "A sock covers a foot.") { Choices = new[] { "foot", "head", "elbow", "neck" } },
                    new("Sapling is to tree as puppy is to what?", "dog", "Think of the adult form.", "A puppy grows into a dog.") { Choices = new[] { "dog", "kitten", "horse", "bird" } },
                    new("Brush is to painter as chisel is to what?", "sculptor", "Think of the tool's user.", "A sculptor uses a chisel.") { Choices = new[] { "sculptor", "singer", "dancer", "baker" } },
                    new("Wheel is to bicycle as wing is to what?", "airplane", "Think of a vehicle part.", "An airplane has wings.") { Choices = new[] { "airplane", "train", "sailboat", "truck" } },
                    new("Page is to book as petal is to what?", "flower", "Think of a part and its whole.", "Petals are parts of flowers.") { Choices = new[] { "flower", "root", "stone", "branch" } },
                    new("Oar is to boat as pedal is to what?", "bicycle", "Think of propulsion.", "A pedal propels a bicycle.") { Choices = new[] { "bicycle", "window", "book", "train" } },
                    new("Needle is to sewing as whisk is to what?", "mixing", "Think of the tool's purpose.", "A whisk mixes ingredients.") { Choices = new[] { "mixing", "painting", "digging", "reading" } },
                    new("Glasses are to eyes as headphones are to what?", "ears", "Think of the body part.", "Headphones cover or sit in ears.") { Choices = new[] { "ears", "hands", "feet", "knees" } },
                    new("Scissors are to cutting as a thermometer is to what?", "measuring temperature", "Think of its purpose.", "A thermometer measures temperature.") { Choices = new[] { "measuring temperature", "weighing", "painting", "counting pages" } },
                    new("A map is to navigation as a recipe is to what?", "cooking", "Think of following instructions.", "A recipe guides cooking.") { Choices = new[] { "cooking", "swimming", "drawing", "weighing" } },
                    new("A wheel is to rotation as a pendulum is to what?", "oscillation", "Think of back-and-forth motion.", "A pendulum oscillates.") { Choices = new[] { "oscillation", "melting", "evaporation", "stretching" } },
                    new("A thermometer is to temperature as a barometer is to what?", "pressure", "Think of atmospheric measurements.", "A barometer measures pressure.") { Choices = new[] { "pressure", "speed", "length", "mass" } },
                    new("A painter is to a brush as a writer is to what?", "pen", "Think of tools.", "A pen is a writing tool.") { Choices = new[] { "pen", "ladle", "spade", "saw" } },
                    new("A calf is to a cow as a foal is to what?", "horse", "Think of an adult animal.", "A foal grows into a horse.") { Choices = new[] { "horse", "goat", "cat", "duck" } },
                    new("A tailor is to cloth as a potter is to what?", "clay", "Think of materials.", "A potter works with clay.") { Choices = new[] { "clay", "paper", "wool", "steel" } },
                    new("A tadpole is to a frog as a caterpillar is to what?", "butterfly", "Think of metamorphosis.", "A caterpillar becomes a butterfly or moth; only butterfly is listed.") { Choices = new[] { "butterfly", "dog", "fish", "sparrow" } },
                    new("A surgeon is to a scalpel as a carpenter is to what?", "saw", "Consider the clue carefully.", "Answer: saw.") { Choices = new[] { "saw", "ladle", "bow", "pen" } },
                    new("A baker is to an oven as a potter is to what?", "kiln", "Consider the clue carefully.", "Answer: kiln.") { Choices = new[] { "kiln", "freezer", "sink", "loom" } },
                    new("A tailor is to a needle as a painter is to what?", "brush", "Think about the stated relationship.", "Both are craft tools.") { Choices = new[] { "brush", "spade", "whistle", "ruler" } },
                    new("An odometer is to distance as a tachometer is to what?", "rotation speed", "Think about the stated relationship.", "A tachometer measures rotation speed.") { Choices = new[] { "rotation speed", "mass", "humidity", "pressure" } },
                    new("A cartographer is to maps as a choreographer is to what?", "dance", "Use the stated clue.", "A choreographer plans dance movements.") { Choices = new[] { "dance", "clocks", "glass", "maps" } },
                    new("A loom is to woven fabric as a kiln is to fired what?", "pottery", "Use the stated clue.", "A kiln fires ceramic pottery.") { Choices = new[] { "pottery", "paper", "wool", "water" } },
                    new("A compass is to direction as a stopwatch is to what?", "elapsed time", "Use the stated clue.", "A stopwatch measures elapsed time.") { Choices = new[] { "elapsed time", "temperature", "mass", "distance" } },
                    new("A whisk is to mixing as a grater is to what?", "shredding", "Use the stated clue.", "A grater shreds food into small pieces.") { Choices = new[] { "shredding", "measuring", "boiling", "freezing" } },
                    new("A ruler is to length as a balance is to what?", "mass", "Use the stated clue.", "A balance compares masses.") { Choices = new[] { "mass", "time", "distance", "temperature" } },
                    new("An index is to locating entries as a glossary is to what?", "defining terms", "Use the stated clue.", "A glossary explains terms.") { Choices = new[] { "defining terms", "binding pages", "numbering chapters", "counting words" } },
                    new("A metronome marks tempo as a tuning fork supplies what?", "pitch", "Use the stated clue.", "The fork vibrates at a reference frequency.") { Choices = new[] { "pitch", "volume", "duration", "rhythm" } },
                    new("A mast supports a sail as a flagpole supports what?", "flag", "Use the stated clue.", "Both support fabric.") { Choices = new[] { "flag", "anchor", "oar", "keel" } },
                    new("An atlas collects maps as an anthology collects what?", "writings", "Use the stated clue.", "Anthologies gather written pieces.") { Choices = new[] { "writings", "telescopes", "minerals", "telescopic lenses" } },
                    new("A dial shows the time as a compass needle indicates what?", "direction", "Use the stated clue.", "It points along a magnetic field.") { Choices = new[] { "direction", "mass", "depth", "humidity" } },
                    new("A glossary explains terms as an atlas displays what?", "maps", "Use the stated clue.", "An atlas is a collection of maps.") { Choices = new[] { "maps", "recipes", "poems", "melodies" } },
                    new("A violinist plays a violin as a percussionist might play what?", "drum", "Use the stated clue.", "A drum is a percussion instrument.") { Choices = new[] { "drum", "oboe", "flute", "cello" } },
                    new("A lens focuses light as a funnel directs what?", "liquid", "Use the stated clue.", "A funnel guides a stream.") { Choices = new[] { "liquid", "gravity", "time", "music" } },
                    new("A hive houses bees as a stable houses what?", "horses", "Use the stated clue.", "Stables house horses.") { Choices = new[] { "horses", "sharks", "salmon", "whales" } },
                    new("Thermometer is to temperature as barometer is to what?", "pressure", "Use the stated clue.", "A barometer measures atmospheric pressure.") { Choices = new[] { "pressure", "length", "mass", "speed" } },
                    new("A thimble protects a finger as a helmet protects what?", "head", "Use the stated clue.", "A helmet protects the head.") { Choices = new[] { "head", "ankle", "elbow", "knee" } },
                     new("A compass indicates direction as a clock indicates what?", "time", "Use the stated clue.", "A clock indicates time.") { Choices = new[] { "time", "mass", "area", "temperature" } },
                    new("A hygrometer measures humidity as an anemometer measures what?", "wind speed", "Use the stated clue.", "An anemometer measures wind speed.") { Choices = new[] { "wind speed", "time", "length", "temperature" } },
                     new("A thermometer measures temperature as a hygrometer measures what?", "humidity", "Use the stated clue.", "A hygrometer measures humidity.") { Choices = new[] { "humidity", "mass", "speed", "length" } },
                    new("A pulley guides a rope as an eyelet guides what on a laced shoe?", "shoelace", "Use the stated clue.", "A shoelace passes through an eyelet.") { Choices = new[] { "shoelace", "heel", "sole", "tongue" } },
                     new("A barometer measures pressure as a speedometer measures what?", "speed", "Use the stated clue.", "A speedometer measures speed.") { Choices = new[] { "speed", "mass", "humidity", "length" } },
                    new("A needle is used for sewing as a plane is used for what in woodworking?", "smoothing wood", "Use the stated clue.", "A woodworking plane shaves surfaces.") { Choices = new[] { "smoothing wood", "weaving", "drilling metal", "painting" } },
                     new("A sextant measures angles as a stopwatch measures what?", "elapsed time", "Use the stated clue.", "A stopwatch measures elapsed time.") { Choices = new[] { "elapsed time", "temperature", "weight", "distance" } },
                    new("A loom is used for weaving as a lathe is used for what?", "turning material", "Use the stated clue.", "A lathe rotates work for shaping.") { Choices = new[] { "turning material", "boiling water", "painting walls", "measuring wind" } },
                    new("A gnomon belongs to a sundial as a pendulum can belong to what?", "clock", "Use the stated clue.", "Both help tell time.") { Choices = new[] { "clock", "book", "flute", "towel" } },
                    new("A coda closes a composition as an epilogue closes what?", "novel", "Use the stated clue.", "Each supplies an ending.") { Choices = new[] { "novel", "bridge", "window", "gate" } },
                    new("Joey is to kangaroo as cygnet is to what?", "swan", "Young birds.", "A cygnet is a young swan.") { Choices = new[] { "swan", "crow", "duck" } },
                    new("Bee is to apiary as grapevine is to what?", "vineyard", "Growing place.", "A vineyard holds grapevines.") { Choices = new[] { "vineyard", "quarry", "wharf" } },
                    new("Alpaca is to cria as hare is to what?", "leveret", "Look for a young hare.", "A leveret is a young hare.") { Choices = new[] { "leveret", "foal", "poult" } },
                    new("Compass is to direction as altimeter is to what?", "altitude", "High above sea level.", "An altimeter measures altitude.") { Choices = new[] { "altitude", "temperature", "speed" } },
                    new("A sextant measures angular altitude as a clinometer measures what?", "inclination", "Apply the stated clue.", "A clinometer measures an angle of slope.") { Choices = new[] { "inclination", "humidity", "mass", "volume" } },
                    new("A cobbler repairs shoes as a luthier makes or repairs what?", "stringed instruments", "Apply the stated clue.", "A luthier works on stringed instruments.") { Choices = new[] { "stringed instruments", "watches", "saddles", "locks" } },
                    new("An archive preserves records as an herbarium preserves what?", "plant specimens", "Apply the stated clue.", "An herbarium stores plant material.") { Choices = new[] { "plant specimens", "mineral specimens", "sound recordings", "coins" } },
                    new("A thimble protects a finger as a helmet protects what?", "the head", "Apply the stated clue.", "Both protect the named body part.") { Choices = new[] { "the head", "ankle", "elbow", "wrist" } },
                    new("Goose is to gosling as swan is to what?", "cygnet", "A baby swan.", "Cygnet means a young swan.") { Choices = new[] { "cygnet", "kid", "joey" } },
                    new("Sheep is to lamb as seal is to what?", "pup", "A young seal.", "A seal has a pup.") { Choices = new[] { "pup", "foal", "fawn" } },
                    new("Hen is to chick as turkey is to what?", "poult", "Young turkey.", "A poult is a young turkey.") { Choices = new[] { "poult", "kid", "foal" } },
                    new("Deer is to fawn as kangaroo is to what?", "joey", "Pouch.", "A joey is a young kangaroo.") { Choices = new[] { "joey", "leveret", "cub" } },
                    new("Composer is to score as architect is to what?", "blueprint", "Building plan.", "Both are plans.") { Choices = new[] { "blueprint", "baton", "violin" } },
                    new("Falcon is to aerie as rabbit is to what?", "burrow", "Home underground.", "Both name shelters.") { Choices = new[] { "burrow", "branch", "kennel" } },
            
                    new("Thermometer is to temperature as compass is to what?", "direction", "Think of what the instrument indicates.", "A compass indicates direction.") { Choices = new[] { "direction", "weight", "volume", "time" } },
                    new("Key is to lock as password is to what?", "account", "Think of access.", "A password grants access to an account.") { Choices = new[] { "account", "window", "shelf", "compass" } },
                    new("Needle is to compass as hand is to what?", "clock", "Think of an indicator on an instrument.", "A clock hand indicates time.") { Choices = new[] { "clock", "book", "ladder", "bowl" } },
                    new("Bookmark is to page as pin is to what?", "map", "Think of marking a place.", "A pin can mark a location on a map.") { Choices = new[] { "map", "cup", "rope", "shoe" } },
                    new("Teacher is to classroom as pilot is to what?", "cockpit", "Think of where the work happens.", "A teacher works in a classroom; a pilot works in a cockpit.") { Choices = new[] { "cockpit", "kitchen", "garden", "library" } },
                    new("Chef is to kitchen as painter is to what?", "studio", "Think of a creative workspace.", "A chef works in a kitchen; a painter works in a studio.") { Choices = new[] { "studio", "garage", "stage", "laboratory" } },
                    new("Chef is to kitchen as librarian is to what?", "library", "Think of where the work happens.", "A chef works in a kitchen; a librarian works in a library.") { Choices = new[] { "library", "garden", "studio", "harbor" } },
                    new("Pen is to writing as brush is to what?", "painting", "Think of what the tool does.", "A pen is used for writing; a brush is used for painting.") { Choices = new[] { "painting", "reading", "cooking", "driving" } },
                    new("Gardener is to trowel as painter is to what?", "brush", "Think of a tool used by a painter.", "A gardener uses a trowel; a painter uses a brush.") { Choices = new[] { "brush", "shovel", "needle", "lens" } },
                    new("Library is to books as gallery is to what?", "paintings", "Think of what is displayed there.", "A library holds books; a gallery displays paintings.") { Choices = new[] { "paintings", "shelves", "tools", "maps" } },
                    new("Chef is to knife as carpenter is to what?", "saw", "Think of a cutting tool used by a carpenter.", "A chef uses a knife; a carpenter uses a saw.") { Choices = new[] { "saw", "oven", "needle", "brush" } },
                    new("Teacher is to classroom as librarian is to what?", "library", "Think of where a librarian works.", "A teacher works in a classroom; a librarian works in a library.") { Choices = new[] { "library", "garden", "kitchen", "stage" } },
                    new("Painter is to brush as sculptor is to what?", "chisel", "Think of a carving tool.", "A painter uses a brush; a sculptor uses a chisel.") { Choices = new[] { "chisel", "canvas", "violin", "easel" } },
                    new("Sailor is to ship as pilot is to what?", "aircraft", "Think of a vehicle that flies.", "A sailor works on a ship; a pilot flies an aircraft.") { Choices = new[] { "aircraft", "harbor", "road", "station" } },
                    new("Teacher is to classroom as chef is to what?", "kitchen", "Think of where a chef works.", "A teacher works in a classroom; a chef works in a kitchen.") { Choices = new[] { "kitchen", "library", "workshop", "garden" } },
                    new("Library is to books as gallery is to what?", "paintings", "Think of what a gallery displays.", "A library holds books; a gallery displays paintings.") { Choices = new[] { "paintings", "tools", "plants", "numbers" } },
                    new("Doctor is to patient as teacher is to what?", "student", "Think of who receives the professional's service.", "A doctor serves a patient; a teacher serves a student.") { Choices = new[] { "student", "classroom", "lesson", "school" } },
                    new("Sculptor is to clay as painter is to what?", "canvas", "Think of the surface that holds the work.", "A sculptor works clay; a painter works a canvas.") { Choices = new[] { "canvas", "museum", "brush", "gallery" } },
                    new("Caregiver is to child as veterinarian is to what?", "animal", "Think of who receives the professional's service.", "A caregiver serves a child; a veterinarian serves an animal.") { Choices = new[] { "animal", "hospital", "farmer", "garden" } },
                    new("Bricklayer is to wall as composer is to what?", "symphony", "Think of what the professional creates.", "A bricklayer builds a wall; a composer writes a symphony.") { Choices = new[] { "symphony", "painter", "brick", "violin" } },
                    new("Author is to novel as sculptor is to what?", "statue", "Think of what the artist makes.", "An author writes a novel; a sculptor makes a statue.") { Choices = new[] { "statue", "chisel", "museum", "painting" } },
                    new("Chef is to kitchen as astronomer is to what?", "observatory", "Think of where the work happens.", "A chef works in a kitchen; an astronomer works in an observatory.") { Choices = new[] { "observatory", "telescope", "laboratory", "library" } },
                    new("A chisel is to wood as a needle is to what?", "cloth", "Think of what each tool works on.", "A chisel shapes wood; a needle stitches cloth.") { Choices = new[] { "cloth", "hammer", "paint", "glue" } },
                    new("Scientist is to laboratory as gardener is to what?", "garden", "Think of where a gardener works.", "A scientist works in a laboratory; a gardener works in a garden.") { Choices = new[] { "garden", "shovel", "flower", "greenhouse" } },
                    new("Painter is to canvas as sculptor is to what?", "clay", "Think of the material shaped by the artist.", "A painter works on canvas; a sculptor shapes clay.") { Choices = new[] { "clay", "brush", "gallery", "easel" } },
                    new("Chef is to kitchen as pilot is to what?", "cockpit", "Think of where the person works.", "A chef works in a kitchen; a pilot works in a cockpit.") { Choices = new[] { "cockpit", "airport", "runway", "hangar" } }
                }));
            case 25:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Which item is not a bird?", "salmon", "Think of habitat.", "A salmon is a fish.") { Choices = new[] { "salmon", "sparrow", "eagle", "robin" } },
                    new("Which item is not a metal?", "oxygen", "Think of elements.", "Oxygen is a gas, not a metal.") { Choices = new[] { "oxygen", "iron", "copper", "gold" } },
                    new("Which item is not a musical instrument?", "telescope", "Three make music.", "A telescope observes distant objects.") { Choices = new[] { "telescope", "violin", "flute", "trumpet" } },
                    new("Which item is not a bird?", "bat", "Three have feathers.", "A bat is a mammal.") { Choices = new[] { "bat", "owl", "falcon", "robin" } },
                    new("Which item is not a gemstone mineral?", "granite", "Three are gemstone minerals.", "Granite is a rock.") { Choices = new[] { "granite", "ruby", "sapphire", "emerald" } },
                    new("Which item is not a punctuation mark?", "paragraph", "Three are marks used in text.", "A paragraph is a block of text.") { Choices = new[] { "paragraph", "comma", "semicolon", "colon" } },
                    new("Which item is not a fruit?", "hammer", "Three grow on plants.", "A hammer is a tool.") { Choices = new[] { "hammer", "apple", "pear", "peach" } },
                    new("Which item is not a unit of time?", "metre", "Three measure duration.", "A metre measures length.") { Choices = new[] { "metre", "second", "minute", "hour" } },
                    new("Which item is not a musical instrument?", "teapot", "Three make music.", "A teapot holds tea.") { Choices = new[] { "teapot", "flute", "violin", "harp" } },
                    new("Which item is not a bird?", "otter", "Three have feathers.", "An otter is a mammal.") { Choices = new[] { "otter", "robin", "owl", "crow" } },
                    new("Which item is not a planet?", "moon", "Three orbit the Sun as planets.", "The Moon is Earth's natural satellite.") { Choices = new[] { "moon", "Mars", "Venus", "Neptune" } },
                    new("Which item is not a writing tool?", "ladle", "Three make marks.", "A ladle serves liquid.") { Choices = new[] { "ladle", "pencil", "pen", "chalk" } },
                    new("Which item is not a tree?", "mackerel", "Three have trunks.", "A mackerel is a fish.") { Choices = new[] { "mackerel", "elm", "ash", "birch" } },
                    new("Which item is not a gemstone?", "celery", "Three are jewellery minerals.", "Celery is a vegetable.") { Choices = new[] { "celery", "opal", "ruby", "topaz" } },
                    new("Which item is not a reptile?", "salmon", "Three are reptiles.", "Salmon are fish.") { Choices = new[] { "salmon", "gecko", "turtle", "iguana" } },
                    new("Which item is not a metal?", "granite", "Three are metals.", "Granite is a rock.") { Choices = new[] { "granite", "copper", "iron", "zinc" } },
                    new("Which item is not a vegetable?", "violin", "Three are vegetables.", "A violin is an instrument.") { Choices = new[] { "violin", "carrot", "radish", "turnip" } },
                    new("Which item is not a unit of length?", "litre", "Three measure length.", "A litre measures volume.") { Choices = new[] { "litre", "metre", "inch", "yard" } },
                    new("Which item is not a mammal?", "trout", "Three are mammals.", "Trout are fish.") { Choices = new[] { "trout", "seal", "otter", "whale" } },
                    new("Which item is not a measure of temperature?", "kilogram", "Three are temperature scales.", "Kilogram measures mass.") { Choices = new[] { "kilogram", "Celsius", "Kelvin", "Fahrenheit" } },
                    new("Which item is not a fruit?", "wrench", "Consider the clue carefully.", "Answer: wrench.") { Choices = new[] { "wrench", "pear", "plum", "peach" } },
                    new("Which item is not a planet?", "oak", "Consider the clue carefully.", "Answer: oak.") { Choices = new[] { "oak", "Mars", "Venus", "Neptune" } },
                    new("Which item is not a percussion instrument?", "clarinet", "Think about the stated relationship.", "A clarinet is a woodwind.") { Choices = new[] { "clarinet", "drum", "triangle", "xylophone" } },
                    new("Which item is not a metal element?", "neon", "Think about the stated relationship.", "Neon is a noble gas.") { Choices = new[] { "neon", "iron", "copper", "silver" } },
                    new("Which item is not a type of cloud?", "granite", "Use the stated clue.", "Granite is rock.") { Choices = new[] { "granite", "cirrus", "stratus", "cumulus" } },
                    new("Which item is not a punctuation mark?", "violin", "Use the stated clue.", "A violin is an instrument.") { Choices = new[] { "violin", "comma", "colon", "semicolon" } },
                    new("Which is not a musical note name?", "triangle", "Use the stated clue.", "A, C and G are note names.") { Choices = new[] { "triangle", "A", "C", "G" } },
                    new("Which is not a kind of textile?", "quartz", "Use the stated clue.", "Quartz is a mineral.") { Choices = new[] { "quartz", "denim", "linen", "satin" } },
                    new("Which is not a geometric shape?", "tundra", "Use the stated clue.", "Tundra is a biome.") { Choices = new[] { "tundra", "ellipse", "rhombus", "pentagon" } },
                    new("Which is not a unit of time?", "newton", "Use the stated clue.", "A newton measures force.") { Choices = new[] { "newton", "second", "minute", "hour" } },
                    new("Which is not a keyboard instrument?", "bassoon", "Use the stated clue.", "A bassoon is a woodwind.") { Choices = new[] { "bassoon", "organ", "piano", "harpsichord" } },
                    new("Which is not a planet?", "Titan", "Use the stated clue.", "Titan is a moon.") { Choices = new[] { "Titan", "Saturn", "Venus", "Mars" } },
                    new("Which is not a type of poem?", "thesaurus", "Use the stated clue.", "It lists related words.") { Choices = new[] { "thesaurus", "sonnet", "limerick", "haiku" } },
                    new("Which is not a brass instrument?", "cello", "Use the stated clue.", "The cello has strings.") { Choices = new[] { "cello", "trumpet", "tuba", "trombone" } },
                    new("Which is not a type of cloud?", "basalt", "Use the stated clue.", "Basalt is a rock.") { Choices = new[] { "basalt", "cirrus", "stratus", "cumulus" } },
                    new("Which is not a type of verse?", "appendix", "Use the stated clue.", "An appendix supplies extra material.") { Choices = new[] { "appendix", "ode", "haiku", "sonnet" } },
                    new("Which is not a kind of stitch?", "teaspoon", "Use the stated clue.", "A teaspoon is a utensil.") { Choices = new[] { "teaspoon", "running stitch", "backstitch", "cross stitch" } },
                    new("Which is not a percussion instrument?", "clarinet", "Use the stated clue.", "A clarinet is a woodwind.") { Choices = new[] { "clarinet", "timpani", "snare drum", "cymbal" } },
                    new("Which is not a unit of length?", "litre", "Use the stated clue.", "A litre measures volume.") { Choices = new[] { "litre", "metre", "inch", "yard" } },
                    new("Which is not a type of punctuation?", "syllable", "Use the stated clue.", "A syllable is a unit of speech.") { Choices = new[] { "syllable", "colon", "comma", "apostrophe" } },
                     new("Which is not a gemstone?", "linen", "Use the stated clue.", "Linen is a fabric.") { Choices = new[] { "linen", "opal", "ruby", "garnet" } },
                    new("Which is not a musical tempo indication?", "semicolon", "Use the stated clue.", "A semicolon is punctuation.") { Choices = new[] { "semicolon", "allegro", "largo", "presto" } },
                     new("Which is not a type of cloud?", "tungsten", "Use the stated clue.", "Tungsten is an element.") { Choices = new[] { "tungsten", "cirrus", "stratus", "cumulus" } },
                    new("Which is not a string instrument?", "anvil", "Use the stated clue.", "An anvil is a metalworking tool.") { Choices = new[] { "anvil", "cello", "viola", "harp" } },
                     new("Which is not a member of the cat family?", "wombat", "Use the stated clue.", "A wombat is a marsupial.") { Choices = new[] { "wombat", "lynx", "caracal", "ocelot" } },
                    new("Which is not a planet?", "Ganymede", "Use the stated clue.", "Ganymede is a moon of Jupiter.") { Choices = new[] { "Ganymede", "Mercury", "Venus", "Neptune" } },
                     new("Which is not a woodwind instrument?", "cello", "Use the stated clue.", "The cello is a string instrument.") { Choices = new[] { "cello", "oboe", "bassoon", "clarinet" } },
                    new("Which is not a chemical element?", "quartz", "Use the stated clue.", "Quartz is silicon dioxide.") { Choices = new[] { "quartz", "copper", "helium", "sulfur" } },
                    new("Which is not a unit of electric current?", "tesla", "Use the stated clue.", "Tesla measures magnetic flux density.") { Choices = new[] { "tesla", "ampere", "milliampere", "microampere" } },
                    new("Which is not a kind of arch?", "joist", "Use the stated clue.", "A joist is a beam.") { Choices = new[] { "joist", "pointed arch", "round arch", "horseshoe arch" } },
                    new("Which item is not a percussion instrument?", "oboe", "Reeds.", "An oboe is a woodwind.") { Choices = new[] { "oboe", "timpani", "tambourine" } },
                    new("Which item is not a citrus fruit?", "plum", "Look for a stone.", "Plums are stone fruit.") { Choices = new[] { "plum", "lime", "pomelo" } },
                    new("Which is not a type of printing process?", "embroidery", "Needlework.", "Embroidery stitches thread.") { Choices = new[] { "embroidery", "lithography", "screen printing" } },
                    new("Which is not a brass instrument?", "bassoon", "Look for a reed.", "A bassoon is a woodwind.") { Choices = new[] { "bassoon", "flugelhorn", "euphonium" } },
                    new("Which is not a unit of electric current?", "joule", "Apply the stated clue.", "A joule measures energy.") { Choices = new[] { "joule", "ampere", "milliampere", "microampere" } },
                    new("Which is not an aquatic mammal?", "sturgeon", "Apply the stated clue.", "A sturgeon is a fish.") { Choices = new[] { "sturgeon", "dugong", "manatee", "porpoise" } },
                    new("Which is not a type of conic section?", "hexagon", "Apply the stated clue.", "A hexagon is a polygon.") { Choices = new[] { "hexagon", "ellipse", "parabola", "hyperbola" } },
                    new("Which is not a bookbinding term?", "cumulus", "Apply the stated clue.", "Cumulus is a cloud type.") { Choices = new[] { "cumulus", "quire", "endpaper", "headband" } },
                    new("Which does not belong in a brass section?", "bassoon", "Uses reeds.", "A bassoon is woodwind.") { Choices = new[] { "bassoon", "tuba", "trombone" } },
                    new("Which is not a sewing stitch?", "dovetail joint", "Woodworking.", "A dovetail joins wood.") { Choices = new[] { "dovetail joint", "backstitch", "running stitch" } },
                    new("Which is not a kitchen utensil?", "pruning saw", "Think garden.", "A pruning saw trims branches.") { Choices = new[] { "pruning saw", "spatula", "ladle" } },
                    new("Which is not a percussion instrument?", "oboe", "A reed.", "An oboe is woodwind.") { Choices = new[] { "oboe", "timpani", "marimba" } },
                    new("Which is not a woodwind instrument?", "trombone", "Brass.", "Trombone belongs to brass.") { Choices = new[] { "trombone", "bassoon", "oboe" } },
                    new("Which is not a printing process?", "welding", "Metalwork.", "Welding joins materials.") { Choices = new[] { "welding", "etching", "lithography" } },
            
                    new("Which item does not belong with the trees?", "salmon", "Three are trees.", "Salmon is a fish.") { Choices = new[] { "salmon", "oak", "pine", "birch" } },
                    new("Which item does not belong with the metals?", "linen", "Three are metals.", "Linen is a textile.") { Choices = new[] { "linen", "copper", "iron", "silver" } },
                    new("Which item does not belong with the writing implements?", "ladle", "Three are used to write or draw.", "A ladle serves food.") { Choices = new[] { "ladle", "pencil", "pen", "chalk" } },
                    new("Which item does not belong with the watercraft?", "violin", "Three are boats.", "A violin is an instrument.") { Choices = new[] { "violin", "canoe", "dinghy", "kayak" } },
                    new("Which item is not a tool for cutting?", "ruler", "Three are used to cut.", "A ruler measures length.") { Choices = new[] { "ruler", "scissors", "saw", "knife" } },
                    new("Which item is not a season?", "Tuesday", "Three are seasons of the year.", "Tuesday is a day of the week.") { Choices = new[] { "Tuesday", "winter", "spring", "autumn" } },
                    new("Which item does not belong with the vehicles?", "banana", "Three are vehicles.", "A banana is a fruit.") { Choices = new[] { "banana", "bus", "train", "car" } },
                    new("Which item is not a musical instrument?", "kettle", "Three are instruments.", "A kettle is cookware.") { Choices = new[] { "kettle", "flute", "violin", "drum" } },
                    new("Which item is not a planet?", "triangle", "Three are planets.", "A triangle is a shape, not a planet.") { Choices = new[] { "triangle", "Mars", "Venus", "Jupiter" } },
                    new("Which item is not a fruit?", "carrot", "Three are fruits.", "A carrot is a root vegetable.") { Choices = new[] { "carrot", "apple", "pear", "peach" } },
                    new("Which item is not an insect?", "spider", "Three are insects.", "A spider is an arachnid.") { Choices = new[] { "spider", "ant", "bee", "beetle" } },
                    new("Which item is not a vegetable?", "peach", "Three are vegetables.", "A peach is a fruit.") { Choices = new[] { "peach", "carrot", "pea", "onion" } },
                    new("Which item is not a bird?", "bat", "Three are birds.", "A bat is a mammal.") { Choices = new[] { "bat", "eagle", "sparrow", "robin" } },
                    new("Which item is not a metal?", "quartz", "Three are metals.", "Quartz is a mineral, not a metal.") { Choices = new[] { "quartz", "copper", "iron", "silver" } },
                    new("Which item is not a planet?", "Moon", "Three are planets.", "The Moon is a natural satellite, not a planet.") { Choices = new[] { "Moon", "Mars", "Venus", "Jupiter" } },
                    new("Which item is not a mammal?", "shark", "Three are mammals.", "A shark is a fish.") { Choices = new[] { "shark", "whale", "bat", "dolphin" } },
                    new("Which item is not a metal?", "wood", "Three are metallic elements.", "Wood comes from trees, not metal.") { Choices = new[] { "wood", "iron", "copper", "silver" } },
                    new("Which item is not a colour?", "seven", "Three name visible colours.", "Seven is a number.") { Choices = new[] { "seven", "red", "blue", "green" } },
                    new("Which item is not a geometric shape?", "comet", "Three name shapes.", "A comet is a celestial body, not a geometric shape.") { Choices = new[] { "comet", "circle", "triangle", "square" } },
                    new("Which item is not a branch of mathematics?", "sculpture", "Three name mathematical fields.", "Sculpture is an art, not a branch of mathematics.") { Choices = new[] { "sculpture", "algebra", "geometry", "calculus" } },
                    new("Which item is not a prime number?", "9", "Three name prime numbers.", "9 is divisible by 3, so it is not prime.") { Choices = new[] { "9", "2", "3", "5" } },
                    new("Which item is not a noble gas?", "oxygen", "Three name noble gases.", "Oxygen is not a noble gas.") { Choices = new[] { "oxygen", "neon", "argon", "helium" } },
                    new("Which item is not a planet?", "moon", "Three name planets.", "A moon orbits a planet.") { Choices = new[] { "moon", "Mars", "Venus", "Jupiter" } },
                    new("Which item is not a study tool?", "hammer", "Three are study aids.", "A hammer is a hand tool, not a study aid.") { Choices = new[] { "hammer", "flashcard", "notebook", "glossary" } },
                    new("Which item is not a weekday?", "Saturday", "Three are Monday through Friday.", "Saturday is a weekend day.") { Choices = new[] { "Saturday", "Monday", "Tuesday", "Friday" } },
                    new("Which item is not a season?", "March", "Three are seasons of the year.", "March is a month.") { Choices = new[] { "March", "spring", "summer", "winter" } }
                }));
            case 26:
                return Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Complete RAIN + ___ = a protective garment.", "coat", "Worn in wet weather.", "A raincoat protects against rain."),
                    new("Complete BOOK + ___ = a store that sells books.", "shop", "Where purchases happen.", "A bookshop sells books."),
                    new("Complete SUN + ___ = a bright flower grown for seeds.", "flower", "A bloom.", "Sunflower is the compound word."),
                    new("Complete BOOK + ___ = a place marker between pages.", "mark", "A sign or indication.", "Bookmark is the compound word."),
                    new("Complete RAIN + ___ = the coloured arc after a shower.", "bow", "An arched shape.", "Rainbow is the compound word."),
                    new("Complete SNOW + ___ = a frozen crystal falling from the sky.", "flake", "A thin piece or particle.", "Snowflake is the compound word."),
                    new("Complete MOON + ___ = light from the moon.", "light", "Illumination.", "Moonlight is the compound word."),
                    new("Complete STAR + ___ = a marine animal with arms radiating from its centre.", "fish", "An aquatic animal.", "Starfish is the compound word."),
                    new("Complete RAIN + ___ = an outer garment worn in wet weather.", "coat", "Clothing.", "Raincoat is the compound word."),
                    new("Complete DOOR + ___ = a device visitors ring.", "bell", "A ringing device.", "Doorbell is the compound word."),
                    new("Complete FIRE + ___ = an insect that emits light.", "fly", "An insect.", "Firefly is the compound word."),
                    new("Complete KEY + ___ = a device used for typing.", "board", "A flat surface.", "Keyboard is the compound word."),
                    new("Complete FOOT + ___ = impression left by a shoe.", "print", "Think of a mark.", "Footprint is the compound word."),
                    new("Complete SAND + ___ = a structure built on a beach.", "castle", "Think of a fortified building.", "Sandcastle is the compound word."),
                    new("Complete LIGHT + ___ = a tower guiding ships.", "house", "Think of a building.", "Lighthouse is the compound word."),
                    new("Complete TOOTH + ___ = a tool for cleaning teeth.", "brush", "Think of bristles.", "Toothbrush is the compound word."),
                    new("Complete MOON + ___ = a ray of moonlight.", "beam", "Think of a ray.", "Moonbeam is the compound word."),
                    new("Complete STAR + ___ = light from stars.", "light", "Think of illumination.", "Starlight is the compound word."),
                    new("Complete DOOR + ___ = a device that signals a visitor.", "bell", "Think of a ringing device.", "Doorbell is the compound word."),
                    new("Complete FIRE + ___ = a place indoors for a fire.", "place", "Think of a hearth.", "Fireplace is the compound word."),
                    new("Complete SNOW + ___ = a small crystal of snow.", "flake", "Consider the clue carefully.", "Answer: flake."),
                    new("Complete FOOT + ___ = a path for walking.", "path", "Consider the clue carefully.", "Answer: path."),
                    new("Complete HONEY + ___ = a wax structure made by bees.", "comb", "Think about the stated relationship.", "Honeycomb is the compound word."),
                    new("Complete SHELL + ___ = an aquatic animal such as a clam.", "fish", "Think about the stated relationship.", "Shellfish is the compound word."),
                    new("Complete FOOT + ___ = a print left by a foot.", "print", "Use the stated clue.", "Footprint is the compound word."),
                    new("Complete FIRE + ___ = a building for firefighters.", "house", "Use the stated clue.", "Firehouse is the compound word."),
                    new("Complete EAR + ___ = a device worn in the ear to block noise.", "plug", "Use the stated clue.", "Earplug is the compound."),
                    new("Complete HONEY + ___ = a structure of wax cells in a hive.", "comb", "Use the stated clue.", "Honeycomb is the compound."),
                    new("Complete RAIN + ___ = a device that measures collected rainfall.", "gauge", "Use the stated clue.", "A rain gauge measures rainfall."),
                    new("Complete BOOK + ___ = a person who binds books.", "binder", "Use the stated clue.", "A bookbinder binds books."),
                    new("Complete FINGER + ___ = a unique ridge impression.", "print", "Use the stated clue.", "Fingerprint."),
                    new("Complete TEA + ___ = a small measure used for stirring.", "spoon", "Use the stated clue.", "Teaspoon."),
                    new("Complete NOTE + ___ = a book for writing observations.", "book", "Use the stated clue.", "Notebook."),
                    new("Complete PAPER + ___ = a wire fastener for loose sheets.", "clip", "Use the stated clue.", "Paperclip."),
                    new("Complete FOUNTAIN + ___ = a writing instrument with a refillable reservoir (two words).", "pen", "Use the stated clue.", "Fountain pen."),
                    new("Complete KEY + ___ = a set of keys used for typing.", "board", "Use the stated clue.", "Keyboard."),
                    new("Complete LAMP + ___ = a cover that softens light.", "shade", "Use the stated clue.", "Lampshade."),
                    new("Complete BOOK + ___ = a support at the side of a row of books.", "end", "Use the stated clue.", "Bookend."),
                    new("Complete WIND + ___ = a machine that uses the wind to turn sails.", "mill", "Use the stated clue.", "Windmill."),
                    new("Complete SIDE + ___ = a paved pedestrian path beside a road.", "walk", "Use the stated clue.", "Sidewalk."),
                     new("Complete HOUR + ___ = a sand-filled timekeeper.", "glass", "Use the stated clue.", "Hourglass."),
                    new("Complete SAND + ___ = a tool that cleans surfaces using abrasive particles.", "blaster", "Use the stated clue.", "Sandblaster."),
                     new("Complete DRAGON + ___ = a flying insect with two pairs of long wings.", "fly", "Use the stated clue.", "Dragonfly."),
                    new("Complete EARTH + ___ = a burrowing segmented invertebrate.", "worm", "Use the stated clue.", "Earthworm."),
                     new("Complete CUP + ___ = a small individual cake baked in a cup-shaped tin.", "cake", "Use the stated clue.", "Cupcake is the compound."),
                    new("Complete THUNDER + ___ = a storm with thunder and lightning.", "storm", "Use the stated clue.", "Thunderstorm."),
                     new("Complete MOON + ___ = pale light from the moon.", "light", "Use the stated clue.", "Moonlight."),
                    new("Complete WHEEL + ___ = a small cart with a single wheel and handles.", "barrow", "Use the stated clue.", "Wheelbarrow."),
                    new("Complete WIND + ___ for an instrument that indicates wind direction at an airfield.", "sock", "Use the stated clue.", "Windsock."),
                    new("Complete BUTTER + ___ for a yellow wildflower.", "cup", "Use the stated clue.", "Buttercup."),
                    new("Complete RAIN + ___ to make a waterproof foot covering.", "boot", "Footwear.", "A rainboot keeps feet dry."),
                    new("Complete FINGER + ___ to name the hard plate at the end of a finger.", "nail", "Protective plate.", "Fingernail combines finger and nail."),
                    new("Complete FOOT + ___ to name a small stool for resting feet.", "stool", "A low seat.", "Footstool combines foot and stool."),
                    new("Complete BIRD + ___ to name a garden basin for feathered visitors.", "bath", "Washing.", "A birdbath holds water."),
                    new("Complete HOUR + ___ to name a device with two glass bulbs and falling sand.", "glass", "Apply the stated clue.", "Hourglass."),
                    new("Complete FIRE + ___ to name a burning piece of wood.", "brand", "Apply the stated clue.", "Firebrand."),
                    new("Complete HONEY + ___ to name the insect that makes honey.", "bee", "Apply the stated clue.", "Honeybee."),
                    new("Complete NOTE + ___ to name a pad of paper for reminders.", "pad", "Apply the stated clue.", "Notepad."),
                    new("Complete LIGHT + ___ to name a coastal tower that guides ships.", "house", "A dwelling.", "A lighthouse guides ships."),
                    new("Complete INK + ___ to name a desk vessel for ink.", "well", "A deep source.", "An inkwell holds ink."),
                    new("Complete SNOW + ___ to name a shelter made by digging into a drift.", "cave", "A hollow.", "A snow cave offers shelter."),
                    new("Complete BOOK + ___ for a strip marking your page.", "mark", "Keep your place.", "Bookmark is one word."),
                    new("Complete PIN + ___ to name a soft pad for sewing supplies.", "cushion", "A little pillow.", "Pincushion."),
                    new("Complete WATCH + ___ to name a tall lookout structure.", "tower", "Tall building.", "Watchtower."),
            
                    new("Complete WIND + ___ = a traditional building whose sails can drive machinery.", "mill", "Think of rotating sails.", "Windmill is the compound word."),
                    new("Complete SUN + ___ = the appearance of the sun above the horizon.", "rise", "Think of dawn.", "Sunrise is the compound word."),
                    new("Complete BOOK + ___ = a piece of furniture for storing books.", "case", "Think of shelving furniture.", "Bookcase is the compound word."),
                    new("Complete SEA + ___ = the hard outer covering left by some marine animals.", "shell", "Think of a beach find.", "Seashell is the compound word."),
                    new("Complete CANDLE + ___ = a holder for a candle.", "stick", "Think of a slender support.", "Candlestick is the compound word."),
                    new("Complete BOOK + ___ = a shop that sells books.", "shop", "Think of a place to buy things.", "Bookshop is the compound word."),
                    new("Complete SUN + ___ = a room with large windows for sunlight.", "room", "Think of a space in a house.", "Sunroom is the compound word."),
                    new("Complete RAIN + ___ = a drop of water from a cloud.", "drop", "Think of a small bit of liquid.", "Raindrop is the compound word."),
                    new("Complete STRAW + ___ = a red fruit.", "berry", "Think of a small fruit.", "Strawberry is the compound word."),
                    new("Complete RAIN + ___ = a curved band of colours.", "bow", "Think of an arc in the sky.", "Rainbow is the compound word."),
                    new("Complete BED + ___ = a room for sleeping.", "room", "A space in a building.", "Bedroom is the compound word."),
                    new("Complete TEA + ___ = a container for brewing leaves.", "pot", "A vessel.", "Teapot is the compound word."),
                    new("Complete RAIN + ___ = a garment worn in wet weather.", "coat", "An outer garment.", "Raincoat is the compound word."),
                    new("Complete STAR + ___ = light from stars.", "light", "Illumination.", "Starlight is the compound word."),
                    new("Complete SEA + ___ = a seabird.", "gull", "A common coastal bird.", "Seagull is the compound word."),
                    new("Complete SNOW + ___ = a small white spring flower.", "drop", "A hanging shape of water.", "Snowdrop is the compound word."),
                    new("Complete RAIN + ___ = a light protective garment worn in wet weather.", "coat", "A warm outer garment.", "Raincoat is the compound word."),
                    new("Complete FOOT + ___ = a path beside a road.", "path", "A route or track.", "Footpath is the compound word."),
                    new("Complete BOOK + ___ = a shelf for storing books.", "case", "A piece of furniture.", "Bookcase is the compound word."),
                    new("Complete STAR + ___ = a sea animal with arms radiating from its centre.", "fish", "A marine animal.", "Starfish is the compound word."),
                    new("Complete RAIN + ___ = a bow-shaped arc of colours.", "bow", "A colourful arc.", "Rainbow is the compound word."),
                    new("Complete NOTE + ___ = a small book for writing.", "book", "You write in it.", "Notebook is the compound word."),
                    new("Complete BOOK + ___ = a piece of furniture that holds books.", "case", "Think of a shelf unit.", "A bookcase holds books."),
                    new("Complete NOTE + ___ = a small pad of paper for writing.", "pad", "Think of a small writing block.", "A notepad is a pad for notes."),
                    new("Complete HAND + ___ = a bag carried by hand.", "bag", "Think of a small carried bag.", "A handbag is a bag carried by hand."),
                    new("Complete WORK + ___ = a book containing exercises.", "book", "Think of a school exercise book.", "A workbook is a book containing exercises.")
                });
            case 27:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Change one letter at a time: HOT → ? → HAT. The middle word must be a real word.", "HUT", "Change O to U, then U to A.", "HOT → HUT → HAT.") { Choices = new[] { "HUT", "HIT", "HOP", "HAT" } },
                    new("Change one letter at a time: COLD → ? → CARD. The middle word must be a real word.", "CORD", "Change L to R first, then O to A.", "COLD → CORD → CARD.") { Choices = new[] { "CORD", "CURD", "CART", "COLD" } },
                    new("Change one letter at a time: CAT → ? → DOT. The missing word means a small bed.", "COT", "Change A to O first.", "CAT → COT → DOT changes one letter each time.") { Choices = new[] { "COT", "CUT", "CAP", "CAN" } },
                    new("Change one letter at a time: COLD → ? → CARD. The missing word means a length of string.", "CORD", "Change L to R first.", "COLD → CORD → CARD changes one letter each time.") { Choices = new[] { "CORD", "COAL", "HOLD", "BOLD" } },
                    new("Change one letter at a time: HAT → ? → HIT. The missing word means having a high temperature.", "HOT", "Change the middle vowel.", "HAT → HOT → HIT changes one letter each time.") { Choices = new[] { "HOT", "HUT", "BAT", "HAY" } },
                    new("Change one letter at a time: MAN → ? → PEN. The missing word means a cooking vessel.", "PAN", "Change the first letter first.", "MAN → PAN → PEN changes one letter each time.") { Choices = new[] { "PAN", "MAT", "MEN", "MAP" } },
                    new("Change one letter at a time: DOG → ? → LOG. The missing word means a layer of water droplets in air.", "FOG", "Change the first letter.", "DOG → FOG → LOG.") { Choices = new[] { "FOG", "DIG", "DOT", "DUG" } },
                    new("Change one letter at a time: BED → ? → BAT. The missing word means a wager.", "BET", "Change D to T first.", "BED → BET → BAT.") { Choices = new[] { "BET", "BID", "BUD", "BAG" } },
                    new("Change one letter at a time: PIN → ? → PET. The missing word is a writing instrument.", "PEN", "Change the middle letter.", "PIN → PEN → PET.") { Choices = new[] { "PEN", "PIG", "FIN", "PUN" } },
                    new("Change one letter at a time: WET → ? → SAT. The missing word means a collection of items.", "SET", "Change the first letter.", "WET → SET → SAT.") { Choices = new[] { "SET", "GET", "PET", "WAT" } },
                    new("Change one letter at a time: BAT → ? → COT. The missing word means a domestic feline.", "CAT", "Change the first letter.", "BAT → CAT → COT.") { Choices = new[] { "CAT", "BET", "BOT", "BAG" } },
                    new("Change one letter at a time: LOG → ? → FIG. The missing word means a layer of water droplets in air.", "FOG", "Change L to F.", "LOG → FOG → FIG.") { Choices = new[] { "FOG", "LEG", "LOT", "LAG" } },
                    new("Change one letter at a time: DOG → ? → POT. The middle word means a small mark.", "DOT", "Change G to T.", "DOG → DOT → POT.") { Choices = new[] { "DOT", "DIG", "LOG", "PIT" } },
                    new("Change one letter at a time: SAND → ? → BEND. The middle word means a group of musicians.", "BAND", "Change S to B.", "SAND → BAND → BEND.") { Choices = new[] { "BAND", "SEND", "HAND", "BOND" } },
                    new("Change one letter at a time: HEAT → ? → MEET. The missing word is food from animals.", "MEAT", "Change H to M.", "HEAT → MEAT → MEET.") { Choices = new[] { "MEAT", "HEAP", "MEAN", "MELT" } },
                    new("Change one letter at a time: FISH → ? → DASH. The missing word means a container for food.", "DISH", "Change F to D.", "FISH → DISH → DASH.") { Choices = new[] { "DISH", "FIST", "FISH", "DUST" } },
                    new("Change one letter at a time: CAME → ? → TAME. The middle word means a recreational activity.", "GAME", "Change C to G.", "CAME → GAME → TAME.") { Choices = new[] { "GAME", "CAME", "TAME", "GATE" } },
                    new("Change one letter at a time: BARK → ? → DART. The middle word means lacking light.", "DARK", "Change B to D.", "BARK → DARK → DART.") { Choices = new[] { "DARK", "BARK", "DART", "DARN" } },
                    new("Change one letter at a time: BOLD → ? → COLD. The middle word means a precious metal.", "GOLD", "Change B to G.", "BOLD → GOLD → COLD.") { Choices = new[] { "GOLD", "BOLT", "COLD", "GOLF" } },
                    new("Change one letter at a time: HAZE → ? → BARE. The middle word means a rabbit-like animal.", "HARE", "Change Z to R.", "HAZE → HARE → BARE.") { Choices = new[] { "HARE", "HAZE", "BARE", "HATE" } },
                    new("Change one letter at a time: COLD → ? → WORD. The middle word is a length of string.", "CORD", "Consider the clue carefully.", "Answer: CORD.") { Choices = new[] { "CORD", "COLD", "WORD", "CARD" } },
                    new("Change one letter at a time: BEAT → ? → BOOT. The middle word means a vessel that floats.", "BOAT", "Consider the clue carefully.", "Answer: BOAT.") { Choices = new[] { "BOAT", "BEAT", "BOOT", "BOLT" } },
                    new("Change one letter at a time: DUST → ? → JUST. The middle word means a strong flow of air.", "GUST", "Think about the stated relationship.", "DUST → GUST → JUST changes one letter each time.") { Choices = new[] { "GUST", "DUST", "JUST", "BUST" } },
                    new("Change one letter at a time: HEAT → ? → MEAL. The middle word means food eaten from animals.", "MEAT", "Think about the stated relationship.", "HEAT → MEAT → MEAL changes one letter each time.") { Choices = new[] { "MEAT", "HEAT", "MEAL", "SEAT" } },
                    new("Change one letter at a time: SAND → ? → LAND. The middle word means a musical group.", "BAND", "Use the stated clue.", "SAND → BAND → LAND.") { Choices = new[] { "BAND", "SAND", "LAND", "HAND" } },
                    new("Change one letter at a time: COAT → ? → GOAL. The middle word means a horned animal.", "GOAT", "Use the stated clue.", "COAT → GOAT → GOAL.") { Choices = new[] { "GOAT", "COAT", "GOAL", "BOAT" } },
                    new("Change one letter at a time: MIND → ? → WINE. The middle word means a mineral excavation.", "MINE", "Use the stated clue.", "MIND → MINE → WINE.") { Choices = new[] { "MINE", "MIND", "WINE", "WIND" } },
                    new("Change one letter at a time: BELL → ? → TALL. The middle word is a round plaything.", "BALL", "Use the stated clue.", "BELL → BALL → TALL.") { Choices = new[] { "BALL", "BELL", "TALL", "TELL" } },
                    new("Change one letter at a time: LATE → ? → LINE. The middle word is a narrow road.", "LANE", "Use the stated clue.", "LATE → LANE → LINE.") { Choices = new[] { "LANE", "LIME", "LATE", "LINE" } },
                    new("Change one letter at a time: MICE → ? → MATE. The middle word is a spice from nutmeg.", "MACE", "Use the stated clue.", "MICE → MACE → MATE.") { Choices = new[] { "MACE", "MITE", "MICE", "MATE" } },
                    new("Change one letter per step: COVE → ? → CORE. The middle word is a system of symbols.", "CODE", "Use the stated clue.", "V becomes D, then D becomes R.") { Choices = new[] { "CODE", "CONE", "COKE", "COTE" } },
                    new("Change one letter per step: SAND → ? → BEND. The middle word is a group of musicians.", "BAND", "Use the stated clue.", "S becomes B, then A becomes E.") { Choices = new[] { "BAND", "SEND", "BOND", "BIND" } },
                    new("Change one letter per step: TAME → ? → TIDE using a word for duration.", "TIME", "Use the stated clue.", "A becomes I and M becomes D.") { Choices = new[] { "TIME", "TAKE", "TILE", "TAPE" } },
                    new("Change one letter per step: BEAN → ? → BOAT using a word for a rhythmic pulse.", "BEAT", "Use the stated clue.", "N becomes T and E becomes O.") { Choices = new[] { "BEAT", "BOON", "BENT", "BEAR" } },
                    new("Change one letter per step: TONE → ? → TUBE. The middle word is a melody.", "TUNE", "Use the stated clue.", "O becomes U then N becomes B.") { Choices = new[] { "TUNE", "TOME", "TIDE", "TINE" } },
                    new("Change one letter per step: HOLE → ? → ROPE. The middle word means expectation of something good.", "HOPE", "Use the stated clue.", "L becomes P then H becomes R.") { Choices = new[] { "HOPE", "HIVE", "RIDE", "HOSE" } },
                    new("Change one letter per step: HALL → ? → BELL. The middle word is a sphere.", "BALL", "Use the stated clue.", "H becomes B then A becomes E.") { Choices = new[] { "BALL", "BILL", "BULL", "HILL" } },
                    new("Change one letter per step: BEND → ? → SAND. The middle word is a musical group.", "BAND", "Use the stated clue.", "E becomes A then B becomes S.") { Choices = new[] { "BAND", "BOND", "SEND", "HAND" } },
                    new("Change one letter per step: SINK → ? → SANG. The middle word means to perform a song.", "SING", "Use the stated clue.", "K becomes G then I becomes A.") { Choices = new[] { "SING", "SANK", "SAND", "RING" } },
                    new("Change one letter per step: BARK → ? → DARN. The middle word is a farm building.", "BARN", "Use the stated clue.", "K becomes N then B becomes D.") { Choices = new[] { "BARN", "DARK", "BANK", "BARD" } },
                     new("Change one letter per step: PAIL → ? → TALL. The middle word means an animal’s rear appendage.", "TAIL", "Use the stated clue.", "P becomes T then I becomes L.") { Choices = new[] { "TAIL", "MAIL", "PALE", "TALL" } },
                    new("Change one letter per step: MILD → ? → WILT. The middle word is the opposite of tame.", "WILD", "Use the stated clue.", "M becomes W then D becomes T.") { Choices = new[] { "WILD", "MILL", "MILE", "WILT" } },
                     new("Change one letter per step: MILE → ? → MATE. The middle word is the opposite of female.", "MALE", "Use the stated clue.", "MILE → MALE → MATE.") { Choices = new[] { "MALE", "MULE", "MALT", "MITE" } },
                    new("Change one letter per step: SAND → ? → BEND. The middle word means a musical group.", "BAND", "Use the stated clue.", "S becomes B then A becomes E.") { Choices = new[] { "BAND", "SEND", "SANG", "BENT" } },
                     new("Change one letter per step: BARK → ? → BURN. The middle word is a place for storing hay.", "BARN", "Use the stated clue.", "BARK → BARN → BURN.") { Choices = new[] { "BARN", "BANK", "BIRD", "BORN" } },
                    new("Change one letter per step: LIME → ? → LONE. The middle word is a narrow piece of written text.", "LINE", "Use the stated clue.", "LIME → LINE → LONE.") { Choices = new[] { "LINE", "LAME", "LIFE", "LION" } },
                     new("Change one letter per step: COLD → ? → CARD. The middle word is a rope-like strand.", "CORD", "Use the stated clue.", "COLD → CORD → CARD.") { Choices = new[] { "CORD", "COLD", "CARD", "CART" } },
                    new("Change one letter per step: FINE → ? → WINE. The middle word is a place where ore is extracted.", "MINE", "Use the stated clue.", "FINE → MINE → WINE.") { Choices = new[] { "MINE", "LINE", "VINE", "PINE" } },
                    new("Change one letter per step. HARE → ? → CORE with a middle word meaning concern.", "CARE", "Use the stated clue.", "H to C then A to O.") { Choices = new[] { "CARE", "HIRE", "CURE", "HARD" } },
                    new("Change one letter per step. SAIL → ? → TALL with a middle word meaning a rear appendage.", "TAIL", "Use the stated clue.", "S to T then I to L.") { Choices = new[] { "TAIL", "SAID", "MALL", "TOIL" } },
                    new("Change one letter per step: BUN → ? → FUN. The middle word means to sprint.", "RUN", "Change the first letter.", "BUN and FUN both differ from RUN by one letter.") { Choices = new[] { "RUN", "RUB", "RUG" } },
                    new("Change one letter per step: MUD → ? → RUG. The middle word holds coffee.", "MUG", "Replace the final D.", "MUG differs by one letter from each end.") { Choices = new[] { "MUG", "CUP", "POT" } },
                    new("Change one letter per step: TAP → ? → SIP. Which middle word means a gratuity?", "TIP", "Change the vowel.", "TIP differs by one letter from each.") { Choices = new[] { "TIP", "TOP", "TIE" } },
                    new("Change one letter per step: BED → ? → BAN. The middle word means poor in quality.", "BAD", "Change the vowel.", "BED and BAN both neighbor BAD.") { Choices = new[] { "BAD", "SAD", "BAG" } },
                    new("Change one letter per step: BEND → ? → WIND. The middle word means to tie or fasten.", "BIND", "Apply the stated clue.", "BEND to BIND to WIND.") { Choices = new[] { "BIND", "BAND", "WEND", "WILD" } },
                    new("Change one letter per step: PILE → ? → PINE. The middle word names a channel for carrying fluid.", "PIPE", "Apply the stated clue.", "PILE to PIPE to PINE.") { Choices = new[] { "PIPE", "PINE", "PIKE", "PILE" } },
                    new("Change one letter per step: COAT → ? → BOOT. The middle word names a small vessel for travelling on water.", "BOAT", "Apply the stated clue.", "COAT to BOAT to BOOT.") { Choices = new[] { "BOAT", "BEAT", "GOAT", "BOLT" } },
                    new("Change one letter per step: RUST → ? → BUST. The middle word means a brief burst of wind.", "GUST", "Apply the stated clue.", "RUST to GUST to BUST.") { Choices = new[] { "GUST", "DUST", "MUST", "LUST" } },
                    new("One letter each move: FIG → ? → FAN. A swimming appendage.", "FIN", "Ends in N.", "G changes to N then I to A.") { Choices = new[] { "FIN", "FIT", "FOG" } },
                    new("One letter each move: RAG → ? → BAT. A small mammal.", "RAT", "Check both ends.", "Change G to T then R to B.") { Choices = new[] { "RAT", "BUG", "RUN" } },
                    new("One letter each move: MAP → ? → CUP. A hat.", "CAP", "Starts with C.", "M becomes C then A becomes U.") { Choices = new[] { "CAP", "MAT", "MOP" } },
                    new("One letter each move: PIN → ? → POT. A hole.", "PIT", "Ends with T.", "N becomes T then I becomes O.") { Choices = new[] { "PIT", "PAN", "PET" } },
                    new("One letter each step: FIN → ? → PAN. A small fastener.", "PIN", "Starts P.", "FIN to PIN to PAN.") { Choices = new[] { "PIN", "FUN", "FAN" } },
                    new("One letter each step: LOG → ? → BAG. A marsh.", "BOG", "Starts B.", "LOG to BOG to BAG.") { Choices = new[] { "BOG", "LAG", "BUG" } },
            
                    new("Change one letter at a time: HIT → ? → HOP. The missing word means warm.", "HOT", "Change the middle letter first.", "HIT → HOT → HOP changes one letter at each step.") { Choices = new[] { "HOT", "HAT", "HIP", "HUT" } },
                    new("Change one letter at a time: BAG → ? → PIG. The missing word means large.", "BIG", "Change the vowel first.", "BAG → BIG → PIG changes one letter at each step.") { Choices = new[] { "BIG", "BUG", "BAT", "BIN" } },
                    new("Change one letter at a time: FAN → ? → FIT. The missing word is part of a fish.", "FIN", "Change the middle letter first.", "FAN → FIN → FIT changes one letter at each step.") { Choices = new[] { "FIN", "FUN", "FAT", "FEN" } },
                    new("Change one letter at a time: MATE → ? → SITE. The missing word is a tiny arachnid.", "MITE", "Change the second letter first.", "MATE → MITE → SITE changes one letter at each step.") { Choices = new[] { "MITE", "MUTE", "MINE", "MALT" } },
                    new("Change one letter at a time: DOG → ? → DIG. The missing word is a hollow place in the ground.", "DUG", "Change the middle letter first.", "DOG → DUG → DIG changes one letter at each step.") { Choices = new[] { "DUG", "BUG", "BAG", "DAY" } },
                    new("Change one letter at a time: PIN → ? → PEN. The missing word is a cooking vessel.", "PAN", "Change the middle letter first.", "PIN → PAN → PEN changes one letter at each step.") { Choices = new[] { "PAN", "PUN", "PAT", "PIT" } },
                    new("Change one letter at a time: BUG → ? → BIG. The missing word means a container.", "BAG", "Change the middle letter first.", "BUG → BAG → BIG changes one letter at each step.") { Choices = new[] { "BAG", "BUG", "BIG", "BEG" } },
                    new("Change one letter at a time: FAR → ? → FOR. The missing word means animal hair.", "FUR", "Change the middle letter first.", "FAR → FUR → FOR changes one letter at each step.") { Choices = new[] { "FUR", "FAR", "FOR", "FIR" } },
                    new("Change one letter at a time: HAT → ? → HOT. The missing word means a small hut.", "HUT", "Change one letter in HAT, then one in HOT.", "HAT → HUT → HOT changes one letter at each step.") { Choices = new[] { "HUT", "HAT", "HOT", "HIT" } },
                    new("Change one letter at a time: SIT → ? → SAT. The missing word means to place gently.", "SET", "Change the middle letter twice.", "SIT → SET → SAT changes one letter at each step.") { Choices = new[] { "SET", "SIT", "SAT", "SOT" } },
                    new("Change one letter at a time: FAR → ? → FIR. The missing word means an animal's coat.", "FUR", "Change one letter twice.", "FAR → FUR → FIR changes one letter at each step.") { Choices = new[] { "FUR", "FAR", "FIR", "FOR" } },
                    new("Change one letter at a time: NET → ? → NOT. The missing word means an insect egg.", "NIT", "Change one letter twice.", "NET → NIT → NOT changes one letter at each step.") { Choices = new[] { "NIT", "NET", "NOT", "NUT" } },
                    new("Change one letter at a time: HOT → ? → HAT. The missing word means to strike.", "HIT", "Change one letter twice.", "HOT → HIT → HAT changes one letter at each step.") { Choices = new[] { "HIT", "HOT", "HAT", "HUT" } },
                    new("Change one letter at a time: PIN → ? → PAN. The missing word means a writing instrument.", "PEN", "Change one letter twice.", "PIN → PEN → PAN changes one letter at each step.") { Choices = new[] { "PEN", "PIN", "PAN", "PUN" } },
                    new("Change one letter at a time: CAT → ? → CUT. The missing word means a small bed.", "COT", "Change one letter twice.", "CAT → COT → CUT changes one letter at each step.") { Choices = new[] { "COT", "CAT", "CUT", "CAP" } },
                    new("Change one letter at a time: BUG → ? → BIG. The missing word means a sack or container.", "BAG", "Change one letter twice.", "BUG → BAG → BIG changes one letter at each step.") { Choices = new[] { "BAG", "BUG", "BIG", "BOG" } },
                    new("Change one letter at a time: HOT → ? → HAT. The missing word means to strike lightly.", "HIT", "Change the vowel twice.", "HOT → HIT → HAT changes one letter at each step.") { Choices = new[] { "HIT", "HOT", "HAT", "HUT" } },
                    new("Change one letter at a time: CAT → ? → CAR. The missing word means a metal container.", "CAN", "Change one letter twice.", "CAT → CAN → CAR changes one letter at each step.") { Choices = new[] { "CAN", "CAT", "CAR", "CUT" } },
                    new("Change one letter at a time: HOT → ? → HUT. The missing word means to strike.", "HIT", "Change the vowel.", "HOT → HIT → HUT changes one letter each time.") { Choices = new[] { "HIT", "HAT", "HUT", "HOT" } },
                    new("Change one letter at a time: PEN → ? → PIN. The missing word is a metal container.", "PAN", "Change the vowel.", "PEN → PAN → PIN changes one letter each time.") { Choices = new[] { "PAN", "PEN", "PIN", "PUN" } },
                    new("Change one letter at a time: CAT → ? → COT. The middle word means to divide with a knife.", "CUT", "Change the vowel.", "CAT → CUT → COT changes one letter each time.") { Choices = new[] { "CUT", "CAT", "CUP", "COT" } },
                    new("Change one letter at a time: MAP → ? → TOP. The middle word means a light touch.", "TAP", "Change the first letter first.", "MAP → TAP → TOP changes one letter each time.") { Choices = new[] { "TAP", "MAP", "TIP", "TOP" } },
                    new("Change one letter at a time: WARM → ? → FORM. The middle word is a small legless creature.", "WORM", "Think of a crawling animal.", "WARM → WORM → FORM changes one letter each time.") { Choices = new[] { "WORM", "WARM", "FORM", "WORD" } },
                    new("Change one letter at a time: LATE → ? → GATE. The middle word means to dislike strongly.", "HATE", "Think of a strong feeling.", "LATE → HATE → GATE changes one letter each time.") { Choices = new[] { "HATE", "LATE", "GATE", "MATE" } },
                    new("Change one letter at a time: LINE → ? → LANE. The middle word means of good quality.", "FINE", "Change L to F, then I to A.", "LINE → FINE → LANE changes one letter each time.") { Choices = new[] { "FINE", "LINE", "LANE", "FIRE" } },
                    new("Change one letter at a time: COLD → ? → CARD. The middle word is a string or rope.", "CORD", "Change L to R, then O to A.", "COLD → CORD → CARD changes one letter each time.") { Choices = new[] { "CORD", "CARD", "CROP", "CORE" } }
                }));
            case 28:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Choose the correctly spelled word.", "committee", "Double m, double t, double e.", "Committee has two m's, two t's and two e's.") { Choices = new[] { "committee", "commitee", "comittee", "committe" } },
                    new("Choose the correctly spelled word.", "acquiesce", "Remember the c after the e.", "Acquiesce ends with -esce.") { Choices = new[] { "acquiesce", "acquiese", "aquiesce", "acquiesc" } },
                    new("Choose the correctly spelled word.", "accommodate", "Two c's and two m's.", "Accommodate contains double c and double m.") { Choices = new[] { "accommodate", "accomodate", "acommodate", "accommadate" } },
                    new("Choose the correctly spelled word.", "necessary", "One c, two s's.", "Necessary contains one c and two s's.") { Choices = new[] { "necessary", "neccessary", "necesary", "necessery" } },
                    new("Choose the correctly spelled word.", "separate", "The middle vowel is a.", "Separate has an a between p and r.") { Choices = new[] { "separate", "seperate", "seperrate", "separrate" } },
                    new("Choose the correctly spelled word.", "rhythm", "No ordinary vowel letter.", "Rhythm is spelled r-h-y-t-h-m.") { Choices = new[] { "rhythm", "rythm", "rhythym", "rythym" } },
                    new("Choose the correctly spelled word.", "definitely", "Think of 'finite'.", "Definitely contains finite.") { Choices = new[] { "definitely", "definately", "definatly", "definetely" } },
                    new("Choose the correctly spelled word.", "occasion", "Two c's, one s.", "Occasion has two c's and one s.") { Choices = new[] { "occasion", "ocasion", "occassion", "occation" } },
                    new("Choose the correctly spelled word.", "privilege", "The final syllable starts with l.", "Privilege is correctly spelled.") { Choices = new[] { "privilege", "priviledge", "privelege", "privilej" } },
                    new("Choose the correctly spelled word.", "calendar", "The final vowel is a.", "Calendar is correctly spelled.") { Choices = new[] { "calendar", "calender", "calandar", "callendar" } },
                    new("Choose the correctly spelled word.", "maintenance", "Think of maintaining.", "Maintenance is correctly spelled.") { Choices = new[] { "maintenance", "maintainance", "maintenence", "maintanance" } },
                    new("Choose the correctly spelled word.", "recommend", "One c, two m's.", "Recommend contains one c and two m's.") { Choices = new[] { "recommend", "reccommend", "recomend", "recommmend" } },
                    new("Choose the correctly spelled word.", "conscience", "Remember the science ending.", "Conscience is spelled c-o-n-s-c-i-e-n-c-e.") { Choices = new[] { "conscience", "concience", "consience", "consciense" } },
                    new("Choose the correctly spelled word.", "restaurant", "Remember the au sequence.", "Restaurant is spelled r-e-s-t-a-u-r-a-n-t.") { Choices = new[] { "restaurant", "restaraunt", "resturant", "restaurent" } },
                    new("Choose the correctly spelled word.", "embarrass", "Double r and double s.", "Embarrass is correctly spelled.") { Choices = new[] { "embarrass", "embarass", "embarras", "embarrasss" } },
                    new("Choose the correctly spelled word.", "pronunciation", "The noun has nun rather than noun.", "Pronunciation is correctly spelled.") { Choices = new[] { "pronunciation", "pronounciation", "pronunciaton", "pronounciaton" } },
                    new("Choose the correctly spelled word.", "liaison", "Remember iai.", "Liaison has iai.") { Choices = new[] { "liaison", "liason", "liaizon", "lision" } },
                    new("Choose the correctly spelled word.", "exaggerate", "Double g.", "Exaggerate has two g letters.") { Choices = new[] { "exaggerate", "exagerate", "exagerrate", "exaggerrate" } },
                    new("Choose the correctly spelled word.", "mnemonic", "Remember the initial mn.", "Mnemonic is correct.") { Choices = new[] { "mnemonic", "nemonic", "mneumonic", "mnemonik" } },
                    new("Choose the correctly spelled word.", "onomatopoeia", "Remember the sequence poeia.", "Onomatopoeia is correct.") { Choices = new[] { "onomatopoeia", "onomatopeia", "onomatopoea", "onomatopoiea" } },
                    new("Choose the correctly spelled word.", "idiosyncrasy", "Consider the clue carefully.", "Answer: idiosyncrasy.") { Choices = new[] { "idiosyncrasy", "idiosyncracy", "ideosyncrasy", "idiosincrasy" } },
                    new("Choose the correctly spelled word.", "subterranean", "Consider the clue carefully.", "Answer: subterranean.") { Choices = new[] { "subterranean", "subteranean", "subterraneen", "subterranian" } },
                    new("Choose the correctly spelled word.", "fluorescent", "Think about the stated relationship.", "Notice the sequence fluor.") { Choices = new[] { "fluorescent", "flourescent", "fluorecent", "fluoresant" } },
                    new("Choose the correctly spelled word.", "chrysanthemum", "Think about the stated relationship.", "Notice chrys and anthemum.") { Choices = new[] { "chrysanthemum", "crysanthemum", "chrysanthemun", "chrysanthimum" } },
                    new("Choose the correctly spelled word.", "conscientious", "Use the stated clue.", "The sequence scient occurs in conscientious.") { Choices = new[] { "conscientious", "concientious", "consciencious", "conscientous" } },
                    new("Choose the correctly spelled word.", "entrepreneur", "Use the stated clue.", "Entrepreneur has the sequence pren.") { Choices = new[] { "entrepreneur", "entrepeneur", "entreprenuer", "entrapreneur" } },
                    new("Choose the correctly spelled word.", "miscellaneous", "Use the stated clue.", "Miscellaneous contains cellan.") { Choices = new[] { "miscellaneous", "miscellanious", "miscelaneous", "miscellaneus" } },
                    new("Choose the correctly spelled word.", "idempotent", "Use the stated clue.", "Idempotent contains potent.") { Choices = new[] { "idempotent", "idempodent", "idempotant", "idempotnent" } },
                    new("Choose the correctly spelled word.", "acquaintance", "Use the stated clue.", "Acquaintance has the sequence cqu.") { Choices = new[] { "acquaintance", "aquaintance", "acquaintence", "accquaintance" } },
                    new("Choose the correctly spelled word.", "perseverance", "Use the stated clue.", "Perseverance ends with erance.") { Choices = new[] { "perseverance", "perseverence", "perserverance", "persevarance" } },
                    new("Choose the correctly spelled word.", "silhouette", "Use the stated clue.", "It ends in ette.") { Choices = new[] { "silhouette", "silouette", "silhuette", "sillhouette" } },
                    new("Choose the correctly spelled word.", "bibliographer", "Use the stated clue.", "The opening is biblio and the ending is grapher.") { Choices = new[] { "bibliographer", "bibliogropher", "biblliographer", "bibliografer" } },
                    new("Choose the correctly spelled word.", "calligraphy", "Use the stated clue.", "The word begins with calli.") { Choices = new[] { "calligraphy", "caligraphy", "calligraphey", "calligrafy" } },
                    new("Choose the correctly spelled word.", "cartography", "Use the stated clue.", "It ends in graphy.") { Choices = new[] { "cartography", "cartogrophy", "cartograffy", "kartography" } },
                    new("Choose the correctly spelled word.", "palaeography", "Use the stated clue.", "The British spelling starts with palaeo.") { Choices = new[] { "palaeography", "palaeograffy", "palaeogrophy", "paleogrophy" } },
                    new("Choose the correctly spelled word.", "quintessential", "Use the stated clue.", "The ending is essential.") { Choices = new[] { "quintessential", "quintesential", "quintessencial", "quintecential" } },
                    new("Choose the correctly spelled word.", "iridescent", "Use the stated clue.", "The opening has a single r.") { Choices = new[] { "iridescent", "irridescent", "iridecent", "irridessent" } },
                    new("Choose the correctly spelled word.", "effervescent", "Use the stated clue.", "It begins with effer and ends with scent.") { Choices = new[] { "effervescent", "efervescent", "effervessent", "effervescant" } },
                    new("Choose the correctly spelled word.", "bureaucracy", "Use the stated clue.", "It begins with bureau.") { Choices = new[] { "bureaucracy", "bureacracy", "bureaucrasy", "bueraucracy" } },
                    new("Choose the correctly spelled word.", "dichotomy", "Use the stated clue.", "The middle is chot.") { Choices = new[] { "dichotomy", "dichotemy", "dicotomy", "dichotamy" } },
                     new("Choose the correctly spelled word.", "incontrovertible", "Use the stated clue.", "The spelling ends in vertible.") { Choices = new[] { "incontrovertible", "incontrovertable", "incontrovertibel", "incontrovertibl" } },
                    new("Choose the correctly spelled word.", "perspicacious", "Use the stated clue.", "The sequence is spicacious.") { Choices = new[] { "perspicacious", "perspicatious", "perspicacous", "perspecacious" } },
                     new("Choose the correctly spelled word.", "synecdoche", "Use the stated clue.", "The sequence is synec-doche.") { Choices = new[] { "synecdoche", "synecdochy", "synechdoche", "synedoche" } },
                    new("Choose the correctly spelled word.", "appoggiatura", "Use the stated clue.", "The spelling has double p and double g.") { Choices = new[] { "appoggiatura", "apoggiatura", "appogiatura", "appoggiatoura" } },
                     new("Which spelling is correct?", "acquiesce", "Use the stated clue.", "Acquiesce is the standard spelling.") { Choices = new[] { "acquiesce", "acquiese", "aquiesce", "acquiesse" } },
                    new("Which spelling is correct?", "idiosyncrasy", "Use the stated clue.", "Idiosyncrasy is the standard spelling.") { Choices = new[] { "idiosyncrasy", "idiosyncracy", "idiosyncrisy", "idiosyncrasyy" } },
                     new("Which spelling is correct?", "silhouette", "Use the stated clue.", "Silhouette is the standard spelling.") { Choices = new[] { "silhouette", "silouette", "silhuette", "silhouete" } },
                    new("Which spelling is correct?", "onomatopoeia", "Use the stated clue.", "Onomatopoeia is the standard spelling.") { Choices = new[] { "onomatopoeia", "onomatopeia", "onomatopioa", "onomatopoea" } },
                    new("Choose the correctly spelled word.", "vicissitude", "Use the stated clue.", "Two adjacent s letters.") { Choices = new[] { "vicissitude", "vicisitude", "vissicitude", "vicissitood" } },
                    new("Choose the correctly spelled word.", "hieroglyphic", "Use the stated clue.", "The opening is hiero.") { Choices = new[] { "hieroglyphic", "heiroglyphic", "hierogliphyc", "hieroglyfic" } },
                    new("Which spelling describes a person who studies insects?", "entomologist", "Think entomology.", "An entomologist studies insects.") { Choices = new[] { "entomologist", "entamologist", "entomoligist" } },
                    new("Which spelling names a small ship for pleasure?", "yacht", "Look for ch.", "Yacht ends with cht.") { Choices = new[] { "yacht", "yatch", "yacth" } },
                    new("Which spelling means the study of birds?", "ornithology", "Think ornithologist.", "Ornithology contains th.") { Choices = new[] { "ornithology", "ornitology", "ornitholagy" } },
                    new("Choose the spelling for the art of beautiful handwriting.", "calligraphy", "A double consonant.", "Calligraphy starts with calli.") { Choices = new[] { "calligraphy", "caligraphy", "calligrafy" } },
                    new("Choose the spelling of fine ornamental metalwork made with wire.", "filigree", "Apply the stated clue.", "Filigree is the standard spelling.") { Choices = new[] { "filigree", "filligree", "filagree", "filigry" } },
                    new("Choose the spelling of a person who studies inscriptions.", "epigrapher", "Apply the stated clue.", "Epigraphy is the study of inscriptions.") { Choices = new[] { "epigrapher", "epigrafer", "epigraphar", "epigraphor" } },
                    new("Choose the spelling of a musical term meaning gradually becoming louder.", "crescendo", "Apply the stated clue.", "Crescendo is the standard spelling.") { Choices = new[] { "crescendo", "cressendo", "crecendo", "creschendo" } },
                    new("Choose the spelling of the scientific study of fungi.", "mycology", "Apply the stated clue.", "Mycology is the standard spelling.") { Choices = new[] { "mycology", "mycollogy", "mycolagy", "mykology" } },
                    new("Which spelling names the study of fungi?", "mycology", "Starts with myco.", "Mycology concerns fungi.") { Choices = new[] { "mycology", "micology", "mycollogy" } },
                    new("Which spelling means a small model world?", "microcosm", "Think cosmos.", "Micro plus cosm.") { Choices = new[] { "microcosm", "microcosim", "microcozm" } },
                    new("Which spelling names the study of fish?", "ichthyology", "Think ichthys.", "Ichthyology studies fish.") { Choices = new[] { "ichthyology", "icthyology", "ichthiology" } },
                    new("Which spelling means a miniature tree grown in a pot?", "bonsai", "Ends in ai.", "Bonsai is the conventional spelling.") { Choices = new[] { "bonsai", "bonzai", "bonsay" } },
                    new("Which spelling names a portable shelter from rain?", "umbrella", "Double L.", "Umbrella has two Ls.") { Choices = new[] { "umbrella", "umbrelah", "umberella" } },
                    new("Which spelling names a person who repairs water pipes?", "plumber", "Silent B.", "Plumber keeps the B.") { Choices = new[] { "plumber", "plummer", "plumer" } },
            
                    new("Choose the correctly spelled word.", "questionnaire", "The middle has double n.", "Questionnaire is spelled q-u-e-s-t-i-o-n-n-a-i-r-e.") { Choices = new[] { "questionnaire", "questionaire", "questionnare", "questionairre" } },
                    new("Choose the correctly spelled word.", "occurrence", "Two c letters and two r letters.", "Occurrence contains double c and double r.") { Choices = new[] { "occurrence", "occurence", "occurrance", "ocurrence" } },
                    new("Choose the correctly spelled word.", "millennium", "Double l and double n.", "Millennium is spelled m-i-l-l-e-n-n-i-u-m.") { Choices = new[] { "millennium", "millenium", "milennium", "milenium" } },
                    new("Choose the correctly spelled word.", "Mediterranean", "Double r after the t.", "Mediterranean is spelled M-e-d-i-t-e-r-r-a-n-e-a-n.") { Choices = new[] { "Mediterranean", "Mediteranean", "Medditerranean", "Mediterranian" } },
                    new("Choose the correctly spelled word.", "Caribbean", "Double b in the middle.", "Caribbean is spelled C-a-r-i-b-b-e-a-n.") { Choices = new[] { "Caribbean", "Caribean", "Carribbean", "Caribbian" } },
                    new("Choose the correctly spelled word.", "hemorrhage", "Double r followed by h.", "Hemorrhage is spelled h-e-m-o-r-r-h-a-g-e.") { Choices = new[] { "hemorrhage", "hemorrage", "hemorhage", "hemorrhagy" } },
                    new("Choose the correctly spelled word.", "acknowledgment", "Keep the d and avoid an extra e.", "Acknowledgment is spelled a-c-k-n-o-w-l-e-d-g-m-e-n-t.") { Choices = new[] { "acknowledgment", "acknowlegment", "acknowledgemant", "aknowledgment" } },
                    new("Choose the correctly spelled word.", "consensus", "End with sus, not sus.", "Consensus is spelled c-o-n-s-e-n-s-u-s.") { Choices = new[] { "consensus", "concensus", "consenus", "consenssus" } },
                    new("Choose the correctly spelled word.", "camouflage", "Keep the silent u after the o.", "Camouflage is spelled c-a-m-o-u-f-l-a-g-e.") { Choices = new[] { "camouflage", "camoflage", "camouflague", "camoufladge" } },
                    new("Choose the correctly spelled word.", "occurred", "Double the c and the r.", "Occurred is spelled o-c-c-u-r-r-e-d.") { Choices = new[] { "occurred", "occured", "ocurred", "occurrd" } },
                    new("Choose the correctly spelled word.", "sergeant", "The first vowel pair is ea.", "Sergeant is spelled s-e-r-g-e-a-n-t.") { Choices = new[] { "sergeant", "sargeant", "sergant", "sargant" } },
                    new("Choose the correctly spelled word.", "seize", "The vowel pair is ei.", "Seize is spelled s-e-i-z-e.") { Choices = new[] { "seize", "sieze", "sease", "seizee" } },
                    new("Choose the correctly spelled word.", "accommodate", "Double c and double m.", "Accommodate is spelled a-c-c-o-m-m-o-d-a-t-e.") { Choices = new[] { "accommodate", "acommodate", "accomodate", "acommoddate" } },
                    new("Choose the correctly spelled word.", "necessary", "One c and two s's.", "Necessary is spelled n-e-c-e-s-s-a-r-y.") { Choices = new[] { "necessary", "neccessary", "necesary", "necessery" } },
                    new("Choose the correctly spelled word.", "definitely", "No a after the e.", "Definitely is spelled d-e-f-i-n-i-t-e-l-y.") { Choices = new[] { "definitely", "definately", "definitly", "definatly" } },
                    new("Choose the correctly spelled word.", "occurrence", "Double c, double r, one r before nce.", "Occurrence is spelled o-c-c-u-r-r-e-n-c-e.") { Choices = new[] { "occurrence", "occurence", "ocurrence", "occurrance" } },
                    new("Choose the correctly spelled word.", "harass", "One r and two s's.", "Harass is spelled h-a-r-a-s-s.") { Choices = new[] { "harass", "harrass", "haras", "harras" } },
                    new("Choose the correctly spelled word.", "supersede", "The ending is -sede, not -cede.", "Supersede is spelled s-u-p-e-r-s-e-d-e.") { Choices = new[] { "supersede", "supercede", "superseed", "supersead" } },
                    new("Choose the correctly spelled word.", "definite", "It ends in -ite.", "Definite is spelled d-e-f-i-n-i-t-e.") { Choices = new[] { "definite", "definate", "definete", "definit" } },
                    new("Choose the correctly spelled word.", "hierarchy", "The middle has -erarch-.", "Hierarchy is spelled h-i-e-r-a-r-c-h-y.") { Choices = new[] { "hierarchy", "heirarchy", "hierachy", "hierarchie" } },
                    new("Choose the correctly spelled word.", "independent", "It ends in -ent.", "Independent is spelled i-n-d-e-p-e-n-d-e-n-t.") { Choices = new[] { "independent", "independant", "indipendent", "independnt" } },
                    new("Choose the correctly spelled word.", "weird", "It is an exception to the ei rule.", "Weird is spelled w-e-i-r-d.") { Choices = new[] { "weird", "wierd", "wered", "weerd" } },
                    new("Choose the correctly spelled word.", "connoisseur", "Double n, double s.", "Connoisseur is spelled c-o-n-n-o-i-s-s-e-u-r.") { Choices = new[] { "connoisseur", "connaisseur", "connoiseur", "connosieur" } },
                    new("Choose the correctly spelled word.", "bureaucrat", "Ends with -crat.", "Bureaucrat is spelled b-u-r-e-a-u-c-r-a-t.") { Choices = new[] { "bureaucrat", "beaurocrat", "bureaucratte", "buraucrat" } },
                    new("Choose the correctly spelled word.", "guerrilla", "Double r, then -illa.", "Guerrilla is spelled g-u-e-r-r-i-l-l-a.") { Choices = new[] { "guerrilla", "guerilla", "guerrila", "guerila" } },
                    new("Choose the correctly spelled word.", "chiaroscuro", "Begins chiaro-.", "Chiaroscuro is spelled c-h-i-a-r-o-s-c-u-r-o.") { Choices = new[] { "chiaroscuro", "chiaroscurro", "chiroscuro", "chiarosccuro" } }
                }));
            case 29:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Dee finishes after Bea. Bea finishes after Ari. Cy finishes before Ari. Who finishes last?", "Dee", "Build the order from first to last.", "The order is Cy, Ari, Bea, Dee.") { Choices = new[] { "Dee", "Bea", "Ari", "Cy" } },
                    new("Lin sits between Kai and Mira. Kai sits left of Mira. Who sits on the left end?", "Kai", "Place the middle person first.", "Left to right: Kai, Lin, Mira.") { Choices = new[] { "Kai", "Lin", "Mira", "Cannot determine" } },
                    new("Ari arrives before Bea. Bea arrives before Cy. Who arrives last?", "Cy", "Follow the order.", "Ari, Bea, then Cy.") { Choices = new[] { "Cy", "Ari", "Bea", "Cannot determine" } },
                    new("Red is above blue. Green is below blue. Which is highest?", "red", "Compare vertical positions.", "Red is above both others.") { Choices = new[] { "red", "blue", "green", "Cannot determine" } },
                    new("Ivo is older than Lin. Lin is older than Mara. Who is youngest?", "Mara", "Read the ages as a chain.", "Mara is younger than both.") { Choices = new[] { "Mara", "Ivo", "Lin", "Cannot determine" } },
                    new("Oak is taller than pine. Birch is taller than oak. Which is shortest?", "pine", "Order the heights.", "Pine, oak, birch.") { Choices = new[] { "pine", "oak", "birch", "Cannot determine" } },
                    new("Mina finishes before Jo. Jo finishes before Lee. Who finishes first?", "Mina", "Follow the order.", "Mina precedes Jo and Lee.") { Choices = new[] { "Mina", "Jo", "Lee", "Cannot determine" } },
                    new("A shelf is below the desk and the floor is below the shelf. Which is highest?", "desk", "Order vertically.", "Desk, shelf, floor.") { Choices = new[] { "desk", "shelf", "floor", "Cannot determine" } },
                    new("Ivy arrives after Mo, who arrives after Lou. Who arrives last?", "Ivy", "Read from earliest to latest.", "Lou, Mo, then Ivy.") { Choices = new[] { "Ivy", "Mo", "Lou", "Cannot determine" } },
                    new("A red folder is above a green folder, and the blue folder is above the red folder. Which is lowest?", "green", "Compare all three.", "Green is below red and blue.") { Choices = new[] { "green", "red", "blue", "Cannot determine" } },
                    new("The blue book is above the red book. The yellow book is above the blue book. Which is highest?", "yellow", "Follow the order.", "Yellow is above blue and red.") { Choices = new[] { "yellow", "blue", "red", "Cannot determine" } },
                    new("Ana finished after Ben but before Cam. Who finished second?", "Ana", "Order all three.", "Ben, Ana, Cam.") { Choices = new[] { "Ana", "Ben", "Cam", "Cannot determine" } },
                    new("Iris finishes before Jo; Kai finishes before Iris. Who finishes first?", "Kai", "Put the names in order.", "Kai, Iris, Jo.") { Choices = new[] { "Kai", "Iris", "Jo", "Cannot determine" } },
                    new("A bronze box is below silver; gold is above silver. Which is lowest?", "bronze", "Compare heights.", "Bronze is below silver and gold.") { Choices = new[] { "bronze", "silver", "gold", "Cannot determine" } },
                    new("Lena is ahead of Mo; Nia is ahead of Lena. Who is last?", "Mo", "Follow the order.", "Nia, Lena, Mo.") { Choices = new[] { "Mo", "Lena", "Nia", "Cannot determine" } },
                    new("A copper plate is below tin and tin is below zinc. Which is highest?", "zinc", "Compare vertical positions.", "Zinc is highest.") { Choices = new[] { "zinc", "tin", "copper", "Cannot determine" } },
                    new("A red cup is left of blue; blue is left of green. Which is rightmost?", "green", "Follow the order.", "Green is rightmost.") { Choices = new[] { "green", "red", "blue", "Cannot determine" } },
                    new("Lee arrives after Ana; Ana arrives after Eve. Who arrives first?", "Eve", "Follow the chain.", "Eve arrives first.") { Choices = new[] { "Eve", "Lee", "Ana", "Cannot determine" } },
                    new("The silver cup is above gold; gold is above bronze. Which is lowest?", "bronze", "Follow the order.", "Bronze is lowest.") { Choices = new[] { "bronze", "gold", "silver", "Cannot determine" } },
                    new("Mara leaves before Niko; Niko leaves before Una. Who leaves last?", "Una", "Follow the chain.", "Una leaves last.") { Choices = new[] { "Una", "Mara", "Niko", "Cannot determine" } },
                    new("A green cup is left of red; red is left of white. Which is leftmost?", "green", "Consider the clue carefully.", "Answer: green.") { Choices = new[] { "green", "red", "white", "Neither" } },
                    new("Uma arrives after Pia; Pia arrives after Kit. Who arrives last?", "Uma", "Consider the clue carefully.", "Answer: Uma.") { Choices = new[] { "Uma", "Pia", "Kit", "Neither" } },
                    new("A bronze box is above silver; silver is above jade. Which is lowest?", "jade", "Think about the stated relationship.", "Jade is below both.") { Choices = new[] { "jade", "silver", "bronze", "Cannot determine" } },
                    new("Tari finishes before Noor; Noor finishes before Ivo. Who finishes in the middle?", "Noor", "Think about the stated relationship.", "Tari, Noor, Ivo.") { Choices = new[] { "Noor", "Tari", "Ivo", "Cannot determine" } },
                    new("A violet ribbon is longer than gold; gold is longer than teal. Which is shortest?", "teal", "Use the stated clue.", "Teal is shorter than both.") { Choices = new[] { "teal", "violet", "gold", "Cannot determine" } },
                    new("Ren enters after Uma but before Zed. Who enters second?", "Ren", "Use the stated clue.", "The order is Uma, Ren, Zed.") { Choices = new[] { "Ren", "Uma", "Zed", "Cannot determine" } },
                    new("A jade bead is heavier than amber, and amber is heavier than glass. Which is lightest?", "glass", "Use the stated clue.", "Glass is lighter than both.") { Choices = new[] { "glass", "jade", "amber", "Cannot determine" } },
                    new("Ona arrives before Pia, who arrives before Rae. Who arrives last?", "Rae", "Use the stated clue.", "The order is Ona, Pia, Rae.") { Choices = new[] { "Rae", "Ona", "Pia", "Cannot determine" } },
                    new("Lia sits before Mo, and Mo sits before Nia in a single row from left to right. Who is in the middle?", "Mo", "Use the stated clue.", "Mo is between Lia and Nia.") { Choices = new[] { "Mo", "Lia", "Nia", "Cannot determine" } },
                    new("A copper rod is shorter than a brass rod, and a steel rod is longer than the brass rod. Which is longest?", "steel", "Use the stated clue.", "The steel rod exceeds both.") { Choices = new[] { "steel", "copper", "brass", "Cannot determine" } },
                    new("Rae finishes before Kit but after Sam. Who finishes first?", "Sam", "Use the stated clue.", "Sam precedes Rae, then Kit.") { Choices = new[] { "Sam", "Rae", "Kit" } },
                    new("Pine is north of Cove and south of Bay. Which is southernmost?", "Cove", "Use the stated clue.", "Bay, Pine, Cove from north to south.") { Choices = new[] { "Cove", "Pine", "Bay" } },
                    new("The index follows the glossary, which follows the appendix. Which comes first?", "appendix", "Use the stated clue.", "The appendix precedes the glossary.") { Choices = new[] { "appendix", "glossary", "index" } },
                    new("A blue volume costs less than a red one but more than a green one. Which costs least?", "green", "Use the stated clue.", "Green costs less than blue.") { Choices = new[] { "green", "red", "blue" } },
                    new("Mia arrived after Lia but before Kai. Who arrived last?", "Kai", "Use the stated clue.", "Lia, Mia, Kai.") { Choices = new[] { "Kai", "Lia", "Mia" } },
                    new("A cedar shelf is wider than the oak shelf and narrower than the ash shelf. Which is narrowest?", "oak", "Use the stated clue.", "Oak precedes cedar in ascending width.") { Choices = new[] { "oak", "ash", "cedar" } },
                    new("Lime is to the left of plum and right of cherry. Which is leftmost?", "cherry", "Use the stated clue.", "Cherry, lime, plum.") { Choices = new[] { "cherry", "lime", "plum" } },
                    new("Oak is newer than pine but older than teak. Which is newest?", "teak", "Use the stated clue.", "Pine came first and teak last.") { Choices = new[] { "teak", "oak", "pine" } },
                    new("The copper volume is heavier than linen but lighter than slate. Which is heaviest?", "slate", "Use the stated clue.", "Slate is heavier than copper and linen.") { Choices = new[] { "slate", "copper", "linen" } },
                    new("Ivo finishes before Noor; Noor finishes before Ruth. Who finishes in the middle?", "Noor", "Use the stated clue.", "The order is Ivo, Noor, Ruth.") { Choices = new[] { "Noor", "Ivo", "Ruth" } },
                     new("Ada reads more pages than Lin, and Lin reads more than Pax. Who reads the fewest?", "Pax", "Use the stated clue.", "Pax is below both others.") { Choices = new[] { "Pax", "Ada", "Lin" } },
                    new("The iron box is wider than the tin box but narrower than the oak box. Which is widest?", "oak", "Use the stated clue.", "Oak is wider than iron and tin.") { Choices = new[] { "oak", "tin", "iron" } },
                     new("Nia arrives before Sol, and Sol arrives before Tess. Who arrives last?", "Tess", "Use the stated clue.", "Tess is after Sol and Nia.") { Choices = new[] { "Tess", "Sol", "Nia" } },
                    new("The plum weighs less than the melon but more than the cherry. Which is lightest?", "cherry", "Use the stated clue.", "Cherry is lighter than the plum.") { Choices = new[] { "cherry", "plum", "melon" } },
                     new("P is taller than Q. R is shorter than Q. Which is tallest?", "P", "Use the stated clue.", "P > Q > R.") { Choices = new[] { "P", "Q", "R" } },
                    new("The copper box is heavier than the silver box. The silver box is heavier than the paper box. Which is lightest?", "paper box", "Use the stated clue.", "The paper box is below both in the order.") { Choices = new[] { "paper box", "copper box", "silver box" } },
                     new("M arrives before N, and N arrives before O. Who arrives last?", "O", "Use the stated clue.", "M precedes N precedes O.") { Choices = new[] { "O", "M", "N" } },
                    new("A red cord is shorter than a green cord, which is shorter than a gold cord. Which is longest?", "gold cord", "Use the stated clue.", "Gold is longer than green and red.") { Choices = new[] { "gold cord", "red cord", "green cord" } },
                    new("Zed rows faster than Pia but slower than Wen. Who is fastest?", "Wen", "Use the stated clue.", "Wen beats Zed and Pia.") { Choices = new[] { "Wen", "Zed", "Pia" } },
                    new("Copper costs less than tin here. Lead costs less than copper. Which costs most?", "tin", "Use the stated clue.", "Tin exceeds both prices.") { Choices = new[] { "tin", "lead", "copper" } },
                    new("Ivo finishes after Rue but before Cal. Who finishes first?", "Rue", "Read after in reverse.", "Rue precedes Ivo and Cal.") { Choices = new[] { "Rue", "Ivo", "Cal" } },
                    new("Tai queues behind Len. Sol queues behind Tai. Who stands in the middle?", "Tai", "Keep the order.", "Len, Tai, Sol.") { Choices = new[] { "Tai", "Len", "Sol" } },
                    new("Fenn arrived after Zed but before Kit. Who arrived last?", "Kit", "Fenn was second.", "Zed, Fenn, Kit.") { Choices = new[] { "Kit", "Zed", "Fenn" } },
                    new("Wren filed after Poe. Lux filed before Poe. Who filed first?", "Lux", "Poe was in the middle.", "Lux, Poe, Wren.") { Choices = new[] { "Lux", "Poe", "Wren" } },
                    new("Ena arrived before Omi; Omi arrived before Fia. Who arrived second?", "Omi", "Apply the stated clue.", "Ena, Omi, Fia.") { Choices = new[] { "Omi", "Ena", "Fia" } },
                    new("The iron box is lighter than the marble box but heavier than the cork box. Which is heaviest?", "marble box", "Apply the stated clue.", "Marble, iron, cork in descending order.") { Choices = new[] { "marble box", "iron box", "cork box" } },
                    new("Sef stands behind Iri and ahead of Nox. Who is last?", "Nox", "Apply the stated clue.", "Iri, Sef, Nox.") { Choices = new[] { "Nox", "Sef", "Iri" } },
                    new("A violet cord is longer than a cream cord but shorter than an indigo cord. Which is shortest?", "cream cord", "Apply the stated clue.", "Indigo, violet, cream in descending order.") { Choices = new[] { "cream cord", "violet cord", "indigo cord" } },
                    new("Rue finished before Paz but after Bo. Who finished first?", "Bo", "Rue was second.", "Bo then Rue then Paz.") { Choices = new[] { "Bo", "Rue", "Paz" } },
                    new("Eda took a seat between Jan and Sol. Jan was leftmost. Who sat on the right?", "Sol", "Eda was central.", "Jan then Eda then Sol.") { Choices = new[] { "Sol", "Eda", "Jan" } },
                    new("Ada crossed before Vic. Sol crossed before Ada. Who was last?", "Vic", "Ada is between them.", "Sol then Ada then Vic.") { Choices = new[] { "Vic", "Ada", "Sol" } },
                    new("Blue follows red but precedes lime. What is in the middle?", "blue", "Between two colors.", "Red then blue then lime.") { Choices = new[] { "blue", "red", "lime" } },
                    new("Nell arrived later than Roy but earlier than Bea. Who came first?", "Roy", "Before Nell.", "Roy precedes both.") { Choices = new[] { "Roy", "Nell", "Bea" } },
                    new("Ash is below Bo and above Ty on a ladder. Who is highest?", "Bo", "Above Ash.", "Bo stands above both.") { Choices = new[] { "Bo", "Ty", "Ash" } },
            
                    new("Mira arrives before Noa. Noa arrives before Pax. Who arrives first?", "Mira", "Follow the chain from earliest to latest.", "Mira is before both Noa and Pax.") { Choices = new[] { "Mira", "Noa", "Pax", "Cannot determine" } },
                    new("Copper is heavier than tin. Tin is heavier than cork. Which is lightest?", "cork", "Read the comparisons as a chain.", "Cork is below both tin and copper in weight.") { Choices = new[] { "cork", "tin", "copper", "Cannot determine" } },
                    new("Shelf A is above shelf B. Shelf C is below shelf B. Which shelf is highest?", "A", "Combine the two vertical relations.", "A is above B, which is above C.") { Choices = new[] { "A", "B", "C", "Cannot determine" } },
                    new("Rin finishes after Sol but before Tia. Who finishes last?", "Tia", "Order the three finish times.", "Sol, Rin, then Tia.") { Choices = new[] { "Tia", "Rin", "Sol", "Cannot determine" } },
                    new("Mila is taller than Noor. Noor is taller than Otto. Who is tallest?", "Mila", "Follow the height chain.", "Mila, Noor, Otto.") { Choices = new[] { "Mila", "Noor", "Otto", "Cannot determine" } },
                    new("Lane 1 finishes before lane 3. Lane 2 finishes after lane 3. Which lane finishes first?", "Lane 1", "Put the lanes in finish order.", "Lane 1, lane 3, lane 2.") { Choices = new[] { "Lane 1", "Lane 2", "Lane 3", "Cannot determine" } },
                    new("Nora arrives before Owen. Owen arrives before Pia. Who arrives last?", "Pia", "Follow the chain from earliest to latest.", "Nora, Owen, then Pia.") { Choices = new[] { "Pia", "Nora", "Owen", "Cannot determine" } },
                    new("Amber is heavier than basalt. Basalt is heavier than cork. Which is lightest?", "cork", "Read the comparisons as a chain.", "Cork is below both basalt and amber in weight.") { Choices = new[] { "cork", "basalt", "amber", "Cannot determine" } },
                    new("Milo finishes before Nia. Nia finishes before Omar. Who finishes last?", "Omar", "Follow the chain from earliest to latest.", "Milo, Nia, then Omar.") { Choices = new[] { "Omar", "Milo", "Nia", "Cannot determine" } },
                    new("Glass is harder than chalk. Chalk is harder than talc. Which is softest?", "talc", "Read the comparisons as a chain.", "Talc is below both chalk and glass in hardness.") { Choices = new[] { "talc", "chalk", "glass", "Cannot determine" } },
                    new("Lena arrives before Marco. Marco arrives before Noah. Who arrives first?", "Lena", "Follow the chain from earliest to latest.", "Lena, Marco, then Noah.") { Choices = new[] { "Lena", "Marco", "Noah", "Cannot determine" } },
                    new("Copper conducts better than iron. Iron conducts better than wood. Which conducts worst?", "wood", "Read the comparisons as a chain.", "Wood is below both iron and copper in conductivity.") { Choices = new[] { "wood", "iron", "copper", "Cannot determine" } },
                    new("Maya is taller than Leo. Leo is taller than Priya. Who is tallest?", "Maya", "Read the comparisons as a chain.", "Maya is taller than Leo, who is taller than Priya.") { Choices = new[] { "Maya", "Leo", "Priya", "Cannot determine" } },
                    new("C is faster than A. A is faster than B. Who is fastest?", "C", "Read the comparisons as a chain.", "C is faster than A, who is faster than B.") { Choices = new[] { "C", "A", "B", "Cannot determine" } },
                    new("Nora is older than Oren. Oren is older than Pia. Who is oldest?", "Nora", "Read the comparisons as a chain.", "Nora is older than Oren, who is older than Pia.") { Choices = new[] { "Nora", "Oren", "Pia", "Cannot determine" } },
                    new("Lina wakes before Milo. Milo wakes before Ned. Who wakes first?", "Lina", "Follow the chain of earlier times.", "Lina wakes before Milo, who wakes before Ned.") { Choices = new[] { "Lina", "Milo", "Ned", "Cannot determine" } },
                    new("Inez wakes before Jonah. Jonah wakes before Kai. Who wakes last?", "Kai", "Follow the chain of earlier times.", "Inez wakes before Jonah, who wakes before Kai.") { Choices = new[] { "Kai", "Inez", "Jonah", "Cannot determine" } },
                    new("Mira is taller than Nell. Nell is taller than Omar. Who is shortest?", "Omar", "Follow the height chain.", "Mira is tallest, then Nell, then Omar.") { Choices = new[] { "Omar", "Mira", "Nell", "Cannot determine" } },
                    new("Lena finishes before Omar. Omar finishes before Pia. Who finishes first?", "Lena", "Follow the order.", "Lena, Omar, then Pia.") { Choices = new[] { "Lena", "Omar", "Pia", "Cannot determine" } },
                    new("Hugo is shorter than Ines. Ines is shorter than Jun. Who is tallest?", "Jun", "Follow the height chain.", "Jun is tallest, then Ines, then Hugo.") { Choices = new[] { "Jun", "Ines", "Hugo", "Same height" } },
                    new("Noah finishes before Priya. Priya finishes before Quinn. Who finishes last?", "Quinn", "Follow the order.", "Noah, Priya, then Quinn.") { Choices = new[] { "Quinn", "Noah", "Priya", "Cannot determine" } },
                    new("Lia is older than Mira. Mira is older than Nia. Who is youngest?", "Nia", "Follow the age chain.", "Lia is oldest, Mira is middle, Nia is youngest.") { Choices = new[] { "Nia", "Lia", "Mira", "Cannot determine" } },
                    new("Mina finishes after Owen. Owen finishes after Pia. Who finishes first?", "Pia", "Reverse the after-chain.", "Pia finishes before Owen and Mina.") { Choices = new[] { "Pia", "Owen", "Mina", "Cannot determine" } },
                    new("The blue train leaves before the red train; the red train leaves before the green train. Which train leaves last?", "green", "Follow the before-chain.", "Blue, then red, then green leaves last.") { Choices = new[] { "green", "red", "blue", "Cannot determine" } },
                    new("Nora finishes before Omar. Omar finishes before Pia. Who finishes last?", "Pia", "Follow the before-chain.", "Nora finishes before Omar, who finishes before Pia, so Pia is last.") { Choices = new[] { "Pia", "Nora", "Omar", "Cannot tell" } },
                    new("The green train leaves after the blue train; the blue train leaves after the red train. Which train leaves first?", "red", "Reverse the after-chain.", "Red leaves before blue, which leaves before green, so red is first.") { Choices = new[] { "red", "blue", "green", "Cannot tell" } }
                }));
            case 30:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("All maps in the drawer are folded. This sheet is a map in the drawer. What follows?", "It is folded", "Apply the stated rule.", "The sheet satisfies both premises, so it is folded.") { Choices = new[] { "It is folded", "It is not folded", "It is blank", "Cannot determine" } },
                    new("If the lamp is on, the room is bright. The room is not bright. What follows?", "The lamp is not on", "Use the contrapositive.", "If the lamp were on the room would be bright, so the lamp is not on.") { Choices = new[] { "The lamp is not on", "The lamp is on", "The room is bright", "Cannot determine" } },
                    new("All lanterns in a crate are green. This is a lantern from that crate. What must follow?", "It is green", "Apply the rule only.", "Every lantern from the crate is green.") { Choices = new[] { "It is green", "It is blue", "All green objects are lanterns", "It is metal" } },
                    new("No wooden tokens in a bag are round. This is a wooden token from the bag. What must follow?", "It is not round", "Apply the exclusion rule.", "The rule excludes round wooden tokens.") { Choices = new[] { "It is not round", "It is square", "It is red", "It is round" } },
                    new("Every chess club member has a badge. Sam is a member. What must follow?", "Sam has a badge", "Apply the rule to Sam.", "Membership establishes badge possession.") { Choices = new[] { "Sam has a badge", "Sam is president", "Sam has two badges", "Everyone with a badge is a member" } },
                    new("All sealed envelopes in a drawer have a stamp. This is a sealed envelope in the drawer. What must follow?", "It has a stamp", "Use only the stated rule.", "All such envelopes have a stamp.") { Choices = new[] { "It has a stamp", "It contains a letter", "It was mailed", "It is empty" } },
                    new("All blue tickets admit one guest. This ticket is blue. What must follow?", "It admits one guest", "Apply only the stated rule.", "All blue tickets admit one guest.") { Choices = new[] { "It admits one guest", "It admits two guests", "It is free", "It is red" } },
                    new("No square tiles here are yellow. This tile is square and here. What must follow?", "It is not yellow", "Use the exclusion.", "The rule excludes yellow square tiles.") { Choices = new[] { "It is not yellow", "It is green", "It is yellow", "It is glass" } },
                    new("Every sealed box has a label. This box is sealed. What must be true?", "It has a label", "Apply the rule.", "All sealed boxes have labels.") { Choices = new[] { "It has a label", "It is empty", "It is red", "It is unlocked" } },
                    new("No glass beads in this jar are square. This is a glass bead from the jar. What follows?", "It is not square", "Apply the exclusion.", "Square glass beads are excluded.") { Choices = new[] { "It is not square", "It is round", "It is blue", "It is square" } },
                    new("Every copper token here is marked. This token is copper and from here. What follows?", "It is marked", "Apply the stated rule.", "Copper tokens here are marked.") { Choices = new[] { "It is marked", "It is round", "It is gold", "It is unmarked" } },
                    new("No paper cards here are blue. This card is paper and from here. What follows?", "It is not blue", "Apply the exclusion.", "Blue paper cards are excluded.") { Choices = new[] { "It is not blue", "It is red", "It is square", "It is blue" } },
                    new("Every ticket in a blue envelope is valid. This ticket is from a blue envelope. What follows?", "It is valid", "Apply the universal rule.", "All such tickets are valid.") { Choices = new[] { "It is valid", "It is expired", "It is blue", "It is free" } },
                    new("No glass beads in this jar are striped. This bead is glass and from the jar. What follows?", "It is not striped", "Apply the exclusion.", "The rule excludes stripes.") { Choices = new[] { "It is not striped", "It is square", "It is green", "It is striped" } },
                    new("Every ceramic tile in this box is white. This ceramic tile is from the box. What follows?", "It is white", "Apply the rule.", "All such tiles are white.") { Choices = new[] { "It is white", "It is round", "It is metal", "It is black" } },
                    new("No wool scarves here are purple. This is a wool scarf from here. What follows?", "It is not purple", "Apply the exclusion.", "Purple wool scarves are excluded.") { Choices = new[] { "It is not purple", "It is blue", "It is silk", "It is purple" } },
                    new("Every bronze token here is engraved. This token is bronze and from here. What follows?", "It is engraved", "Apply the rule.", "Bronze tokens here are engraved.") { Choices = new[] { "It is engraved", "It is blue", "It is silver", "It is unmarked" } },
                    new("No cotton shirts here are wet. This cotton shirt is from here. What follows?", "It is not wet", "Apply the exclusion.", "Wet cotton shirts are excluded.") { Choices = new[] { "It is not wet", "It is wet", "It is silk", "It is red" } },
                    new("All glass jars here are transparent. This is a glass jar from here. What follows?", "It is transparent", "Apply the rule.", "It must be transparent.") { Choices = new[] { "It is transparent", "It is metal", "It is square", "It is opaque" } },
                    new("No wooden crates here are painted. This is a wooden crate from here. What follows?", "It is not painted", "Apply the exclusion.", "Painted wooden crates are excluded.") { Choices = new[] { "It is not painted", "It is painted", "It is plastic", "It is empty" } },
                    new("Every copper token here is circular. This token is copper and from here. What follows?", "It is circular", "Consider the clue carefully.", "Answer: It is circular.") { Choices = new[] { "It is circular", "It is square", "It is iron", "It is wooden" } },
                    new("No paper maps here are torn. This paper map is from here. What follows?", "It is not torn", "Consider the clue carefully.", "Answer: It is not torn.") { Choices = new[] { "It is not torn", "It is torn", "It is leather", "It is metal" } },
                    new("All ceramic tiles in this box are hexagonal. This tile is ceramic and from this box. What follows?", "It is hexagonal", "Think about the stated relationship.", "The rule covers every ceramic tile in the box.") { Choices = new[] { "It is hexagonal", "It is round", "It is wooden", "It is blue" } },
                    new("No glass beads in this pouch are striped. This is a glass bead from the pouch. What follows?", "It is not striped", "Think about the stated relationship.", "Striped glass beads are excluded.") { Choices = new[] { "It is not striped", "It is striped", "It is green", "It is metal" } },
                    new("Every copper token in this bag is square. This is a copper token from the bag. What follows?", "It is square", "Use the stated clue.", "Apply the rule to copper tokens in this bag.") { Choices = new[] { "It is square", "It is round", "It is wooden", "It is red" } },
                    new("No wool scarves in this drawer are torn. This is a wool scarf from the drawer. What follows?", "It is not torn", "Use the stated clue.", "The rule excludes torn wool scarves.") { Choices = new[] { "It is not torn", "It is torn", "It is silk", "It is green" } },
                    new("All ivory tokens in the pouch are stamped. This is an ivory token from the pouch. What follows?", "It is stamped", "Use the stated clue.", "The universal rule applies.") { Choices = new[] { "It is stamped", "It is metal", "It is round", "It is unstamped" } },
                    new("No linen cloths in this basket are damp. This is a linen cloth from the basket. What follows?", "It is not damp", "Use the stated clue.", "The rule excludes damp linen cloths.") { Choices = new[] { "It is not damp", "It is damp", "It is blue", "It is silk" } },
                    new("Every sealed envelope in this tray has a date. This is a sealed envelope in the tray. What follows?", "It has a date", "Use the stated clue.", "The rule applies to every sealed envelope in the tray.") { Choices = new[] { "It has a date", "It is empty", "It is red", "It has no date" } },
                    new("No cracked cups on this shelf are for sale. This is a cracked cup on the shelf. What follows?", "It is not for sale", "Use the stated clue.", "The rule excludes every cracked cup there.") { Choices = new[] { "It is not for sale", "It is for sale", "It is new", "It is blue" } },
                    new("All tickets in box A are red. Ticket 9 is blue only. Can it be in A?", "no", "Use the stated clue.", "It is not red.") { Choices = new[] { "no", "yes", "unknown" } },
                    new("Every guest has a badge. Nia is a guest. Must Nia have a badge?", "yes", "Use the stated clue.", "The rule includes Nia.") { Choices = new[] { "yes", "no", "unknown" } },
                    new("No overdue item can be renewed here. Can an overdue atlas be renewed here?", "no", "Use the stated clue.", "The rule covers all overdue items.") { Choices = new[] { "no", "yes", "unknown" } },
                    new("Every folio is numbered. Sheet B is a folio. Must it be numbered?", "yes", "Use the stated clue.", "Sheet B is in the stated set.") { Choices = new[] { "yes", "no", "unknown" } },
                    new("All notes here are dated. Is an undated note in this set?", "no", "Use the stated clue.", "Every member has a date.") { Choices = new[] { "no", "yes", "unknown" } },
                    new("Every marked answer is checked. Answer K is marked. Is K checked?", "yes", "Use the stated clue.", "Apply the rule to K.") { Choices = new[] { "yes", "no", "unknown" } },
                    new("All red tiles here are round. Can a red tile here be square?", "no", "Use the stated clue.", "All red ones are round.") { Choices = new[] { "no", "yes", "unknown" } },
                    new("Every exhibit has a label. Is exhibit 9 labelled?", "yes", "Use the stated clue.", "The rule covers exhibit 9.") { Choices = new[] { "yes", "no", "unknown" } },
                    new("Every blue ticket grants entry. Ticket 8 is blue. What follows?", "It grants entry", "Use the stated clue.", "Apply the universal condition.") { Choices = new[] { "It grants entry", "It denies entry", "Its color is unknown" } },
                    new("No archived draft is editable. Draft Q is archived. Can Q be edited under this rule?", "no", "Use the stated clue.", "The rule excludes every archived draft.") { Choices = new[] { "no", "yes", "unknown" } },
                     new("Every sealed envelope contains a letter. Envelope M is sealed. What follows?", "It contains a letter", "Use the stated clue.", "Apply the stated universal rule.") { Choices = new[] { "It contains a letter", "It is empty", "Its contents are unknown" } },
                    new("No unsigned form is valid. Form R is unsigned. Is it valid under this rule?", "no", "Use the stated clue.", "The rule excludes unsigned forms.") { Choices = new[] { "no", "yes", "unknown" } },
                     new("All valid tickets have a stamp. Ticket Z has no stamp. Can it be valid?", "no", "Use the stated clue.", "A valid ticket necessarily has a stamp.") { Choices = new[] { "no", "yes", "unknown" } },
                    new("No closed case is open. Case K is closed. Is it open?", "no", "Use the stated clue.", "The stipulated categories exclude each other.") { Choices = new[] { "no", "yes", "unknown" } },
                     new("Every member of set A has a blue badge. Kim is a member of A. Does Kim have a blue badge?", "yes", "Use the stated clue.", "The given universal rule applies.") { Choices = new[] { "yes", "no", "unknown" } },
                    new("No triangle in this drawing is shaded. Shape P is a triangle in the drawing. Is P shaded?", "no", "Use the stated clue.", "No triangle in the drawing is shaded.") { Choices = new[] { "no", "yes", "unknown" } },
                     new("All sealed jars are labeled. Jar R is sealed. Is R labeled?", "yes", "Use the stated clue.", "The universal premise applies to R.") { Choices = new[] { "yes", "no", "unknown" } },
                    new("No member of group K is absent. Lia belongs to K. Is Lia absent?", "no", "Use the stated clue.", "The exclusion applies to all members of K.") { Choices = new[] { "no", "yes", "unknown" } },
                    new("All cobalt labels require initials. Label Z is cobalt. Does Z require initials?", "yes", "Use the stated clue.", "Apply the rule to Z.") { Choices = new[] { "yes", "unknown", "no" } },
                    new("No fluted cup is blue. Can a blue cup be fluted?", "no", "Use the stated clue.", "The groups cannot overlap.") { Choices = new[] { "no", "yes", "unknown" } },
                    new("All badges in tray Q are oval. Badge 19 is in Q. What follows?", "It is oval", "Use tray membership.", "The rule covers every badge in Q.") { Choices = new[] { "It is oval", "It is blue", "It is round" } },
                    new("Only green tickets enter hall F. This ticket entered F. What follows?", "It is green", "Required color.", "Entry implies a green ticket.") { Choices = new[] { "It is green", "It is red", "It is new" } },
                    new("Only striped badges enter lane C. Badge 7 entered lane C. What follows?", "It is striped", "Use the necessary condition.", "Every badge admitted has stripes.") { Choices = new[] { "It is striped", "It is square", "It is blue" } },
                    new("Every packet stamped T weighs two grams. This packet has stamp T. What is its mass?", "two grams", "Use the stamp.", "The rule gives two grams.") { Choices = new[] { "two grams", "one gram", "three grams" } },
                    new("Every container bearing a circular seal contains a ceramic tile. This container bears a circular seal. What follows?", "It contains a ceramic tile", "Apply the stated clue.", "Apply the universal condition.") { Choices = new[] { "It contains a ceramic tile", "It contains glass", "It is empty" } },
                    new("No member of group P wears a bronze pin. Ara is a member of P. Does Ara wear a bronze pin?", "no", "Apply the stated clue.", "The stated exclusion applies to every member.") { Choices = new[] { "no", "yes", "unknown" } },
                    new("All keys for cabinet Q have seven notches. This key has six notches. Can it be a key for Q?", "no", "Apply the stated clue.", "It fails a necessary condition.") { Choices = new[] { "no", "yes", "unknown" } },
                    new("Every sheet in the blue folder is numbered. A sheet is in that folder. What follows?", "It is numbered", "Apply the stated clue.", "The universal rule applies.") { Choices = new[] { "It is numbered", "It is folded", "It is blank" } },
                    new("Only wool coats get tag M. A coat has tag M. What is its material?", "wool", "Apply the necessary condition.", "M implies wool.") { Choices = new[] { "wool", "linen", "silk" } },
                    new("All silver clips are numbered. Clip D is silver. What must it have?", "a number", "Use the general rule.", "Silver implies numbered.") { Choices = new[] { "a number", "a letter only", "a lock" } },
                    new("Every coral ticket is valid on Friday. Ticket K is coral. When must it be valid?", "Friday", "Use the stated day.", "All coral tickets qualify on Friday.") { Choices = new[] { "Friday", "Monday", "Sunday" } },
                    new("No red crates are empty. A red crate is found. What follows?", "It holds something", "Negate empty.", "It cannot be empty.") { Choices = new[] { "It holds something", "It is empty", "It contains tools" } },
                    new("Every green box needs two stamps. A parcel is a green box. Required stamp count?", "two", "Apply the rule.", "Two for every green box.") { Choices = new[] { "two", "one", "three" } },
                    new("No brass key fits door C. Key M is brass. Can M fit C?", "no", "No exceptions.", "M is ruled out.") { Choices = new[] { "no", "yes", "uncertain" } },
            
                    new("Every blue folder is labelled. This folder is blue. What must follow?", "It is labelled", "Apply the universal rule.", "A blue folder must satisfy the stated label condition.") { Choices = new[] { "It is labelled", "It is heavy", "Every labelled folder is blue", "It is open" } },
                    new("No sealed jars are empty. This jar is sealed. What must follow?", "It is not empty", "Apply the exclusion directly.", "Being sealed rules out being empty.") { Choices = new[] { "It is not empty", "It is full to the rim", "It is glass", "It is warm" } },
                    new("All cedar boxes are wooden. This box is cedar. What must follow?", "It is wooden", "Use the stated category rule.", "Every cedar box in the premise is wooden.") { Choices = new[] { "It is wooden", "It is painted", "All wooden boxes are cedar", "It is locked" } },
                    new("No archived notes are editable. This note is archived. What must follow?", "It is not editable", "Apply the prohibition.", "Archived notes are excluded from editable notes.") { Choices = new[] { "It is not editable", "It is deleted", "It is public", "It is printed" } },
                    new("All oak trees in the park are deciduous. This tree is an oak in the park. What must follow?", "It is deciduous", "Apply the general rule.", "Every oak in the park is deciduous.") { Choices = new[] { "It is deciduous", "It is evergreen", "It has no leaves", "It is not a tree" } },
                    new("No unsealed jars in the cabinet contain fresh ink. This jar is unsealed and in the cabinet. What must follow?", "It does not contain fresh ink", "Apply the prohibition.", "Unsealed jars in the cabinet are excluded from those containing fresh ink.") { Choices = new[] { "It does not contain fresh ink", "It is empty", "It is sealed", "It contains fresh ink" } },
                    new("All copper kettles in the shop are polished. This kettle is copper and in the shop. What must follow?", "It is polished", "Apply the general rule.", "Every copper kettle in the shop is polished.") { Choices = new[] { "It is polished", "It is dented", "It is new", "It is empty" } },
                    new("No locked drawers in the desk are empty. This drawer is locked and in the desk. What must follow?", "It is not empty", "Apply the prohibition.", "Locked drawers in the desk are excluded from being empty.") { Choices = new[] { "It is not empty", "It is full", "It is wooden", "It is broken" } },
                    new("Every brass key in the drawer opens the gate. This key is brass and in the drawer. What must follow?", "It opens the gate", "Apply the general rule.", "Every brass key in the drawer opens the gate.") { Choices = new[] { "It opens the gate", "It is silver", "It is lost", "Cannot determine" } },
                    new("No glass jars in the cabinet contain sugar. This jar is glass and in the cabinet. What must follow?", "It does not contain sugar", "Apply the prohibition.", "Glass jars in the cabinet are excluded from containing sugar.") { Choices = new[] { "It does not contain sugar", "It contains sugar", "It is empty", "Cannot determine" } },
                    new("Every cedar in the grove is evergreen. This tree is a cedar in the grove. What must follow?", "It is evergreen", "Apply the general rule.", "Every cedar in the grove is evergreen.") { Choices = new[] { "It is evergreen", "It is deciduous", "It is a pine", "Cannot determine" } },
                    new("No metal shelf in the lab holds glass. This shelf is metal and in the lab. What must follow?", "It does not hold glass", "Apply the prohibition.", "Metal shelves in the lab are excluded from holding glass.") { Choices = new[] { "It does not hold glass", "It holds glass", "It is wooden", "Cannot determine" } },
                    new("All rivers in the park are monitored. This river is in the park. What must follow?", "It is monitored", "Apply the general rule.", "Every river in the park is monitored.") { Choices = new[] { "It is monitored", "It is unmonitored", "It is a lake", "Cannot determine" } },
                    new("No glass container in the lab holds acid. This container is glass and in the lab. What must follow?", "It does not hold acid", "Apply the prohibition.", "Glass containers in the lab are excluded from holding acid.") { Choices = new[] { "It does not hold acid", "It holds acid", "It is metal", "Cannot determine" } },
                    new("All fruit in the basket is ripe. This mango is in the basket. What must follow?", "It is ripe", "Apply the general rule.", "Every fruit in the basket is ripe.") { Choices = new[] { "It is ripe", "It is unripe", "It is a vegetable", "Cannot determine" } },
                    new("If a badge is expired, the gate stays closed. This badge is expired. What must follow?", "The gate stays closed", "Apply the conditional rule.", "An expired badge keeps the gate closed.") { Choices = new[] { "The gate stays closed", "The gate opens", "The badge is new", "Cannot determine" } },
                    new("All clocks in the shop are accurate. This clock is in the shop. What must follow?", "It is accurate", "Apply the general rule.", "Every clock in the shop is accurate.") { Choices = new[] { "It is accurate", "It is slow", "It is broken", "Cannot determine" } },
                    new("If a plant receives no light, it turns pale. This plant receives no light. What must follow?", "It turns pale", "Apply the conditional rule.", "A plant without light turns pale under this rule.") { Choices = new[] { "It turns pale", "It stays green", "It grows faster", "Cannot determine" } },
                    new("Every instrument in the cabinet is tuned. This is an instrument from that cabinet. What must follow?", "It is tuned", "Apply the rule only.", "Every instrument from the cabinet is tuned.") { Choices = new[] { "It is tuned", "It is broken", "It is new", "Cannot determine" } },
                    new("All maps in the drawer are folded. This is a map from that drawer. What must follow?", "It is folded", "Apply the rule only.", "Every map from the drawer is folded.") { Choices = new[] { "It is folded", "It is torn", "It is old", "Cannot determine" } },
                    new("All notebooks on the shelf are labeled. This is a notebook from that shelf. What must follow?", "It is labeled", "Apply the rule only.", "Every notebook from the shelf is labeled.") { Choices = new[] { "It is labeled", "It is blank", "It is new", "Cannot determine" } },
                    new("Every metal spoon in the drawer is nonmagnetic. This is a metal spoon from that drawer. What must follow?", "It is nonmagnetic", "Apply the rule only.", "Every metal spoon from the drawer is nonmagnetic.") { Choices = new[] { "It is nonmagnetic", "It is magnetic", "It is wooden", "Cannot determine" } },
                    new("All recycled notebooks in the bin are blue. This is a recycled notebook from the bin. What must follow?", "It is blue", "Apply the rule only.", "Every recycled notebook in the bin is blue.") { Choices = new[] { "It is blue", "It is new", "It has lined pages", "Cannot determine" } },
                    new("Every library book on the cart is catalogued. This is a library book from the cart. What must follow?", "It is catalogued", "Apply the rule only.", "Every library book on the cart is catalogued.") { Choices = new[] { "It is catalogued", "It is overdue", "It is fiction", "Cannot determine" } },
                    new("Every glass in the crate is wrapped. This is a glass from the crate. What must follow?", "It is wrapped", "Apply the rule only.", "All glasses in the crate are wrapped, so this one is wrapped.") { Choices = new[] { "It is wrapped", "It is broken", "It is empty", "Cannot tell" } },
                    new("All marked folders contain a rubric. This is a marked folder. What must follow?", "It contains a rubric", "Apply the rule only.", "Every marked folder contains a rubric.") { Choices = new[] { "It contains a rubric", "It is unmarked", "It is empty", "Cannot tell" } }
                }));
            case 31:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Exactly one statement is true. Box A says: 'The key is in Box B.' Box B says: 'The key is not in Box B.' Box C says: 'The key is not in Box A.' The key is in exactly one box. Which box has the key?", "Box A", "Test each box and count true statements.", "Key in Box A makes only Box B's statement true.") { Choices = new[] { "Box A", "Box B", "Box C", "Cannot determine" } },
                    new("Exactly one statement is true. Ari says: 'Bea took the pen.' Bea says: 'I did not take the pen.' Cy says: 'Ari did not take the pen.' Exactly one person took the pen. Who took it?", "Ari", "Test each person and count true statements.", "If Ari took it, only Bea's statement is true.") { Choices = new[] { "Ari", "Bea", "Cy", "Cannot determine" } },
                    new("Exactly one statement is true. Ava and Chen say 'The key is in the red box.' Ben says 'The key is not in the red box.' Where is the key?", "Not in the red box", "The identical claims share a truth value.", "Only Ben can be true.") { Choices = new[] { "Not in the red box", "In the red box", "Both places", "Cannot determine" } },
                    new("Exactly one statement is true. Dee says 'The door is open.' Eli and Fay say 'The door is closed.' What is the door's state?", "Open", "Two people make the same claim.", "Closed would make two claims true.") { Choices = new[] { "Open", "Closed", "Both open and closed", "Cannot determine" } },
                    new("Exactly one statement is true. Gia and Hal say 'The lamp is on.' Ira says 'The lamp is off.' What follows?", "The lamp is off", "Identical claims share a truth value.", "On makes two true; off makes only Ira true.") { Choices = new[] { "The lamp is off", "The lamp is on", "Both", "Cannot determine" } },
                    new("Exactly one statement is true. Jo and Kai say 'The parcel is here.' Lou says 'The parcel is not here.' What follows?", "The parcel is not here", "Consider the two matching claims.", "If the parcel were here, two would be true.") { Choices = new[] { "The parcel is not here", "The parcel is here", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. Two people say the window is shut; one says it is not shut. What follows?", "Not shut", "Two claims are identical.", "Shut would make two claims true.") { Choices = new[] { "Not shut", "Shut", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. One person says the flag is red; two say it is not red. What follows?", "Red", "Consider the duplicated claim.", "Not red would make two true.") { Choices = new[] { "Red", "Not red", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. One person says the bell rang; two say it did not. What follows?", "The bell rang", "Identical claims share truth values.", "If it did not ring, two claims would be true.") { Choices = new[] { "The bell rang", "It did not ring", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. Two people say the gate is locked; one says it is unlocked. What follows?", "Unlocked", "Consider the matching claims.", "Locked would make two claims true.") { Choices = new[] { "Unlocked", "Locked", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. Two say the cup is empty; one says it is not empty. What follows?", "Not empty", "Identical claims agree.", "Empty would make two claims true.") { Choices = new[] { "Not empty", "Empty", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. One says the coin is silver; two say it is not silver. What follows?", "Silver", "Two claims match.", "Not silver would make two true.") { Choices = new[] { "Silver", "Not silver", "Both", "Cannot determine" } },
                    new("Exactly one statement is true. Two signs say 'The lamp is on'; a third says 'The lamp is off'. What is its state?", "Off", "The duplicate statements share a truth value.", "On would make two statements true.") { Choices = new[] { "Off", "On", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. One card says 'The token is round'; two cards say 'The token is not round'. What follows?", "Round", "The duplicated claim must be false.", "Round makes only the first claim true.") { Choices = new[] { "Round", "Not round", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. Two say the radio is on; one says it is off. What follows?", "Off", "The matching claims must be false.", "On would make two claims true.") { Choices = new[] { "Off", "On", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. One says the drawer is closed; two say it is open. What follows?", "Closed", "The matching claims must be false.", "Closed makes one claim true.") { Choices = new[] { "Closed", "Open", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. Two say the box is empty; one says it is not empty. What follows?", "Not empty", "Matching claims must be false.", "Only the single claim is true.") { Choices = new[] { "Not empty", "Empty", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. One says the candle is lit; two say it is unlit. What follows?", "Lit", "Matching claims must be false.", "Lit makes one claim true.") { Choices = new[] { "Lit", "Unlit", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. Two say the gate is locked; one says it is unlocked. What follows?", "Unlocked", "Matching claims must be false.", "Unlocked makes one claim true.") { Choices = new[] { "Unlocked", "Locked", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. One says the lamp is on; two say it is off. What follows?", "On", "Matching claims must be false.", "On makes one claim true.") { Choices = new[] { "On", "Off", "Both", "Cannot determine" } },
                    new("Exactly one claim is true. Two say the window is open; one says it is shut. What follows?", "Shut", "Consider the clue carefully.", "Answer: Shut.") { Choices = new[] { "Shut", "Open", "Both", "Neither" } },
                    new("Exactly one claim is true. One says the fan is running; two say it is stopped. What follows?", "Running", "Consider the clue carefully.", "Answer: Running.") { Choices = new[] { "Running", "Stopped", "Both", "Neither" } },
                    new("Exactly one claim is true. Two say the switch is up; one says it is down. What follows?", "Down", "Think about the stated relationship.", "Only the down claim can be true.") { Choices = new[] { "Down", "Up", "Both", "Neither" } },
                    new("Exactly one claim is true. One says the kettle is empty; two say it is full. What follows?", "Empty", "Think about the stated relationship.", "Only empty makes one claim true.") { Choices = new[] { "Empty", "Full", "Both", "Neither" } },
                    new("Exactly one claim is true. Two say a two-sided coin landed heads; one says tails. What follows?", "Tails", "Use the stated clue.", "The repeated heads claim must be false.") { Choices = new[] { "Tails", "Heads", "Both", "Neither" } },
                    new("Exactly one claim is true. One says the switch is off; two say it is on. What follows?", "Off", "Use the stated clue.", "Only off makes exactly one claim true.") { Choices = new[] { "Off", "On", "Both", "Neither" } },
                    new("Exactly one of three claims is true: two say a two-sided coin is tails, one says heads. What follows?", "Heads", "Use the stated clue.", "Only heads makes one claim true.") { Choices = new[] { "Heads", "Tails", "Both", "Neither" } },
                    new("Exactly one claim is true: two say the door is locked, one says unlocked. What follows?", "Unlocked", "Use the stated clue.", "Only unlocked makes one claim true.") { Choices = new[] { "Unlocked", "Locked", "Both", "Neither" } },
                    new("A two-state switch is either up or down. Exactly two of three claims are true: two say up, one says down. What follows?", "Up", "Use the stated clue.", "The two matching claims must be true.") { Choices = new[] { "Up", "Down", "Both", "Neither" } },
                    new("A token is either square or circular. Exactly two of three claims are false: two say square, one says circular. What follows?", "Circular", "Use the stated clue.", "If circular, both square claims are false.") { Choices = new[] { "Circular", "Square", "Both", "Neither" } },
                    new("One claim is true: the lamp is on, the lamp is off, the lamp is on. Which state holds?", "off", "Use the stated clue.", "On would make two claims true.") { Choices = new[] { "off", "on", "unknown" } },
                    new("One claim is false: the coin shows heads, tails, heads. Which side is showing?", "heads", "Use the stated clue.", "Both heads statements must hold.") { Choices = new[] { "heads", "tails", "unknown" } },
                    new("Exactly two claims hold: ink is black, ink is green, ink is green. It has one color. Which?", "green", "Use the stated clue.", "Both green claims must hold.") { Choices = new[] { "green", "black", "blue" } },
                    new("Exactly one label is right: drawer A, drawer A, drawer B. Which drawer holds the only key?", "B", "Use the stated clue.", "A would make two labels right.") { Choices = new[] { "B", "A", "neither" } },
                    new("A door is open or closed. Two statements are true: closed, open, closed. Which state holds?", "closed", "Use the stated clue.", "Closed appears twice.") { Choices = new[] { "closed", "open", "neither" } },
                    new("Only one statement holds about a single digit: it is 6, it is 8, it is 6. What is the digit?", "8", "Use the stated clue.", "Six would satisfy two statements.") { Choices = new[] { "8", "6", "4" } },
                    new("Exactly one claim holds about x: x is 4, x is odd, x is odd. What is x?", "4", "Use the stated clue.", "Odd values satisfy two claims.") { Choices = new[] { "4", "3", "5" } },
                    new("One lamp is lit. Two claims hold: blue is lit, gold is lit, gold is lit. Which is lit?", "gold", "Use the stated clue.", "Gold satisfies two claims.") { Choices = new[] { "gold", "blue", "red" } },
                    new("Exactly one cabinet is open. Two claims are true: oak is open; ash is open; ash is open. Which is open?", "ash", "Use the stated clue.", "Only ash makes two claims true.") { Choices = new[] { "ash", "oak", "pine" } },
                    new("Exactly one flag is raised. Two of these claims hold: white is raised; green is raised; green is raised. Which is raised?", "green", "Use the stated clue.", "Green satisfies two claims.") { Choices = new[] { "green", "white", "blue" } },
                     new("Exactly one lamp is lit. Two claims are true: the blue lamp is lit; the amber lamp is lit; the amber lamp is lit. Which is lit?", "amber", "Use the stated clue.", "Only amber makes two claims true.") { Choices = new[] { "amber", "blue", "white" } },
                    new("Exactly one drawer is unlocked. Two claims are true: drawer 2 is unlocked; drawer 4 is unlocked; drawer 4 is unlocked. Which is unlocked?", "4", "Use the stated clue.", "Only drawer 4 satisfies two claims.") { Choices = new[] { "4", "2", "1" } },
                     new("Three cups are each full or empty, and exactly one is full. The claims \"A is full\" and \"B is empty\" are both false. Which is full?", "B", "Use the stated clue.", "B is not empty.") { Choices = new[] { "B", "A", "C" } },
                    new("Exactly one of three switches is on. Switch 1 is off and switch 3 is off. Which is on?", "2", "Use the stated clue.", "Only switch 2 remains.") { Choices = new[] { "2", "1", "3" } },
                     new("Exactly one drawer is open. A is shut and B is shut. Which of A, B, C is open?", "C", "Use the stated clue.", "C is the only remaining drawer.") { Choices = new[] { "C", "A", "B" } },
                    new("Exactly one lamp of X, Y, Z is lit. X is dark; Z is dark. Which lamp is lit?", "Y", "Use the stated clue.", "Only Y can be lit.") { Choices = new[] { "Y", "X", "Z" } },
                     new("Exactly one of three bells rang. Brass and iron were silent. Which rang?", "silver", "Use the stated clue.", "Only silver remains.") { Choices = new[] { "silver", "brass", "iron" } },
                    new("Exactly one of D, E and F contains a coin. E and F are empty. Which contains the coin?", "D", "Use the stated clue.", "D is the only remaining option.") { Choices = new[] { "D", "E", "F" } },
                    new("Only one claim holds about a number. It equals 12, it exceeds 30, it exceeds 20. Which listed number works if it is below 20?", "12", "Use the stated clue.", "Only equality can hold below 20.") { Choices = new[] { "12", "15", "19" } },
                    new("Exactly two claims hold. The signal is red, the signal is red, the signal is white. Which single color is shown?", "red", "Use the stated clue.", "Red satisfies two claims.") { Choices = new[] { "red", "white", "blue" } },
                    new("Exactly one claim is true. Two people say the flag is up and one says down. Choose up or down.", "down", "The pair must be wrong.", "Up would give two truths.") { Choices = new[] { "down", "up", "unknown" } },
                    new("Exactly one claim is false. Two say the gate is open and one says closed. Which state fits?", "open", "The pair must be right.", "Closed would give two false claims.") { Choices = new[] { "open", "closed", "unknown" } },
                    new("Two of three claims are true. Two say the token is ivory. One says it is jet. Which color is it?", "ivory", "Look for the pair.", "Two matching claims must be true.") { Choices = new[] { "ivory", "jet", "neither" } },
                    new("Only one claim is true. Two say the lid is brass and one says it is tin. Which material fits?", "tin", "A pair cannot be the sole truth.", "The matching brass claims are false.") { Choices = new[] { "tin", "brass", "neither" } },
                    new("Exactly two of three claims are true. Two say the parcel is triangular and one says it is circular. What is its shape?", "triangular", "Apply the stated clue.", "The matching pair must be true.") { Choices = new[] { "triangular", "circular", "neither" } },
                    new("Exactly one of three claims is true. Two say the marker is copper and one says it is zinc. What metal is it?", "zinc", "Apply the stated clue.", "The identical pair cannot supply exactly one truth.") { Choices = new[] { "zinc", "copper", "neither" } },
                    new("Exactly one of drawers J, K, L is open. J and L are closed. Which is open?", "K", "Apply the stated clue.", "The sole remaining drawer is K.") { Choices = new[] { "K", "J", "L" } },
                    new("Exactly two of three claims are true. Two say the ribbon is teal and one says it is rose. Which colour fits?", "teal", "Apply the stated clue.", "The two matching true claims determine the answer.") { Choices = new[] { "teal", "rose", "neither" } },
                    new("Exactly one sign is true. Two read LEFT and one reads RIGHT. Only one way works. Which?", "right", "Matching signs stand together.", "Both left signs are false.") { Choices = new[] { "right", "left", "neither" } },
                    new("Two of three cards tell the truth about a coin. Two say tails and one says heads. Which face shows?", "tails", "Count matching claims.", "Both tails claims hold.") { Choices = new[] { "tails", "heads", "neither" } },
                    new("Only one of three votes is for tea. The rest are for milk. Which wins?", "milk", "Count the rest.", "Two votes for milk.") { Choices = new[] { "milk", "tea", "tie" } },
                    new("Two matching signs lie and one different sign is true. The pair say closed. The third says open. Which is true?", "open", "Ignore the pair.", "The single sign tells the truth.") { Choices = new[] { "open", "closed", "neither" } },
                    new("Four of seven trays are full. The rest are empty. Which are fewer?", "empty", "Seven minus four.", "Three empty against four full.") { Choices = new[] { "empty", "full", "tie" } },
                    new("Five of nine taps are off. The rest run. Which group is larger?", "off", "Count running taps.", "Four run against five off.") { Choices = new[] { "off", "running", "tie" } },
            
                    new("Exactly one statement is true. Ada says the key is blue. Ben and Cora say the key is not blue. What colour condition holds?", "blue", "Two people make the same negative claim.", "If the key is blue, only Ada is true.") { Choices = new[] { "blue", "not blue", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Eli and Fay say the door is open. Gus says the door is closed. What is the door state?", "closed", "Two identical claims must both share a truth value.", "Closed makes only Gus true.") { Choices = new[] { "closed", "open", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Hana says the lamp is on. Ines and Jon say the lamp is off. What is the lamp state?", "on", "The duplicated claim cannot be the single truth.", "On makes only Hana true.") { Choices = new[] { "on", "off", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Kei and Lee say the drawer is locked. Mara says the drawer is unlocked. What is its state?", "unlocked", "The two matching claims cannot both be true.", "Unlocked makes only Mara true.") { Choices = new[] { "unlocked", "locked", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Nia says the paper is in the folder. Otto and Pia say the paper is not in the folder. Where is the paper?", "in the folder", "The two matching claims cannot both be true.", "In the folder makes only Nia true.") { Choices = new[] { "in the folder", "outside the folder", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Ravi says the light is on. Sena and Tori say the light is off. What is the light state?", "on", "The two matching claims cannot both be true.", "On makes only Ravi true.") { Choices = new[] { "on", "off", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Tessa says the box is red. Ulla and Vera say the box is blue. What is the box color?", "red", "The two matching claims cannot both be true.", "Red makes only Tessa true.") { Choices = new[] { "red", "blue", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Wren says the light is off. Xena and York say the light is on. What is the light state?", "off", "The two matching claims cannot both be true.", "Off makes only Wren true.") { Choices = new[] { "off", "on", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Pia says the cup is clean. Quinn and Rhea say the cup is dirty. What is the cup state?", "clean", "The two matching claims cannot both be true.", "Clean makes only Pia true.") { Choices = new[] { "clean", "dirty", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Soren says the door is open. Tessa and Uma say the door is closed. What is the door state?", "open", "The two matching claims cannot both be true.", "Open makes only Soren true.") { Choices = new[] { "open", "closed", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Lina says the lamp is on. Omar and Vera say the lamp is off. What is the lamp state?", "on", "The two matching claims cannot both be true.", "On makes only Lina true.") { Choices = new[] { "on", "off", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Taro says the window is open. Uma and Vic say the window is closed. What is the window state?", "open", "The two matching claims cannot both be true.", "Open makes only Taro true.") { Choices = new[] { "open", "closed", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Ada says the light is on. Ben and Cy say the light is off. What is the light state?", "on", "The two matching claims cannot both be true.", "On makes only Ada true.") { Choices = new[] { "on", "off", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Gus says the gate is locked. Hal and Ivy say the gate is unlocked. What is the gate state?", "locked", "The two matching claims cannot both be true.", "Locked makes only Gus true.") { Choices = new[] { "locked", "unlocked", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Jo says the key is red. Kim and Lou say the key is blue. What colour is the key?", "red", "The mixed claims help identify the truth.", "Red makes only Jo true.") { Choices = new[] { "red", "blue", "green", "Cannot determine" } },
                    new("Exactly one statement is true. Pip says the box is empty. Quin and Rae say the box is full. What is the box state?", "empty", "The two matching claims cannot both be true.", "Empty makes only Pip true.") { Choices = new[] { "empty", "full", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Ada says the cup is blue. Ben and Cy say the cup is green. What colour is the cup?", "blue", "The two matching claims cannot both be true.", "Blue makes only Ada true.") { Choices = new[] { "blue", "green", "red", "Cannot determine" } },
                    new("Exactly one statement is true. Mia says the lamp is on. Ned and Ola say the lamp is off. What is the lamp state?", "on", "The two matching claims cannot both be true.", "On makes only Mia true.") { Choices = new[] { "on", "off", "both", "Cannot determine" } },
                    new("Exactly one statement is true. Tia says the light is on. Uma and Vic say the light is off. What is the light state?", "on", "The two matching claims share a truth value.", "On makes only Tia true.") { Choices = new[] { "on", "off", "dim", "Cannot determine" } },
                    new("Exactly one statement is true. Ravi says the key is under the mat. Sela and Tomo say the key is not under the mat. Where is the key?", "Under the mat", "The two matching claims share a truth value.", "Under the mat makes only Ravi true.") { Choices = new[] { "Under the mat", "On the table", "In the pocket", "Cannot determine" } },
                    new("Exactly one statement is true. Ada says the book is red. Ben and Cy say the book is blue. What colour is the book?", "red", "The two matching claims share a truth value.", "Red makes only Ada true.") { Choices = new[] { "red", "blue", "green", "Cannot determine" } },
                    new("Exactly one statement is true. Lei says the coin is in the box. Mina and Noel say the coin is not in the box. Where is the coin?", "In the box", "The two matching claims share a truth value.", "In the box makes only Lei true.") { Choices = new[] { "In the box", "On the desk", "In the drawer", "Cannot determine" } },
                    new("Exactly one statement is true. Uma says the key is on the hook. Vic and Wes say the key is not on the hook. Where is the key?", "On the hook", "The two matching claims share a truth value.", "On the hook makes only Uma true.") { Choices = new[] { "On the hook", "In the drawer", "On the desk", "Cannot determine" } },
                    new("Exactly one statement is true. Kal says the map is in the bag. Lin and Mo say the map is not in the bag. Where is the map?", "In the bag", "The two matching claims share a truth value.", "In the bag makes only Kal true.") { Choices = new[] { "In the bag", "On the table", "On the shelf", "Cannot determine" } },
                    new("Exactly one statement is true. Nia says the ticket is in the drawer. Oli and Pat say the ticket is not in the drawer. Where is the ticket?", "In the drawer", "Test the drawer claim against the two matching denials.", "If the ticket is in the drawer, Nia is the only truthful speaker.") { Choices = new[] { "In the drawer", "On the desk", "Under the chair" } },
                    new("Exactly one statement is true. Uma says the key is in the box. Vic and Wes say the key is not in the box. Where is the key?", "In the box", "Test the box claim against the two matching denials.", "If the key is in the box, Uma is the only truthful speaker.") { Choices = new[] { "In the box", "On the hook", "Under the mat" } }
                }));
            case 32:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Face south, turn clockwise 90 degrees, then turn clockwise 90 degrees again. Which direction are you facing?", "north", "Turn clockwise each time.", "South → west → north.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("A token moves one cell north, then one cell east, then one cell south. Where is it relative to the start?", "one cell east", "Cancel opposite moves.", "North and south cancel, leaving one cell east.") { Choices = new[] { "one cell east", "one cell west", "one cell north", "back at the start" } },
                    new("Face north, turn right, then right again. Which direction are you facing?", "south", "Each turn is a quarter turn.", "North → east → south.") { Choices = new[] { "south", "east", "west", "north" } },
                    new("Face east, turn left, then left again. Which direction are you facing?", "west", "Each turn is a quarter turn.", "East → north → west.") { Choices = new[] { "west", "north", "south", "east" } },
                    new("Face south, turn right, then left. Which direction are you facing?", "south", "The turns cancel.", "South → west → south.") { Choices = new[] { "south", "west", "east", "north" } },
                    new("Face west, turn right, then right again. Which direction are you facing?", "east", "Two turns reverse your direction.", "West → north → east.") { Choices = new[] { "east", "north", "south", "west" } },
                    new("Face north, turn left, then left again. Which direction are you facing?", "south", "Two quarter turns reverse direction.", "North → west → south.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face west, turn left, then right, then right. Which direction are you facing?", "north", "The first two cancel.", "West → south → west → north.") { Choices = new[] { "north", "west", "south", "east" } },
                    new("Face east, turn right, then left, then left. Which direction are you facing?", "north", "The first two turns cancel.", "East → south → east → north.") { Choices = new[] { "north", "east", "south", "west" } },
                    new("Face south, turn left, then left, then left. Which direction are you facing?", "west", "Follow three quarter turns.", "South → east → north → west.") { Choices = new[] { "west", "north", "east", "south" } },
                    new("Face north, turn right, then left. Which direction are you facing?", "north", "The turns cancel.", "North → east → north.") { Choices = new[] { "north", "east", "south", "west" } },
                    new("Face east, turn right three times. Which direction are you facing?", "north", "Follow three quarter turns.", "East → south → west → north.") { Choices = new[] { "north", "east", "south", "west" } },
                    new("Face south, turn left, then turn left. Which direction are you facing?", "north", "Two quarter turns reverse direction.", "South → east → north.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face west, turn right, then turn left. Which direction are you facing?", "west", "The turns cancel.", "West → north → west.") { Choices = new[] { "west", "north", "east", "south" } },
                    new("Face north, turn right, right, then left. Which direction are you facing?", "east", "Two opposite turns cancel.", "North → east → south → east.") { Choices = new[] { "east", "north", "south", "west" } },
                    new("Face south, turn right three times. Which direction are you facing?", "east", "Follow each quarter turn.", "South → west → north → east.") { Choices = new[] { "east", "north", "south", "west" } },
                    new("Face east, turn left, left, then right. Which direction are you facing?", "north", "Cancel opposite turns.", "East → north → west → north.") { Choices = new[] { "north", "east", "south", "west" } },
                    new("Face west, turn left three times. Which direction are you facing?", "north", "Follow quarter turns.", "West → south → east → north.") { Choices = new[] { "north", "east", "south", "west" } },
                    new("Face east, turn right twice, then left. Which direction are you facing?", "south", "Net one right turn.", "East → south → west → south.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face north, turn left twice, then right. Which direction are you facing?", "west", "Net one left turn.", "North → west → south → west.") { Choices = new[] { "west", "north", "east", "south" } },
                    new("Face south, turn left twice, then right. Which direction are you facing?", "east", "Consider the clue carefully.", "Answer: east.") { Choices = new[] { "east", "north", "south", "west" } },
                    new("Face west, turn right twice, then left. Which direction are you facing?", "north", "Consider the clue carefully.", "Answer: north.") { Choices = new[] { "north", "east", "south", "west" } },
                    new("Face east, turn right, left, left, then right. Which direction are you facing?", "east", "Think about the stated relationship.", "The net rotation is zero.") { Choices = new[] { "east", "west", "north", "south" } },
                    new("Face north, turn right three times, then left once. Which direction are you facing?", "south", "Think about the stated relationship.", "Net two right turns rotate 180 degrees.") { Choices = new[] { "south", "east", "west", "north" } },
                    new("Face west, turn left twice, then right once. Which direction are you facing?", "south", "Use the stated clue.", "West plus a net left turn is south.") { Choices = new[] { "south", "east", "north", "west" } },
                    new("Face south, turn right four times, then left once. Which direction are you facing?", "east", "Use the stated clue.", "A full turn cancels; left from south is east.") { Choices = new[] { "east", "north", "west", "south" } },
                    new("Face north, turn right three times and then left once. Which direction are you facing?", "south", "Use the stated clue.", "The net turn is two right turns.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face east, turn left four times and then right once. Which direction are you facing?", "south", "Use the stated clue.", "Four turns cancel; right from east is south.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face west, turn left twice, then turn right once. Which direction are you facing?", "south", "Use the stated clue.", "West to south to east, then south.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face south, turn right once, then turn left twice. Which direction are you facing?", "east", "Use the stated clue.", "The net turn is one left from south.") { Choices = new[] { "east", "north", "south", "west" } },
                    new("Facing east, turn around and then left. Which direction now?", "south", "Use the stated clue.", "West then south.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face north and make five quarter turns clockwise. Where do you face?", "east", "Use the stated clue.", "Four turns return to north.") { Choices = new[] { "east", "north", "south", "west" } },
                    new("Face east. Turn left three times and then right twice. Where do you face?", "north", "Use the stated clue.", "Net one left turn from east.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Facing west, turn around twice and turn left. Which way now?", "south", "Use the stated clue.", "Two half turns cancel.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face south. Turn left three times then right once. Which way now?", "north", "Use the stated clue.", "The net turn is a half turn.") { Choices = new[] { "north", "east", "south", "west" } },
                    new("Face west and turn clockwise through 270 degrees. Which way now?", "south", "Use the stated clue.", "Three right turns are one left turn.") { Choices = new[] { "south", "east", "north", "west" } },
                    new("Face east. Turn left then turn through 180 degrees. Which way now?", "south", "Use the stated clue.", "North then south.") { Choices = new[] { "south", "east", "north", "west" } },
                    new("Face north. Turn clockwise 450 degrees. Where do you face?", "east", "Use the stated clue.", "A complete revolution plus a right turn.") { Choices = new[] { "east", "west", "south", "north" } },
                    new("Face west. Turn clockwise 270 degrees. Which way do you face?", "south", "Use the stated clue.", "Three clockwise quarter turns from west end south.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face east. Turn counterclockwise 540 degrees. Which direction do you face?", "west", "Use the stated clue.", "A full turn and a half turn reverse east.") { Choices = new[] { "west", "east", "north", "south" } },
                     new("Face south. Turn counterclockwise 270 degrees. Which direction do you face?", "west", "Use the stated clue.", "Three counterclockwise quarter turns from south end west.") { Choices = new[] { "west", "north", "south", "east" } },
                    new("Face north. Turn clockwise 630 degrees. Which direction do you face?", "west", "Use the stated clue.", "630 degrees equals 270 after a full turn.") { Choices = new[] { "west", "south", "east", "north" } },
                     new("Face west. Turn clockwise 450 degrees. Which direction do you face?", "north", "Use the stated clue.", "450 degrees is 90 degrees after a full turn.") { Choices = new[] { "north", "east", "south", "west" } },
                    new("Face east. Turn counterclockwise 900 degrees. Which direction do you face?", "west", "Use the stated clue.", "900 degrees is 180 degrees after two full turns.") { Choices = new[] { "west", "east", "north", "south" } },
                     new("Face south. Turn clockwise 630 degrees. Which direction do you face?", "east", "Use the stated clue.", "630 mod 360 is 270 degrees clockwise.") { Choices = new[] { "east", "north", "west", "south" } },
                    new("Face north. Turn counterclockwise 810 degrees. Which direction do you face?", "west", "Use the stated clue.", "810 mod 360 is 90 degrees counterclockwise.") { Choices = new[] { "west", "east", "north", "south" } },
                     new("Face north. Turn clockwise 1170 degrees. Which direction do you face?", "east", "Use the stated clue.", "1170 is equivalent to 90 degrees clockwise.") { Choices = new[] { "east", "north", "south", "west" } },
                    new("Face west. Turn counterclockwise 1080 degrees. Which direction do you face?", "west", "Use the stated clue.", "1080 is three complete turns.") { Choices = new[] { "west", "north", "south", "east" } },
                    new("Face south and turn clockwise 630 degrees. Which way now?", "east", "Use the stated clue.", "Subtract one revolution then turn left.") { Choices = new[] { "east", "west", "north", "south" } },
                    new("Face east and turn counterclockwise 540 degrees. Which way now?", "west", "Use the stated clue.", "A full turn plus half a turn.") { Choices = new[] { "west", "east", "north", "south" } },
                    new("Face west, turn left, then reverse. Which direction now?", "north", "Left faces south.", "Reverse south to north.") { Choices = new[] { "north", "east", "south" } },
                    new("Face south and make five right quarter turns. Which way now?", "west", "Four turns cancel.", "One right turn from south faces west.") { Choices = new[] { "west", "east", "north" } },
                    new("Face east, turn left three times and then turn right twice. Where do you face?", "north", "Cancel opposite turns.", "One left turn from east remains.") { Choices = new[] { "north", "south", "west" } },
                    new("Face north, reverse, turn left twice, then right. Which way now?", "east", "The two half turns cancel.", "Only a right turn remains.") { Choices = new[] { "east", "north", "west" } },
                    new("Face west. Turn right 90 degrees, then turn left 180 degrees. Which direction now?", "south", "Apply the stated clue.", "West to north to south.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face south. Turn left 270 degrees, then right 180 degrees. Which direction now?", "east", "Apply the stated clue.", "South to west to east.") { Choices = new[] { "east", "west", "north", "south" } },
                    new("Face east. Turn clockwise 450 degrees and then counterclockwise 180 degrees. Which direction now?", "north", "Apply the stated clue.", "East to south to north.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face north. Turn counterclockwise 630 degrees and then clockwise 180 degrees. Which direction now?", "west", "Apply the stated clue.", "Left 630 equals right 90, then reverse.") { Choices = new[] { "west", "east", "north", "south" } },
                    new("Face west. Turn right, reverse, then turn left twice. Where now?", "north", "Two lefts cancel a reverse.", "The net turn is right.") { Choices = new[] { "north", "east", "south" } },
                    new("Face south, turn left twice, then right once. Where now?", "east", "One left remains.", "Left from south is east.") { Choices = new[] { "east", "west", "north" } },
                    new("Face north, turn right, reverse, then turn left. Direction?", "south", "Cancel opposite turns.", "Only the reverse remains.") { Choices = new[] { "south", "west", "east" } },
                    new("Face east and turn left five times. Direction?", "north", "Four turns complete a circle.", "One left remains.") { Choices = new[] { "north", "south", "west" } },
                    new("Facing west turn left twice then right once. Where are you facing?", "south", "Net left.", "Left of west is south.") { Choices = new[] { "south", "north", "east" } },
                    new("Facing east reverse then turn right twice. Final direction?", "east", "Two half turns.", "A full turn returns east.") { Choices = new[] { "east", "west", "north" } },
            
                    new("Face north, turn left, then right, then right. Which direction are you facing?", "east", "Track one quarter turn at a time.", "North → west → north → east.") { Choices = new[] { "east", "west", "north", "south" } },
                    new("Face west, turn right, then right. Which direction are you facing?", "east", "Two right turns reverse direction.", "West → north → east.") { Choices = new[] { "east", "west", "north", "south" } },
                    new("Face south, turn left three times. Which direction are you facing?", "west", "Three left turns equal one right turn.", "South → east → north → west.") { Choices = new[] { "west", "east", "north", "south" } },
                    new("Face east, turn around, then left. Which direction are you facing?", "south", "Turn around first.", "East → west → south.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face west, turn left, then turn around. Which direction are you facing?", "north", "Turn left first.", "West → south → north.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face south, turn right, then right again. Which direction are you facing?", "north", "Turn right twice.", "South → west → north.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face north, turn right three times. Which direction are you facing?", "west", "Three right turns equal one left turn.", "North → east → south → west.") { Choices = new[] { "west", "east", "north", "south" } },
                    new("Face east, turn around, then right. Which direction are you facing?", "north", "Turn around first, then turn right.", "East → west → north.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face south, turn left, then turn around. Which direction are you facing?", "west", "South → east after left; east → west after turning around.", "South → east → west.") { Choices = new[] { "west", "east", "north", "south" } },
                    new("Face west, turn right twice. Which direction are you facing?", "east", "Two right turns make a half turn.", "West → north → east.") { Choices = new[] { "east", "west", "north", "south" } },
                    new("Face north, turn right, then turn around. Which direction are you facing?", "west", "North → east after right; east → west after turning around.", "North → east → west.") { Choices = new[] { "west", "east", "north", "south" } },
                    new("Face south, turn right twice. Which direction are you facing?", "north", "Two right turns make a half turn.", "South → west → north.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face east, turn left, then turn around. Which direction are you facing?", "south", "East → north after left; north → south after turning around.", "East → north → south.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face west, turn right twice. Which direction are you facing?", "east", "Two right turns make a half turn.", "West → north → east.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face north, turn right, then turn around. Which direction are you facing?", "west", "North → east after right; east → west after turning around.", "North → east → west.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face south, turn left twice. Which direction are you facing?", "north", "Two left turns make a half turn.", "South → east → north.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face east, turn left twice. Which direction are you facing?", "west", "Two left turns make a half turn.", "East → north → west.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face north, turn left, then turn around. Which direction are you facing?", "east", "Turn left, then make a half turn.", "North → west → east.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face east, turn left, then turn left again. Which direction are you facing?", "west", "Each turn is a quarter turn.", "East → north → west.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face west, turn around, then turn right. Which direction are you facing?", "north", "A turn around is a half turn.", "West → east → north.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face east, turn around, then turn right. Which direction are you facing?", "north", "A turn around is a half turn.", "East → west → north.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face south, turn left, then turn left again. Which direction are you facing?", "north", "Each turn is a quarter turn.", "South → east → north.") { Choices = new[] { "north", "south", "east", "west" } },
                    new("Face north, turn right, then turn around. Which direction are you facing?", "south", "Turn right, then reverse direction.", "North → east → south.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face west, turn left, then turn around. Which direction are you facing?", "east", "Turn left, then reverse direction.", "West → south → east.") { Choices = new[] { "east", "west", "north", "south" } },
                    new("Face north, turn left, then turn left again. Which direction are you facing?", "south", "Turn left twice.", "North → west → south.") { Choices = new[] { "south", "north", "east", "west" } },
                    new("Face east, turn right, then turn right again. Which direction are you facing?", "west", "Turn right twice.", "East → south → west.") { Choices = new[] { "west", "east", "north", "south" } }
                }));
            case 33:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Passage: The museum opens at nine, closes at five, and is closed on Mondays. A visitor arrives at noon on Tuesday. Is the museum open?", "Yes", "Check the day and the hours.", "Tuesday is not Monday, and noon is between nine and five.") { Choices = new[] { "Yes", "No", "Only before noon", "Cannot determine" } },
                    new("Passage: Mina packed a coat because the forecast predicted rain. She also packed a lunch. Why did Mina pack a coat?", "The forecast predicted rain", "Look for the stated reason.", "The passage says she packed it because rain was predicted.") { Choices = new[] { "The forecast predicted rain", "She planned to swim", "The museum was cold", "She lost her umbrella" } },
                    new("Nia put her notebook on the desk before putting keys in the drawer. Which item is on the desk?", "notebook", "Read the first action.", "The notebook was placed on the desk.") { Choices = new[] { "notebook", "keys", "drawer", "Neither" } },
                    new("A blue train leaves after a red train but before a green train. Which leaves second?", "blue", "Follow the stated order.", "Red, blue, green.") { Choices = new[] { "blue", "red", "green", "Cannot determine" } },
                    new("The library opens Monday and Wednesday but is closed Tuesday. Which day is it closed?", "Tuesday", "Look for the exception.", "Tuesday is explicitly listed as closed.") { Choices = new[] { "Tuesday", "Monday", "Wednesday", "Both Monday and Wednesday" } },
                    new("Kai packed a scarf because the forecast was cold. He left his umbrella at home. What did he pack?", "scarf", "Distinguish packed from left behind.", "The passage says he packed a scarf.") { Choices = new[] { "scarf", "umbrella", "coat", "gloves" } },
                    new("Sam put tea in the blue mug and water in the red mug. What is in the red mug?", "water", "Read the second clause.", "Water is in the red mug.") { Choices = new[] { "water", "tea", "coffee", "milk" } },
                    new("Eli returned the novel on Tuesday and the atlas on Friday. Which was returned on Friday?", "atlas", "Match the day to the item.", "The atlas was returned Friday.") { Choices = new[] { "atlas", "novel", "both", "neither" } },
                    new("The green folder contains receipts; the blue folder contains sketches. Which holds sketches?", "blue", "Match folder to contents.", "The blue folder holds sketches.") { Choices = new[] { "blue", "green", "both", "neither" } },
                    new("Jules took the bus on Thursday and the train on Saturday. Which transport did Jules use Saturday?", "train", "Read the second clause.", "Jules took the train Saturday.") { Choices = new[] { "train", "bus", "car", "bike" } },
                    new("Ari placed the map in a bag and the key in a pocket. Where is the map?", "bag", "Read the first clause.", "The map is in a bag.") { Choices = new[] { "bag", "pocket", "desk", "drawer" } },
                    new("The shop sells bread on Monday and cakes on Friday. Which is sold Friday?", "cakes", "Match the day.", "Cakes are sold Friday.") { Choices = new[] { "cakes", "bread", "fruit", "tea" } },
                    new("Mira put a red mug on a shelf, then carried a blue plate to the table. Which item is on the shelf?", "red mug", "Read the first action.", "The red mug was put on the shelf.") { Choices = new[] { "red mug", "blue plate", "table", "Neither" } },
                    new("The museum opens on Monday and Thursday, but the archive opens only on Thursday. When are both open?", "Thursday", "Find the shared day.", "Both are open Thursday.") { Choices = new[] { "Thursday", "Monday", "Tuesday", "Neither" } },
                    new("The red box contains beads and the silver box contains stamps. Which box contains stamps?", "silver", "Read the second clause.", "The silver box contains stamps.") { Choices = new[] { "silver", "red", "both", "neither" } },
                    new("The ferry runs on Tuesday and Friday; the bus runs on Monday and Friday. Which day do both run?", "Friday", "Find the shared day.", "Both run Friday.") { Choices = new[] { "Friday", "Monday", "Tuesday", "Neither" } },
                    new("The blue drawer holds scissors; the green drawer holds thread. Which contains thread?", "green", "Read the second clause.", "The green drawer contains thread.") { Choices = new[] { "green", "blue", "both", "neither" } },
                    new("The bakery opens Friday and Saturday; the florist opens Saturday and Sunday. Which day do both open?", "Saturday", "Find the overlap.", "Both open Saturday.") { Choices = new[] { "Saturday", "Friday", "Sunday", "Neither" } },
                    new("The red shelf holds maps; the yellow shelf holds jars. Which holds jars?", "yellow", "Match the contents.", "Yellow holds jars.") { Choices = new[] { "yellow", "red", "both", "neither" } },
                    new("The pool opens Tuesday and Thursday; the gym opens Thursday and Sunday. Which day do both open?", "Thursday", "Find the shared day.", "Both open Thursday.") { Choices = new[] { "Thursday", "Tuesday", "Sunday", "Neither" } },
                    new("The copper tin holds chalk; the iron tin holds thread. Which holds chalk?", "copper", "Consider the clue carefully.", "Answer: copper.") { Choices = new[] { "copper", "iron", "both", "neither" } },
                    new("The library opens Monday and Wednesday; the pool opens Wednesday and Friday. Which day do both open?", "Wednesday", "Consider the clue carefully.", "Answer: Wednesday.") { Choices = new[] { "Wednesday", "Monday", "Friday", "Neither" } },
                    new("The blue folder holds invoices; the green folder holds sketches. Which folder holds sketches?", "green", "Think about the stated relationship.", "The second assignment names the green folder.") { Choices = new[] { "green", "blue", "both", "neither" } },
                    new("A museum opens Tuesday and Saturday; a garden opens Saturday and Sunday. Which day do both open?", "Saturday", "Think about the stated relationship.", "Saturday occurs in both schedules.") { Choices = new[] { "Saturday", "Tuesday", "Sunday", "Neither" } },
                    new("The red bus stops at Oak and Elm; the yellow bus stops at Elm and Ash. Which stop do they share?", "Elm", "Use the stated clue.", "Elm appears in both routes.") { Choices = new[] { "Elm", "Oak", "Ash", "Neither" } },
                    new("A brass key opens the cabinet; a steel key opens the gate. Which opens the gate?", "steel", "Use the stated clue.", "The second assignment names steel.") { Choices = new[] { "steel", "brass", "both", "neither" } },
                    new("The green route stops at Pine and Birch; the blue route stops at Birch and Cedar. Which stop is shared?", "Birch", "Use the stated clue.", "Birch is in both routes.") { Choices = new[] { "Birch", "Pine", "Cedar", "Neither" } },
                    new("A linen bag holds pencils; a canvas bag holds shells. Which bag holds shells?", "canvas", "Use the stated clue.", "The second assignment specifies canvas.") { Choices = new[] { "canvas", "linen", "both", "neither" } },
                    new("The brass key opens the study; the iron key opens the cellar. Which key opens the study?", "brass", "Use the stated clue.", "The first clause identifies the study key.") { Choices = new[] { "brass", "iron", "both", "neither" } },
                    new("A train leaves Elm at 8 and arrives at Ash at 9. A bus leaves Ash at 10. Where can a traveler change from train to bus?", "Ash", "Use the stated clue.", "Both routes pass through Ash in order.") { Choices = new[] { "Ash", "Elm", "Pine", "Neither" } },
                    new("Only the ferry visits Reef. A visitor reaches Reef by public transport. What did they ride?", "ferry", "Use the stated clue.", "Only one route serves Reef.") { Choices = new[] { "ferry", "train", "tram" } },
                    new("A room opens with a four-digit code. Of these codes which has the right length?", "6381", "Use the stated clue.", "It has four digits.") { Choices = new[] { "6381", "638", "63810" } },
                    new("Only bus K calls at both Elm and Pier. Which bus travels directly between them?", "K", "Use the stated clue.", "K serves both stops.") { Choices = new[] { "K", "L", "P" } },
                    new("The lift serves even floors only. Which listed floor can it reach?", "18", "Use the stated clue.", "Eighteen is even.") { Choices = new[] { "18", "17", "19" } },
                    new("You may borrow only green books. The atlas is red and the novel green. Which can you borrow?", "novel", "Use the stated clue.", "The novel is the only green book.") { Choices = new[] { "novel", "atlas", "both" } },
                    new("A door requires an odd two-digit code. Which works?", "37", "Use the stated clue.", "37 is odd and has two digits.") { Choices = new[] { "37", "42", "103" } },
                    new("Only multiples of seven qualify. Which number qualifies?", "91", "Use the stated clue.", "Thirteen sevens make 91.") { Choices = new[] { "91", "81", "92" } },
                    new("Only vowels may enter. Which letter passes?", "U", "Use the stated clue.", "U is a vowel.") { Choices = new[] { "U", "W", "T" } },
                    new("A red folder holds maps; a green folder holds notes. In which folder are maps?", "red", "Use the stated clue.", "The first clause locates the maps.") { Choices = new[] { "red", "green", "blue" } },
                    new("Only entries with an even number qualify. Which qualifies?", "14", "Use the stated clue.", "14 is even.") { Choices = new[] { "14", "11", "13", "17" } },
                     new("The green drawer contains chalk and the white drawer contains ink. Which contains ink?", "white", "Use the stated clue.", "The second clause locates ink.") { Choices = new[] { "white", "green", "yellow" } },
                    new("Only multiples of five qualify. Which qualifies?", "35", "Use the stated clue.", "35 equals 7 × 5.") { Choices = new[] { "35", "23", "32", "49" } },
                     new("The copper tin holds pens and the brass tin holds pins. Which holds pins?", "brass", "Use the stated clue.", "The second clause identifies the brass tin.") { Choices = new[] { "brass", "copper", "silver" } },
                    new("Only multiples of eleven qualify. Which qualifies?", "77", "Use the stated clue.", "Seven times eleven is 77.") { Choices = new[] { "77", "71", "75", "79" } },
                     new("A label says the green box contains chalk; the red box contains paper. Which contains paper?", "red", "Use the stated clue.", "The second clause names the red box.") { Choices = new[] { "red", "green", "both" } },
                    new("Only items weighing exactly 12 grams qualify. Which qualifies?", "12 grams", "Use the stated clue.", "Exactly 12 is required.") { Choices = new[] { "12 grams", "10 grams", "13 grams", "24 grams" } },
                     new("The label says the second shelf holds atlases and the third shelf holds journals. Where are the journals?", "third shelf", "Use the stated clue.", "The second clause says third shelf.") { Choices = new[] { "third shelf", "second shelf", "both" } },
                    new("Access opens on weekdays except Tuesday. Which of these days is closed?", "Tuesday", "Use the stated clue.", "Tuesday is the exception.") { Choices = new[] { "Tuesday", "Monday", "Wednesday", "Friday" } },
                    new("A pass requires two different digits summing to 14. Which qualifies?", "68", "Use the stated clue.", "Six plus eight is fourteen.") { Choices = new[] { "68", "77", "69" } },
                    new("Only four-letter words ending in T qualify. Which fits?", "loft", "Use the stated clue.", "Loft has four letters.") { Choices = new[] { "loft", "lefty", "loutish" } },
                    new("Uma placed a stamp in a tin and a seal on a tray. What is in the tin?", "stamp", "Read the first location.", "The seal stayed on the tray.") { Choices = new[] { "stamp", "seal", "tray" } },
                    new("A ferry left before a tug but after a barge. Which boat left second?", "ferry", "Place the barge first.", "Barge then ferry then tug.") { Choices = new[] { "ferry", "tug", "barge" } },
                    new("Lina packed a flask before a mat and a torch after the mat. What went in last?", "torch", "Read after carefully.", "Flask, mat, torch.") { Choices = new[] { "torch", "mat", "flask" } },
                    new("The green van stopped at a pier. The red van drove to a mill. Where did the red van go?", "mill", "Follow the color.", "The second sentence says mill.") { Choices = new[] { "mill", "pier", "station" } },
                    new("The ledger records a parcel marked S on the lower shelf and one marked T on the upper shelf. Which mark is on the upper shelf?", "T", "Apply the stated clue.", "The second parcel is on the upper shelf.") { Choices = new[] { "T", "S", "both" } },
                    new("The note says: collect the blue notebook on Wednesday and return the green binder on Friday. Which day is the return?", "Friday", "Apply the stated clue.", "The return is on Friday.") { Choices = new[] { "Friday", "Wednesday", "Thursday" } },
                    new("Three items are listed: a brush costing 8 tokens, a ruler costing 5, and a spool costing 3. Which costs 5 tokens?", "ruler", "Apply the stated clue.", "The ruler costs five.") { Choices = new[] { "ruler", "brush", "spool" } },
                    new("Mera placed the scarf in a chest, the cap on a hook, and the gloves in a drawer. Where are the gloves?", "drawer", "Apply the stated clue.", "The last clause names the drawer.") { Choices = new[] { "drawer", "chest", "hook" } },
                    new("Ria hung a lamp then a garland then a print. What went up second?", "garland", "Between lamp and print.", "The garland came second.") { Choices = new[] { "garland", "print", "lamp" } },
                    new("After tea, Mo painted. Before tea, Mo read. Which came first?", "reading", "Start before tea.", "Reading preceded tea.") { Choices = new[] { "reading", "painting", "tea" } },
                    new("Jin folded paper, wrote a note, then sealed it. What happened after writing?", "sealing", "Last step.", "Sealing was last.") { Choices = new[] { "sealing", "folding", "cutting" } },
                    new("Before lunch Kai sketched. After lunch Kai inked. What separates the two activities?", "lunch", "Find the time marker.", "Lunch divides them.") { Choices = new[] { "lunch", "sketching", "inking" } },
                    new("Liv rinsed the cups, stacked them and dried the counter. What followed rinsing immediately?", "stacking", "Middle action.", "Stacking was second.") { Choices = new[] { "stacking", "drying", "washing" } },
                    new("Sol sketched a bird, inked it and erased pencil marks. What preceded erasing directly?", "inking", "Second step.", "Ink before erasing.") { Choices = new[] { "inking", "sketching", "painting" } },
            
                    new("Mara placed the map in the drawer and the compass on the desk. Where is the compass?", "desk", "Use the second placement.", "The compass was placed on the desk.") { Choices = new[] { "desk", "drawer", "map", "Cannot determine" } },
                    new("The blue tram arrives before the green tram but after the red tram. Which arrives first?", "red", "Read the stated order.", "Red arrives before blue, which arrives before green.") { Choices = new[] { "red", "blue", "green", "Cannot determine" } },
                    new("The archive opens Tuesday and Thursday and is closed Wednesday. Is it open Wednesday?", "no", "Use the explicit schedule.", "The archive is stated to be closed Wednesday.") { Choices = new[] { "no", "yes", "only morning", "Cannot determine" } },
                    new("Noa stored the pen beside the notebook, then moved the notebook to the shelf. Which object was moved?", "notebook", "Look at the second action.", "The notebook was moved to the shelf.") { Choices = new[] { "notebook", "pen", "shelf", "Cannot determine" } },
                    new("Tomas put the ticket in the envelope before sealing it. What was sealed?", "envelope", "Identify the object receiving the action.", "The envelope was sealed.") { Choices = new[] { "envelope", "ticket", "stamp", "Cannot determine" } },
                    new("A green bus leaves before a blue bus, and a red bus leaves after the blue bus. Which bus leaves last?", "red bus", "Order the three departures.", "Green, blue, then red.") { Choices = new[] { "red bus", "blue bus", "green bus", "Cannot determine" } },
                    new("Lena placed the green cup beside the plate, then moved the plate to the sink. Which object was moved?", "plate", "Look at the second action.", "The plate was moved to the sink.") { Choices = new[] { "plate", "cup", "sink", "Cannot determine" } },
                    new("Owen packed the map before leaving, and left the compass on the table. What did he pack?", "map", "Distinguish packed from left behind.", "The passage says he packed the map.") { Choices = new[] { "map", "compass", "table", "Cannot determine" } },
                    new("Mina dropped the key into the basket and left the lid open. What happened to the key?", "It fell into the basket", "Look at where it was dropped.", "The passage says she dropped the key into the basket.") { Choices = new[] { "It fell into the basket", "It stayed on the table", "It was lost outside", "Cannot determine" } },
                    new("Tomas wiped the lens before returning the camera to its case. Which object was put in the case?", "camera", "Distinguish the cleaned part from the stored object.", "The passage says he returned the camera to its case.") { Choices = new[] { "camera", "lens", "table", "Cannot determine" } },
                    new("Nora folded the letter and placed it in the blue drawer. Where did the letter go?", "the blue drawer", "Look at where the letter was placed.", "The passage says she placed it in the blue drawer.") { Choices = new[] { "the blue drawer", "the desk", "the shelf", "Cannot determine" } },
                    new("Eli rinsed the brush before setting it beside the jar. Which object was rinsed?", "brush", "Look at what received the rinsing action.", "The passage says he rinsed the brush.") { Choices = new[] { "brush", "jar", "table", "Cannot determine" } },
                    new("Tessa placed the brass key inside the red tin before locking the drawer. Where is the brass key?", "the red tin", "Look at where the key was placed.", "The passage says she placed it inside the red tin.") { Choices = new[] { "the red tin", "the drawer", "the lock", "Cannot determine" } },
                    new("Milo wiped the lens with a soft cloth and returned the camera to its case. What was wiped?", "the lens", "Look at what received the wiping action.", "The passage says he wiped the lens.") { Choices = new[] { "the lens", "the cloth", "the case", "Cannot determine" } },
                    new("Nadia folded the letter and placed it in the blue envelope. Where is the letter?", "the blue envelope", "Look at where the letter was placed.", "The passage says it was placed in the blue envelope.") { Choices = new[] { "the blue envelope", "the desk", "the folder", "Cannot determine" } },
                    new("Owen rinsed the brush and set it beside the jar. What did Owen rinse?", "the brush", "Look at what received the rinsing.", "The passage says he rinsed the brush.") { Choices = new[] { "the brush", "the jar", "the sink", "Cannot determine" } },
                    new("Talia folded the map and slipped it into her coat pocket. Where is the map?", "the coat pocket", "Look at where the map was placed.", "The passage says she slipped the map into her coat pocket.") { Choices = new[] { "the coat pocket", "the table", "the backpack", "Cannot determine" } },
                    new("Bram wiped the window with a blue cloth and hung the cloth on a hook. What did Bram wipe?", "the window", "Look at what received the wiping action.", "The passage says Bram wiped the window with the cloth.") { Choices = new[] { "the window", "the hook", "the floor", "Cannot determine" } },
                    new("Milo placed the red folder beside the lamp before opening the notebook. Where is the red folder?", "beside the lamp", "Read the first action.", "The red folder was placed beside the lamp.") { Choices = new[] { "beside the lamp", "under the desk", "in the drawer", "behind the door" } },
                    new("Nora poured tea into the blue cup after wiping the table. What is in the blue cup?", "tea", "Look at what was poured.", "Nora poured tea into the blue cup.") { Choices = new[] { "tea", "water", "juice", "nothing" } },
                    new("Passage: The library opens at nine and closes at six, and it is closed on Sundays. A visitor arrives at ten on Saturday. Is the library open?", "Yes", "Check the day and the hours.", "Saturday is open, and ten is between nine and six.") { Choices = new[] { "Yes", "No", "Only after noon", "Cannot determine" } },
                    new("Passage: Dev packed sandwiches and a flask before cycling to the lake. He stopped at the bridge to check his map. What did Dev pack?", "sandwiches and a flask", "Read the first sentence.", "Dev packed sandwiches and a flask.") { Choices = new[] { "sandwiches and a flask", "only a map", "boots and a coat", "nothing" } },
                    new("Passage: The study room opens at eight and closes at ten. On Fridays it closes at six. A student arrives at nine on Friday. Is the study room open?", "Yes", "Compare the arrival time with Friday hours.", "The room is open from eight until six on Friday, so nine is inside the hours.") { Choices = new[] { "Yes", "No", "Cannot determine" } },
                    new("Passage: Nia borrowed a red pen from Tomas and returned it after lunch. Tomas also lent a ruler to Ivo in the morning. What did Nia borrow?", "a red pen", "Read the first sentence.", "Nia borrowed a red pen from Tomas.") { Choices = new[] { "a red pen", "a ruler", "a lunch box", "nothing" } },
                    new("Passage: The archive opens at nine and closes at five. It is closed on Sundays. A visitor arrives at ten on Monday. Is the archive open?", "Yes", "Check the day and time.", "Monday is not Sunday and ten is between nine and five.") { Choices = new[] { "Yes", "No", "Cannot tell" } },
                    new("Passage: Leo borrowed a blue pen from Maya and returned it after lunch. Maya also lent a ruler to Sam in the morning. What did Leo borrow?", "a blue pen", "Find who borrowed what.", "Leo borrowed a blue pen from Maya.") { Choices = new[] { "a blue pen", "a ruler", "a notebook" } }
                }));
            case 34:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Which word links 'tree ___' and '___ boat'?", "house", "Forms treehouse and houseboat.", "Treehouse and houseboat share house.") { Choices = new[] { "house", "boat", "tree", "yard" } },
                    new("Which word links 'fire ___' and '___ land'?", "wood", "Forms firewood and woodland.", "Firewood and woodland share wood.") { Choices = new[] { "wood", "fire", "land", "tree" } },
                    new("Which word links 'coffee ___' and '___ plant'?", "bean", "Think of a seed.", "Coffee bean and bean plant share bean.") { Choices = new[] { "bean", "leaf", "mug", "root" } },
                    new("Which word links 'door ___' and '___ board'?", "key", "Think of a lock.", "Door key and keyboard share key.") { Choices = new[] { "key", "frame", "hinge", "bell" } },
                    new("Which word links 'rain ___' and '___ tie'?", "bow", "Think of an arc and clothing.", "Rainbow and bow tie share bow.") { Choices = new[] { "bow", "coat", "drop", "cloud" } },
                    new("Which word links 'moon ___' and '___ house'?", "light", "Think of illumination.", "Moonlight and lighthouse share light.") { Choices = new[] { "light", "rock", "beam", "night" } },
                    new("Which word links 'tooth ___' and '___ stroke'?", "brush", "Think of grooming.", "Toothbrush and brushstroke share brush.") { Choices = new[] { "brush", "paste", "pick", "soap" } },
                    new("Which word links 'foot ___' and '___ room'?", "ball", "Think of a round object.", "Football and ballroom share ball.") { Choices = new[] { "ball", "step", "shoe", "path" } },
                    new("Which word links 'sun ___' and '___ pot'?", "flower", "Think of a bloom.", "Sunflower and flowerpot share flower.") { Choices = new[] { "flower", "light", "beam", "ray" } },
                    new("Which word links 'tea ___' and '___ holder'?", "cup", "Think of a vessel.", "Teacup and cupholder share cup.") { Choices = new[] { "cup", "leaf", "bag", "pot" } },
                    new("Which word links 'snow ___' and '___ room'?", "ball", "Think of a round object.", "Snowball and ballroom share ball.") { Choices = new[] { "ball", "flake", "man", "drift" } },
                    new("Which word links 'hand ___' and '___ case'?", "book", "Think of pages.", "Handbook and bookcase share book.") { Choices = new[] { "book", "shake", "soap", "bag" } },
                    new("Which word links 'star ___' and '___ bowl'?", "fish", "Think of an aquatic animal.", "Starfish and fishbowl share fish.") { Choices = new[] { "fish", "light", "ship", "dust" } },
                    new("Which word links 'door ___' and '___ work'?", "frame", "Think of a supporting structure.", "Doorframe and framework share frame.") { Choices = new[] { "frame", "bell", "knob", "hinge" } },
                    new("Which word links 'sea ___' and '___ board'?", "side", "Think of furniture.", "Seaside and sideboard share side.") { Choices = new[] { "side", "foam", "shell", "wave" } },
                    new("Which word links 'bed ___' and '___ mate'?", "room", "Think of a living space.", "Bedroom and roommate share room.") { Choices = new[] { "room", "sheet", "frame", "time" } },
                    new("Which word links 'rain ___' and '___ rack'?", "coat", "Think of clothing.", "Raincoat and coat rack share coat.") { Choices = new[] { "coat", "drop", "bow", "water" } },
                    new("Which word links 'note ___' and '___ shelf'?", "book", "Think of pages.", "Notebook and bookshelf share book.") { Choices = new[] { "book", "pad", "card", "paper" } },
                    new("Which word links 'tea ___' and '___ lid'?", "pot", "Think of a vessel.", "Teapot and pot lid share pot.") { Choices = new[] { "pot", "bag", "leaf", "spoon" } },
                    new("Which word links 'arm ___' and '___ leg'?", "chair", "Think of furniture.", "Armchair and chair leg share chair.") { Choices = new[] { "chair", "rest", "hand", "seat" } },
                    new("Which word links 'door ___' and '___ smith'?", "lock", "Consider the clue carefully.", "Answer: lock.") { Choices = new[] { "lock", "frame", "bell", "mat" } },
                    new("Which word links 'rain ___' and '___ hook'?", "coat", "Consider the clue carefully.", "Answer: coat.") { Choices = new[] { "coat", "drop", "bow", "water" } },
                    new("Which word links 'tea ___' and '___ handle'?", "cup", "Think about the stated relationship.", "Tea cup and cup handle.") { Choices = new[] { "cup", "leaf", "water", "bag" } },
                    new("Which word links 'book ___' and '___ life'?", "shelf", "Think about the stated relationship.", "Bookshelf and shelf life.") { Choices = new[] { "shelf", "cover", "mark", "page" } },
                    new("Which word links 'sea ___' and '___ light'?", "star", "Use the stated clue.", "Sea star and starlight.") { Choices = new[] { "star", "weed", "salt", "shell" } },
                    new("Which word links 'book ___' and '___ house'?", "light", "Use the stated clue.", "Book light and lighthouse.") { Choices = new[] { "light", "fork", "leg", "mat" } },
                    new("Which word links 'rain ___' and '___ hanger'?", "coat", "Use the stated clue.", "Raincoat and coat hanger.") { Choices = new[] { "coat", "drop", "cloud", "water" } },
                    new("Which word links 'door ___' and '___ watch'?", "stop", "Use the stated clue.", "Doorstop and stopwatch.") { Choices = new[] { "stop", "frame", "mat", "hinge" } },
                    new("Which word links 'snow ___' and '___ game'?", "ball", "Use the stated clue.", "Snowball and ball game.") { Choices = new[] { "ball", "flake", "fall", "storm" } },
                    new("Which word links 'day ___' and '___ house'?", "light", "Use the stated clue.", "Daylight and lighthouse.") { Choices = new[] { "light", "dream", "time", "break" } },
                    new("Which word links cross ___ and ___ string?", "bow", "Use the stated clue.", "Crossbow and bowstring.") { Choices = new[] { "bow", "cloud", "knot", "coat" } },
                    new("Which word links butter ___ and ___ trap?", "fly", "Use the stated clue.", "Butterfly and flytrap.") { Choices = new[] { "fly", "milk", "cup", "nut" } },
                    new("Which word links scrap ___ and ___ mark?", "book", "Use the stated clue.", "Scrapbook and bookmark.") { Choices = new[] { "book", "pad", "card", "case" } },
                    new("Which word links news ___ and ___ trail?", "paper", "Use the stated clue.", "Newspaper and paper trail.") { Choices = new[] { "paper", "stand", "print", "room" } },
                    new("Which word links school ___ and ___ stop?", "bus", "Use the stated clue.", "School bus and bus stop.") { Choices = new[] { "bus", "coat", "light", "fall" } },
                    new("Which word links door ___ and ___ tower?", "bell", "Use the stated clue.", "Doorbell and bell tower.") { Choices = new[] { "bell", "key", "step", "mat" } },
                    new("Which word links snow ___ and ___ room to form compounds?", "ball", "Use the stated clue.", "Snowball and ballroom.") { Choices = new[] { "ball", "ice", "flake", "storm" } },
                    new("Which word links over ___ and ___ hanger?", "coat", "Use the stated clue.", "Overcoat and coat hanger.") { Choices = new[] { "coat", "cloud", "fall", "drop" } },
                    new("Which word links \"door ___\" and \"___ hole\"?", "key", "Use the stated clue.", "Door key and keyhole.") { Choices = new[] { "key", "bell", "mat", "frame" } },
                    new("Which word links cook ___ and ___ case?", "book", "Use the stated clue.", "Cookbook and bookcase.") { Choices = new[] { "book", "pad", "paper", "line" } },
                     new("Which word links \"fire ___\" and \"___ place\"?", "work", "Use the stated clue.", "Firework and workplace.") { Choices = new[] { "work", "wood", "light", "bell" } },
                    new("Which word links \"sail ___\" and \"___ house\"?", "boat", "Use the stated clue.", "Sailboat and boathouse.") { Choices = new[] { "boat", "mast", "cloth", "rope" } },
                     new("Which word links class ___ and ___ service?", "room", "Use the stated clue.", "Classroom and room service.") { Choices = new[] { "room", "side", "post", "spread" } },
                    new("Which word links cannon ___ and ___ bearing?", "ball", "Use the stated clue.", "Cannonball and ball bearing.") { Choices = new[] { "ball", "step", "rest", "wear" } },
                     new("Which word links \"snow ___\" and \"___ park\"?", "ball", "Use the stated clue.", "Snowball and ballpark.") { Choices = new[] { "ball", "flake", "man", "fall" } },
                    new("Which word links wild ___ and ___ bed?", "flower", "Use the stated clue.", "Wildflower and flower bed.") { Choices = new[] { "flower", "rise", "light", "beam" } },
                     new("Which word links \"sand ___\" and \"___ room\"?", "box", "Use the stated clue.", "Sandbox and boxroom.") { Choices = new[] { "box", "stone", "pit", "storm" } },
                    new("Which word links \"fire ___\" and \"___ paper\"?", "wall", "Use the stated clue.", "Firewall and wallpaper.") { Choices = new[] { "wall", "wood", "place", "fly" } },
                    new("Which word links fountain ___ and ___ name?", "pen", "Use the stated clue.", "Fountain pen and pen name.") { Choices = new[] { "pen", "ink", "tip", "pond" } },
                    new("Which word links neck ___ and ___ breaker?", "tie", "Use the stated clue.", "Necktie and tiebreaker.") { Choices = new[] { "tie", "lace", "line", "lacework" } },
                    new("Link thunder ___ and ___ cutter.", "bolt", "Lightning.", "Thunderbolt and bolt cutter.") { Choices = new[] { "bolt", "rain", "sky" } },
                    new("Link snow ___ and ___ lace.", "shoe", "Choose the footwear word.", "Snowshoe and shoelace.") { Choices = new[] { "shoe", "boot", "ship" } },
                    new("Link green ___ and ___ boat.", "house", "A dwelling.", "Greenhouse and houseboat.") { Choices = new[] { "house", "lane", "stone" } },
                    new("Link hair ___ and ___ stroke.", "brush", "Bristles.", "Hairbrush and brushstroke.") { Choices = new[] { "brush", "wing", "nest" } },
                    new("Link moon ___ and ___ house.", "light", "Apply the stated clue.", "Moonlight and lighthouse.") { Choices = new[] { "light", "stone", "beam", "rise" } },
                    new("Link rain ___ and ___ stand.", "coat", "Apply the stated clue.", "Raincoat and coat stand.") { Choices = new[] { "coat", "drop", "bow", "fall" } },
                    new("Link rain ___ and ___ tie.", "bow", "Apply the stated clue.", "Rainbow and bow tie.") { Choices = new[] { "bow", "coat", "drop", "fall" } },
                    new("Link news ___ and ___ clip.", "paper", "Apply the stated clue.", "Newspaper and paperclip.") { Choices = new[] { "paper", "cast", "room", "stand" } },
                    new("Link sail ___ and ___ yard.", "boat", "A vessel.", "Sailboat and boatyard.") { Choices = new[] { "boat", "rope", "cloth" } },
                    new("Link ear ___ and ___ tone.", "ring", "A circular band.", "Earring and ringtone.") { Choices = new[] { "ring", "bud", "drum" } },
                    new("Link tea ___ and ___ cake.", "cup", "A small vessel.", "Teacup and cupcake.") { Choices = new[] { "cup", "bag", "pot" } },
                    new("Link day ___ and ___ bulb.", "light", "Brightness.", "Daylight and light bulb.") { Choices = new[] { "light", "break", "time" } },
                    new("Link wind ___ and ___ house.", "mill", "Grinding grain.", "Windmill and mill house.") { Choices = new[] { "mill", "sock", "shield" } },
                    new("Link book ___ and ___ mill.", "paper", "Pages are made of it.", "Book paper and paper mill.") { Choices = new[] { "paper", "shelf", "mark" } },
            
                    new("Which word links 'time ___' and '___ work'?", "piece", "Think of an object and a unit of work.", "Timepiece and piecework share piece.") { Choices = new[] { "piece", "clock", "shift", "hand" } },
                    new("Which word links 'book ___' and '___ mark'?", "mark", "Think of a page marker and a sign.", "Bookmark and mark share the linking word mark.") { Choices = new[] { "mark", "page", "case", "line" } },
                    new("Which word links 'star ___' and '___ house'?", "fish", "Think of a sea animal and an aquarium building name.", "Starfish and fish house share fish.") { Choices = new[] { "fish", "light", "dust", "board" } },
                    new("Which word links 'hand ___' and '___ road'?", "rail", "Think of a support and a railway.", "Handrail and railroad share rail.") { Choices = new[] { "rail", "cart", "line", "way" } },
                    new("Which word links 'sun ___' and '___ back'?", "set", "Think of the evening sky and a reversal.", "Sunset and setback share set.") { Choices = new[] { "set", "rise", "down", "light" } },
                    new("Which word links 'tooth ___' and '___ axe'?", "pick", "Think of a tooth cleaner and a tool.", "Toothpick and pickaxe share pick.") { Choices = new[] { "pick", "brush", "clean", "tool" } },
                    new("Which word links 'foot ___' and '___ game'?", "ball", "Think of a sport and a match.", "Football and ball game share ball.") { Choices = new[] { "ball", "pitch", "field", "goal" } },
                    new("Which word links 'watch ___' and '___ bag'?", "hand", "Think of a timepiece part and a carried bag.", "Watch hand and handbag share hand.") { Choices = new[] { "hand", "strap", "case", "face" } },
                    new("Which word links 'rain ___' and '___ cloth'?", "drop", "Think of a falling raindrop and a protective cloth.", "Raindrop and drop cloth share drop.") { Choices = new[] { "drop", "coat", "bow", "cloud" } },
                    new("Which word links 'fire ___' and '___ place'?", "work", "Think of a firework and a workplace.", "Firework and workplace share work.") { Choices = new[] { "work", "fly", "side", "wood" } },
                    new("Which word links 'water ___' and '___ out'?", "fall", "Think of a cascade and a departure.", "Waterfall and fallout share fall.") { Choices = new[] { "fall", "drop", "flow", "wind" } },
                    new("Which word links 'day ___' and '___ fast'?", "break", "Think of dawn and the morning meal.", "Daybreak and breakfast share break.") { Choices = new[] { "break", "light", "meal", "time" } },
                    new("Which word links 'foot ___' and '___ room'?", "ball", "Think of a sport and a large room.", "Football and ballroom share ball.") { Choices = new[] { "ball", "step", "mark", "work" } },
                    new("Which word links 'book ___' and '___ front'?", "shop", "Think of a store and a storefront.", "Bookshop and shopfront share shop.") { Choices = new[] { "shop", "store", "shelf", "mark" } },
                    new("Which word links 'sun ___' and '___ house'?", "light", "Think of daylight and a beacon building.", "Sunlight and lighthouse share light.") { Choices = new[] { "light", "shine", "room", "day" } },
                    new("Which word links 'water ___' and '___ out'?", "fall", "Think of a cascade and a departure.", "Waterfall and fallout share fall.") { Choices = new[] { "fall", "flow", "drop", "wave" } },
                    new("Which word links 'stone ___' and '___ flower'?", "wall", "Think of a stone barrier and a climbing bloom.", "Stonewall and wallflower share wall.") { Choices = new[] { "wall", "stone", "flower", "brick" } },
                    new("Which word links 'ware ___' and '___ boat'?", "house", "Think of a storage building and a vessel that is also a home.", "Warehouse and houseboat share house.") { Choices = new[] { "house", "ware", "boat", "home" } },
                    new("Which word links 'wall ___' and '___ clip'?", "paper", "Think of wallpaper and a paperclip.", "Wallpaper and paperclip share paper.") { Choices = new[] { "paper", "board", "staple", "paint" } },
                    new("Which word links 'rain ___' and '___ kick'?", "drop", "Think of a raindrop and a dropkick.", "Raindrop and dropkick share drop.") { Choices = new[] { "drop", "fall", "coat", "puddle" } },
                    new("Which word links 'paper ___' and '___ board'?", "clip", "Think of paperclip and clipboard.", "Paperclip and clipboard share clip.") { Choices = new[] { "clip", "board", "paper", "staple" } },
                    new("Which word links 'candle ___' and '___ shift'?", "stick", "Think of candlestick and stick shift.", "Candlestick and stick shift share stick.") { Choices = new[] { "stick", "wick", "shift", "candle" } },
                    new("Which word links 'study ___' and '___mate'?", "room", "Think of a place to read and a person who shares it.", "Study room and roommate share room.") { Choices = new[] { "room", "desk", "time", "book" } },
                    new("Which word links 'study ___' and '___ pass'?", "hall", "Think of a school space and a permission slip.", "Study hall and hall pass share hall.") { Choices = new[] { "hall", "room", "desk", "class" } },
                    new("Which word links 'foot ___' and '___ way'?", "path", "Forms footpath and pathway.", "Footpath and pathway share path.") { Choices = new[] { "path", "ball", "light", "line" } },
                    new("Which word links 'hand ___' and '___ mark'?", "book", "Forms handbook and bookmark.", "Handbook and bookmark share book.") { Choices = new[] { "book", "hand", "mark", "case" } }
                }));
            case 35:
                string original = words[random.Next(words.Length)];
                string encoded = new(original.Select(letter => (char)('Z' - (letter - 'A'))).ToArray());
                return new($"Decode {encoded} using the reversed alphabet: A↔Z, B↔Y, C↔X, and so on.",
                    original, "Replace each letter with its opposite in the alphabet.", $"Atbash is its own inverse; the decoded word is {original}.");
            case 36:
                string[] directions = { "left", "right", "up", "down" };
                string[] trail = Enumerable.Range(0, random.Next(3, 41)).Select(_ => directions[random.Next(directions.Length)]).ToArray();
                string[] reflected = trail.Select(direction => direction == "left" ? "right" : direction == "right" ? "left" : direction).ToArray();
                string solution = string.Join(", ", reflected);
                var options = new List<string> { solution };
                int position = random.Next(reflected.Length);
                foreach (string direction in directions.Where(direction => direction != reflected[position]))
                {
                    string[] wrong = (string[])reflected.Clone();
                    wrong[position] = direction;
                    options.Add(string.Join(", ", wrong));
                }
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    "Reflect each direction in a vertical mirror, without changing their order: " + string.Join(", ", trail),
                    solution, "Left and right swap; up and down stay the same.", "The mirrored directions are " + solution + ".")
                    { Choices = options.AsReadOnly() });
            case 37:
                string railWord = words[random.Next(words.Length)];
                string firstRail = new(railWord.Where((_, index) => index % 2 == 0).ToArray());
                string secondRail = new(railWord.Where((_, index) => index % 2 != 0).ToArray());
                return new($"Decode the two-rail transposition: {firstRail} / {secondRail}. The first rail holds odd-position letters; the second holds even-position letters.",
                    railWord, "Alternate letters from the first and second rails, starting with the first.", $"Interleaving the two rails gives {railWord}.");
            case 38:
                string[] tiles = VisualSymbols.ToArray();
                random.Shuffle(tiles.AsSpan());
                string[] pattern = tiles.Take(4).ToArray();
                int missingRow = random.Next(4), missingColumn = random.Next(4);
                string gridAnswer = pattern[(missingRow + missingColumn) % 4];
                string grid = string.Join("\n", Enumerable.Range(0, 4).Select(row => string.Join("   ",
                    Enumerable.Range(0, 4).Select(column => row == missingRow && column == missingColumn ? "?" : pattern[(row + column) % 4]))));
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    "Complete the grid. Each row is the preceding row shifted one tile to the left; each column uses every tile once.\n\n" + grid,
                    gridAnswer, "Look at the complete row above or below the missing tile.", $"The missing tile is {gridAnswer}; every row and column contains each symbol once.")
                    { Choices = Array.AsReadOnly(pattern) });
            case 39:
                string morseWord = words[random.Next(words.Length)];
                string[] morse = { ".-", "-...", "-.-.", "-..", ".", "..-.", "--.", "....", "..", ".---", "-.-", ".-..", "--",
                    "-.", "---", ".--.", "--.-", ".-.", "...", "-", "..-", "...-", ".--", "-..-", "-.--", "--.." };
                string message = string.Join(" / ", morseWord.Select(letter => morse[letter - 'A']));
                string key = string.Join("   ", morseWord.Distinct().OrderBy(letter => letter).Select(letter => $"{letter}={morse[letter - 'A']}"));
                return new($"Decode the Morse letters (separated by /):\n{message}\n\nReference: {key}",
                    morseWord, "Match each group of dots and dashes to its letter in the reference.", $"Reading the groups in order gives {morseWord}.");
            case 40:
                string[] people = { "Ari", "Bea", "Cy", "Dee", "Eli", "Fay", "Gia", "Hal", "Ivy", "Jo", "Kai", "Lin", "Mira", "Nia", "Ora", "Pax", "Quin", "Rae", "Sol", "Tess", "Uma", "Vera", "Wyn", "Zia", "Ada", "Bo", "Nell", "Rory", "Iris", "Toby", "Lena", "Milo", "Rumi", "Inez", "Lyle", "Zoya", "Hugo", "Tilda", "Cato", "Emil", "Anya", "Jules", "Nico", "Suri", "Rhea", "Dane", "Tariq", "Cleo", "Lina", "Rafi", "Ines", "Axton", "Mirel", "Tova", "Iona", "Zeno", "Sela", "Dorian", "Neris", "Avel", "Eira", "Bryn", "Ewan", "Sable", "Zora", "Leif" , "Nova", "Tobin", "Nola", "Quinn", "Wren", "Orin", "Mina", "Zane", "Alden", "Briar", "Cora", "Dax", "Frida", "Otis" , "Kira", "Tobias", "Zelda", "Hector", "Maren", "Devon" , "Imani", "Mateo", "Soren", "Zadie", "Nadia", "Owen", "Talia", "Rowan", "Zara", "Omar"};
                string[] objects = { "lantern", "book", "compass", "scarf", "pencil", "key", "mug", "map", "ring", "brush", "coin", "shell", "ribbon", "spoon", "button", "feather", "bead", "stamp", "buttonhook", "lantern wick", "tassel", "thimble", "whistle", "spindle", "spool", "magnifier", "ruler", "candle", "basket", "pouch", "flask", "notebook", "astrolabe", "abacus", "trowel", "tuning fork", "hour hand", "chalkboard", "desk lamp", "wax stamp", "paper clip", "letter opener", "inkwell", "bookmark", "sealing wax", "page weight", "paper knife", "wax seal", "caliper", "inkstone", "plaster cast", "ink roller", "tuning peg", "lanyard", "paperweight", "metronome", "shoemaker's last", "carving mallet", "weaving shuttle", "sextant", "ribbon spool", "quill case", "ticket punch", "bobbin case", "thimble case", "quilt hoop" , "ledger", "dividers", "spool rack", "brass key", "spyglass", "letter scale", "ink bottle", "pocket watch", "candlestick", "magnifying glass", "protractor", "stencil", "brass bell", "paper folder" , "kaleidoscope", "hourglass", "brass compass", "glass prism", "brass sextant", "glass paperweight" , "ink eraser", "map weight", "wax tablet", "quill rest", "ink stamp", "book stand", "pencil case", "reading glass", "ink pad", "paper tray"};
                random.Shuffle(people.AsSpan());
                random.Shuffle(objects.AsSpan());
                string[] given = objects.Take(3).ToArray();
                string[] offered = given.Append("Cannot determine").ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"{people[0]}, {people[1]} and {people[2]} each have exactly one different object: {given[0]}, {given[1]} or {given[2]}. " +
                    $"{people[0]} has neither the {given[1]} nor the {given[2]}. {people[1]} does not have the {given[2]}. What does {people[2]} have?",
                    given[2], "Determine the first person's object, then eliminate it from the other two possibilities.",
                    $"{people[0]} has the {given[0]}, leaving the {given[1]} for {people[1]} and the {given[2]} for {people[2]}.")
                    { Choices = offered });
            case 41:
                string vowelWord = words[random.Next(words.Length)];
                const string vowels = "AEIOU";
                int vowelShift = random.Next(1, vowels.Length);
                string vowelCipher = new(vowelWord.Select(letter => vowels.Contains(letter) ? vowels[(vowels.IndexOf(letter) + vowelShift) % vowels.Length] : letter).ToArray());
                string mapping = string.Join(", ", vowels.Select((letter, index) => $"{letter}→{vowels[(index + vowelShift) % vowels.Length]}"));
                return new($"Decode {vowelCipher}. Only vowels were replaced, using this forward key: {mapping}.",
                    vowelWord, "Reverse the vowel mapping; keep consonants unchanged.", $"Reversing the mapping restores {vowelWord}.");
            case 42:
                string[] cells = "ABCDEFGHIJKLMNOP".Select(letter => letter.ToString()).ToArray();
                random.Shuffle(cells.AsSpan());
                int origin = random.Next(cells.Length);
                int routePosition = origin;
                var moves = new List<string>();
                int routeLength = random.Next(3, 137);
                for (int step = 0; step < routeLength; step++)
                {
                    var legal = new List<(int Offset, string Name)>();
                    if (routePosition >= 4) legal.Add((-4, "up"));
                    if (routePosition < 12) legal.Add((4, "down"));
                    if (routePosition % 4 > 0) legal.Add((-1, "left"));
                    if (routePosition % 4 < 3) legal.Add((1, "right"));
                    var move = legal[random.Next(legal.Count)];
                    routePosition += move.Offset;
                    moves.Add(move.Name);
                }
                string routeGrid = string.Join("\n", Enumerable.Range(0, 4).Select(row => string.Join("  ", cells.Skip(row * 4).Take(4))));
                string[] routeChoices = cells.Where(cell => cell != cells[routePosition]).Take(3).Append(cells[routePosition]).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"Start at {cells[origin]}. Follow these moves: {string.Join(", ", moves)}. Which letter do you reach?\n\n{routeGrid}",
                    cells[routePosition], "Move one cell at a time, keeping your position after each move.", $"Following the route ends at {cells[routePosition]}.")
                    { Choices = routeChoices });
            case 43:
                string hiddenWord = words[random.Next(words.Length)];
                string noise = "XZQJVWKBFGHMPCTDNRLSYAOEUI";
                int noiseIndex = random.Next(noise.Length);
                char marker = noise[noiseIndex];
                string interrupted = string.Join(marker.ToString(), hiddenWord.Select(letter => letter.ToString()));
                return new($"Decode the interrupted word: {interrupted}. Remove only the character inserted BETWEEN each pair of original letters (every second character).",
                    hiddenWord, "Keep the first, third, fifth and subsequent odd-position characters.", $"Reading the odd positions restores {hiddenWord}.");
            case 44:
                var categories = ClassificationCategories;
                var categoryNames = ClassificationCategoryNames;
                int excludedGroup = random.Next(categories.Length);
                int remainingGroup = (excludedGroup + random.Next(1, categories.Length)) % categories.Length;
                string correctObject = categories[remainingGroup][random.Next(categories[remainingGroup].Length)];
                string[] rejectedObjects = categories[excludedGroup].ToArray();
                random.Shuffle(rejectedObjects.AsSpan());
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"A collection may contain {categoryNames[remainingGroup]} items, but it must not contain any {categoryNames[excludedGroup]} items. Which candidate is permitted?",
                    correctObject, $"Eliminate every {categoryNames[excludedGroup]}.", $"{correctObject} belongs to the permitted category.")
                    { Choices = rejectedObjects.Take(3).Append(correctObject).ToArray() });
            case 45:
                int definitionIndex = random.Next(words.Length);
                string definitionAnswer = words[definitionIndex];
                string[] definitionOptions = words.Where(word => word != definitionAnswer).OrderBy(_ => random.Next()).Take(3).Append(definitionAnswer).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Which word best fits this definition: {clues[definitionIndex]}?",
                    definitionAnswer, $"The word begins with {definitionAnswer[0]}.", $"{definitionAnswer} means {clues[definitionIndex]}.") { Choices = definitionOptions });
            case 46:
                int reflectionRow = random.Next(1, 6), reflectionColumn = random.Next(1, 6);
                bool horizontalAxis = random.Next(2) == 0;
                string reflectedCell = $"{(char)('A' + (horizontalAxis ? reflectionColumn : 6 - reflectionColumn) - 1)}{(horizontalAxis ? 6 - reflectionRow : reflectionRow)}";
                string originalCell = $"{(char)('A' + reflectionColumn - 1)}{reflectionRow}";
                string[] reflectionOptions = Enumerable.Range(0, 25).Select(index => $"{(char)('A' + index % 5)}{index / 5 + 1}")
                    .Where(cell => cell != reflectedCell).OrderBy(_ => random.Next()).Take(3).Append(reflectedCell).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"On a 5×5 board, columns A–E run left to right and rows 1–5 top to bottom. Reflect cell {originalCell} across the {(horizontalAxis ? "horizontal middle row" : "vertical middle column")}. Which cell results?",
                    reflectedCell, horizontalAxis ? "Swap top and bottom; keep the column." : "Swap left and right; keep the row.", $"The reflected cell is {reflectedCell}.") { Choices = reflectionOptions });
            case 47:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("What does the prefix 'contra-' mean in contradict?", "against", "Think of opposition.", "Contra- means against.") { Choices = new[] { "against", "under", "before", "not" } },
                    new("What does the prefix 'auto-' mean in automatic?", "self", "Think of self-operation.", "Auto- means self.") { Choices = new[] { "self", "other", "before", "many" } },
                    new("What does the prefix 're-' mean in rewrite?", "again", "Think of doing something twice.", "Rewrite means write again.") { Choices = new[] { "again", "before", "under", "not" } },
                    new("What does the prefix 'pre-' mean in preheat?", "before", "Think of preparation.", "Preheat means heat beforehand.") { Choices = new[] { "before", "after", "without", "across" } },
                    new("What does the prefix 'mis-' mean in misread?", "incorrectly", "Think of an error.", "Misread means read incorrectly.") { Choices = new[] { "incorrectly", "again", "together", "above" } },
                    new("What does the prefix 'sub-' mean in submarine?", "under", "Think of the surface of water.", "Submarine means under the sea.") { Choices = new[] { "under", "above", "between", "after" } },
                    new("What does the prefix 'inter-' mean in international?", "between", "Think of relationships among nations.", "Inter- means between or among.") { Choices = new[] { "between", "under", "against", "again" } },
                    new("What does the prefix 'anti-' mean in antifreeze?", "against", "Think of preventing freezing.", "Anti- means against or opposing.") { Choices = new[] { "against", "before", "together", "within" } },
                    new("What does the prefix 'non-' mean in nonfiction?", "not", "Think of the opposite of fiction.", "Non- means not.") { Choices = new[] { "not", "again", "under", "before" } },
                    new("What does the prefix 'post-' mean in postwar?", "after", "Think of the period following a war.", "Post- means after.") { Choices = new[] { "after", "before", "against", "without" } },
                    new("What does the prefix 'over-' mean in overcook?", "too much", "Think of excessive cooking.", "Overcook means cook too much.") { Choices = new[] { "too much", "before", "under", "again" } },
                    new("What does the prefix 'un-' mean in unfair?", "not", "Think of negation.", "Unfair means not fair.") { Choices = new[] { "not", "again", "above", "before" } },
                    new("What does 'co-' mean in coauthor?", "together", "Think of shared work.", "Coexisting things exist together.") { Choices = new[] { "together", "under", "before", "not" } },
                    new("What does 'micro-' mean in microscope?", "small", "Think of tiny objects.", "Micro- refers to small things.") { Choices = new[] { "small", "large", "after", "again" } },
                    new("What does 'bi-' mean in bicycle?", "two", "Think of the wheels.", "Bi- means two.") { Choices = new[] { "two", "three", "before", "under" } },
                    new("What does 'tri-' mean in triangle?", "three", "Count its sides.", "Tri- means three.") { Choices = new[] { "three", "two", "one", "across" } },
                    new("What does 'semi-' mean in semicircle?", "half", "Think of half a circle.", "Semi- means half.") { Choices = new[] { "half", "twice", "before", "against" } },
                    new("What does 'super-' mean in superhuman?", "beyond", "Think of exceeding normal ability.", "Super- can mean beyond.") { Choices = new[] { "beyond", "under", "before", "not" } },
                    new("What does 'multi-' mean in multicolored?", "many", "Think of several colors.", "Multi- means many.") { Choices = new[] { "many", "one", "half", "after" } },
                    new("What does 'mono-' mean in monorail?", "one", "Think of a single rail.", "Mono- means one.") { Choices = new[] { "one", "two", "many", "before" } },
                    new("What does 'post-' mean in postwar?", "after", "Consider the clue carefully.", "Answer: after.") { Choices = new[] { "after", "before", "under", "twice" } },
                    new("What does 'pre-' mean in preheat?", "before", "Consider the clue carefully.", "Answer: before.") { Choices = new[] { "before", "after", "under", "twice" } },
                    new("What does 'circum-' mean in circumnavigate?", "around", "Think about the stated relationship.", "Circum- means around.") { Choices = new[] { "around", "under", "before", "twice" } },
                    new("What does 'inter-' mean in intercontinental?", "between", "Think about the stated relationship.", "Inter- indicates between.") { Choices = new[] { "between", "above", "after", "again" } },
                    new("What does the prefix 'peri-' mean in perimeter?", "around", "Use the stated clue.", "Peri- denotes around.") { Choices = new[] { "around", "under", "before", "twice" } },
                    new("What does the prefix 'endo-' mean in endoskeleton?", "within", "Use the stated clue.", "An endoskeleton is internal.") { Choices = new[] { "within", "outside", "after", "twice" } },
                    new("What does the prefix 'infra-' mean in infrared?", "below", "Use the stated clue.", "Infra- denotes below.") { Choices = new[] { "below", "above", "twice", "again" } },
                    new("What does the prefix 'hexa-' mean in hexagon?", "six", "Use the stated clue.", "A hexagon has six sides.") { Choices = new[] { "six", "five", "seven", "ten" } },
                    new("What does the prefix 'tri-' mean in tricycle?", "three", "Use the stated clue.", "A tricycle has three wheels.") { Choices = new[] { "three", "two", "four", "five" } },
                    new("What does the prefix 'sub-' mean in subsoil?", "below", "Use the stated clue.", "Subsoil lies below the topsoil.") { Choices = new[] { "below", "above", "again", "between" } },
                    new("What does bi- mean in bilingual?", "two", "Use the stated clue.", "Two languages.") { Choices = new[] { "two", "one", "many" } },
                    new("What does circum- mean in circumscribe?", "around", "Use the stated clue.", "Draw around.") { Choices = new[] { "around", "below", "within" } },
                    new("What does inter- mean in interstate?", "between", "Use the stated clue.", "Between states.") { Choices = new[] { "between", "under", "against" } },
                    new("What does post- mean in postscript?", "after", "Use the stated clue.", "Written after the main text.") { Choices = new[] { "after", "before", "during" } },
                    new("What does pre- mean in prehistory?", "before", "Use the stated clue.", "It means before recorded history.") { Choices = new[] { "before", "after", "twice" } },
                    new("What does mis- mean in misread?", "wrongly", "Use the stated clue.", "Misreading is reading incorrectly.") { Choices = new[] { "wrongly", "again", "first" } },
                    new("What does semi- mean in semitone?", "half", "Use the stated clue.", "A semitone is half a tone.") { Choices = new[] { "half", "double", "above" } },
                    new("What does post- mean in postglacial?", "after", "Use the stated clue.", "It follows a glacial period.") { Choices = new[] { "after", "before", "during" } },
                    new("What does co- mean in coexist?", "together", "Use the stated clue.", "Coexisting things exist together.") { Choices = new[] { "together", "before", "below", "again" } },
                    new("What does trans- mean in transatlantic?", "across", "Use the stated clue.", "Transatlantic means across the Atlantic.") { Choices = new[] { "across", "under", "after", "twice" } },
                     new("What does fore- mean in forewarn?", "before", "Use the stated clue.", "A forewarning comes before an event.") { Choices = new[] { "before", "under", "again", "without" } },
                    new("What does ex- mean in ex-president?", "former", "Use the stated clue.", "An ex-president formerly held the office.") { Choices = new[] { "former", "next", "under", "both" } },
                     new("What does pseudo- mean in pseudonym?", "false", "Use the stated clue.", "A pseudonym is an assumed name.") { Choices = new[] { "false", "before", "after", "double" } },
                    new("What does ante- mean in antechamber?", "before", "Use the stated clue.", "An antechamber precedes another chamber.") { Choices = new[] { "before", "against", "inside", "around" } },
                     new("What does hypo- mean in hypothermia?", "below normal", "Use the stated clue.", "Hypothermia is abnormally low body temperature.") { Choices = new[] { "below normal", "above normal", "twice", "after" } },
                    new("What does hyper- mean in hyperactive?", "excessive", "Use the stated clue.", "Hyperactive means excessively active.") { Choices = new[] { "excessive", "below", "before", "between" } },
                     new("What does inter- mean in international?", "between", "Use the stated clue.", "International concerns relations between nations.") { Choices = new[] { "between", "below", "against", "before" } },
                    new("What does sub- mean in subterranean?", "under", "Use the stated clue.", "Subterranean means beneath the earth.") { Choices = new[] { "under", "above", "across", "after" } },
                    new("What does contra- mean in contraindicate?", "against", "Use the stated clue.", "It signals a reason against an action.") { Choices = new[] { "against", "below", "before" } },
                    new("What does intra- mean in intramural?", "within", "Use the stated clue.", "Within one institution.") { Choices = new[] { "within", "outside", "above" } },
                    new("What does tetra- mean in tetrahedron?", "four", "Count the triangular faces.", "A tetrahedron has four faces.") { Choices = new[] { "four", "nine", "two" } },
                    new("What does octa- mean in octagon?", "eight", "Count the sides.", "An octagon has eight sides.") { Choices = new[] { "eight", "six", "nine" } },
                    new("What does peri- indicate in perimeter?", "around", "Consider a boundary.", "The perimeter measures around a shape.") { Choices = new[] { "around", "below", "against" } },
                    new("What does mono- indicate in monochrome?", "one", "Count the hues.", "Monochrome uses one color.") { Choices = new[] { "one", "many", "after" } },
                    new("What does demi- mean in demigod?", "half or partial", "Apply the stated clue.", "A demigod is partly divine.") { Choices = new[] { "half or partial", "before", "after", "outside" } },
                    new("What does exo- indicate in exoskeleton?", "outside", "Apply the stated clue.", "An exoskeleton is an external skeleton.") { Choices = new[] { "outside", "inside", "below", "after" } },
                    new("What does neo- indicate in neonatal?", "new", "Apply the stated clue.", "Neonatal concerns a newborn.") { Choices = new[] { "new", "old", "two", "under" } },
                    new("What does poly- indicate in polyglot?", "many", "Apply the stated clue.", "A polyglot knows multiple languages.") { Choices = new[] { "many", "one", "half", "against" } },
                    new("What does intra- indicate in intramural?", "within", "One school.", "Within the walls.") { Choices = new[] { "within", "above", "outside" } },
                    new("What does trans- indicate in transatlantic?", "across", "An ocean crossing.", "Across the Atlantic.") { Choices = new[] { "across", "before", "under" } },
                    new("What does inter- mean in intercity?", "between", "Consider two cities.", "It links one city to another.") { Choices = new[] { "between", "inside", "beneath" } },
                    new("What does tri- mean in tricycle?", "three", "Count wheels.", "Tri means three.") { Choices = new[] { "three", "two", "four" } },
                    new("What does bi- mean in biped?", "two", "Count feet.", "Two feet.") { Choices = new[] { "two", "ten", "one" } },
                    new("What does peri- mean in periorbital?", "around", "Surrounding the eye.", "Around the eye socket.") { Choices = new[] { "around", "behind", "within" } },
            
                    new("What does the prefix 'circum-' mean in circumference?", "around", "Think of a line around a circle.", "Circum- means around.") { Choices = new[] { "around", "under", "against", "before" } },
                    new("What does the prefix 'trans-' mean in transatlantic?", "across", "Think of crossing.", "Trans- can mean across.") { Choices = new[] { "across", "inside", "without", "after" } },
                    new("What does the prefix 'inter-' mean in intercity?", "between", "Think of multiple places.", "Inter- can mean between or among.") { Choices = new[] { "between", "under", "before", "not" } },
                    new("What does the prefix 'ultra-' mean in ultraviolet?", "beyond", "Think of a range extending past violet.", "Ultra- can mean beyond.") { Choices = new[] { "beyond", "again", "inside", "after" } },
                    new("What does the prefix 'auto-' mean in autobiography?", "self", "Think of writing about oneself.", "Auto- can mean self.") { Choices = new[] { "self", "other", "before", "many" } },
                    new("What does the prefix 'tele-' mean in telescope?", "far", "Think of seeing distant objects.", "Tele- can mean far or distant.") { Choices = new[] { "far", "near", "heat", "light" } },
                    new("What does the prefix 'hyper-' mean in hyperactive?", "excessive", "Think of too much activity.", "Hyper- can mean excessive.") { Choices = new[] { "excessive", "under", "before", "not" } },
                    new("What does the prefix 'trans-' mean in transport?", "across", "Think of moving between places.", "Trans- can mean across.") { Choices = new[] { "across", "under", "not", "again" } },
                    new("What does the prefix 'anti-' mean in antisocial?", "against", "Think of opposing society.", "Anti- can mean against.") { Choices = new[] { "against", "with", "before", "after" } },
                    new("What does the prefix 'inter-' mean in interstate?", "between", "Think of travel between states.", "Inter- can mean between.") { Choices = new[] { "between", "below", "after", "without" } },
                    new("What does the prefix 'de-' mean in defrost?", "remove", "Think of undoing frost.", "De- can mean remove or reverse.") { Choices = new[] { "remove", "add", "before", "under" } },
                    new("What does the prefix 'auto-' mean in autograph?", "self", "Think of writing one's own name.", "Auto- means self.") { Choices = new[] { "self", "other", "before", "after" } },
                    new("What does the prefix 're-' mean in rebuild?", "again", "Think of doing something once more.", "Re- can mean again.") { Choices = new[] { "again", "before", "not", "under" } },
                    new("What does the prefix 'inter-' mean in international?", "between", "Think of relationships among nations.", "Inter- means between.") { Choices = new[] { "between", "after", "self", "without" } },
                    new("What does the prefix 'pre-' mean in preview?", "before", "Think of seeing something in advance.", "Pre- means before.") { Choices = new[] { "before", "after", "against", "under" } },
                    new("What does the prefix 'sub-' mean in submarine?", "under", "Think of a vessel below the surface.", "Sub- means under or below.") { Choices = new[] { "under", "over", "between", "again" } },
                    new("What does the prefix 'circum-' mean in circumnavigate?", "around", "Think of sailing around the world.", "Circum- means around.") { Choices = new[] { "around", "under", "before", "again" } },
                    new("What does the prefix 'mal-' mean in malfunction?", "badly", "Think of something working poorly.", "Mal- means badly or wrongly.") { Choices = new[] { "badly", "well", "between", "again" } },
                    new("What does the prefix 'semi-' mean in semicircle?", "half", "Think of half a circle.", "Semi- means half.") { Choices = new[] { "half", "whole", "before", "around" } },
                    new("What does the prefix 'mono-' mean in monologue?", "one", "Think of a single speaker.", "Mono- means one.") { Choices = new[] { "one", "many", "two", "again" } },
                    new("What does the prefix 'mis-' mean in misplace?", "wrongly", "Think of placing something in the wrong spot.", "Mis- means wrongly.") { Choices = new[] { "wrongly", "before", "again", "under" } },
                    new("What does the prefix 'over-' mean in overreact?", "too much", "Think of an excessive response.", "Over- means too much.") { Choices = new[] { "too much", "too little", "before", "against" } },
                    new("What does the prefix 'bene-' mean in benefit?", "good", "Think of well-being.", "Bene- means good or well.") { Choices = new[] { "good", "bad", "before", "under" } },
                    new("What does the prefix 'mal-' mean in malfunction?", "bad", "Think of something working poorly.", "Mal- means bad or poorly.") { Choices = new[] { "bad", "good", "again", "after" } },
                    new("What does the prefix 'anti-' mean in antidote?", "against", "Think of opposing something.", "Anti- means against.") { Choices = new[] { "against", "before", "under", "after" } },
                    new("What does the prefix 'fore-' mean in forecast?", "before", "Think of what comes first.", "Fore- means before or in front.") { Choices = new[] { "before", "after", "against", "under" } }
                }));
            case 48:
                string[] parityTiles = VisualSymbols.ToArray();
                random.Shuffle(parityTiles.AsSpan());
                int paritySize = random.Next(3, 6);
                int parityRow = random.Next(paritySize), parityColumn = random.Next(paritySize);
                string parityAnswer = parityTiles[(parityRow + parityColumn) % 2];
                string parityGrid = string.Join("\n", Enumerable.Range(0, paritySize).Select(row => string.Join("   ",
                    Enumerable.Range(0, paritySize).Select(column => row == parityRow && column == parityColumn ? "?" : parityTiles[(row + column) % 2]))));
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    "Complete the checkerboard pattern: adjacent horizontal and vertical tiles alternate.\n\n" + parityGrid,
                    parityAnswer, "Every adjacent tile is the other symbol.", $"The missing tile is {parityAnswer}.") { Choices = parityTiles.Take(4).ToArray() });
            case 49:
            {
                string originalWord = words[random.Next(words.Length)];
                char[] encodedWord = originalWord.ToCharArray();
                for (int pair = 0; pair + 1 < encodedWord.Length; pair += 2)
                    (encodedWord[pair], encodedWord[pair + 1]) = (encodedWord[pair + 1], encodedWord[pair]);
                return new($"Decode {new string(encodedWord)} by swapping each adjacent pair of letters. Leave an unpaired final letter unchanged.",
                    originalWord, "Swap positions 1 and 2, then 3 and 4, and so on.", $"Undoing each swap restores {originalWord}.");
            }
            case 50:
            {
                string[] chain = words.OrderBy(_ => random.Next()).Take(3).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"In a fictional code system: if {chain[0]} is active, {chain[1]} is active. If {chain[1]} is active, {chain[2]} is active. {chain[0]} is active. Which other code must be active besides {chain[1]}?",
                    chain[2], "Follow both implications in order.", $"{chain[0]} implies {chain[1]}, which implies {chain[2]}.")
                    { Choices = new[] { chain[2], "None", "Cannot determine", "All other codes" } });
            }
            case 51:
            {
                string sourceWord = words[random.Next(words.Length)];
                int columns = random.Next(3, 5);
                string transposed = string.Concat(Enumerable.Range(0, columns).Select(column =>
                    new string(sourceWord.Where((_, index) => index % columns == column).ToArray())));
                return new($"Decode {transposed}. The original word was written left to right across rows of {columns} columns, then read down each column. The last row may be incomplete.",
                    sourceWord, "Rebuild the columns using the original word length; then read across the rows.", $"Reading the reconstructed rows gives {sourceWord}.");
            }
            case 52:
            {
                string[] exclusiveOptions = words.OrderBy(_ => random.Next()).Take(4).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"Exactly one of these codes is active: {exclusiveOptions[0]}, {exclusiveOptions[1]}, {exclusiveOptions[2]}, {exclusiveOptions[3]}. The first and last codes are inactive. If {exclusiveOptions[1]} were active, the last would be active. Which code must be active?",
                    exclusiveOptions[2], "Eliminate the second code because it would contradict the inactive last code.", $"Only {exclusiveOptions[2]} remains possible.")
                    { Choices = exclusiveOptions });
            }
            case 53:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("What does '-tion' mean in creation?", "act or process", "Think of making something.", "The suffix -tion forms a noun for an action or process.") { Choices = new[] { "act or process", "without", "person who", "small" } },
                    new("What does '-cy' mean in accuracy?", "state or quality", "Think of being accurate.", "The suffix -cy names a state or quality.") { Choices = new[] { "state or quality", "full of", "one who", "before" } },
                    new("What does '-less' mean in harmless?", "without", "Think of absence.", "Harmless means without harm.") { Choices = new[] { "without", "before", "again", "many" } },
                    new("What does '-ful' mean in hopeful?", "full of", "Think of having hope.", "Hopeful means full of hope.") { Choices = new[] { "full of", "without", "after", "against" } },
                    new("What does '-er' mean in painter?", "one who does", "Think of a person.", "A painter is one who paints.") { Choices = new[] { "one who does", "without", "before", "not" } },
                    new("What does '-able' mean in washable?", "can be", "Think of possibility.", "Washable means can be washed.") { Choices = new[] { "can be", "without", "again", "before" } },
                    new("What does '-ness' form in kindness?", "a state or quality", "Think of a noun.", "Kindness is the quality of being kind.") { Choices = new[] { "a state or quality", "a direction", "a person", "a number" } },
                    new("What does '-ish' express in greenish?", "somewhat", "Think of approximation.", "Greenish means somewhat green.") { Choices = new[] { "somewhat", "without", "before", "exactly twice" } },
                    new("What does '-ward' express in homeward?", "toward", "Think of direction.", "Homeward means toward home.") { Choices = new[] { "toward", "without", "before", "again" } },
                    new("What does '-ship' express in friendship?", "state or relationship", "Think of a bond.", "Friendship describes a relationship.") { Choices = new[] { "state or relationship", "a number", "a direction", "a colour" } },
                    new("What does '-ist' indicate in pianist?", "a practitioner", "Think of the person who plays.", "A pianist plays piano.") { Choices = new[] { "a practitioner", "without", "before", "a place" } },
                    new("What does '-ly' do in slowly?", "forms an adverb", "Think of how an action happens.", "Slowly describes how an action happens.") { Choices = new[] { "forms an adverb", "forms a plural", "forms a place", "forms a number" } },
                    new("What does '-ment' form in enjoyment?", "a noun", "Think of the result of an action.", "Enjoyment is a noun.") { Choices = new[] { "a noun", "a number", "a color", "a verb" } },
                    new("What does '-ous' mean in dangerous?", "having the quality of", "Think of danger.", "Dangerous means having danger.") { Choices = new[] { "having the quality of", "without", "before", "twice" } },
                    new("What does '-hood' express in childhood?", "a state or period", "Think of being a child.", "Childhood is the period of being a child.") { Choices = new[] { "a state or period", "a place", "a number", "a verb" } },
                    new("What does '-ize' do in modernize?", "forms a verb", "Think of making modern.", "Modernize is a verb.") { Choices = new[] { "forms a verb", "forms a plural", "forms a number", "forms a color" } },
                    new("What does '-less' mean in cloudless?", "without", "Consider the clue carefully.", "Answer: without.") { Choices = new[] { "without", "with", "before", "twice" } },
                    new("What function does '-able' serve in the word washable?", "capable of being", "Consider the meaning.", "Answer: capable of being.") { Choices = new[] { "capable of being", "without", "before", "twice" } },
                    new("What does '-ward' mean in homeward?", "toward", "Think about the stated relationship.", "Homeward means toward home.") { Choices = new[] { "toward", "without", "before", "again" } },
                    new("What does '-ist' identify in violinist?", "a practitioner", "Think about the stated relationship.", "A violinist practices playing the violin.") { Choices = new[] { "a practitioner", "a place", "an absence", "a number" } },
                    new("What does '-ette' indicate in kitchenette?", "small version", "Use the context and the stated clue.", "A kitchenette is a small kitchen.") { Choices = new[] { "small version", "a person", "a direction", "a number" } },
                    new("What does '-ology' mean in geology?", "study of", "Use the context and the stated clue.", "Geology studies Earth and its materials.") { Choices = new[] { "study of", "fear of", "without", "twice" } },
                    new("What does '-ism' denote in realism as an artistic movement?", "a doctrine or practice", "Use the context and the stated clue.", "Realism is an artistic approach.") { Choices = new[] { "a doctrine or practice", "a place", "a number", "a direction" } },
                    new("What does '-oid' mean in humanoid?", "resembling", "Use the context and the stated clue.", "A humanoid resembles a human.") { Choices = new[] { "resembling", "opposite of", "before", "without" } },
                    new("What does '-phile' mean in bibliophile?", "lover of", "Use the stated clue.", "A bibliophile loves books.") { Choices = new[] { "lover of", "fear of", "before", "without" } },
                    new("What does '-meter' indicate in speedometer?", "measuring instrument", "Use the stated clue.", "A speedometer measures speed.") { Choices = new[] { "measuring instrument", "a person", "a place", "a number" } },
                    new("What does '-cracy' indicate in democracy?", "rule or government", "Use the stated clue.", "Democracy concerns government by the people.") { Choices = new[] { "rule or government", "a disease", "a measurement", "a place" } },
                    new("What does '-scopy' indicate in microscopy?", "viewing or examination", "Use the stated clue.", "Microscopy concerns examination using magnification.") { Choices = new[] { "viewing or examination", "a person", "without", "before" } },
                    new("What does '-phobia' mean in arachnophobia?", "fear", "Use the stated clue.", "The word names a fear of spiders.") { Choices = new[] { "fear", "love", "study", "measurement" } },
                    new("What does '-logy' mean in geology?", "study of", "Use the stated clue.", "Geology is the study of Earth.") { Choices = new[] { "study of", "without", "a person", "before" } },
                    new("What does -less mean in motionless?", "without", "Use the stated clue.", "Without motion.") { Choices = new[] { "without", "full of", "again" } },
                    new("What does -able mean in washable?", "capable of being", "Use the stated clue.", "It can be washed.") { Choices = new[] { "capable of being", "already", "never" } },
                    new("What does -ful mean in joyful?", "full of", "Use the stated clue.", "Full of joy.") { Choices = new[] { "full of", "without", "before" } },
                    new("What does -ist denote in violinist?", "a person who plays", "Use the stated clue.", "A violinist plays the violin.") { Choices = new[] { "a person who plays", "a small violin", "a violin case" } },
                    new("What does -ness do in kindness?", "forms a noun", "Use the stated clue.", "Kindness names the quality of being kind.") { Choices = new[] { "forms a noun", "forms a verb", "forms an adverb" } },
                    new("What does -er denote in baker?", "one who bakes", "Use the stated clue.", "It names the person doing the action.") { Choices = new[] { "one who bakes", "without baking", "baked twice" } },
                    new("What does -less mean in seedless?", "without", "Use the stated clue.", "There are no seeds.") { Choices = new[] { "without", "full of", "like" } },
                    new("What does -able mean in foldable?", "can be", "Use the stated clue.", "It can be folded.") { Choices = new[] { "can be", "never", "already" } },
                    new("What does -let mean in booklet?", "small version", "Use the stated clue.", "A booklet is a small book.") { Choices = new[] { "small version", "opposite", "person", "direction" } },
                    new("What does -en do in soften?", "forms a verb", "Use the stated clue.", "To soften is to make soft.") { Choices = new[] { "forms a verb", "forms a plural", "forms a place", "forms an adverb" } },
                     new("What does -dom express in kingdom?", "domain or state", "Use the stated clue.", "A kingdom is a domain ruled by a monarch.") { Choices = new[] { "domain or state", "tiny object", "direction", "negation" } },
                    new("What does -ify do in simplify?", "forms a verb", "Use the stated clue.", "Simplify means make simple.") { Choices = new[] { "forms a verb", "forms a plural", "forms a number", "forms a colour" } },
                     new("What does -ward express in homeward?", "direction toward", "Use the stated clue.", "Homeward means toward home.") { Choices = new[] { "direction toward", "negation", "a person", "a number" } },
                    new("What does -en do in sharpen?", "forms a verb", "Use the stated clue.", "Sharpen means make sharp.") { Choices = new[] { "forms a verb", "forms a plural", "forms a place", "forms a number" } },
                     new("What does -ify do in solidify?", "forms a verb meaning make", "Use the stated clue.", "Solidify means to make solid.") { Choices = new[] { "forms a verb meaning make", "forms a plural", "forms a place", "forms a number" } },
                    new("What does -th form in warmth?", "a noun expressing a quality", "Use the stated clue.", "Warmth is the quality of being warm.") { Choices = new[] { "a noun expressing a quality", "a verb", "a direction", "a number" } },
                     new("What does -hood form in childhood?", "a state or period", "Use the stated clue.", "Childhood is the period of being a child.") { Choices = new[] { "a state or period", "a direction", "a verb", "a number" } },
                    new("What does -less mean in sleepless?", "without", "Use the stated clue.", "Sleepless means without sleep.") { Choices = new[] { "without", "full of", "twice", "before" } },
                    new("What does -hood indicate in adulthood?", "state of being", "Use the stated clue.", "The state of being an adult.") { Choices = new[] { "state of being", "opposite", "absence" } },
                    new("What does -ward indicate in homeward?", "direction", "Use the stated clue.", "Toward home.") { Choices = new[] { "direction", "size", "time" } },
                    new("What does -let indicate in booklet?", "small", "Size.", "A booklet is a small book.") { Choices = new[] { "small", "many", "again" } },
                    new("What does -ling suggest in duckling?", "a young animal", "Think of a hatchling.", "A duckling is a young duck.") { Choices = new[] { "a young animal", "a location", "a color" } },
                    new("What does -ful indicate in teaspoonful?", "an amount held", "Think of measuring.", "A teaspoonful is the quantity that fits.") { Choices = new[] { "an amount held", "without", "a person" } },
                    new("What does -ist indicate in violinist?", "a person who plays", "Think performer.", "A violinist plays the violin.") { Choices = new[] { "a person who plays", "a location", "small size" } },
                    new("What does -hood express in adulthood?", "state or period of life", "Apply the stated clue.", "Adulthood is the state of being an adult.") { Choices = new[] { "state or period of life", "small size", "a person", "a direction" } },
                    new("What does -arium indicate in terrarium?", "a place or container", "Apply the stated clue.", "A terrarium is a container for terrestrial organisms.") { Choices = new[] { "a place or container", "a measurement", "a negation", "a sound" } },
                    new("What does -ous indicate in mountainous?", "having the quality of", "Apply the stated clue.", "Mountainous means characterized by mountains.") { Choices = new[] { "having the quality of", "without", "a number", "past time" } },
                    new("What does -ify do in humidify?", "forms a verb meaning make", "Apply the stated clue.", "Humidify means make humid.") { Choices = new[] { "forms a verb meaning make", "forms a plural", "creates a diminutive", "indicates a location" } },
                    new("What does -less indicate in sleeveless?", "without", "Missing something.", "Without sleeves.") { Choices = new[] { "without", "full", "again" } },
                    new("What does -ism denote in pacifism?", "a doctrine", "Consider a belief system.", "The suffix names a principle or belief.") { Choices = new[] { "a doctrine", "a location", "a past tense" } },
                    new("What does -en do in widen?", "make or become", "Think of a change.", "Widen means become wider.") { Choices = new[] { "make or become", "a material", "a place" } },
                    new("What does -hood indicate in adulthood?", "a state of being", "A phase of life.", "It means the condition of being adult.") { Choices = new[] { "a state of being", "a tool", "a number" } },
                    new("What does -less mean in treeless?", "without", "Bare land.", "Without trees.") { Choices = new[] { "without", "abundant", "again" } },
                    new("What does -ist denote in harpist?", "player", "A person.", "The person playing the harp.") { Choices = new[] { "player", "location", "size" } },
            
                    new("What does '-ness' do in darkness?", "forms a state noun", "Think of the quality of being dark.", "The suffix -ness forms a noun describing a state or quality.") { Choices = new[] { "forms a state noun", "means without", "means before", "forms a location" } },
                    new("What does '-ment' do in movement?", "forms a noun", "Think of the result or process.", "The suffix -ment commonly forms nouns.") { Choices = new[] { "forms a noun", "means against", "means small", "forms a colour" } },
                    new("What does '-ist' mean in violinist?", "person who practices", "Think of the person.", "A violinist is a person who plays the violin.") { Choices = new[] { "person who practices", "without", "before", "place for" } },
                    new("What does '-ward' mean in homeward?", "in the direction of", "Think of movement.", "Homeward means in the direction of home.") { Choices = new[] { "in the direction of", "without", "full of", "again" } },
                    new("What does '-age' mean in breakage?", "result of breaking", "Think of the outcome of an action.", "The suffix names a result or collection related to the base.") { Choices = new[] { "result of breaking", "capable of breaking", "without breaking", "one who breaks" } },
                    new("What does '-ee' mean in employee?", "person who receives", "Think of someone affected by an action.", "The suffix names the person who receives the action.") { Choices = new[] { "person who receives", "person who performs", "place for actions", "without action" } },
                    new("What does '-less' mean in careless?", "without", "Think of absence.", "Careless means without care.") { Choices = new[] { "without", "full of", "before", "again" } },
                    new("What does '-al' mean in coastal?", "relating to", "Think of connection to the coast.", "Coastal means relating to the coast.") { Choices = new[] { "relating to", "without", "a person", "a number" } },
                    new("What does '-ful' mean in careful?", "full of", "Think of being full of care.", "Careful means full of care.") { Choices = new[] { "full of", "without", "before", "relating to" } },
                    new("What does '-ish' mean in childish?", "somewhat", "Think of a quality in a loose way.", "Childish means somewhat like a child.") { Choices = new[] { "somewhat", "without", "before", "a number" } },
                    new("What does '-ist' mean in pianist?", "one who plays or practices", "Think of a person who performs.", "A pianist is one who plays the piano.") { Choices = new[] { "one who plays or practices", "without", "before", "a colour" } },
                    new("What does '-y' mean in sleepy?", "having the quality of", "Think of being full of sleep.", "Sleepy means having the quality of sleep.") { Choices = new[] { "having the quality of", "without", "before", "one who does" } },
                    new("What does '-less' mean in fearless?", "without", "Think of lacking fear.", "Fearless means without fear.") { Choices = new[] { "without", "full of", "before", "one who does" } },
                    new("What does '-able' mean in readable?", "capable of being", "Think of something that can be read.", "Readable means capable of being read.") { Choices = new[] { "capable of being", "one who does", "without", "before" } },
                    new("What does '-ful' mean in careful?", "full of", "Think of having plenty of care.", "Careful means full of care.") { Choices = new[] { "full of", "without", "before", "one who does" } },
                    new("What does '-er' mean in painter?", "one who does", "Think of a person with that job.", "Painter means one who paints.") { Choices = new[] { "one who does", "without", "capable of being", "before" } },
                    new("What does the suffix '-less' mean in hopeless?", "without", "Think of having no hope.", "Hopeless means without hope.") { Choices = new[] { "without", "full of", "one who does", "capable of being" } },
                    new("What does the suffix '-able' mean in readable?", "capable of being", "Think of something that can be read.", "Readable means capable of being read.") { Choices = new[] { "capable of being", "without", "one who does", "full of" } },
                    new("What does the suffix '-ful' mean in careful?", "full of", "Think of having care.", "Careful means full of care.") { Choices = new[] { "full of", "without", "capable of", "resemble" } },
                    new("What does the suffix '-ist' mean in artist?", "one who practices", "Think of a person who makes art.", "Artist means one who practices art.") { Choices = new[] { "one who practices", "without", "capable of being", "small" } },
                    new("What does the suffix '-less' mean in careless?", "without", "Think of lacking care.", "Careless means without care.") { Choices = new[] { "without", "full of", "capable of", "resembling" } },
                    new("What does the suffix '-ment' mean in movement?", "state or result of", "Think of the result of moving.", "Movement means the state or result of moving.") { Choices = new[] { "state or result of", "without", "one who", "full of" } },
                    new("What does the suffix '-ship' mean in friendship?", "state of", "Think of a relationship.", "Friendship is the state of being friends.") { Choices = new[] { "state of", "without", "one who", "before" } },
                    new("What does the suffix '-hood' mean in childhood?", "condition of", "Think of a period of life.", "Childhood is the condition of being a child.") { Choices = new[] { "condition of", "full of", "capable of", "without" } },
                    new("What does the suffix '-ness' mean in kindness?", "state or quality of", "Think of a noun for a quality.", "-ness names a state or quality.") { Choices = new[] { "state or quality of", "without", "full of", "one who" } },
                    new("What does the suffix '-ize' mean in modernize?", "make or become", "Think of a verb of change.", "-ize means make or become.") { Choices = new[] { "make or become", "state of", "without", "one who" } }
                }));
            case 54:
            {
                string[] edgeSymbols = VisualSymbols.ToArray();
                random.Shuffle(edgeSymbols.AsSpan());
                string[] edges = edgeSymbols.Take(4).ToArray();
                int quarterTurns = random.Next(1, 4);
                bool clockwise = random.Next(2) == 0;
                int rotationShift = clockwise ? quarterTurns : 4 - quarterTurns;
                string Rotation(int offset) => string.Join("  ", Enumerable.Range(0, 4).Select(index => edges[(index - offset + 4) % 4]));
                string rotated = Rotation(rotationShift);
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"A square tile has these edge symbols in top, right, bottom, left order: {Rotation(0)}. Rotate the whole tile {quarterTurns} quarter-turn(s) {(clockwise ? "clockwise" : "counterclockwise")}. What is the new top, right, bottom, left order?",
                    rotated, "For a clockwise quarter-turn, the left edge becomes the top edge; the other edges move with it.", $"The rotated edge order is {rotated}.")
                    { Choices = Enumerable.Range(0, 4).Select(Rotation).ToArray() });
            }
            case 55:
            {
                string[] orderedWords = words.OrderBy(_ => random.Next()).Take(5).OrderBy(word => word, StringComparer.Ordinal).ToArray();
                int at = random.Next(1, 4);
                string target = orderedWords[at];
                string[] shuffled = orderedWords.ToArray();
                random.Shuffle(shuffled.AsSpan());
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"Sort these words alphabetically: {string.Join(", ", shuffled)}. Which word comes immediately after {orderedWords[at - 1]}?",
                    target, "Compare letters from left to right.", $"The order is {string.Join(", ", orderedWords)}.")
                    { Choices = orderedWords.Where(word => word != orderedWords[at - 1]).ToArray() });
            }
            case 56:
            {
                string[] symbols = VisualSymbols.ToArray();
                random.Shuffle(symbols.AsSpan());
                int size = random.Next(3, 7);
                string[] half = Enumerable.Range(0, size).Select(_ => symbols[random.Next(symbols.Length)]).ToArray();
                string[] line = half.Concat(half.Reverse()).ToArray();
                int missing = random.Next(line.Length);
                string answer = line[missing];
                line[missing] = "?";
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    "Complete the mirror-symmetric row: " + string.Join("  ", line), answer,
                    "The left and right halves are reflections.", $"The tile opposite the gap is {answer}.")
                    { Choices = symbols.Take(4).ToArray() });
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Generates the additional families from the six-category equalization checkpoint.</summary>
    private static FocusExitPuzzleSpec GenerateEqualization(Random random, int family, string[] words)
    {
        switch (family)
        {
            case 57:
            {
                string[] picked = words.OrderBy(_ => random.Next()).Take(random.Next(3,7)).ToArray();
                string answer = new(picked.Select(w => w[^1]).ToArray());
                return new($"Read the final letter of every word in order: {string.Join(", ", picked)}.", answer, "Use the last letters only.", $"The final letters form {answer}.");
            }
            case 58:
            {
                string w = words[random.Next(words.Length)];
                string code = string.Join(" ", w.Select(c => c - 'A' + 1));
                return new($"Decode A=1, B=2, …, Z=26: {code}.", w, "Use alphabet positions.", $"The letters spell {w}.");
            }
            case 59:
            {
                string[] p = words.OrderBy(_ => random.Next()).Take(2).ToArray();
                string answer = $"{p[0]} is inactive";
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"If {p[0]} is active, {p[1]} is active. {p[1]} is inactive. What must follow?", answer, "An active first code would contradict the second fact.", $"The implication forces {answer}.") { Choices = new[] { answer, $"{p[0]} is active", "Both active", "Cannot determine" } });
            }
            case 60:
            {
                string[] eligible = words.Where(w => w.Any(c => "AEIOU".Contains(c))).ToArray();
                string w = eligible[random.Next(eligible.Length)];
                string answer = new(w.Where(c => "AEIOU".Contains(c)).ToArray());
                return new($"Write only the vowels A,E,I,O,U in {w}, in their original order.", answer, "Ignore consonants.", $"The vowels are {answer}.");
            }
            case 61:
            {
                string w = words[random.Next(words.Length)];
                int[] multipliers = { 3, 5, 7, 9, 11, 15, 17, 19, 21, 23, 25 };
                int a = multipliers[random.Next(multipliers.Length)], b = random.Next(26);
                const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
                string key = new(alphabet.Select(c => (char)('A' + (a * (c - 'A') + b) % 26)).ToArray());
                string code = new(w.Select(c => key[c - 'A']).ToArray());
                return new($"Decode {code}. Plain alphabet: {alphabet}. Cipher alphabet: {key}.", w, "Match positions in the two alphabets.", $"The affine substitution decodes to {w}.");
            }
            case 62:
            {
                int x = random.Next(2,8), y = random.Next(2,8), dx = random.Next(1,4), dy = random.Next(1,4);
                string answer = $"({x + dx}, {y + dy})";
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Translate ({x}, {y}) right {dx} and up {dy}. Which point results?", answer, "Add the offsets.", $"The translated point is {answer}.") { Choices = new[] { answer, $"({x - dx}, {y + dy})", $"({x + dx}, {y - dy})", $"({x - dx}, {y - dy})" } });
            }
            case 63:
            {
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("I can ___ the bell from here. (perceive sound)", "hear", "Homophone of here.", "Hear means perceive sound.") { Choices = new[] { "hear", "here", "hair" } },
                    new("The wind ___ fiercely last night. (past tense)", "blew", "Homophone of blue.", "Blew is the past tense of blow.") { Choices = new[] { "blew", "blue", "blow" } },
                    new("Please ___ the letter to me. (send by post)", "mail", "Think of a letter.", "Mail means send by post.") { Choices = new[] { "mail", "male", "meal" } },
                    new("The ship sailed on the ___.", "sea", "Think of water.", "Sea is salt water.") { Choices = new[] { "sea", "see", "sew" } },
                    new("She ate a ripe ___.", "pear", "Think of fruit.", "Pear is a fruit.") { Choices = new[] { "pear", "pair", "pare" } },
                    new("The baker used whole wheat ___.", "flour", "Think of ground grain.", "Flour is ground grain.") { Choices = new[] { "flour", "flower", "floor" } },
                    new("The tailor used a needle to ___ the seam. (join with stitches)", "sew", "Think of stitching.", "Sew means join with stitches.") { Choices = new[] { "sew", "so", "sow" } },
                    new("Please ___ the correct answer. (put in writing)", "write", "Think of a pen.", "Write means put words down.") { Choices = new[] { "write", "right", "rite" } },
                    new("She wore a ___ dress. (the color of the sky)", "blue", "Think of color.", "Blue is a color.") { Choices = new[] { "blue", "blew", "bleu" } },
                    new("The horse ate a bale of ___. (dried grass)", "hay", "Think of animal feed.", "Hay is dried grass.") { Choices = new[] { "hay", "hey", "heigh" } },
                    new("The clock struck ___. (the number after seven)", "eight", "Think of counting.", "Eight follows seven.") { Choices = new[] { "eight", "ate", "ait" } },
                    new("The knight rode through the ___. (an opening in a wall)", "gate", "Think of an entrance.", "A gate is an entrance.") { Choices = new[] { "gate", "gait", "great" } },
                    new("She gave him a ___. (flower with petals and thorns)", "rose", "Consider the clue carefully.", "Answer: rose.") { Choices = new[] { "rose", "rows", "roes" } },
                    new("The painter used a ___. (small container for water)", "pail", "Consider the clue carefully.", "Answer: pail.") { Choices = new[] { "pail", "pale", "peal" } },
                    new("The baker added a little ___. (ground grain)", "flour", "Think about the stated relationship.", "Flour is ground grain.") { Choices = new[] { "flour", "flower", "floor" } },
                    new("The carriage lost a ___. (round component that rolls)", "wheel", "Think about the stated relationship.", "A wheel is a round rolling component.") { Choices = new[] { "wheel", "weal", "wheal" } },
                    new("The carpenter checked that the board was ___. (not bent)", "straight", "Use the context and the stated clue.", "Straight means not bent.") { Choices = new[] { "straight", "strait", "street" } },
                    new("The boat crossed the narrow ___. (channel of water)", "strait", "Use the context and the stated clue.", "A strait is a narrow water passage.") { Choices = new[] { "strait", "straight", "street" } },
                    new("The monarch began a long ___. (period of rule)", "reign", "Use the context and the stated clue.", "A reign is a period of rule.") { Choices = new[] { "reign", "rain", "rein" } },
                    new("The rider tightened the ___. (strap used to guide a horse)", "rein", "Use the context and the stated clue.", "A rein guides a horse.") { Choices = new[] { "rein", "rain", "reign" } },
                    new("The tailor cut along the ___. (join between pieces of fabric)", "seam", "Use the context and the stated clue.", "A seam joins fabric.") { Choices = new[] { "seam", "seem", "seen" } },
                    new("The climber reached the mountain ___. (highest point)", "peak", "Use the context and the stated clue.", "Peak means summit.") { Choices = new[] { "peak", "peek", "pique" } },
                    new("The teacher asked the class to remain ___. (in one place)", "stationary", "Use the context and the stated clue.", "Stationary means not moving.") { Choices = new[] { "stationary", "stationery", "station" } },
                    new("The children heard the dog's ___. (plaintive sound)", "whine", "Use the context and the stated clue.", "A whine is a plaintive sound.") { Choices = new[] { "whine", "wine", "wind" } },
                    new("The knight wore a suit of ___. (linked metal armor)", "mail", "Use the stated clue.", "Mail is armor made of linked rings.") { Choices = new[] { "mail", "male", "meal" } },
                    new("The gardener planted a ___ of seeds. (a line)", "row", "Use the stated clue.", "A row is a line of objects.") { Choices = new[] { "row", "roe", "raw" } },
                    new("The gardener put a ___ in the ground to support the plant. (pointed support)", "stake", "Use the stated clue.", "A stake supports a plant.") { Choices = new[] { "stake", "steak", "stack" } },
                    new("The boat tied up beside the ___. (structure projecting into water)", "pier", "Use the stated clue.", "A pier extends into water.") { Choices = new[] { "pier", "peer", "pear" } },
                    new("The perfume had a pleasant ___. (smell)", "scent", "Use the stated clue.", "Scent means smell.") { Choices = new[] { "scent", "sent", "cent" } },
                    new("The armored medieval rider was a ___.", "knight", "Use the stated clue.", "Knight is the historical title.") { Choices = new[] { "knight", "night", "nite" } },
                    new("The captain raised the ___ to catch the wind.", "sail", "Use the stated clue.", "A sail catches wind.") { Choices = new[] { "sail", "sale", "seal" } },
                    new("The dog wagged its ___.", "tail", "Use the stated clue.", "The animal has a tail.") { Choices = new[] { "tail", "tale", "tile" } },
                    new("We need a ___ of scissors.", "pair", "Use the stated clue.", "Two linked blades form a pair.") { Choices = new[] { "pair", "pear", "pare" } },
                    new("The rising ___ covered the beach.", "tide", "Use the stated clue.", "Tide describes the water level.") { Choices = new[] { "tide", "tied", "dyed" } },
                    new("The bakery uses wheat ___ for bread.", "flour", "Use the stated clue.", "Flour is milled grain.") { Choices = new[] { "flour", "flower", "floor" } },
                    new("The narrow mountain ___ led to a lake.", "trail", "Use the stated clue.", "A trail is a path.") { Choices = new[] { "trail", "trial", "trawl" } },
                    new("She played a ___ on the piano.", "chord", "Use the stated clue.", "A chord combines notes.") { Choices = new[] { "chord", "cord", "card" } },
                    new("They hoisted the ___ on the mast.", "sail", "Use the stated clue.", "A sail catches wind.") { Choices = new[] { "sail", "sale", "seal" } },
                    new("The ___ in the forest had branching antlers.", "deer", "Use the stated clue.", "A deer is an animal.") { Choices = new[] { "deer", "dear", "dare" } },
                    new("She heard the ___ of the church bells.", "peal", "Use the stated clue.", "A peal is a ringing of bells.") { Choices = new[] { "peal", "peel", "pail" } },
                     new("She tied the ribbon into a ___.", "bow", "Use the stated clue.", "Bow is a knot with loops.") { Choices = new[] { "bow", "bough", "bowe" } },
                    new("The baker kneaded the ___ before baking.", "dough", "Use the stated clue.", "Dough is the mixture to be baked.") { Choices = new[] { "dough", "doe", "do" } },
                     new("The glass had a small ___ along its rim.", "chip", "Use the stated clue.", "A chip is a small missing piece.") { Choices = new[] { "chip", "chyp", "cheep" } },
                    new("A boat sailed through the narrow ___.", "strait", "Use the stated clue.", "A strait is a narrow water passage.") { Choices = new[] { "strait", "straight", "strate" } },
                     new("The carpenter checked the joint with a ___.", "square", "Use the stated clue.", "A square checks right angles.") { Choices = new[] { "square", "squair", "squere" } },
                    new("The waiter carried the plates on a ___.", "tray", "Use the stated clue.", "A tray carries objects.") { Choices = new[] { "tray", "trey", "trai" } },
                     new("The ___ of the storm was a calm centre. (eye/aye)", "eye", "Use the stated clue.", "Eye names the storm centre.") { Choices = new[] { "eye", "aye" } },
                    new("She wrote the date in the ___ of the page. (margin/margine)", "margin", "Use the stated clue.", "Margin is the blank area at the page edge.") { Choices = new[] { "margin", "margine" } },
                    new("The tailor stitched a neat ___ in the jacket.", "seam", "Use the stated clue.", "A seam joins fabric.") { Choices = new[] { "seam", "seem", "steam" } },
                    new("The conductor raised a ___ to lead the orchestra.", "baton", "Use the stated clue.", "Conductors use batons.") { Choices = new[] { "baton", "batten", "button" } },
                    new("The ___ of the staircase squeaked. (single step surface)", "tread", "Where feet land.", "A tread supports the foot.") { Choices = new[] { "tread", "thread", "trend" } },
                    new("Please ___ the dough with your hands. (work by pressing)", "knead", "Baking.", "Knead means work dough.") { Choices = new[] { "knead", "need", "kneed" } },
                    new("We watched the ___ reach the shore. (ocean swell)", "wave", "Moving water.", "A wave can reach a beach.") { Choices = new[] { "wave", "waive", "weave" } },
                    new("I read the ___ of the island. (map collection)", "atlas", "A book of maps.", "An atlas collects maps.") { Choices = new[] { "atlas", "attic", "altar" } },
                    new("The musician tuned the ___ before playing. (stringed instrument)", "lyre", "Apply the stated clue.", "A lyre is a stringed instrument.") { Choices = new[] { "lyre", "liar", "lire" } },
                    new("The seamstress wound thread onto a ___. (a spool or cylinder)", "reel", "Apply the stated clue.", "A reel holds wound thread.") { Choices = new[] { "reel", "real", "rial" } },
                    new("The shepherd drove the flock through the ___. (narrow passage between hills)", "pass", "Apply the stated clue.", "A pass is a mountain passage.") { Choices = new[] { "pass", "past", "passe" } },
                    new("The rider held the horse's ___ loosely. (straps used to guide a horse)", "reins", "Apply the stated clue.", "Reins guide a horse.") { Choices = new[] { "reins", "reigns", "rains" } },
                    new("We pulled the rope ___ with no slack.", "taut", "Stretched tight.", "Taut means tight.") { Choices = new[] { "taut", "taught", "tot" } },
                    new("The baker added ___ to the dough.", "flour", "Ground grain.", "Flour comes from grain.") { Choices = new[] { "flour", "flower", "floor" } },
                    new("The carpenter used a ___ to smooth wood.", "plane", "Shaving tool.", "A plane removes thin shavings.") { Choices = new[] { "plane", "plain", "plains" } },
                    new("A ___ of sunlight reached the floor.", "ray", "Light beam.", "A ray is a beam.") { Choices = new[] { "ray", "whey", "weigh" } },
                    new("The cart rolled on a wooden ___.", "wheel", "Round part.", "A wheel rolls.") { Choices = new[] { "wheel", "weal", "we'll" } },
                    new("The shepherd counted the whole ___ of sheep.", "flock", "Group.", "Sheep gather in flocks.") { Choices = new[] { "flock", "floc", "floe" } },
            
                    new("Press the ___ pedal to slow the bicycle.", "brake", "Think of stopping.", "Brake is the stopping mechanism.") { Choices = new[] { "brake", "break", "bray" } },
                    new("The story described a medieval ___.", "knight", "Think of an armoured person.", "Knight is the historical warrior.") { Choices = new[] { "knight", "night", "nite" } },
                    new("Please ___ the cheese finely.", "grate", "Think of shredding food.", "Grate is the verb for shredding.") { Choices = new[] { "grate", "great", "greit" } },
                    new("The desk remained ___ during the move.", "stationary", "Think of not moving.", "Stationary means not moving.") { Choices = new[] { "stationary", "stationery", "stationairy" } },
                    new("The referee ___ the goal after review. (allowed)", "allowed", "Think of a homophone for permitted and a word for out loud.", "Allowed means permitted.") { Choices = new[] { "allowed", "aloud", "alowed" } },
                    new("Everyone was present ___ for the rain. (not including)", "except", "Think of a homophone meaning to receive.", "Except means not including.") { Choices = new[] { "except", "accept", "expect" } },
                    new("The farmer sells ___ at the market. (root vegetable)", "beets", "Think of a red root.", "Beets are a root vegetable.") { Choices = new[] { "beets", "beats", "betes" } },
                    new("The knight drew his ___ before the duel. (blade weapon)", "sword", "Think of a long blade.", "Sword is a blade weapon.") { Choices = new[] { "sword", "soared", "sored" } },
                    new("The treaty brought a lasting ___ between the towns. (calm)", "peace", "Think of a homophone of piece.", "Peace means calm or freedom from conflict.") { Choices = new[] { "peace", "piece", "peas" } },
                    new("The baker shaped the ___ for the bread. (dough)", "dough", "Think of a homophone of doe.", "Dough is the mixture used to make bread.") { Choices = new[] { "dough", "doe", "doh" } },
                    new("The gardener planted a ___ tree near the gate. (fruit)", "pear", "Think of a fruit that sounds like a pair.", "Pear is the fruit; pair is the homophone.") { Choices = new[] { "pear", "pair", "pare" } },
                    new("The sky had a pale blue ___ in the evening. (colour)", "hue", "Think of a colour that sounds like hew.", "Hue is the colour; hew is the homophone.") { Choices = new[] { "hue", "hew", "who" } },
                    new("The knight rode a white ___ across the field. (an animal)", "horse", "Think of an animal ridden with a saddle.", "Horse is the animal; hoarse means rough-voiced.") { Choices = new[] { "horse", "hoarse", "hors" } },
                    new("The artist chose a bright ___ for the sky. (a colour)", "blue", "Think of a colour.", "Blue is the colour; blew is the past of blow.") { Choices = new[] { "blue", "blew", "bloo" } },
                    new("The wind ___ all night. (blow)", "blew", "Use the past tense of blow.", "Blew is the past of blow; blue is a colour.") { Choices = new[] { "blew", "blue", "bloo" } },
                    new("We walked ___ the park. (direction)", "to", "Choose the preposition of direction.", "To is a preposition; too means also or excessively.") { Choices = new[] { "to", "too", "two" } },
                    new("The keys rested ___ the table. (position)", "on", "Choose the preposition showing contact with a surface.", "On shows the keys rest on the table surface.") { Choices = new[] { "on", "in", "at" } },
                    new("We waited ___ the gate for the bus. (position)", "at", "Choose the preposition for a point or location.", "At marks the gate as the location.") { Choices = new[] { "at", "in", "on" } },
                    new("The wind ___ the leaves across the yard. (past tense of blow)", "blew", "Use the past tense of blow.", "Blew is the past of blow; blue is a colour.") { Choices = new[] { "blew", "blue", "blowy", "bloo" } },
                    new("Sift the ___ before mixing the dough. (ground grain)", "flour", "Think of baking.", "Flour is ground grain; flower is a bloom.") { Choices = new[] { "flour", "flower", "floor", "flow" } },
                    new("The team will ___ the final plan tomorrow. (agree to)", "accept", "Choose the verb meaning agree to.", "Accept means agree to; except means excluding.") { Choices = new[] { "accept", "except", "effect", "affect" } },
                    new("The medicine had a quick ___ on the pain. (result)", "effect", "Choose the noun meaning result.", "Effect is a noun meaning result; affect is usually a verb.") { Choices = new[] { "effect", "affect", "accept", "except" } },
                    new("The baker shaped the ___ before baking. (bread mixture)", "dough", "Homophone of doe.", "Dough is the mixture used for bread.") { Choices = new[] { "dough", "doe", "do" } },
                    new("They reached the mountain ___ before noon. (highest point)", "peak", "Homophone of peek.", "Peak means the highest point.") { Choices = new[] { "peak", "peek", "pique" } },
                    new("The rider mounted a white ___ before sunset. (animal)", "horse", "Homophone of hoarse.", "Horse is the animal; hoarse means rough-voiced.") { Choices = new[] { "horse", "hoarse", "house" } },
                    new("She gave me a ___ of cake after dinner. (portion)", "piece", "Homophone of peace.", "Piece means a portion; peace means calm.") { Choices = new[] { "piece", "peace", "peas" } }
                }));
            }
            case 64:
            {
                string w = words[random.Next(words.Length)];
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"A fictional library requires a {w} token for access, but a token does not guarantee access. Someone has the token. Can you conclude they have access?", "Cannot determine", "Necessary does not mean sufficient.", "The token may not be the only requirement.") { Choices = new[] { "Cannot determine", "Definitely yes", "Definitely no" } });
            }
            case 65:
            {
                string[] eligible = words.Where(w => w.Any(c => !"AEIOU".Contains(c))).ToArray();
                string w = eligible[random.Next(eligible.Length)];
                string answer = new(w.Where(c => !"AEIOU".Contains(c)).ToArray());
                return new($"Remove A,E,I,O,U from {w}, keeping the remaining letters in order.", answer, "Keep consonants including Y.", $"The remaining letters are {answer}.");
            }
            case 66:
            {
                string w = words[random.Next(words.Length)], keyword = words[random.Next(words.Length)];
                const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
                string key = new(keyword.Concat(alphabet).Distinct().ToArray());
                string code = new(w.Select(c => key[c - 'A']).ToArray());
                return new($"Decode {code}. Plain alphabet: {alphabet}. Keyword cipher alphabet: {key}.", w, "Match the cipher letters to plain alphabet positions.", $"The original word is {w}.");
            }
            case 67:
            {
                int r = random.Next(1,7), c = random.Next(1,7);
                string answer = $"{c},{r}";
                return new($"Reflect cell (row {r}, column {c}) across the main diagonal of a square grid. Enter the new row,column without spaces.", answer, "Swap row and column.", $"The reflected coordinate is {answer}.") { Alternatives = new[] { $"{c}, {r}", $"({c},{r})", $"({c}, {r})" } };
            }
            case 68:
            {
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Yesterday she ___ a new word. (teach)", "taught", "Use the simple past.", "Teach becomes taught.") { Choices = new[] { "taught", "teached", "teacht" } },
                    new("Yesterday they ___ the heavy door. (hold)", "held", "Use the simple past.", "Hold becomes held.") { Choices = new[] { "held", "holded", "holden" } },
                    new("Yesterday I ___ the bell. (ring)", "rang", "Use simple past.", "Ring becomes rang.") { Choices = new[] { "rang", "ringed", "rung" } },
                    new("Yesterday she ___ the letter. (write)", "wrote", "Use simple past.", "Write becomes wrote.") { Choices = new[] { "wrote", "written", "writed" } },
                    new("Yesterday they ___ the river. (swim)", "swam", "Use simple past.", "Swim becomes swam.") { Choices = new[] { "swam", "swum", "swimmed" } },
                    new("Yesterday we ___ the answer. (know)", "knew", "Use simple past.", "Know becomes knew.") { Choices = new[] { "knew", "known", "knowed" } },
                    new("Yesterday I ___ a glass. (break)", "broke", "Use simple past.", "Break becomes broke.") { Choices = new[] { "broke", "broken", "breaked" } },
                    new("Yesterday she ___ a picture. (draw)", "drew", "Use simple past.", "Draw becomes drew.") { Choices = new[] { "drew", "drawn", "drawed" } },
                    new("Yesterday she ___ the book. (take)", "took", "Use simple past.", "Take becomes took.") { Choices = new[] { "took", "taken", "taked" } },
                    new("Yesterday we ___ a song. (sing)", "sang", "Use simple past.", "Sing becomes sang.") { Choices = new[] { "sang", "sung", "singed" } },
                    new("Yesterday we ___ a cake. (make)", "made", "Use simple past.", "Make becomes made.") { Choices = new[] { "made", "maked", "making" } },
                    new("Yesterday he ___ the ball. (throw)", "threw", "Use simple past.", "Throw becomes threw.") { Choices = new[] { "threw", "thrown", "throwed" } },
                    new("Yesterday she ___ a letter. (write)", "wrote", "Consider the clue carefully.", "Answer: wrote.") { Choices = new[] { "wrote", "written", "writed" } },
                    new("Yesterday they ___ a boat. (build)", "built", "Consider the clue carefully.", "Answer: built.") { Choices = new[] { "built", "builded", "building" } },
                    new("Yesterday she ___ the rope. (bind)", "bound", "Think about the stated relationship.", "Bind becomes bound.") { Choices = new[] { "bound", "binded", "binding" } },
                    new("Yesterday they ___ the flag. (tear)", "tore", "Think about the stated relationship.", "Tear becomes tore.") { Choices = new[] { "tore", "teared", "torn" } },
                    new("Yesterday she ___ the cold. (feel)", "felt", "Use the context and the stated clue.", "Feel becomes felt.") { Choices = new[] { "felt", "feeled", "feeling" } },
                    new("Yesterday they ___ a hole. (dig)", "dug", "Use the context and the stated clue.", "Dig becomes dug.") { Choices = new[] { "dug", "digged", "digging" } },
                    new("Yesterday he ___ his keys. (lose)", "lost", "Use the context and the stated clue.", "Lose becomes lost.") { Choices = new[] { "lost", "losed", "losing" } },
                    new("Yesterday we ___ a new song. (hear)", "heard", "Use the context and the stated clue.", "Hear becomes heard.") { Choices = new[] { "heard", "heared", "hearing" } },
                    new("Yesterday the balloon ___ away. (fly)", "flew", "Use the context and the stated clue.", "Fly becomes flew.") { Choices = new[] { "flew", "flown", "flyed" } },
                    new("Yesterday she ___ the jar. (shake)", "shook", "Use the context and the stated clue.", "Shake becomes shook.") { Choices = new[] { "shook", "shaken", "shaked" } },
                    new("Yesterday he ___ the door. (shut)", "shut", "Use the context and the stated clue.", "Shut is unchanged in the simple past.") { Choices = new[] { "shut", "shutted", "shutting" } },
                    new("Yesterday they ___ a bargain. (strike)", "struck", "Use the context and the stated clue.", "Strike becomes struck.") { Choices = new[] { "struck", "striked", "striking" } },
                    new("Yesterday the ice ___. (freeze)", "froze", "Use the stated clue.", "Freeze becomes froze.") { Choices = new[] { "froze", "freezed", "frozen" } },
                    new("Yesterday he ___ the blanket. (spread)", "spread", "Use the stated clue.", "Spread is unchanged in the simple past.") { Choices = new[] { "spread", "spreaded", "spreading" } },
                    new("Yesterday she ___ a sweater. (wear)", "wore", "Use the stated clue.", "Wear becomes wore.") { Choices = new[] { "wore", "weared", "worn" } },
                    new("Yesterday he ___ the rope around a hook. (wind, meaning coil)", "wound", "Use the stated clue.", "Wind meaning coil becomes wound.") { Choices = new[] { "wound", "winded", "winding" } },
                    new("Yesterday she ___ the letter into an envelope. (put)", "put", "Use the stated clue.", "Put is unchanged in the past tense.") { Choices = new[] { "put", "putted", "putting" } },
                    new("Yesterday he ___ the fabric into two pieces. (cut)", "cut", "Use the stated clue.", "Cut is unchanged in the past tense.") { Choices = new[] { "cut", "cutted", "cutting" } },
                    new("Last winter the pond ___ solid. (freeze)", "froze", "Use the stated clue.", "Simple past of freeze.") { Choices = new[] { "froze", "frozen", "freezed" } },
                    new("Last night the bell ___ twice. (ring)", "rang", "Use the stated clue.", "Simple past of ring.") { Choices = new[] { "rang", "rung", "ringed" } },
                    new("Last spring we ___ seeds. (sow)", "sowed", "Use the stated clue.", "Sowed is the simple past.") { Choices = new[] { "sowed", "sown", "sewn" } },
                    new("Yesterday the tailor ___ a coat. (sew)", "sewed", "Use the stated clue.", "Sewed is the simple past.") { Choices = new[] { "sewed", "sewn", "sown" } },
                    new("Last month she ___ an essay. (write)", "wrote", "Use the stated clue.", "The simple past is wrote.") { Choices = new[] { "wrote", "written", "writed" } },
                    new("Yesterday he ___ the receipt. (keep)", "kept", "Use the stated clue.", "The simple past is kept.") { Choices = new[] { "kept", "keeped", "keeps" } },
                    new("Yesterday we ___ the river. (swim)", "swam", "Use the stated clue.", "The simple past is swam.") { Choices = new[] { "swam", "swum", "swimmed" } },
                    new("Last winter the lake ___ solid. (freeze)", "froze", "Use the stated clue.", "The simple past is froze.") { Choices = new[] { "froze", "frozen", "freezed" } },
                    new("Yesterday the gardener ___ the hedge. (trim)", "trimmed", "Use the stated clue.", "Trim doubles the final consonant before ed.") { Choices = new[] { "trimmed", "trimed", "trimming" } },
                    new("Last night the candle ___ out. (go)", "went", "Use the stated clue.", "Go becomes went.") { Choices = new[] { "went", "goed", "gone" } },
                     new("Yesterday the climber ___ to the rope. (cling)", "clung", "Use the stated clue.", "Clung is the simple past of cling.") { Choices = new[] { "clung", "clinged", "clanged" } },
                    new("Last week the wind ___ the leaves away. (blow)", "blew", "Use the stated clue.", "Blew is the simple past of blow.") { Choices = new[] { "blew", "blowed", "blown" } },
                     new("Yesterday she ___ the torn cloth. (tear)", "tore", "Use the stated clue.", "Tore is the simple past of tear.") { Choices = new[] { "tore", "teared", "torn" } },
                    new("Yesterday the child ___ the bell. (ring)", "rang", "Use the stated clue.", "Rang is the simple past of ring.") { Choices = new[] { "rang", "rung", "ringed" } },
                     new("Yesterday the smith ___ the iron. (strike)", "struck", "Use the stated clue.", "Struck is the simple past of strike.") { Choices = new[] { "struck", "striked", "stricken" } },
                    new("Yesterday they ___ the heavy load. (bear)", "bore", "Use the stated clue.", "Bore is the simple past of bear.") { Choices = new[] { "bore", "beared", "borne" } },
                     new("Yesterday she ___ the letter in half. (tear)", "tore", "Use the stated clue.", "Tore is the simple past of tear.") { Choices = new[] { "tore", "teared", "torn" } },
                    new("Yesterday the boat ___ near the shore. (sink)", "sank", "Use the stated clue.", "Sank is the simple past of sink.") { Choices = new[] { "sank", "sunk", "sinked" } },
                    new("In 1998 she ___ a tapestry. (weave)", "wove", "Use the stated clue.", "The past tense is wove.") { Choices = new[] { "wove", "weaveded", "woven" } },
                    new("Yesterday the wind ___ the papers away. (blow)", "blew", "Use the stated clue.", "The simple past is blew.") { Choices = new[] { "blew", "blown", "blowed" } },
                    new("Yesterday I ___ a sweater from wool. (knit, use the regular -ed form)", "knitted", "Double the final t.", "The requested regular form is knitted.") { Choices = new[] { "knitted", "knitten", "knitting" } },
                    new("Yesterday he ___ the entire distance underwater. (swim)", "swam", "Use simple past.", "Swim becomes swam.") { Choices = new[] { "swam", "swum", "swimming" } },
                    new("Yesterday the cloth ___ in hot water. (shrink)", "shrank", "Simple past.", "The standard past here is shrank.") { Choices = new[] { "shrank", "shrinking", "shrinks" } },
                    new("Yesterday she ___ the injured wing carefully. (bind)", "bound", "An irregular verb.", "Bind becomes bound.") { Choices = new[] { "bound", "binding", "binds" } },
                    new("Yesterday she ___ the missing page. (find)", "found", "Apply the stated clue.", "The simple past of find is found.") { Choices = new[] { "found", "finded", "finding" } },
                    new("Yesterday he ___ the candle at dusk. (light; use the irregular form)", "lit", "Apply the stated clue.", "Lit is a standard simple past of light.") { Choices = new[] { "lit", "lighting", "lights" } },
                    new("Yesterday they ___ shelter from the storm. (seek)", "sought", "Apply the stated clue.", "Seek has irregular past sought.") { Choices = new[] { "sought", "seeked", "seeking" } },
                    new("Yesterday the child ___ a secret to her friend. (tell)", "told", "Apply the stated clue.", "The simple past of tell is told.") { Choices = new[] { "told", "telled", "telling" } },
                    new("Last week the choir ___ a canon. (sing)", "sang", "Simple past.", "Sing becomes sang.") { Choices = new[] { "sang", "sung", "singed" } },
                    new("Yesterday a bird ___ a nest here. (build)", "built", "Irregular verb.", "Build becomes built.") { Choices = new[] { "built", "builded", "builds" } },
                    new("Last spring we ___ seedlings. (grow)", "grew", "Simple past.", "Grow becomes grew.") { Choices = new[] { "grew", "grown", "growed" } },
                    new("Yesterday Jo ___ a bell. (ring)", "rang", "Simple past.", "Ring becomes rang.") { Choices = new[] { "rang", "rung", "ringed" } },
                    new("Yesterday the wind ___ the gate shut. (blow)", "blew", "Simple past.", "Blow becomes blew.") { Choices = new[] { "blew", "blown", "blowed" } },
                    new("Last evening I ___ the old bell. (ring)", "rang", "Simple past.", "Ring becomes rang.") { Choices = new[] { "rang", "rung", "ringed" } },
            
                    new("Yesterday she ___ the class. (teach)", "taught", "Use simple past.", "Teach becomes taught.") { Choices = new[] { "taught", "teached", "teach" } },
                    new("Yesterday he ___ the ball. (catch)", "caught", "Use simple past.", "Catch becomes caught.") { Choices = new[] { "caught", "catched", "catch" } },
                    new("Yesterday we ___ the boxes inside. (bring)", "brought", "Use simple past.", "Bring becomes brought.") { Choices = new[] { "brought", "bringed", "brung" } },
                    new("Yesterday they ___ the blue route. (choose)", "chose", "Use simple past.", "Choose becomes chose.") { Choices = new[] { "chose", "choosed", "chosen" } },
                    new("Yesterday he ___ the juice. (drink)", "drank", "Use simple past.", "Drink becomes drank.") { Choices = new[] { "drank", "drunk", "drinked" } },
                    new("Yesterday she ___ the van. (drive)", "drove", "Use simple past.", "Drive becomes drove.") { Choices = new[] { "drove", "driven", "drived" } },
                    new("Yesterday she ___ the picture. (draw)", "drew", "Use simple past.", "Draw becomes drew.") { Choices = new[] { "drew", "drawn", "drawed" } },
                    new("Yesterday he ___ the rope. (hold)", "held", "Use simple past.", "Hold becomes held.") { Choices = new[] { "held", "holded", "holder" } },
                    new("Yesterday she ___ the cake. (make)", "made", "Use simple past.", "Make becomes made.") { Choices = new[] { "made", "maked", "making" } },
                    new("Yesterday he ___ the truth. (tell)", "told", "Use simple past.", "Tell becomes told.") { Choices = new[] { "told", "telled", "telling" } },
                    new("Yesterday she ___ the bell. (ring)", "rang", "Use simple past.", "Ring becomes rang.") { Choices = new[] { "rang", "ringed", "rung" } },
                    new("Yesterday he ___ the water. (drink)", "drank", "Use simple past.", "Drink becomes drank.") { Choices = new[] { "drank", "drinked", "drunk" } },
                    new("Yesterday she ___ a new coat. (buy)", "bought", "Use simple past.", "Buy becomes bought.") { Choices = new[] { "bought", "buyed", "buys" } },
                    new("Last night they ___ the song. (sing)", "sang", "Use simple past.", "Sing becomes sang.") { Choices = new[] { "sang", "singed", "sung" } },
                    new("Yesterday he ___ the ball over the fence. (throw)", "threw", "Use simple past.", "Throw becomes threw.") { Choices = new[] { "threw", "throwed", "thrown" } },
                    new("She ___ the letter on the desk. (write)", "wrote", "Use simple past.", "Write becomes wrote.") { Choices = new[] { "wrote", "writed", "written" } },
                    new("She ___ the bell before assembly. (ring)", "rang", "Use simple past of ring.", "Ring becomes rang in simple past.") { Choices = new[] { "rang", "ringed", "rung" } },
                    new("They ___ the kite over the hill. (fly)", "flew", "Use simple past of fly.", "Fly becomes flew in simple past.") { Choices = new[] { "flew", "flied", "flown" } },
                    new("Yesterday she ___ the last slice of cake. (eat)", "ate", "Use simple past.", "Eat becomes ate.") { Choices = new[] { "ate", "eaten", "eated", "eats" } },
                    new("Yesterday they ___ their bikes to the park. (ride)", "rode", "Use simple past.", "Ride becomes rode.") { Choices = new[] { "rode", "ridden", "rided", "rides" } },
                    new("Yesterday he ___ a new word in his notebook. (write)", "wrote", "Use simple past.", "Write becomes wrote.") { Choices = new[] { "wrote", "written", "writed", "writes" } },
                    new("Yesterday she ___ the answer during the quiz. (know)", "knew", "Use simple past.", "Know becomes knew.") { Choices = new[] { "knew", "known", "knowed", "knows" } },
                    new("Yesterday he ___ a new kite. (fly)", "flew", "Use simple past.", "Fly becomes flew.") { Choices = new[] { "flew", "flown", "flied" } },
                    new("Yesterday she ___ to the library. (go)", "went", "Use simple past.", "Go becomes went.") { Choices = new[] { "went", "gone", "goed" } },
                    new("Last night he ___ the final slice of cake. (eat)", "ate", "Use the simple past.", "Eat becomes ate.") { Choices = new[] { "ate", "eaten", "eated" } },
                    new("Yesterday they ___ a path through the snow. (dig)", "dug", "Use the simple past.", "Dig becomes dug.") { Choices = new[] { "dug", "digged", "digs" } }
                }));
            }
            case 69:
            {
                string[] p = words.OrderBy(_ => random.Next()).Take(3).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"At least one of {p[0]} and {p[1]} is active; both may be. {p[0]} is inactive. Which code must be active?", p[1], "At least one must be active.", $"{p[1]} must be active.") { Choices = new[] { p[0], p[1], p[2], "Neither" } });
            }
            case 70:
            {
                string w = words[random.Next(words.Length)];
                string[] eligible = words.Where(v => v != w && v.Intersect(w).Any()).ToArray();
                string v = eligible[random.Next(eligible.Length)];
                string answer = new(w.Intersect(v).OrderBy(c => c).ToArray());
                return new($"Which letters appear in both {w} and {v}? Write each shared letter once, alphabetically without spaces.", answer, "Compare the sets of letters.", $"The shared letters are {answer}.");
            }
            case 71:
            {
                string w = words[random.Next(words.Length)];
                const string consonants = "BCDFGHJKLMNPQRSTVWXYZ";
                int shift = random.Next(1, consonants.Length);
                string code = new(w.Select(c => consonants.Contains(c) ? consonants[(consonants.IndexOf(c) + shift) % consonants.Length] : c).ToArray());
                return new($"Decode {code}. Consonants were shifted {shift} places forward in {consonants}, wrapping around; vowels are unchanged.", w, "Reverse the consonant shift.", $"The original word is {w}.");
            }
            case 72:
            {
                string[] directions = { "N", "E", "S", "W" };
                int[] moves = Enumerable.Range(0, random.Next(3,8)).Select(_ => random.Next(4)).ToArray();
                string answer = string.Concat(moves.Reverse().Select(m => directions[(m + 2) % 4]));
                return new($"A route is {string.Join(" ", moves.Select(m => directions[m]))}. Write the route back to the start, retracing the moves in reverse order. Use N,E,S,W without spaces.", answer, "Reverse order and invert directions.", $"The return route is {answer}.");
            }
            case 73:
            {
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("What does 'in hot water' mean?", "in trouble", "Think of a difficult situation.", "In hot water means in trouble.") { Choices = new[] { "in trouble", "taking a bath", "cooking dinner" } },
                    new("What does 'on the same wavelength' mean?", "thinking alike", "Think of shared understanding.", "People on the same wavelength think alike.") { Choices = new[] { "thinking alike", "swimming together", "reading a signal" } },
                    new("What does 'spill the beans' mean?", "reveal a secret", "Think of information.", "The idiom means reveal a secret.") { Choices = new[] { "reveal a secret", "cook dinner", "drop a plate" } },
                    new("What does 'under the weather' mean?", "feel unwell", "Think of health.", "The idiom means feel unwell.") { Choices = new[] { "feel unwell", "stand outside", "predict rain" } },
                    new("What does 'hit the books' mean?", "study", "Think of learning.", "The idiom means study.") { Choices = new[] { "study", "destroy books", "buy books" } },
                    new("What does 'on the fence' mean?", "undecided", "Think of a choice.", "The idiom means undecided.") { Choices = new[] { "undecided", "angry", "outside" } },
                    new("What does 'break the ice' mean in conversation?", "ease social tension", "Think of a first meeting.", "The idiom means make conversation easier.") { Choices = new[] { "ease social tension", "freeze water", "end a friendship" } },
                    new("What does 'a piece of cake' mean as an idiom?", "easy", "Think of difficulty.", "The idiom means very easy.") { Choices = new[] { "easy", "expensive", "late" } },
                    new("What does 'once in a blue moon' mean?", "very rarely", "Think of frequency.", "It means very rarely.") { Choices = new[] { "very rarely", "every day", "at noon" } },
                    new("What does 'bite the bullet' mean?", "face something difficult", "Think of resolve.", "It means face something difficult.") { Choices = new[] { "face something difficult", "eat a meal", "take a nap" } },
                    new("What does 'call it a day' mean?", "stop working for now", "Think of finishing work.", "It means stop working for now.") { Choices = new[] { "stop working for now", "name a date", "start a shift" } },
                    new("What does 'keep an eye on' mean?", "watch carefully", "Think of attention.", "It means watch carefully.") { Choices = new[] { "watch carefully", "close your eyes", "look away" } },
                    new("What does 'hit the nail on the head' mean?", "be exactly right", "Consider the clue carefully.", "Answer: be exactly right.") { Choices = new[] { "be exactly right", "repair a roof", "miss the point" } },
                    new("In a conversation, if someone says they are 'under the weather', what do they mean?", "feeling ill", "Consider the meaning.", "Answer: feeling ill.") { Choices = new[] { "feeling ill", "outside in rain", "studying clouds" } },
                    new("What does 'throw in the towel' mean in a contest?", "give up", "Think about the stated relationship.", "The idiom means concede or give up.") { Choices = new[] { "give up", "wash laundry", "start running" } },
                    new("What does 'bite the bullet' mean about an unpleasant job?", "face it with resolve", "Think about the stated relationship.", "The idiom means face something difficult.") { Choices = new[] { "face it with resolve", "eat quickly", "avoid the task" } },
                    new("What does 'jump the gun' mean in a discussion?", "act too soon", "Use the context and the stated clue.", "The idiom means start prematurely.") { Choices = new[] { "act too soon", "run faster", "wait patiently" } },
                    new("What does 'read between the lines' mean?", "infer an unstated meaning", "Use the context and the stated clue.", "The idiom means infer what is not explicit.") { Choices = new[] { "infer an unstated meaning", "skip every other line", "read aloud" } },
                    new("What does 'cut corners' mean about a project?", "omit necessary care", "Use the context and the stated clue.", "The idiom means skip proper steps.") { Choices = new[] { "omit necessary care", "draw a square", "add more detail" } },
                    new("What does 'the ball is in your court' mean in a decision?", "it is your turn to act", "Use the context and the stated clue.", "Responsibility for action passes to you.") { Choices = new[] { "it is your turn to act", "the game has ended", "the room is empty" } },
                    new("What does 'go back to the drawing board' mean?", "start planning again", "Use the context and the stated clue.", "A failed approach calls for a new plan.") { Choices = new[] { "start planning again", "hang a picture", "finish without changes" } },
                    new("What does 'out of the blue' mean?", "unexpectedly", "Use the context and the stated clue.", "The idiom describes an unexpected occurrence.") { Choices = new[] { "unexpectedly", "in a blue coat", "at sea" } },
                    new("What does 'a blessing in disguise' mean?", "an apparent problem with an unexpected benefit", "Use the context and the stated clue.", "An unwelcome event turns out beneficial.") { Choices = new[] { "an apparent problem with an unexpected benefit", "a concealed costume", "an obvious disaster" } },
                    new("What does 'see eye to eye' mean about an issue?", "agree", "Use the context and the stated clue.", "The idiom means share a view.") { Choices = new[] { "agree", "stare at a mirror", "avoid discussion" } },
                    new("What does 'get cold feet' mean before an event?", "lose courage", "Use the stated clue.", "The idiom means become apprehensive.") { Choices = new[] { "lose courage", "need socks", "walk in snow" } },
                    new("What does 'keep your chin up' mean after a setback?", "remain hopeful", "Use the stated clue.", "The idiom encourages optimism.") { Choices = new[] { "remain hopeful", "look at the ceiling", "remain silent" } },
                    new("What does 'keep something under wraps' mean?", "keep it secret", "Use the stated clue.", "The idiom means not reveal it yet.") { Choices = new[] { "keep it secret", "wrap a gift", "discard it" } },
                    new("What does 'go the extra mile' mean about an effort?", "do more than required", "Use the stated clue.", "The idiom refers to additional effort.") { Choices = new[] { "do more than required", "travel exactly one mile", "stop early" } },
                    new("What does 'in a nutshell' mean when explaining something?", "briefly", "Use the stated clue.", "The idiom means in a few words.") { Choices = new[] { "briefly", "inside a shell", "in secret" } },
                    new("What does 'call a spade a spade' mean?", "speak plainly", "Use the stated clue.", "The idiom means describe something directly.") { Choices = new[] { "speak plainly", "dig a hole", "avoid the topic" } },
                    new("What does break the ice mean at a party?", "start conversation", "Use the stated clue.", "Reduce social awkwardness.") { Choices = new[] { "start conversation", "leave early", "serve dessert" } },
                    new("What does miss the boat mean figuratively?", "lose an opportunity", "Use the stated clue.", "The chance has passed.") { Choices = new[] { "lose an opportunity", "feel cold", "change direction" } },
                    new("When asked to infer what a letter hints at, what should you do?", "infer an unstated meaning", "Use the stated clue.", "Look for implied ideas.") { Choices = new[] { "infer an unstated meaning", "skip chapters", "count sentences" } },
                    new("What does on the same page mean figuratively?", "in agreement", "Use the stated clue.", "The speakers share an understanding.") { Choices = new[] { "in agreement", "reading aloud", "turning pages" } },
                    new("What does learn the ropes mean?", "learn the basics", "Use the stated clue.", "It means learning how to do a job.") { Choices = new[] { "learn the basics", "go climbing", "end a meeting" } },
                    new("What does hit the books mean idiomatically?", "study hard", "Use the stated clue.", "It refers to serious study.") { Choices = new[] { "study hard", "damage a book", "shelve books" } },
                    new("What does under the weather mean idiomatically?", "feeling ill", "Use the stated clue.", "It describes mild illness.") { Choices = new[] { "feeling ill", "outside", "well rested" } },
                    new("What does call it a day mean?", "stop working", "Use the stated clue.", "The work ends for now.") { Choices = new[] { "stop working", "check the date", "wake up" } },
                    new("A reviewer implies a flaw without naming it. What must you do to understand the hint?", "infer an unstated meaning", "Use the stated clue.", "Look beyond the literal wording.") { Choices = new[] { "infer an unstated meaning", "skip every other line", "count sentences" } },
                    new("Two editors see eye to eye. How do they stand?", "in agreement", "Use the stated clue.", "The people share an understanding.") { Choices = new[] { "in agreement", "in the same book", "at the library" } },
                     new("What does \"keep an eye on\" mean figuratively?", "monitor", "Use the stated clue.", "Keep watching something.") { Choices = new[] { "monitor", "close your eyes", "draw an eye" } },
                    new("What does \"under the weather\" mean figuratively?", "feeling unwell", "Use the stated clue.", "The idiom means feeling ill.") { Choices = new[] { "feeling unwell", "standing in rain", "studying clouds" } },
                     new("What does \"read between the lines\" mean figuratively?", "infer an unstated meaning", "Use the stated clue.", "Infer what is implied rather than said.") { Choices = new[] { "infer an unstated meaning", "erase the text", "measure the spacing" } },
                    new("What does \"the last straw\" mean figuratively?", "final intolerable event", "Use the stated clue.", "It is the final event that exceeds tolerance.") { Choices = new[] { "final intolerable event", "a farm tool", "a drinking tube" } },
                     new("What does \"cross that bridge when you come to it\" mean figuratively?", "deal with the problem when it arises", "Use the stated clue.", "It means postponing a worry until it becomes relevant.") { Choices = new[] { "deal with the problem when it arises", "cross a river", "build a bridge" } },
                    new("What does \"a silver lining\" mean figuratively?", "a hopeful aspect of a bad situation", "Use the stated clue.", "It suggests something positive amid difficulty.") { Choices = new[] { "a hopeful aspect of a bad situation", "a metal coating", "a torn garment" } },
                     new("What does \"keep an ear to the ground\" mean figuratively?", "stay alert to developments", "Use the stated clue.", "The expression suggests paying attention to news or changes.") { Choices = new[] { "stay alert to developments", "lie down", "listen to soil" } },
                    new("What does \"move the goalposts\" mean figuratively?", "change the criteria unfairly", "Use the stated clue.", "It refers to changing the requirements after work has begun.") { Choices = new[] { "change the criteria unfairly", "play football", "build a fence" } },
                    new("What does keep something at bay mean?", "hold it off", "Use the stated clue.", "Keep it at a distance.") { Choices = new[] { "hold it off", "sail away", "bring it closer" } },
                    new("What does go back to square one mean?", "start over", "Use the stated clue.", "Return to the beginning.") { Choices = new[] { "start over", "finish", "take a walk" } },
                    new("What does move the goalposts mean?", "change the rules unfairly", "The original target shifts.", "The standard changes after work begins.") { Choices = new[] { "change the rules unfairly", "end a match", "keep a promise" } },
                    new("What does read between the lines mean?", "infer unstated meaning", "Think of hints.", "Context can imply more than the words say.") { Choices = new[] { "infer unstated meaning", "read aloud", "skip paragraphs" } },
                    new("What does keep your ear to the ground mean?", "stay alert for news", "Listen for developments.", "It means paying attention to new information.") { Choices = new[] { "stay alert for news", "take a nap", "ignore updates" } },
                    new("What does a drop in the ocean mean?", "a very small amount", "Compare scales.", "One drop is tiny beside an ocean.") { Choices = new[] { "a very small amount", "a huge cost", "bad weather" } },
                    new("What does throw in the towel mean figuratively?", "admit defeat", "Apply the stated clue.", "It means to stop trying.") { Choices = new[] { "admit defeat", "wash a towel", "fold clothes" } },
                    new("What does have an ace up your sleeve mean figuratively?", "have a hidden advantage", "Apply the stated clue.", "An undisclosed advantage.") { Choices = new[] { "have a hidden advantage", "wear a shirt", "shuffle cards" } },
                    new("What does take it with a grain of salt mean figuratively?", "treat it with skepticism", "Apply the stated clue.", "Do not accept a claim unquestioningly.") { Choices = new[] { "treat it with skepticism", "add seasoning", "cook slowly" } },
                    new("What does get the ball rolling mean figuratively?", "begin an activity", "Apply the stated clue.", "It means to start a process.") { Choices = new[] { "begin an activity", "play football", "stop working" } },
                    new("What does cut to the chase mean?", "get to the point", "Skip preliminaries.", "Move to the central issue.") { Choices = new[] { "get to the point", "start running", "cancel a show" } },
                    new("What does read the room mean figuratively?", "gauge the mood", "Observe the audience.", "It means noticing how others feel.") { Choices = new[] { "gauge the mood", "recite a map", "measure space" } },
                    new("What does get cold feet mean before a performance?", "lose confidence", "Think nerves.", "Doubt takes over.") { Choices = new[] { "lose confidence", "change socks", "sing louder" } },
                    new("What does learn the ropes mean at a new job?", "learn the basics", "Understand procedures.", "It means becoming familiar with the work.") { Choices = new[] { "learn the basics", "tie knots", "resign" } },
                    new("What does to spill the beans about a surprise mean?", "reveal a secret", "Tell too much.", "The secret gets out.") { Choices = new[] { "reveal a secret", "cook lunch", "make a plan" } },
                    new("What does to call it a day after work mean?", "stop working", "Time to rest.", "The workday ends.") { Choices = new[] { "stop working", "set an alarm", "ask the date" } },
            
                    new("What does 'break the ice' mean?", "make people more comfortable", "Think of easing an awkward beginning.", "The idiom means to make a social situation more comfortable.") { Choices = new[] { "make people more comfortable", "damage frozen water", "leave immediately" } },
                    new("What does 'burn the midnight oil' mean?", "work late into the night", "Think of staying awake to finish work.", "The idiom means to work late into the night.") { Choices = new[] { "work late into the night", "set a fire", "sleep early" } },
                    new("What does 'piece of cake' mean?", "very easy", "Think of difficulty.", "The idiom means something is very easy.") { Choices = new[] { "very easy", "very expensive", "unfinished" } },
                    new("What does 'on the same page' mean?", "in agreement", "Think of shared understanding.", "The idiom means sharing an understanding or agreement.") { Choices = new[] { "in agreement", "reading silently", "standing nearby" } },
                    new("What does 'let the cat out of the bag' mean?", "reveal a secret", "Think of a hidden surprise being spoiled.", "The idiom means to reveal a secret.") { Choices = new[] { "reveal a secret", "buy a pet", "open a sack" } },
                    new("What does 'face the music' mean?", "accept the consequences", "Think of taking responsibility.", "The idiom means to accept the consequences of an action.") { Choices = new[] { "accept the consequences", "play an instrument", "turn toward a band" } },
                    new("What does 'break the ice' mean?", "start a conversation", "Think of easing tension.", "The idiom means to start a conversation in an awkward setting.") { Choices = new[] { "start a conversation", "freeze water", "end a meeting" } },
                    new("What does 'hit the nail on the head' mean?", "say exactly the right thing", "Think of accuracy.", "The idiom means to say exactly the right thing.") { Choices = new[] { "say exactly the right thing", "miss the target", "build a house" } },
                    new("What does 'under the weather' mean?", "feeling unwell", "Think of health.", "The idiom means feeling unwell.") { Choices = new[] { "feeling unwell", "very hungry", "feeling cheerful" } },
                    new("What does 'cost an arm and a leg' mean?", "be very expensive", "Think of a high price.", "The idiom means to be very expensive.") { Choices = new[] { "be very expensive", "be very cheap", "take a long time" } },
                    new("What does 'on thin ice' mean?", "in a risky situation", "Think of a dangerous position.", "On thin ice means in a risky situation.") { Choices = new[] { "in a risky situation", "skating quickly", "feeling cold" } },
                    new("What does 'a blessing in disguise' mean?", "a hidden benefit", "Think of a good result you did not expect.", "A blessing in disguise is an unexpected benefit.") { Choices = new[] { "a hidden benefit", "a costume party", "a quick meal" } },
                    new("What does 'hit the books' mean?", "study hard", "Think of opening a textbook.", "Hit the books means study hard.") { Choices = new[] { "study hard", "close a shop", "start a fight" } },
                    new("What does 'spill the beans' mean?", "reveal a secret", "Think of sharing hidden information.", "Spill the beans means reveal a secret.") { Choices = new[] { "reveal a secret", "cook dinner", "lose money" } },
                    new("What does 'break the ice' mean?", "start a conversation", "Think of making people comfortable.", "Break the ice means start a conversation.") { Choices = new[] { "start a conversation", "freeze water", "leave a room", "cancel a plan" } },
                    new("What does 'once in a blue moon' mean?", "very rarely", "Think of something uncommon.", "Once in a blue moon means very rarely.") { Choices = new[] { "very rarely", "every night", "very loudly", "immediately" } },
                    new("What does 'under the weather' mean?", "unwell", "Think of feeling ill.", "Under the weather means feeling unwell.") { Choices = new[] { "unwell", "outdoors", "cheerful" } },
                    new("What does 'raining cats and dogs' mean?", "raining heavily", "Think of a strong downpour.", "Raining cats and dogs means raining very heavily.") { Choices = new[] { "raining heavily", "raining lightly", "a pet show" } },
                    new("What does 'hit the sack' mean?", "go to bed", "Think of sleep.", "Hit the sack means go to bed.") { Choices = new[] { "go to bed", "wake up", "eat lunch", "leave work" } },
                    new("What does 'break a leg' mean?", "good luck", "Think of wishing success.", "Break a leg means good luck.") { Choices = new[] { "good luck", "injure yourself", "hurry up", "stay calm" } },
                    new("What does 'piece of cake' mean?", "easy task", "Think of something simple.", "Piece of cake means an easy task.") { Choices = new[] { "easy task", "sweet snack", "large slice", "difficult test" } },
                    new("What does 'when pigs fly' mean?", "never", "Think of something that will not happen.", "When pigs fly means never.") { Choices = new[] { "never", "often", "always", "tomorrow" } },
                    new("What does 'burn the midnight oil' mean?", "work late", "Think of studying late at night.", "Burning the midnight oil means working or studying late.") { Choices = new[] { "work late", "cook dinner", "sleep early" } },
                    new("What does 'bite the bullet' mean?", "endure something difficult", "Think of facing a hard task.", "Biting the bullet means enduring something difficult.") { Choices = new[] { "endure something difficult", "eat quickly", "run away" } },
                    new("What does 'throw in the towel' mean?", "admit defeat", "Think of ending a struggle.", "Throwing in the towel means admitting defeat.") { Choices = new[] { "admit defeat", "dry off", "start again" } },
                    new("What does 'bite off more than you can chew' mean?", "take on too much", "Think of an oversized task.", "It means taking on more than you can manage.") { Choices = new[] { "take on too much", "eat quickly", "refuse food" } }
                }));
            }
            case 74:
            {
                string[] p = words.OrderBy(_ => random.Next()).Take(2).ToArray();
                string answer = $"A red {p[0]} token";
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"A rule claims every {p[0]} token is blue. Which observation disproves it?", answer, "Find a token of the specified kind that is not blue.", $"{answer} is a counterexample.") { Choices = new[] { answer, $"A blue {p[0]} token", $"A red {p[1]} token", $"A blue {p[1]} token" } });
            }
            case 75:
            {
                string[] eligible = words.Where(w => w.Distinct().Count() < w.Length).ToArray();
                string w = eligible[random.Next(eligible.Length)];
                string answer = new(w.GroupBy(c => c).Where(g => g.Count() > 1).Select(g => g.Key).OrderBy(c => c).ToArray());
                return new($"Which letters occur more than once in {w}? Write each repeated letter once, alphabetically without spaces.", answer, "Count the occurrences of each letter.", $"The repeated letters are {answer}.");
            }
            case 76:
            {
                string w = words[random.Next(words.Length)];
                int shift = random.Next(1, w.Length);
                string code = w[shift..] + w[..shift];
                return new($"Decode {code}. The original word was rotated left {shift} letters, moving front letters to the end.", w, "Move that many final letters back to the front.", $"Rotating back gives {w}.");
            }
            case 77:
            {
                string[] tiles = VisualSymbols.ToArray();
                random.Shuffle(tiles.AsSpan());
                int r = random.Next(3), c = random.Next(3);
                string grid = string.Join("\n", Enumerable.Range(0,3).Select(row => string.Join("  ", tiles.Skip(row * 3).Take(3))));
                string answer = tiles[c * 3 + r];
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Transpose the grid (rows become columns). Which symbol is then in row {r + 1}, column {c + 1}?\n{grid}", answer, "Find the original cell with swapped indices.", $"The symbol is {answer}.") { Choices = tiles.Where(t => t != answer).Take(3).Append(answer).ToArray() });
            }
            case 78:
            {
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Plural of 'analysis'?", "analyses", "The ending changes from -is to -es.", "Analysis becomes analyses.") { Choices = new[] { "analyses", "analysises", "analysis" } },
                    new("Plural of 'hypothesis'?", "hypotheses", "The ending changes from -is to -es.", "Hypothesis becomes hypotheses.") { Choices = new[] { "hypotheses", "hypothesises", "hypothesis" } },
                    new("Plural of goose?", "geese", "The vowel changes.", "Goose becomes geese.") { Choices = new[] { "geese", "gooses", "goose" } },
                    new("Plural of mouse (animal)?", "mice", "The vowel changes.", "Mouse becomes mice.") { Choices = new[] { "mice", "mouses", "mouse" } },
                    new("Plural of child?", "children", "An irregular ending.", "Child becomes children.") { Choices = new[] { "children", "childs", "childes" } },
                    new("Plural of tooth?", "teeth", "The vowel changes.", "Tooth becomes teeth.") { Choices = new[] { "teeth", "tooths", "toothes" } },
                    new("Plural of foot (body part)?", "feet", "The vowel changes.", "Foot becomes feet.") { Choices = new[] { "feet", "foots", "foot" } },
                    new("Plural of ox?", "oxen", "An irregular ending.", "Ox becomes oxen.") { Choices = new[] { "oxen", "oxes", "ox" } },
                    new("Plural of man?", "men", "The vowel changes.", "Man becomes men.") { Choices = new[] { "men", "mans", "man" } },
                    new("Plural of woman?", "women", "The vowel changes.", "Woman becomes women.") { Choices = new[] { "women", "womans", "woman" } },
                    new("Plural of deer?", "deer", "The plural stays the same.", "Deer has an unchanged plural.") { Choices = new[] { "deer", "deers", "deeres" } },
                    new("Plural of sheep?", "sheep", "The plural stays the same.", "Sheep has an unchanged plural.") { Choices = new[] { "sheep", "sheeps", "sheepen" } },

                    new("Give the standard irregular plural for a single louse.", "lice", "Consider the meaning.", "Answer: lice.") { Choices = new[] { "lice", "louses", "louse" } },
                    new("Give the standard irregular plural of an individual gaming die.", "dice", "Consider the meaning.", "Answer: dice.") { Choices = new[] { "dice", "dies", "die" } },
                    new("Give the irregular plural of a single bacterium.", "bacteria", "Think about the stated relationship.", "The Latin-derived plural is bacteria.") { Choices = new[] { "bacteria", "bacteriums", "bacterium" } },
                    new("Give the standard plural of a single criterion.", "criteria", "Think about the stated relationship.", "The Greek-derived plural is criteria.") { Choices = new[] { "criteria", "criterions", "criterion" } },
                    new("Give the classical plural of a single phenomenon.", "phenomena", "Use the context and the stated clue.", "The Greek-derived plural is phenomena.") { Choices = new[] { "phenomena", "phenomenons", "phenomenas" } },
                    new("Give the standard scientific plural of a single genus.", "genera", "Use the context and the stated clue.", "The Latin plural is genera.") { Choices = new[] { "genera", "genuses", "genus" } },
                    new("Give the standard plural of a single analysis.", "analyses", "Use the context and the stated clue.", "The ending changes from -sis to -ses.") { Choices = new[] { "analyses", "analysises", "analysis" } },
                    new("Give the standard plural of a single diagnosis.", "diagnoses", "Use the context and the stated clue.", "Diagnosis becomes diagnoses.") { Choices = new[] { "diagnoses", "diagnosises", "diagnosis" } },
                    new("Give the classical plural of a single datum.", "data", "Use the context and the stated clue.", "Datum becomes data in the classical plural.") { Choices = new[] { "data", "datums", "datum" } },
                    new("Give the classical plural of a single nucleus.", "nuclei", "Use the context and the stated clue.", "Nucleus takes the Latin-derived plural nuclei.") { Choices = new[] { "nuclei", "nucleuses", "nucleus" } },
                    new("Give the standard plural of a single parenthesis.", "parentheses", "Use the context and the stated clue.", "Parenthesis becomes parentheses.") { Choices = new[] { "parentheses", "parenthesises", "parenthesis" } },
                    new("Give the classical plural of a single alumnus.", "alumni", "Use the context and the stated clue.", "Alumnus takes the Latin plural alumni.") { Choices = new[] { "alumni", "alumnuses", "alumnus" } },
                    new("Give the classical plural of a single radius.", "radii", "Use the stated clue.", "Radius takes the Latin plural radii.") { Choices = new[] { "radii", "radies", "radius" } },
                    new("Give the standard plural of a single thesis.", "theses", "Use the stated clue.", "Thesis becomes theses.") { Choices = new[] { "theses", "thesises", "thesis" } },
                    new("Give the classical plural of a single appendix.", "appendices", "Use the stated clue.", "Appendix takes the classical plural appendices.") { Choices = new[] { "appendices", "appendix", "appendicess" } },
                    new("Give the classical plural of a single vertebra.", "vertebrae", "Use the stated clue.", "Vertebra takes the Latin plural vertebrae.") { Choices = new[] { "vertebrae", "vertebra", "vertebraes" } },
                    new("Give the traditional Greek-derived plural of a single crisis.", "crises", "Use the stated clue.", "Crisis becomes crises.") { Choices = new[] { "crises", "crisises", "crisies" } },
                    new("Give the classical plural of vertebra.", "vertebrae", "Use the stated clue.", "The Latin ending changes to ae.") { Choices = new[] { "vertebrae", "vertebri", "vertebrum" } },
                    new("Give the classical plural of bacterium.", "bacteria", "Use the stated clue.", "The neuter plural ends in a.") { Choices = new[] { "bacteria", "bacterii", "bacteriae" } },
                    new("Give the classical Latin plural of a single cactus.", "cacti", "Use the stated clue.", "The classical Latin plural is cacti.") { Choices = new[] { "cacti", "cactuses", "cactusses" } },
                    new("Give the traditional Latin plural of alumnus.", "alumni", "Use the stated clue.", "The masculine plural ends in i.") { Choices = new[] { "alumni", "alumnae", "alumnum" } },
                    new("Give the classical plural of larva.", "larvae", "Use the stated clue.", "The Latin plural ends in ae.") { Choices = new[] { "larvae", "larvi", "larvum" } },
                    new("Give the classical plural of stratum.", "strata", "Use the stated clue.", "The neuter plural ends in a.") { Choices = new[] { "strata", "strati", "stratae" } },
                    new("Give the Latin plural of alumna.", "alumnae", "Use the stated clue.", "The feminine plural ends in ae.") { Choices = new[] { "alumnae", "alumni", "alumnum" } },
                    new("Give the Latin plural of addendum.", "addenda", "Use the stated clue.", "The neuter plural ends in a.") { Choices = new[] { "addenda", "addendi", "addendae" } },
                    new("Give the classical plural of criterion.", "criteria", "Use the stated clue.", "The Greek plural ends in a.") { Choices = new[] { "criteria", "criterii", "criteriae" } },
                    new("Give the usual plural of phenomenon.", "phenomena", "Use the stated clue.", "The Greek plural ends in a.") { Choices = new[] { "phenomena", "phenomenons", "phenomenae" } },
                    new("Give the plural of bookshelf.", "bookshelves", "Use the stated clue.", "The final f changes to ves.") { Choices = new[] { "bookshelves", "bookshelfs", "bookshelfes" } },
                     new("Give the plural of synthesis.", "syntheses", "Use the stated clue.", "The final -is becomes -es.") { Choices = new[] { "syntheses", "synthesises", "synthesis" } },
                    new("Give the plural of axis (a reference line).", "axes", "Use the stated clue.", "Axis becomes axes in the plural.") { Choices = new[] { "axes", "axises", "axis" } },
                     new("Give the plural of ox.", "oxen", "Use the stated clue.", "Ox has the irregular plural oxen.") { Choices = new[] { "oxen", "oxes", "oxs" } },
                    new("Give the plural of louse.", "lice", "Use the stated clue.", "Louse changes its vowel in the plural.") { Choices = new[] { "lice", "louses", "lousees" } },
                     new("Give the plural of appendix in the sense of a book supplement; use the Latin-derived plural.", "appendices", "Use the stated clue.", "Appendices is the Latin-derived plural.") { Choices = new[] { "appendices", "appendixs", "appendice" } },
                    new("Give the plural of larva.", "larvae", "Use the stated clue.", "Larvae is the conventional plural.") { Choices = new[] { "larvae", "larvas", "larvaes" } },
                     new("Give the Latin-derived plural of stratum.", "strata", "Use the stated clue.", "Stratum has the plural strata.") { Choices = new[] { "strata", "stratums", "stratae" } },
                    new("Give the Greek-derived plural of analysis.", "analyses", "Use the stated clue.", "Analysis becomes analyses.") { Choices = new[] { "analyses", "analysises", "analysi" } },
                    new("Give the classical plural of automaton.", "automata", "Use the stated clue.", "The Greek plural ends in a.") { Choices = new[] { "automata", "automati", "automatae" } },
                    new("Give the Latin plural of lacuna.", "lacunae", "Use the stated clue.", "The ending changes to ae.") { Choices = new[] { "lacunae", "lacuni", "lacunum" } },
                    new("Plural of passerby?", "passersby", "Pluralize the person.", "Add s to passer.") { Choices = new[] { "passersby", "passerbys", "passersbys" } },
                    new("Plural of manservant?", "menservants", "Both parts change.", "Man becomes men and servant becomes servants.") { Choices = new[] { "menservants", "manservantes", "menservant" } },
                    new("Plural of daughter-in-law?", "daughters-in-law", "Pluralize the main noun.", "Daughter takes the s.") { Choices = new[] { "daughters-in-law", "daughter-in-laws", "daughters-in-laws" } },
                    new("Plural of jack-in-the-box?", "jack-in-the-boxes", "Treat the toy as a unit.", "Add es to box.") { Choices = new[] { "jack-in-the-boxes", "jack-in-the-boxs", "jack-in-the-boxen" } },
                    new("Give the traditional Latin plural of alga.", "algae", "Apply the stated clue.", "Alga takes the plural algae.") { Choices = new[] { "algae", "algas", "algaes" } },
                    new("Give the plural of formula using the Latin form.", "formulae", "Apply the stated clue.", "Formulae is the Latin-derived plural.") { Choices = new[] { "formulae", "formulaes", "formulies" } },
                    new("Give the plural of index using the mathematical Latin-derived form.", "indices", "Apply the stated clue.", "Index takes indices in mathematics.") { Choices = new[] { "indices", "indexs", "indicies" } },
                    new("Give the plural of oasis.", "oases", "Apply the stated clue.", "Oasis becomes oases.") { Choices = new[] { "oases", "oasises", "oasies" } },
                    new("Plural of passer-by?", "passers-by", "Pluralize the person.", "Passer takes s.") { Choices = new[] { "passers-by", "passer-bys", "passers-by's" } },
                    new("Plural of editor-in-chief?", "editors-in-chief", "Count editors.", "Only editor changes.") { Choices = new[] { "editors-in-chief", "editor-in-chiefs", "editors-in-chiefs" } },
                    new("Plural of court-martial?", "courts-martial", "Pluralize court.", "Court takes s.") { Choices = new[] { "courts-martial", "court-martials", "courts-martials" } },
                    new("Plural of runner-up?", "runners-up", "Count runners.", "Runner takes s.") { Choices = new[] { "runners-up", "runner-ups", "runners-ups" } },
                    new("Plural of passer-by in standard English?", "passers-by", "Change passer.", "Passers is plural.") { Choices = new[] { "passers-by", "passer-bys", "passers-bys" } },
                    new("Plural of stepchild?", "stepchildren", "Irregular child.", "Child becomes children.") { Choices = new[] { "stepchildren", "stepchilds", "stepschild" } },
            
                    new("Plural of 'knife'?", "knives", "Change f to ves.", "Knife becomes knives.") { Choices = new[] { "knives", "knifes", "knive" } },
                    new("Plural of person?", "people", "Use the common irregular plural.", "Person commonly becomes people.") { Choices = new[] { "people", "persons", "peoples" } },
                    new("Plural of foot?", "feet", "The vowel changes.", "Foot becomes feet.") { Choices = new[] { "feet", "foots", "feets" } },
                    new("Plural of 'leaf'?", "leaves", "Change f to ves.", "Leaf becomes leaves.") { Choices = new[] { "leaves", "leafs", "leafes" } },
                    new("Plural of loaf?", "loaves", "Change the ending for a f sound.", "Loaf becomes loaves.") { Choices = new[] { "loaves", "loafs", "loafes" } },
                    new("Plural of calf?", "calves", "Change the ending for a f sound.", "Calf becomes calves.") { Choices = new[] { "calves", "calfs", "calfes" } },
                    new("Plural of mouse?", "mice", "The vowel changes.", "Mouse becomes mice.") { Choices = new[] { "mice", "mouses", "mices" } },
                    new("Plural of 'child'?", "children", "Add a syllable and change the vowel.", "Child becomes children.") { Choices = new[] { "children", "childs", "childes" } },
                    new("Plural of 'goose'?", "geese", "The vowel changes.", "Goose becomes geese.") { Choices = new[] { "geese", "gooses", "geeses" } },
                    new("Plural of 'tooth'?", "teeth", "The vowel changes.", "Tooth becomes teeth.") { Choices = new[] { "teeth", "tooths", "teethes" } },
                    new("Plural of 'mouse'?", "mice", "The vowel changes.", "Mouse becomes mice.") { Choices = new[] { "mice", "mouses", "mices" } },
                    new("Plural of 'woman'?", "women", "The vowel changes.", "Woman becomes women.") { Choices = new[] { "women", "womans", "womens" } },
                    new("Plural of 'child'?", "children", "An irregular ending.", "Child becomes children.") { Choices = new[] { "children", "childs", "childrens" } },
                    new("Plural of 'tooth'?", "teeth", "The vowel changes.", "Tooth becomes teeth.") { Choices = new[] { "teeth", "tooths", "teethes" } },
                    new("Plural of 'ox'?", "oxen", "An old irregular ending.", "Ox becomes oxen.") { Choices = new[] { "oxen", "oxes", "oxs" } },
                    new("Plural of 'crisis'?", "crises", "The final -is changes to -es.", "Crisis becomes crises.") { Choices = new[] { "crises", "crisiss", "crisis" } },
                    new("Plural of 'phenomenon'?", "phenomena", "A Greek-derived irregular ending.", "Phenomenon becomes phenomena.") { Choices = new[] { "phenomena", "phenomenons", "phenomenas" } },
                    new("Plural of 'criterion'?", "criteria", "A Greek-derived irregular ending.", "Criterion becomes criteria.") { Choices = new[] { "criteria", "criterions", "criterias" } },
                    new("Plural of 'vertex'?", "vertices", "A classical plural ending.", "Vertex becomes vertices.") { Choices = new[] { "vertices", "vertexes", "verticies", "vertex" } },
                    new("Plural of 'matrix'?", "matrices", "The ending changes from -ix to -ices.", "Matrix becomes matrices.") { Choices = new[] { "matrices", "matrixes", "matricies", "matrix" } },
                    new("Plural of 'cactus'?", "cacti", "A Latin plural ending.", "Cactus becomes cacti.") { Choices = new[] { "cacti", "cactuses", "cactus", "cacties" } },
                    new("Plural of 'fungus'?", "fungi", "A Latin plural ending.", "Fungus becomes fungi.") { Choices = new[] { "fungi", "funguses", "fungus", "fungies" } },
                    new("Plural of 'stimulus'?", "stimuli", "A Latin plural ending.", "Stimulus becomes stimuli.") { Choices = new[] { "stimuli", "stimuluses", "stimulus" } },
                    new("Plural of 'louse'?", "lice", "The vowel changes and the ending drops.", "Louse becomes lice.") { Choices = new[] { "lice", "louses", "louse" } },
                    new("Plural of 'datum'?", "data", "A Latin plural ending changes -um to -a.", "Datum becomes data.") { Choices = new[] { "data", "datums", "datum" } },
                    new("Plural of 'alumnus'?", "alumni", "A Latin plural ending changes -us to -i.", "Alumnus becomes alumni.") { Choices = new[] { "alumni", "alumnuses", "alumnae" } }
                }));
            }
            case 79:
            {
                string[] p = words.OrderBy(_ => random.Next()).Take(2).ToArray();
                string answer = random.Next(2) == 0 ? "Active" : "Inactive";
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Code {p[0]} is active if and only if {p[1]} is active. {p[1]} is {answer.ToLowerInvariant()}. What is the state of {p[0]}?", answer, "Equivalence works both ways.", $"The states match: {answer}.") { Choices = new[] { "Active", "Inactive", "Cannot determine" } });
            }
            case 80:
            {
                string[] picked = words.GroupBy(w => w.Length).OrderBy(_ => random.Next()).Take(4).Select(g => g.ElementAt(random.Next(g.Count()))).ToArray();
                string answer = picked.MaxBy(w => w.Length)!;
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Which of these words has the most letters: {string.Join(", ", picked)}?", answer, "Compare lengths.", $"{answer} has {answer.Length} letters.") { Choices = picked });
            }
            case 81:
            {
                string w = words[random.Next(words.Length)];
                string code = string.Join(" ", w.Select(c => Convert.ToString(c - 'A', 2).PadLeft(5, '0')));
                return new($"Decode the five-bit groups using 00000=A, 00001=B, …, 11001=Z: {code}.", w, "Read the binary weights 16,8,4,2,1.", $"The letters spell {w}.");
            }
            case 82:
            {
                int r = random.Next(1,5), c = random.Next(1,5);
                string answer = $"{r + 1},{c}";
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Rows increase downward, columns increase rightward. Which cell is directly below ({r},{c})?", answer, "Keep the column; increase the row.", $"The cell below is {answer}.") { Choices = new[] { answer, $"{r},{c + 1}", $"{r - 1},{c}", $"{r},{c - 1}" } });
            }
            case 83:
            {
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Expand 'daren't'.", "dare not", "Expand the contraction fully.", "Daren't means dare not.") { Choices = new[] { "dare not", "dared not", "dare never" } },
                    new("Expand 'oughtn't'.", "ought not", "Expand the contraction fully.", "Oughtn't means ought not.") { Choices = new[] { "ought not", "owned not", "ought never" } },
                    new("Expand 'can't'.", "cannot", "Think of ability and negation.", "Can't expands to cannot.") { Choices = new[] { "cannot", "can now", "can it" } },
                    new("Expand 'they're'.", "they are", "Subject and verb.", "They're expands to they are.") { Choices = new[] { "they are", "they were", "they have" } },
                    new("Expand 'we've'.", "we have", "Think of the perfect tense.", "We've expands to we have.") { Choices = new[] { "we have", "we are", "we will" } },
                    new("Expand 'didn't'.", "did not", "Think of past negation.", "Didn't expands to did not.") { Choices = new[] { "did not", "does not", "do not" } },
                    new("Expand 'isn't'.", "is not", "Think of negation.", "Isn't expands to is not.") { Choices = new[] { "is not", "was not", "are not" } },
                    new("Expand 'I'll'.", "I will", "Think of future action.", "I'll expands to I will.") { Choices = new[] { "I will", "I am", "I have" } },
                    new("Expand 'won't'.", "will not", "Think of future negation.", "Won't expands to will not.") { Choices = new[] { "will not", "would not", "want not" } },
                    new("Expand 'she's' in 'she's running'.", "she is", "Think of the progressive tense.", "She's running means she is running.") { Choices = new[] { "she is", "she has", "she was" } },
                    new("Expand 'couldn't'.", "could not", "Think of ability and negation.", "Couldn't means could not.") { Choices = new[] { "could not", "can not", "could now" } },
                    new("Expand 'we'll'.", "we will", "Think of future action.", "We'll means we will.") { Choices = new[] { "we will", "we are", "we have" } },
                    new("Expand 'weren't'.", "were not", "Consider the clue carefully.", "Answer: were not.") { Choices = new[] { "were not", "was not", "will not" } },
                    new("Expand 'you'll'.", "you will", "Consider the clue carefully.", "Answer: you will.") { Choices = new[] { "you will", "you are", "you have" } },
                    new("Expand 'mightn't'.", "might not", "Think about the stated relationship.", "The contraction combines might and not.") { Choices = new[] { "might not", "might have", "might be" } },
                    new("Expand 'it'll'.", "it will", "Think about the stated relationship.", "The contraction combines it and will.") { Choices = new[] { "it will", "it was", "it had" } },
                    new("Expand 'haven't'.", "have not", "Use the context and the stated clue.", "The contraction combines have and not.") { Choices = new[] { "have not", "had not", "has not" } },
                    new("Expand 'hasn't'.", "has not", "Use the context and the stated clue.", "The contraction combines has and not.") { Choices = new[] { "has not", "had not", "have not" } },
                    new("Expand 'hadn't'.", "had not", "Use the context and the stated clue.", "The contraction combines had and not.") { Choices = new[] { "had not", "has not", "have not" } },
                    new("Expand 'shouldn't'.", "should not", "Use the context and the stated clue.", "The contraction combines should and not.") { Choices = new[] { "should not", "shall not", "should have" } },
                    new("Expand 'mustn't'.", "must not", "Use the context and the stated clue.", "The contraction combines must and not.") { Choices = new[] { "must not", "might not", "must have" } },
                    new("Expand 'I'm'.", "I am", "Use the context and the stated clue.", "The contraction combines I and am.") { Choices = new[] { "I am", "I have", "I will" } },
                    new("Expand 'you're'.", "you are", "Use the context and the stated clue.", "The contraction combines you and are.") { Choices = new[] { "you are", "you were", "you have" } },
                    new("Expand 'we'd' in 'we'd already eaten'.", "we had", "Use the context and the stated clue.", "The past perfect uses had.") { Choices = new[] { "we had", "we would", "we did" } },
                    new("Expand 'doesn't'.", "does not", "Use the stated clue.", "Doesn't combines does and not.") { Choices = new[] { "does not", "did not", "do not" } },
                    new("Expand 'aren't'.", "are not", "Use the stated clue.", "Aren't combines are and not.") { Choices = new[] { "are not", "were not", "is not" } },
                    new("Expand 'wasn't'.", "was not", "Use the stated clue.", "Wasn't combines was and not.") { Choices = new[] { "was not", "were not", "is not" } },
                    new("Expand 'you've'.", "you have", "Use the stated clue.", "You've combines you and have.") { Choices = new[] { "you have", "you had", "you will" } },
                    new("Expand 'I'd' when it means a conditional intention rather than past possession.", "I would", "Use the stated clue.", "I'd can mean I would in conditional statements.") { Choices = new[] { "I would", "I had", "I am" } },
                    new("Expand 'they'll'.", "they will", "Use the stated clue.", "They'll combines they and will.") { Choices = new[] { "they will", "they shall", "they are" } },
                    new("Expand she’d in she’d already gone.", "she had", "Use the stated clue.", "A past participle follows had.") { Choices = new[] { "she had", "she would", "she did" } },
                    new("Expand we’re in we’re ready.", "we are", "Use the stated clue.", "The contraction represents are.") { Choices = new[] { "we are", "we were", "we will" } },
                    new("Expand you’ve in you’ve finished.", "you have", "Use the stated clue.", "Finished follows have.") { Choices = new[] { "you have", "you are", "you had" } },
                    new("Expand it’ll in it’ll rain.", "it will", "Use the stated clue.", "Will marks the prediction.") { Choices = new[] { "it will", "it has", "it is" } },
                    new("Expand we’d in we’d already written it.", "we had", "Use the stated clue.", "Written follows had.") { Choices = new[] { "we had", "we would", "we did" } },
                    new("Expand who’ll in who’ll go first?", "who will", "Use the stated clue.", "Will expresses the future.") { Choices = new[] { "who will", "who has", "who is" } },
                    new("Expand she'd in she'd already flown.", "she had", "Use the stated clue.", "A past participle follows had.") { Choices = new[] { "she had", "she would", "she did" } },
                    new("Expand they'll in they'll arrive soon.", "they will", "Use the stated clue.", "The future uses will.") { Choices = new[] { "they will", "they have", "they are" } },
                    new("Expand \"you've finished\".", "you have finished", "Use the stated clue.", "The contraction stands for you have.") { Choices = new[] { "you have finished", "you were finished", "you will finish" } },
                    new("Expand \"we're ready\".", "we are ready", "Use the stated clue.", "The contraction stands for we are.") { Choices = new[] { "we are ready", "we were ready", "we have ready" } },
                     new("Expand \"they'll arrive\".", "they will arrive", "Use the stated clue.", "They will contracts to they’ll.") { Choices = new[] { "they will arrive", "they have arrived", "they are arriving" } },
                    new("Expand \"I'm listening\".", "I am listening", "Use the stated clue.", "I am contracts to I’m.") { Choices = new[] { "I am listening", "I was listening", "I will listen" } },
                     new("Expand \"we're leaving\".", "we are leaving", "Use the stated clue.", "We’re contracts we are.") { Choices = new[] { "we are leaving", "we were leaving", "we will leave" } },
                    new("Expand \"she'll sing\".", "she will sing", "Use the stated clue.", "She’ll contracts she will.") { Choices = new[] { "she will sing", "she has sung", "she is singing" } },
                     new("Expand \"you've seen it\".", "you have seen it", "Use the stated clue.", "You’ve contracts you have.") { Choices = new[] { "you have seen it", "you are seen it", "you will seen it" } },
                    new("Expand \"it'd have helped\".", "it would have helped", "Use the stated clue.", "Before have helped, it’d means it would.") { Choices = new[] { "it would have helped", "it had have helped", "it will have helped" } },
                     new("Expand \"we'd been waiting\".", "we had been waiting", "Use the stated clue.", "We’d before been expands to we had.") { Choices = new[] { "we had been waiting", "we would been waiting", "we did been waiting" } },
                    new("Expand \"she'll understand\".", "she will understand", "Use the stated clue.", "She’ll is she will.") { Choices = new[] { "she will understand", "she shall have understood", "she had understand" } },
                    new("Expand he’d in he’d rather stay.", "he would", "Use the stated clue.", "Would rather expresses preference.") { Choices = new[] { "he would", "he had", "he did" } },
                    new("Expand it’s in it’s been repaired.", "it has", "Use the stated clue.", "Been follows has.") { Choices = new[] { "it has", "it is", "it was" } },
                    new("Expand who’ve.", "who have", "The ending is an auxiliary.", "The contraction combines who and have.") { Choices = new[] { "who have", "who of", "who are" } },
                    new("Expand should’ve.", "should have", "Auxiliary verb.", "The ending stands for have.") { Choices = new[] { "should have", "should of", "should not" } },
                    new("Expand how’ve in how’ve you been?", "how have", "An auxiliary verb.", "The ending stands for have.") { Choices = new[] { "how have", "how of", "how will" } },
                    new("Expand what’ll in what’ll happen next?", "what will", "A future question.", "Here the ending means will.") { Choices = new[] { "what will", "what is", "what has" } },
                    new("Expand I’d in I’d like a cup of tea.", "I would", "Apply the stated clue.", "The verb like follows would here.") { Choices = new[] { "I would", "I had", "I did" } },
                    new("Expand you’d in you’d already finished.", "you had", "Apply the stated clue.", "Had combines with the past participle finished.") { Choices = new[] { "you had", "you would", "you did" } },
                    new("Expand there’s in there’s a notebook on the shelf.", "there is", "Apply the stated clue.", "There is introduces the singular notebook.") { Choices = new[] { "there is", "there has", "there was" } },
                    new("Expand let’s in let’s begin.", "let us", "Apply the stated clue.", "Let’s contracts let us.") { Choices = new[] { "let us", "let is", "let has" } },
                    new("Expand who’ll in who’ll lead?", "who will", "Future tense.", "The ending means will.") { Choices = new[] { "who will", "who all", "who has" } },
                    new("Expand they’d in they’d gone home.", "they had", "Past perfect.", "Gone follows had.") { Choices = new[] { "they had", "they would", "they did" } },
                    new("Expand where’s in where’s my key?", "where is", "Present tense.", "It asks for location.") { Choices = new[] { "where is", "where has", "where us" } },
                    new("Expand I’d in I’d already eaten.", "I had", "Past perfect.", "Eaten uses had.") { Choices = new[] { "I had", "I would", "I did" } },
                    new("Expand who’ll in who’ll answer?", "who will", "Future.", "Will marks the future.") { Choices = new[] { "who will", "who had", "who is" } },
                    new("Expand they’ve in they’ve gone home.", "they have", "Present perfect.", "Have gone.") { Choices = new[] { "they have", "they are", "they would" } },
            
                    new("Expand 'mustn\'t'.", "must not", "Think of obligation and negation.", "Mustn\'t expands to must not.") { Choices = new[] { "must not", "must now", "might not" } },
                    new("Expand 'you\'re'.", "you are", "Subject and verb.", "You\'re expands to you are.") { Choices = new[] { "you are", "your", "you were" } },
                    new("Expand 'we\'re'.", "we are", "Subject and verb.", "We\'re expands to we are.") { Choices = new[] { "we are", "we were", "we have" } },
                    new("Expand 'hasn\'t'.", "has not", "Think of negation.", "Hasn\'t expands to has not.") { Choices = new[] { "has not", "have not", "had not" } },
                    new("Expand 'wouldn't'.", "would not", "Subject and negative auxiliary.", "Wouldn't expands to would not.") { Choices = new[] { "would not", "could not", "was not" } },
                    new("Expand 'don't'.", "do not", "Think of negation in the present.", "Don't expands to do not.") { Choices = new[] { "do not", "did not", "does not" } },
                    new("Expand 'we'd'.", "we would", "Subject and modal verb.", "We'd expands to we would or we had; here it expands to we would.") { Choices = new[] { "we would", "we had", "we did" } },
                    new("Expand 'they've'.", "they have", "Subject and auxiliary verb.", "They've expands to they have.") { Choices = new[] { "they have", "they had", "they would" } },
                    new("Expand 'would've'.", "would have", "Subject and auxiliary verb.", "Would've expands to would have.") { Choices = new[] { "would have", "would of", "would had" } },
                    new("Expand 'could've'.", "could have", "Subject and auxiliary verb.", "Could've expands to could have.") { Choices = new[] { "could have", "could of", "could had" } },
                    new("Expand 'should've'.", "should have", "Subject and auxiliary verb.", "Should've expands to should have.") { Choices = new[] { "should have", "should of", "should had" } },
                    new("Expand 'we're'.", "we are", "Subject and auxiliary verb.", "We're expands to we are.") { Choices = new[] { "we are", "we were", "we will" } },
                    new("Expand 'they've'.", "they have", "Subject and auxiliary verb.", "They've expands to they have.") { Choices = new[] { "they have", "they of", "they had" } },
                    new("Expand 'couldn't'.", "could not", "Modal verb and negation.", "Couldn't expands to could not.") { Choices = new[] { "could not", "could of", "could had" } },
                    new("Expand 'we're'.", "we are", "Subject and auxiliary verb.", "We're expands to we are.") { Choices = new[] { "we are", "we were", "we have" } },
                    new("Expand 'shouldn't'.", "should not", "Modal verb and negation.", "Shouldn't expands to should not.") { Choices = new[] { "should not", "should of", "should had" } },
                    new("Expand 'shan't'.", "shall not", "Modal verb and negation.", "Shan't expands to shall not.") { Choices = new[] { "shall not", "shall of", "should not" } },
                    new("Expand 'needn't'.", "need not", "Modal verb and negation.", "Needn't expands to need not.") { Choices = new[] { "need not", "need of", "needed not" } },
                    new("Expand 'ma'am'.", "madam", "A polite term of address.", "Ma'am is a contraction of madam.") { Choices = new[] { "madam", "mother", "miss", "mister" } },
                    new("Expand 'o'clock'.", "of the clock", "Think of telling time.", "O'clock derives from of the clock.") { Choices = new[] { "of the clock", "on the clock", "clock tower", "only clock" } },
                    new("Expand 'they’re'.", "they are", "Think of a pronoun and a verb.", "They’re is a contraction of they are.") { Choices = new[] { "they are", "their", "there", "they were" } },
                    new("Expand 'we’ve'.", "we have", "Think of a pronoun and a helping verb.", "We’ve is a contraction of we have.") { Choices = new[] { "we have", "we were", "we will", "we are" } },
                    new("Expand 'they'd' in 'they'd already left'.", "they had", "A past participle follows had.", "They'd before a past participle stands for they had.") { Choices = new[] { "they had", "they would", "they did" } },
                    new("Expand 'he'll'.", "he will", "Think of a future auxiliary.", "He'll expands to he will.") { Choices = new[] { "he will", "he would", "he had" } },
                    new("Expand 'there'll'.", "there will", "Think of there and will.", "There'll expands to there will.") { Choices = new[] { "there will", "they will", "there were" } },
                    new("Expand 'he's' in 'he's reading'.", "he is", "The helping verb needs -ing.", "He's before reading expands to he is.") { Choices = new[] { "he is", "he has", "he was" } }
                }));
            }
            case 84:
            {
                string w = words[random.Next(words.Length)];
                string answer = $"At least one {w} token is not green";
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"What is the logical negation of 'Every {w} token is green'?", answer, "One exception defeats a universal statement.", "Negating every means at least one exception.") { Choices = new[] { answer, $"No {w} tokens are green", $"Every {w} token is green", $"At least one {w} token is green" } });
            }
            case 85:
            {
                string[] eligible = words.Where(w => w.Length >= 5).ToArray();
                string w = eligible[random.Next(eligible.Length)];
                int index = random.Next(1, w.Length - 1);
                string answer = w.Remove(index, 1);
                return new($"Remove exactly letter {index + 1} from {w}, keeping the other letters in order.", answer, "Count positions from one.", $"Deleting {w[index]} gives {answer}.");
            }
            case 86:
            {
                string w = words[random.Next(words.Length)];
                string code = string.Join(" ", w.Select(c => $"{(c - 'A') / 6 + 1}{(c - 'A') % 6 + 1}"));
                return new($"Decode {code}. Write A–Z in a six-column grid, left to right; each pair is row then column, starting at 1.", w, "The first row is A–F, the second G–L.", $"The coordinates spell {w}.");
            }
            case 87:
            {
                string[] tiles = VisualSymbols.ToArray();
                random.Shuffle(tiles.AsSpan());
                string[] seq = tiles.Take(3).SelectMany(t => Enumerable.Repeat(t,3)).ToArray();
                random.Shuffle(seq.AsSpan());
                int missing = random.Next(seq.Length);
                string answer = seq[missing];
                seq[missing] = "?";
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Each of three symbols must occur exactly three times. Which fills the gap? {string.Join(" ",seq)}", answer, "Count visible occurrences.", $"{answer} appears only twice before filling the gap.") { Choices = tiles.Take(3).ToArray() });
            }
            case 88:
            {
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("Which collective noun conventionally describes peacocks?", "ostentation", "Think of a showy display.", "A group of peacocks is an ostentation.") { Choices = new[] { "ostentation", "flight", "herd", "pack" } },
                    new("Which collective noun conventionally describes rhinos?", "crash", "Think of a heavy impact.", "A group of rhinos is a crash.") { Choices = new[] { "crash", "flock", "school", "swarm" } },
                    new("Which collective noun conventionally describes wolves?", "pack", "Think of travelling together.", "Wolves form a pack.") { Choices = new[] { "pack", "flock", "shoal" } },
                    new("Which collective noun describes swimming fish?", "shoal", "Think of aquatic animals.", "Fish form a shoal.") { Choices = new[] { "shoal", "herd", "pack" } },
                    new("Which collective noun describes lions?", "pride", "Think of big cats.", "Lions form a pride.") { Choices = new[] { "pride", "flock", "shoal" } },
                    new("Which collective noun describes flying bees?", "swarm", "Think of flying insects.", "Bees form a swarm.") { Choices = new[] { "swarm", "herd", "pack" } },
                    new("Which collective noun describes cattle?", "herd", "Think of grazing animals.", "Cattle form a herd.") { Choices = new[] { "herd", "shoal", "flock" } },
                    new("Which collective noun describes birds in flight?", "flock", "Think of birds together.", "Birds form a flock.") { Choices = new[] { "flock", "herd", "shoal" } },
                    new("Which collective noun conventionally describes ships travelling together?", "fleet", "Think of vessels.", "Ships form a fleet.") { Choices = new[] { "fleet", "herd", "shoal" } },
                    new("Which collective noun conventionally describes puppies born together?", "litter", "Think of offspring.", "Puppies born together form a litter.") { Choices = new[] { "litter", "flock", "shoal" } },
                    new("Which collective noun conventionally describes a group of elephants?", "herd", "Think of large mammals.", "Elephants form a herd.") { Choices = new[] { "herd", "shoal", "fleet" } },
                    new("Which collective noun conventionally describes a group of musicians playing together?", "band", "Think of music.", "Musicians may form a band.") { Choices = new[] { "band", "shoal", "litter" } },
                    new("Which collective noun describes a group of wolves?", "pack", "Consider the clue carefully.", "Answer: pack.") { Choices = new[] { "pack", "shoal", "fleet" } },
                    new("Which collective noun describes a group of fish?", "school", "Consider the clue carefully.", "Answer: school.") { Choices = new[] { "school", "band", "herd" } },
                    new("Which collective noun conventionally describes a group of ships?", "fleet", "Think about the stated relationship.", "Ships can form a fleet.") { Choices = new[] { "fleet", "pack", "brood" } },
                    new("Which collective noun conventionally describes a group of bees?", "swarm", "Think about the stated relationship.", "Bees can form a swarm.") { Choices = new[] { "swarm", "shoal", "herd" } },
                    new("Which collective noun describes musicians singing together?", "choir", "Use the context and the stated clue.", "A choir is a group of singers.") { Choices = new[] { "choir", "fleet", "pack" } },
                    new("Which collective noun describes players performing orchestral music?", "orchestra", "Use the context and the stated clue.", "An orchestra performs instrumental music.") { Choices = new[] { "orchestra", "shoal", "herd" } },
                    new("Which collective noun describes flowers tied together?", "bouquet", "Use the context and the stated clue.", "A bouquet is an arrangement of flowers.") { Choices = new[] { "bouquet", "flock", "fleet" } },
                    new("Which collective noun describes keys attached together?", "bunch", "Use the context and the stated clue.", "Keys may be kept in a bunch.") { Choices = new[] { "bunch", "brood", "shoal" } },
                    new("Which collective noun describes a collection of islands?", "archipelago", "Use the context and the stated clue.", "An archipelago is a group of islands.") { Choices = new[] { "archipelago", "litter", "pack" } },
                    new("Which collective noun describes a line of vehicles traveling together?", "convoy", "Use the context and the stated clue.", "A convoy is a traveling group of vehicles.") { Choices = new[] { "convoy", "choir", "bouquet" } },
                    new("Which collective noun describes people appointed to judge a trial?", "jury", "Use the context and the stated clue.", "A jury is a panel of jurors.") { Choices = new[] { "jury", "fleet", "swarm" } },
                    new("Which collective noun describes eggs laid in one nesting attempt?", "clutch", "Use the context and the stated clue.", "A clutch is a group of eggs laid together.") { Choices = new[] { "clutch", "flock", "herd" } },
                    new("Which collective noun describes dancers performing together?", "troupe", "Use the stated clue.", "A troupe is a company of performers.") { Choices = new[] { "troupe", "shoal", "herd" } },
                    new("Which noun describes stars forming a named pattern?", "constellation", "Use the stated clue.", "A constellation is a named star pattern.") { Choices = new[] { "constellation", "fleet", "clutch" } },
                    new("Which collective noun describes a group of sailors working aboard a vessel?", "crew", "Use the stated clue.", "A crew operates a vessel.") { Choices = new[] { "crew", "shoal", "choir" } },
                    new("Which collective noun describes a group of elected representatives convened to deliberate?", "assembly", "Use the stated clue.", "An assembly is a deliberative group.") { Choices = new[] { "assembly", "fleet", "bouquet" } },
                    new("Which collective noun describes a group of musicians performing together under a conductor?", "ensemble", "Use the stated clue.", "An ensemble is a performing group.") { Choices = new[] { "ensemble", "fleet", "shoal" } },
                    new("Which collective noun describes a group of islands?", "archipelago", "Use the stated clue.", "An archipelago is a group of islands.") { Choices = new[] { "archipelago", "herd", "choir" } },
                    new("What is a group of geese on the ground traditionally called?", "gaggle", "Use the stated clue.", "A gaggle of geese.") { Choices = new[] { "gaggle", "pride", "shoal" } },
                    new("What is a group of lions traditionally called?", "pride", "Use the stated clue.", "A pride of lions.") { Choices = new[] { "pride", "herd", "school" } },
                    new("What collective noun traditionally describes a group of whales?", "pod", "Use the stated clue.", "A pod of whales.") { Choices = new[] { "pod", "pride", "kennel" } },
                    new("What collective noun describes ships under one command?", "fleet", "Use the stated clue.", "A fleet of ships.") { Choices = new[] { "fleet", "flock", "swarm" } },
                    new("What traditional collective noun describes a group of crows?", "murder", "Use the stated clue.", "A murder of crows.") { Choices = new[] { "murder", "pride", "pod" } },
                    new("Which collective noun describes a group of dogs hunting together?", "pack", "Use the stated clue.", "A pack of dogs.") { Choices = new[] { "pack", "shoal", "flock" } },
                    new("What traditional collective noun describes lions?", "pride", "Use the stated clue.", "A pride of lions.") { Choices = new[] { "pride", "flock", "gaggle" } },
                    new("What collective noun describes geese on the ground?", "gaggle", "Use the stated clue.", "A gaggle of geese.") { Choices = new[] { "gaggle", "pod", "pack" } },
                    new("Which collective noun describes a group of singers performing together?", "choir", "Use the stated clue.", "A choir is a group of singers.") { Choices = new[] { "choir", "flock", "fleet" } },
                    new("Which collective noun describes a set of performers playing instrumental music together?", "ensemble", "Use the stated clue.", "An ensemble performs together.") { Choices = new[] { "ensemble", "pod", "herd" } },
                     new("Which collective noun describes a group of bees living together in a hive?", "colony", "Use the stated clue.", "A colony is the resident social group.") { Choices = new[] { "colony", "fleet", "herd" } },
                    new("Which collective noun describes a group of trees growing together?", "grove", "Use the stated clue.", "A grove is a group of trees.") { Choices = new[] { "grove", "fleet", "pack" } },
                     new("Which collective noun describes a group of bees flying together?", "swarm", "Use the stated clue.", "A swarm is a moving group of bees.") { Choices = new[] { "swarm", "flock", "fleet" } },
                    new("Which collective noun describes a group of ships under common command?", "fleet", "Use the stated clue.", "A fleet is a group of ships.") { Choices = new[] { "fleet", "grove", "herd" } },
                     new("Which collective noun describes a group of ants living together?", "colony", "Use the stated clue.", "Ants live in a colony.") { Choices = new[] { "colony", "fleet", "choir" } },
                    new("Which collective noun describes a group of actors performing together?", "cast", "Use the stated clue.", "Actors in a production form a cast.") { Choices = new[] { "cast", "flock", "shoal" } },
                     new("Which collective noun names a group of dancers in a performing company?", "troupe", "Use the stated clue.", "A troupe is a performing group.") { Choices = new[] { "troupe", "herd", "fleet" } },
                    new("Which collective noun names a group of ships sailing together?", "convoy", "Use the stated clue.", "A convoy travels together.") { Choices = new[] { "convoy", "choir", "pack" } },
                    new("What traditional collective noun describes quail?", "covey", "Use the stated clue.", "A covey of quail.") { Choices = new[] { "covey", "herd", "pod" } },
                    new("What traditional collective noun describes larks?", "exaltation", "Use the stated clue.", "An exaltation of larks.") { Choices = new[] { "exaltation", "pack", "swarm" } },
                    new("Which term describes judges hearing a case together?", "panel", "A legal group.", "A panel hears a case.") { Choices = new[] { "panel", "flock", "pack" } },
                    new("Which term groups singers performing hymns together?", "choir", "Listen for voices.", "A choir sings together.") { Choices = new[] { "choir", "fleet", "herd" } },
                    new("What is a group of singers performing as four voices called?", "quartet", "Count the voices.", "A quartet has four members.") { Choices = new[] { "quartet", "duet", "trio" } },
                    new("Which term describes a collection of maps bound together?", "atlas", "Look in a library.", "An atlas gathers maps.") { Choices = new[] { "atlas", "brood", "flock" } },
                    new("Which collective noun describes eggs laid together in one nest?", "clutch", "Apply the stated clue.", "A clutch is a set of eggs.") { Choices = new[] { "clutch", "fleet", "choir" } },
                    new("What is a group of musicians performing as six called?", "sextet", "Apply the stated clue.", "A sextet has six members.") { Choices = new[] { "sextet", "trio", "quartet" } },
                    new("Which collective noun describes a group of bees living together in one hive?", "colony", "Apply the stated clue.", "A bee colony lives together.") { Choices = new[] { "colony", "grove", "convoy" } },
                    new("What is a group of musicians performing as five called?", "quintet", "Apply the stated clue.", "A quintet has five members.") { Choices = new[] { "quintet", "quartet", "trio" } },
                    new("What is a group of eight musicians called?", "octet", "Think octagon.", "Octet indicates eight.") { Choices = new[] { "octet", "septet", "nonet" } },
                    new("What is a group of nine musicians called?", "nonet", "One beyond eight.", "Nonet indicates nine.") { Choices = new[] { "nonet", "octet", "sextet" } },
                    new("What is a group of six singers called?", "sextet", "Six.", "A sextet has six members.") { Choices = new[] { "sextet", "octet", "quintet" } },
                    new("What is a group of seven players called?", "septet", "Seven.", "A septet has seven members.") { Choices = new[] { "septet", "trio", "sextet" } },
                    new("What is a set of four connected literary works called?", "tetralogy", "Four stories.", "Tetra signals four.") { Choices = new[] { "tetralogy", "trilogy", "duology" } },
                    new("What is a group of eight singers called?", "octet", "Eight.", "Octet means eight performers.") { Choices = new[] { "octet", "sextet", "duet" } },
            
                    new("Which collective noun conventionally describes geese on the ground?", "gaggle", "Think of geese together.", "A group of geese on the ground is conventionally a gaggle.") { Choices = new[] { "gaggle", "herd", "pod" } },
                    new("Which traditional collective noun describes crows?", "murder", "Think of the conventional expression.", "A group of crows is traditionally called a murder.") { Choices = new[] { "murder", "pride", "shoal" } },
                    new("Which collective noun commonly describes sheep?", "flock", "Think of grazing animals together.", "Sheep commonly form a flock.") { Choices = new[] { "flock", "fleet", "litter" } },
                    new("Which collective noun commonly describes dolphins?", "pod", "Think of marine mammals.", "Dolphins commonly form a pod.") { Choices = new[] { "pod", "pack", "band" } },
                    new("Which collective noun conventionally describes owls?", "parliament", "Think of a gathered assembly.", "A group of owls is called a parliament.") { Choices = new[] { "parliament", "murder", "pack" } },
                    new("Which collective noun conventionally describes flamingos?", "flamboyance", "Think of a striking display.", "A group of flamingos is called a flamboyance.") { Choices = new[] { "flamboyance", "pride", "fleet" } },
                    new("Which collective noun conventionally describes lions?", "pride", "Think of a group of big cats.", "A group of lions is called a pride.") { Choices = new[] { "pride", "pack", "school" } },
                    new("Which collective noun conventionally describes fish?", "school", "Think of a group swimming together.", "A group of fish is called a school.") { Choices = new[] { "school", "flock", "herd" } },
                    new("Which collective noun conventionally describes crows?", "murder", "Think of a mysterious group name.", "A group of crows is called a murder.") { Choices = new[] { "murder", "pack", "herd" } },
                    new("Which collective noun conventionally describes bees?", "swarm", "Think of a buzzing group.", "A group of bees is called a swarm.") { Choices = new[] { "swarm", "flock", "school" } },
                    new("Which collective noun conventionally describes ravens?", "unkindness", "Think of a group of black birds.", "A group of ravens is called an unkindness.") { Choices = new[] { "unkindness", "murder", "pack" } },
                    new("Which collective noun conventionally describes whales?", "pod", "Think of a group of marine mammals.", "A group of whales is called a pod.") { Choices = new[] { "pod", "herd", "flock" } },
                    new("Which collective noun conventionally describes owls?", "parliament", "Think of a group of birds.", "A group of owls is called a parliament.") { Choices = new[] { "parliament", "flock", "pack" } },
                    new("Which collective noun conventionally describes crows?", "murder", "Think of a group of black birds.", "A group of crows is called a murder.") { Choices = new[] { "murder", "herd", "school" } },
                    new("Which collective noun conventionally describes lions?", "pride", "Think of a group of big cats.", "A group of lions is called a pride.") { Choices = new[] { "pride", "flock", "school" } },
                    new("Which collective noun conventionally describes bees?", "swarm", "Think of a group of insects.", "A group of bees is called a swarm.") { Choices = new[] { "swarm", "herd", "pack" } },
                    new("Which collective noun conventionally describes sheep?", "flock", "Think of a group of woolly animals.", "A group of sheep is called a flock.") { Choices = new[] { "flock", "herd", "school" } },
                    new("Which collective noun conventionally describes cows?", "herd", "Think of a group of cattle.", "A group of cows is called a herd.") { Choices = new[] { "herd", "flock", "school" } },
                    new("Which collective noun conventionally describes porcupines?", "prickle", "Think of a sharp covering.", "A group of porcupines is called a prickle.") { Choices = new[] { "prickle", "pack", "herd", "school" } },
                    new("Which collective noun conventionally describes otters?", "romp", "Think of playful movement.", "A group of otters is called a romp.") { Choices = new[] { "romp", "pack", "herd", "flock" } },
                    new("Which collective noun conventionally describes jellyfish?", "smack", "Think of a sharp sound.", "A group of jellyfish is called a smack.") { Choices = new[] { "smack", "flock", "pack", "herd" } },
                    new("Which collective noun conventionally describes rhinoceroses?", "crash", "Think of a sudden impact.", "A group of rhinoceroses is called a crash.") { Choices = new[] { "crash", "flock", "school", "swarm" } },
                    new("Which collective noun conventionally describes starlings?", "murmuration", "Think of a swirling flock.", "A group of starlings is called a murmuration.") { Choices = new[] { "murmuration", "herd", "pack" } },
                    new("Which collective noun conventionally describes apes?", "shrewdness", "Think of sharp intelligence.", "A group of apes is called a shrewdness.") { Choices = new[] { "shrewdness", "herd", "school" } },
                    new("Which collective noun conventionally describes giraffes?", "tower", "Think of a tall group.", "A group of giraffes is called a tower.") { Choices = new[] { "tower", "herd", "pack" } },
                    new("Which collective noun conventionally describes hummingbirds?", "charm", "Think of an appealing group.", "A group of hummingbirds is called a charm.") { Choices = new[] { "charm", "flock", "swarm" } }
                }));
            }
            case 89:
            {
                string w = words[random.Next(words.Length)];
                string[] days = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" };
                int a = random.Next(3);
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"The {w} meeting may occur on {days[a]}, {days[a + 1]} or {days[a + 2]}. The first and last are unavailable. Which day remains?", days[a + 1], "Eliminate the unavailable dates.", $"Only {days[a + 1]} remains.") { Choices = days.Skip(a).Take(3).ToArray() });
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Generates the first complete six-family batch after exact category equalization.</summary>
    private static FocusExitPuzzleSpec GenerateBalancedBatch(Random random, int family, string[] words)
    {
        switch (family)
        {
            case 90:
            {
                int factor = random.Next(2, 21), a = random.Next(2, 12), b = a + 1;
                return new($"What is the greatest common divisor of {factor * a} and {factor * b}?", factor,
                    "Consecutive integers share no divisor larger than one.", $"Both numbers are multiples of {factor}, and {a} and {b} are coprime.");
            }
            case 91:
            {
                string word = words[random.Next(words.Length)];
                string answer = new(word.OrderBy(letter => letter).ToArray());
                return new($"Arrange every letter of {word} in alphabetical order, preserving duplicates and using no spaces.", answer,
                    "Sort letters from A to Z.", $"The sorted letters are {answer}.");
            }
            case 92:
            {
                string word = words[random.Next(words.Length)];
                int oddShift = random.Next(1, 13), evenShift = random.Next(1, 13);
                string encoded = new(word.Select((letter, index) => (char)('A' + (letter - 'A' + (index % 2 == 0 ? oddShift : evenShift)) % 26)).ToArray());
                return new($"Decode {encoded}. Odd positions were shifted forward {oddShift} places, even positions {evenShift}, wrapping Z to A.", word,
                    "Subtract the matching shift for each position.", $"Reversing the alternating shifts gives {word}.");
            }
            case 93:
            {
                int size = random.Next(3, 7), row = random.Next(size), column = random.Next(size);
                string answer = $"({column + 1},{size - row})";
                var cells = Enumerable.Range(0, size * size).Select(index => $"({index / size + 1},{index % size + 1})").Where(cell => cell != answer).OrderBy(_ => random.Next()).Take(3).Append(answer).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"A {size}×{size} square grid has row 1 at the top and column 1 at the left. Rotate cell ({row + 1},{column + 1}) clockwise by 90 degrees. What is its new (row,column)?", answer,
                    "The old column becomes the new row; the old row is reflected to the new column.", $"The rotated coordinate is {answer}.") { Choices = cells });
            }
            case 94:
                return WithShuffledChoices(random, Pick(random, new FocusExitPuzzleSpec[]
                {
                    new("In 'she has a good head for numbers', what does head mean?", "aptitude", "Think of ability.", "Having a head for numbers means having an aptitude for them.") { Choices = new[] { "aptitude", "physical head", "leader", "first place" } },
                    new("In 'the schedule is on track', what does track mean?", "progressing as planned", "Think of progress.", "On track means progressing as planned.") { Choices = new[] { "progressing as planned", "railway line", "running path", "race course" } },
                    new("In 'the crane lifted the steel beam', what does crane mean?", "lifting machine", "Think of construction.", "A crane is a machine that lifts loads.") { Choices = new[] { "lifting machine", "bird", "river" } },
                    new("In 'she parked by the bank of the river', what does bank mean?", "river edge", "Think of the water.", "A bank is the land alongside a river.") { Choices = new[] { "river edge", "financial institution", "aircraft turn" } },
                    new("In 'the bat flew out at dusk', what does bat mean?", "flying mammal", "Think of a nocturnal animal.", "A bat is a flying mammal.") { Choices = new[] { "flying mammal", "sports implement", "insect" } },
                    new("In 'the violinist adjusted the bow', what does bow mean?", "string-playing implement", "Think of the instrument.", "A bow draws across the strings.") { Choices = new[] { "string-playing implement", "ship front", "ribbon knot" } },
                    new("In 'the musician played a scale', what does scale mean?", "ordered musical notes", "Think of music.", "A musical scale is an ordered sequence of notes.") { Choices = new[] { "ordered musical notes", "weighing device", "fish covering" } },
                    new("In 'the locksmith turned the key', what does key mean?", "lock-opening object", "Think of a lock.", "A key operates a lock.") { Choices = new[] { "lock-opening object", "musical tonality", "answer guide" } },
                    new("In 'the lamp casts a shadow', what does casts mean?", "produces", "Think of light.", "The lamp produces a shadow.") { Choices = new[] { "produces", "throws a fishing line", "assigns actors" } },
                    new("In 'the carpenter drove a nail', what does drove mean?", "hammered in", "Think of fastening.", "The carpenter hammered in a nail.") { Choices = new[] { "hammered in", "operated a vehicle", "herded cattle" } },
                    new("In 'the sailor tied a knot', what does knot mean?", "tied loop", "Consider the clue carefully.", "Answer: tied loop.") { Choices = new[] { "tied loop", "speed unit", "wood defect" } },
                    new("In 'the photographer used a flash', what does flash mean?", "brief burst of light", "Consider the clue carefully.", "Answer: brief burst of light.") { Choices = new[] { "brief burst of light", "news bulletin", "a memory" } },
                    new("In 'the violinist drew the bow across the strings', what does bow mean?", "string-playing implement", "Think about the stated relationship.", "A bow is used to play strings.") { Choices = new[] { "string-playing implement", "weapon", "front of a ship" } },
                    new("In 'the editor checked the proof', what does proof mean?", "trial print or copy", "Think about the stated relationship.", "A proof is a prepublication copy.") { Choices = new[] { "trial print or copy", "mathematical argument", "alcohol strength" } },
                    new("In 'the geologist examined the fault', what does fault mean?", "fracture in rock", "Use the context and the stated clue.", "A geological fault is a fracture along which movement occurs.") { Choices = new[] { "fracture in rock", "a personal mistake", "an electrical defect" } },
                    new("In 'the gardener planted a bulb', what does bulb mean?", "underground plant structure", "Use the context and the stated clue.", "A plant bulb stores nutrients and produces new growth.") { Choices = new[] { "underground plant structure", "light source", "rubber pump" } },
                    new("In 'the judge heard the appeal', what does appeal mean?", "request for review", "Use the context and the stated clue.", "An appeal asks a higher authority to review a decision.") { Choices = new[] { "request for review", "pleasant quality", "public donation request" } },
                    new("In 'the tailor pressed the seam', what does pressed mean?", "flattened with an iron", "Use the context and the stated clue.", "Pressing uses heat and pressure to flatten fabric.") { Choices = new[] { "flattened with an iron", "published", "asked urgently" } },
                    new("In 'the mechanic checked the bearing', what does bearing mean?", "part supporting rotation", "Use the context and the stated clue.", "A mechanical bearing supports relative motion.") { Choices = new[] { "part supporting rotation", "compass direction", "personal demeanor" } },
                    new("In 'the astronomer studied the transit', what does transit mean?", "passage across a celestial disc", "Use the context and the stated clue.", "An astronomical transit is a passage in front of another body.") { Choices = new[] { "passage across a celestial disc", "public transport", "shipping process" } },
                    new("In 'the photographer adjusted the aperture', what does aperture mean?", "light-admitting opening", "Use the context and the stated clue.", "A lens aperture regulates incoming light.") { Choices = new[] { "light-admitting opening", "camera bag", "image file" } },
                    new("In 'the potter glazed the bowl', what does glazed mean?", "coated with a glasslike finish", "Use the context and the stated clue.", "Ceramic glaze forms a glasslike surface when fired.") { Choices = new[] { "coated with a glasslike finish", "fell asleep", "added window glass" } },
                    new("In 'the programmer inspected the thread', what does thread mean?", "sequence of execution", "Use the context and the stated clue.", "A program thread is a sequence of execution.") { Choices = new[] { "sequence of execution", "sewing fiber", "metal screw ridge" } },
                    new("In 'the map showed the contour', what does contour mean?", "line of equal elevation", "Use the context and the stated clue.", "A topographic contour connects points of equal elevation.") { Choices = new[] { "line of equal elevation", "facial expression", "musical chord" } },
                    new("In 'the baker kneaded the dough', what does kneaded mean?", "worked by pressing and folding", "Use the stated clue.", "Kneading works dough by pressing and folding.") { Choices = new[] { "worked by pressing and folding", "measured", "froze" } },
                    new("In 'the orchestra tuned to concert pitch', what does pitch mean?", "perceived highness or lowness of sound", "Use the stated clue.", "Musical pitch concerns perceived frequency.") { Choices = new[] { "perceived highness or lowness of sound", "playing field", "sales presentation" } },
                    new("In 'the mason laid the course', what does course mean?", "horizontal layer of masonry", "Use the stated clue.", "A course is a layer of bricks or stones.") { Choices = new[] { "horizontal layer of masonry", "academic class", "meal" } },
                    new("In 'the sailor trimmed the sail', what does trimmed mean?", "adjusted the sail angle", "Use the stated clue.", "Sail trim adjusts the sail for wind.") { Choices = new[] { "adjusted the sail angle", "cut the fabric", "decorated" } },
                    new("In 'the archivist accessioned the manuscript', what does accessioned mean?", "formally added to the collection", "Use the stated clue.", "Accessioning records material as part of a collection.") { Choices = new[] { "formally added to the collection", "translated", "discarded" } },
                    new("In 'the editor queried the assertion', what does queried mean?", "asked for clarification", "Use the stated clue.", "A query asks about a claim.") { Choices = new[] { "asked for clarification", "approved", "deleted" } },
                    new("In the printer collated the sheets, what did the printer do?", "arranged them in order", "Use the stated clue.", "Collation puts sheets in sequence.") { Choices = new[] { "arranged them in order", "shredded them", "colored them" } },
                    new("In she abridged the account, what did she do?", "shortened it", "Use the stated clue.", "Abridging reduces length.") { Choices = new[] { "shortened it", "translated it", "illustrated it" } },
                    new("In the librarian deaccessioned a book, what happened?", "removed it from the collection", "Use the stated clue.", "The book was withdrawn.") { Choices = new[] { "removed it from the collection", "added it", "illustrated it" } },
                    new("In the author annotated the paper, what did the author do?", "added notes", "Use the stated clue.", "Annotations are explanatory notes.") { Choices = new[] { "added notes", "burned it", "folded it" } },
                    new("In the scholar emended the passage, what did the scholar do?", "corrected the text", "Use the stated clue.", "An emendation corrects a text.") { Choices = new[] { "corrected the text", "hid it", "read it aloud" } },
                    new("In the book was reissued, what happened?", "published again", "Use the stated clue.", "A reissue is another publication.") { Choices = new[] { "published again", "destroyed", "withdrawn" } },
                    new("In the librarian catalogued the box, what happened?", "recorded its contents", "Use the stated clue.", "Cataloguing describes items.") { Choices = new[] { "recorded its contents", "burned it", "sealed it" } },
                    new("In she abridged the story, what did she do?", "shortened it", "Use the stated clue.", "An abridgement is shorter.") { Choices = new[] { "shortened it", "translated it", "expanded it" } },
                    new("In \"the jeweler set the stone\", what does set mean?", "fixed in a mounting", "Use the stated clue.", "A jeweler sets a stone in a mounting.") { Choices = new[] { "fixed in a mounting", "made hard", "arranged the table" } },
                    new("In \"the editor queried the date\", what did the editor do?", "asked about it", "Use the stated clue.", "A query is a question.") { Choices = new[] { "asked about it", "deleted it", "memorized it" } },
                     new("In \"the tailor hemmed the skirt\", what did the tailor do?", "finished the edge", "Use the stated clue.", "Hemming finishes the edge of fabric.") { Choices = new[] { "finished the edge", "dyed it", "lengthened the belt" } },
                    new("In \"the clock chimed noon\", what does chimed mean?", "sounded the hour", "Use the stated clue.", "A clock chimes by sounding bells.") { Choices = new[] { "sounded the hour", "stopped ticking", "lost its hands" } },
                     new("In \"the sculptor chiseled the stone\", what did chiseled mean?", "cut or shaped with a chisel", "Use the stated clue.", "A chisel removes material.") { Choices = new[] { "cut or shaped with a chisel", "painted it", "melted it" } },
                    new("In \"the gardener pruned the shrub\", what did pruned mean?", "trimmed its branches", "Use the stated clue.", "Pruning removes selected plant growth.") { Choices = new[] { "trimmed its branches", "watered it", "planted it" } },
                     new("In \"the mason mortared the bricks\", what did mortared mean?", "joined them with mortar", "Use the stated clue.", "Mortar binds masonry.") { Choices = new[] { "joined them with mortar", "painted them", "polished them" } },
                    new("In \"the tailor basted the seam\", what did basted mean?", "sewed temporary stitches", "Use the stated clue.", "Basting holds material temporarily.") { Choices = new[] { "sewed temporary stitches", "cooked it", "dyed it" } },
                     new("In \"the gardener mulched the bed\", what did mulched mean?", "covered the soil with protective material", "Use the stated clue.", "Mulch covers soil.") { Choices = new[] { "covered the soil with protective material", "removed all roots", "painted the leaves" } },
                    new("In \"the editor abridged the text\", what did abridged mean?", "shortened it", "Use the stated clue.", "To abridge is to shorten while retaining essentials.") { Choices = new[] { "shortened it", "translated it", "bound it" } },
                    new("The reader annotated a margin. What did the reader add?", "notes", "Use the stated clue.", "Annotations are notes.") { Choices = new[] { "notes", "binding", "a cover" } },
                    new("The archivist deacidified a document. What was reduced?", "acidity", "Use the stated clue.", "Deacidification neutralizes acid.") { Choices = new[] { "acidity", "page count", "length" } },
                    new("In the stage curtain rose, what does stage refer to?", "performance platform", "Theatre.", "A curtain rises over the performance area.") { Choices = new[] { "performance platform", "life phase", "coach" } },
                    new("In the miner followed a vein of copper, what is a vein?", "mineral deposit", "Geology.", "The vein contains ore.") { Choices = new[] { "mineral deposit", "blood vessel", "leaf rib" } },
                    new("In the violinist tightened the bow, what does bow mean?", "string instrument tool", "Think of the violin.", "A bow draws sound from strings.") { Choices = new[] { "string instrument tool", "ship front", "greeting" } },
                    new("In the locksmith examined the ward of a lock, what is a ward?", "internal obstruction", "Consider a key shape.", "A ward restricts keys inside the lock.") { Choices = new[] { "internal obstruction", "hospital room", "city district" } },
                    new("In the archivist accessioned the manuscript, what did accessioned mean?", "formally added it to the archive", "Apply the stated clue.", "Accessioning adds an item to an institutional collection.") { Choices = new[] { "formally added it to the archive", "discarded it", "translated it" } },
                    new("In the joiner planed the board, what did planed mean?", "smoothed it using a plane", "Apply the stated clue.", "A plane removes thin shavings.") { Choices = new[] { "smoothed it using a plane", "painted it", "split it" } },
                    new("In the chemist titrated the solution, what did titrated mean?", "measured concentration through controlled reagent addition", "Apply the stated clue.", "Titration adds a reagent to determine concentration.") { Choices = new[] { "measured concentration through controlled reagent addition", "froze it", "filtered it" } },
                    new("In the printer collated the sheets, what did collated mean?", "assembled them in the required order", "Apply the stated clue.", "Collation puts sheets into sequence.") { Choices = new[] { "assembled them in the required order", "laminated them", "burned them" } },
                    new("In the judge approached the bench, what is the bench?", "judicial seat", "Courtroom.", "The judge sits there.") { Choices = new[] { "judicial seat", "work table", "hill" } },
                    new("In the drummer struck the snare, what is the snare?", "a drum", "Music context.", "A snare drum is percussion.") { Choices = new[] { "a drum", "a trap", "a knot" } },
                    new("In the sailor checked the chart, what is a chart?", "nautical map", "Navigation.", "It shows navigable waters.") { Choices = new[] { "nautical map", "song ranking", "pie graph" } },
                    new("In the baker punched the dough, what does dough mean?", "unbaked mixture", "Bread.", "It is prepared for baking.") { Choices = new[] { "unbaked mixture", "cash", "a utensil" } },
                    new("In a printer ran out of ink, what is ink?", "printing fluid", "Marks on paper.", "Fluid used to print.") { Choices = new[] { "printing fluid", "a margin", "a binding" } },
                    new("In the potter turned the wheel, what is the wheel?", "rotating platform", "Clay shaping.", "The platform spins the clay.") { Choices = new[] { "rotating platform", "steering control", "bicycle tire" } },
            
                    new("In 'the hikers found a spring beside the trail', what does spring mean?", "water source", "Think of the landscape.", "A spring is a natural source of water.") { Choices = new[] { "water source", "season", "metal coil" } },
                    new("In 'the porter carried a light case', what does light mean?", "not heavy", "Think of weight.", "Here light describes low weight.") { Choices = new[] { "not heavy", "illumination", "pale colour" } },
                    new("In 'the editor reviewed the first draft', what does draft mean?", "preliminary version", "Think of writing.", "A draft is a preliminary version of a text.") { Choices = new[] { "preliminary version", "air current", "military selection" } },
                    new("In 'the technician replaced the rubber seal', what does seal mean?", "closing gasket", "Think of preventing leaks.", "A seal is a component that closes a gap.") { Choices = new[] { "closing gasket", "marine mammal", "official emblem" } },
                    new("In 'the battery is dead', what does dead mean?", "drained of charge", "Think of an electrical battery.", "A dead battery has no charge left.") { Choices = new[] { "drained of charge", "no longer alive", "completely silent", "unlit" } },
                    new("In 'the runner set a new record', what does record mean?", "best measured performance", "Think of a sporting achievement.", "A record here is the best measured result so far.") { Choices = new[] { "best measured performance", "written account", "memory of an event", "vinyl disc" } },
                    new("In 'the pilot checked the controls', what does pilot mean?", "aircraft operator", "Think of flying.", "A pilot operates an aircraft.") { Choices = new[] { "aircraft operator", "harbor guide", "test episode" } },
                    new("In 'the painter used a roller', what does roller mean?", "paint-applying cylinder", "Think of painting walls.", "A roller applies paint.") { Choices = new[] { "paint-applying cylinder", "ocean wave", "bird" } },
                    new("In 'the crane lifted the beam', what does crane mean?", "tall lifting machine", "Think of construction equipment.", "A crane is a machine for lifting heavy loads.") { Choices = new[] { "tall lifting machine", "long-legged bird", "paper-folding tool" } },
                    new("In 'the bank approved the loan', what does bank mean?", "financial institution", "Think of money and loans.", "A bank is an institution that handles money.") { Choices = new[] { "financial institution", "river edge", "row of switches" } },
                    new("In 'the wave crashed on the shore', what does wave mean?", "moving ridge of water", "Think of the sea.", "A wave is a moving ridge of water.") { Choices = new[] { "moving ridge of water", "hand gesture", "sound wave" } },
                    new("In 'she planted a seed', what does planted mean?", "placed in soil", "Think of gardening.", "Planted means placed in soil to grow.") { Choices = new[] { "placed in soil", "built a factory", "told a secret" } },
                    new("In 'she rolled up the map', what does rolled mean?", "folded into a tube", "Think of putting a map away.", "Rolled up a map means folded into a tube.") { Choices = new[] { "folded into a tube", "made a sound", "moved on wheels" } },
                    new("In 'the soup began to simmer', what does simmer mean?", "cook gently below boiling", "Think of a low heat.", "Simmer means cook gently below boiling.") { Choices = new[] { "cook gently below boiling", "freeze quickly", "boil over" } },
                    new("In 'she planted a seed', what does planted mean?", "put in soil", "Think of gardening.", "Planted means put in soil to grow.") { Choices = new[] { "put in soil", "pulled up", "watered" } },
                    new("In 'the train left the station', what does left mean?", "departed", "Think of travel.", "Left means departed from the station.") { Choices = new[] { "departed", "arrived", "stopped" } },
                    new("In 'the artist chose a vibrant hue', what does hue mean?", "colour", "Think of a shade or tint.", "Hue means colour.") { Choices = new[] { "colour", "texture", "shape" } },
                    new("In 'the committee will convene at noon', what does convene mean?", "meet", "Think of people gathering.", "Convene means come together or meet.") { Choices = new[] { "meet", "adjourn", "dismiss" } },
                    new("In 'the pupil dilated in bright light', what does pupil mean?", "the dark opening in the eye", "Think of the eye.", "Pupil means the dark opening in the eye here.") { Choices = new[] { "the dark opening in the eye", "a student", "a mirror", "a lens" } },
                    new("In 'the seal on the jar was broken', what does seal mean?", "a closure that keeps contents fresh", "Think of a container lid.", "Seal means a closure here.") { Choices = new[] { "a closure that keeps contents fresh", "a sea mammal", "a stamp", "a signature" } },
                    new("In 'she left a note on the table', what does note mean?", "a short written message", "Think of writing.", "Note means a short written message here.") { Choices = new[] { "a short written message", "a musical pitch", "a bank bill", "a careful observation" } },
                    new("In 'the train began to bank around the curve', what does bank mean?", "to tilt to one side", "Think of a moving vehicle.", "Bank means to tilt to one side here.") { Choices = new[] { "to tilt to one side", "to deposit money", "a river edge", "a row of switches" } },
                    new("In 'the lecturer drew a conclusion', what does drew mean?", "reached", "Think of making a judgment.", "Drew a conclusion means reached a conclusion.") { Choices = new[] { "reached", "sketched with a pencil", "pulled a cart", "ended in a tie" } },
                    new("In 'the gardener pruned the roses', what does pruned mean?", "trimmed", "Think of cutting back plants.", "Pruned means trimmed by cutting back.") { Choices = new[] { "trimmed", "watered", "planted", "painted" } },
                    new("In 'the ship anchored in the bay', what does bay mean?", "a broad inlet of water", "Think of coastal geography.", "Bay means a broad inlet of water here.") { Choices = new[] { "a broad inlet of water", "a deep bark", "a section of a room", "a horse color" } },
                    new("In 'the mug's handle was chipped', what does handle mean?", "a part held by hand", "Think of holding a cup.", "Handle means a part designed to be held.") { Choices = new[] { "a part held by hand", "a name", "to manage a task", "a door frame" } }
                }));
            case 95:
            {
                string[] labels = words.OrderBy(_ => random.Next()).Take(3).ToArray();
                string answer = labels[2];
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Every member of group {labels[0]} belongs to group {labels[1]}, and every member of {labels[1]} belongs to {labels[2]}. A token belongs to {labels[0]}. Which third group must contain it?", answer,
                    "Follow the inclusions through the intermediate group.", $"The token must belong to {answer}.") { Choices = new[] { answer, "No other group", "Cannot determine" } });
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }


    /// <summary>Rank and suit identity for a standard deck; cards are drawn without replacement.</summary>
    private readonly record struct PuzzleCard(int Rank, int Suit)
    {
        internal string Name => (Rank switch { 1 => "A", 11 => "J", 12 => "Q", 13 => "K", _ => Rank.ToString() }) + " " + SuitName(Suit);
        internal bool Red => Suit is 0 or 1;
    }

    private static string SuitName(int suit) => new[] { "Hearts", "Diamonds", "Clubs", "Spades" }[suit];
    private static PuzzleCard[] DrawCards(Random random, int count) =>
        Enumerable.Range(0, 52).Select(i => new PuzzleCard(i % 13 + 1, i / 13)).OrderBy(_ => random.Next()).Take(count).ToArray();

    /// <summary>Scores exact matches first, then consumes remaining letters once. G = exact, Y = misplaced, X = absent.</summary>
    internal static string ScoreWordGuess(string answer, string guess)
    {
        if (answer.Length != guess.Length) throw new ArgumentException("Equal word lengths required.");
        var remaining = answer.ToCharArray();
        var marks = Enumerable.Repeat('X', guess.Length).ToArray();
        for (int i = 0; i < guess.Length; i++)
            if (guess[i] == answer[i]) { marks[i] = 'G'; remaining[i] = '\0'; }
        for (int i = 0; i < guess.Length; i++)
        {
            if (marks[i] == 'G') continue;
            int match = Array.IndexOf(remaining, guess[i]);
            if (match < 0) continue;
            marks[i] = 'Y'; remaining[match] = '\0';
        }
        return new string(marks);
    }

    /// <summary>Creates bounded, self-contained card and minigame challenges. No external service, wagering or mandatory play.</summary>
    private static FocusExitPuzzleSpec GenerateGamePuzzle(Random random, int family)
    {
        FocusExitPuzzleSpec Choice(string question, string answer, string hint, string explanation, IEnumerable<string> options) =>
            WithShuffledChoices(random, new FocusExitPuzzleSpec(question, answer, hint, explanation)
            { Choices = options.Append(answer).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() });
        FocusExitPuzzleSpec Text(string question, string answer, string hint, string explanation) => new(question, answer, hint, explanation);
        string CardList(IEnumerable<PuzzleCard> cards) => string.Join(" | ", cards.Select(card => card.Name));
        string[] wordBank = FiveLetterWords.ToArray();
        string[] suitNames = Enumerable.Range(0, 4).Select(SuitName).ToArray();
        string[] positions = Enumerable.Range(1, 9).Select(i => i.ToString()).ToArray();
        var hand = DrawCards(random, 7);
        int rank = random.Next(2, 13), suit = random.Next(4);
        switch (family)
        {
            case 96:
                return Choice($"Ace is 1 and King is 13. What rank immediately follows {rank} in ascending order?", (rank + 1).ToString(), "Add one.", $"The next rank value is {rank + 1}.", new[] { rank.ToString(), (rank - 1).ToString(), "1" });
            case 97:
            {
                string answer = wordBank[random.Next(wordBank.Length)];
                string guess = wordBank.Where(w => w != answer).OrderBy(_ => random.Next()).First();
                string marks = ScoreWordGuess(answer, guess);
                var distractors = wordBank.Where(w => w != answer && ScoreWordGuess(w, guess) != marks).OrderBy(_ => random.Next()).Take(3);
                return Choice($"Wordle-style deduction. Guess: {guess} | Feedback: {marks}. G = exact, Y = misplaced, X = absent. Which listed candidate fits?", answer, "Apply exact matches before misplaced letters.", $"{answer} produces {marks}.", distractors);
            }
            case 98:
            {
                string answer = hand.Count(c => c.Suit == suit).ToString();
                return Choice($"Count the {SuitName(suit)} in this hand: {CardList(hand)}", answer, "Look at suit names only.", $"There are {answer} matching cards.", Enumerable.Range(0, 8).Select(n => n.ToString()).Where(n => n != answer).OrderBy(_ => random.Next()).Take(3));
            }
            case 99:
            {
                string answer = wordBank.Where(w => w.Distinct().Count() < w.Length).OrderBy(_ => random.Next()).First();
                string guess = wordBank.Where(w => w != answer && w.Distinct().Count() < w.Length).OrderBy(_ => random.Next()).First();
                string score = ScoreWordGuess(answer, guess);
                return Text($"Score this Wordle-style guess against the given answer. Answer: {answer}. Guess: {guess}. Write five marks, no spaces: G exact, Y misplaced, X absent. Each answer letter can score once.", score, "Mark greens first, then consume remaining letters.", $"The correct feedback is {score}.");
            }
            case 100:
            {
                var distinct = hand.GroupBy(c => c.Rank).Select(g => g.First()).ToArray();
                var winner = distinct.MaxBy(c => c.Rank);
                return Choice($"Ace is low (1), King high (13). Which card has the highest rank? {CardList(distinct)}", winner.Name, "Compare numeric rank, not suit.", $"{winner.Name} has rank {winner.Rank}.", distinct.Select(c => c.Name));
            }
            case 101:
            {
                string target = wordBank[random.Next(wordBank.Length)];
                string guess = wordBank.Where(w => w != target).OrderBy(_ => random.Next()).First();
                string feedback = ScoreWordGuess(target, guess);
                var other = wordBank.Where(w => w != guess && ScoreWordGuess(target, w) != feedback).OrderBy(_ => random.Next()).Take(3);
                return Choice($"The answer is {target}. Which listed guess would give feedback {feedback}? G exact, Y misplaced, X absent.", guess, "Score each candidate against the answer.", $"{guess} gives {feedback}.", other);
            }
            case 102:
            {
                int red = hand.Count(c => c.Red);
                string answer = red > 3 ? "Red" : "Black";
                return Choice($"Hearts and Diamonds are red; Clubs and Spades black. Which color has more cards? {CardList(hand)}", answer, "Seven cards means no tie.", $"{red} red and {7-red} black.", new[] { "Red", "Black" });
            }
            case 103:
            {
                string word = wordBank[random.Next(wordBank.Length)];
                int pos = random.Next(5);
                string guess = wordBank.Where(w => w[pos] == word[pos] && w != word).OrderBy(_ => random.Next()).FirstOrDefault() ?? word;
                string marks = ScoreWordGuess(word, guess);
                return Choice($"Guess {guess} has feedback {marks}. At position {pos+1}, which letter is confirmed by G?", guess[pos].ToString(), "G means the letter is in that exact position.", $"The confirmed letter is {guess[pos]}.", "ABCDEFGHIJKLMNOPQRSTUVWXYZ".Select(c=>c.ToString()).Where(c=>c!=guess[pos].ToString()).OrderBy(_=>random.Next()).Take(3));
            }
            case 104:
            {
                var card = new PuzzleCard(rank, suit);
                string answer = new PuzzleCard(rank, (suit + 1) % 4).Name;
                return Choice($"Which listed card makes a pair with {card.Name} (same rank, different suit)?", answer, "Match the rank.", $"Both cards have rank {rank}.", Enumerable.Range(1, 13).Where(r=>r!=rank).OrderBy(_=>random.Next()).Take(3).Select(r=>new PuzzleCard(r,(suit+1)%4).Name));
            }
            case 105:
            {
                int[] code = Enumerable.Range(0, 10).OrderBy(_=>random.Next()).Take(4).ToArray();
                int pos = random.Next(4);
                return Choice($"Codebreaker: a four-digit code uses distinct digits. The known code is {string.Join("",code.Select((n,i)=>i==pos?"?":n.ToString()))}. The sum of its digits is {code.Sum()}. What is the missing digit?", code[pos].ToString(), "Subtract the three known digits from the total.", $"The missing digit is {code[pos]}.", Enumerable.Range(0,10).Where(n=>n!=code[pos]).OrderBy(_=>random.Next()).Take(3).Select(n=>n.ToString()));
            }
            case 106:
            {
                int start=random.Next(1,10), gap=random.Next(5);
                return Choice($"Ace low. Complete the five consecutive rank values: {string.Join(" ", Enumerable.Range(start,5).Select((n,i)=>i==gap?"?":n.ToString()))}.", (start+gap).ToString(), "Ranks increase by one.", $"The missing rank is {start+gap}.", Enumerable.Range(1,13).Where(n=>n!=start+gap).OrderBy(_=>random.Next()).Take(3).Select(n=>n.ToString()));
            }
            case 107:
            {
                int[] symbols=Enumerable.Range(1,4).OrderBy(_=>random.Next()).ToArray();
                int row=random.Next(4), col=random.Next(4);
                int Cell(int r,int c)=>symbols[(r*2+r/2+c)%4];
                string board=string.Join("\n",Enumerable.Range(0,4).Select(r=>string.Join(" ",Enumerable.Range(0,4).Select(c=>r==row&&c==col?"?":Cell(r,c).ToString()))));
                return Choice($"Mini Sudoku: each row, column and 2×2 box contains 1–4 once. Fill the blank.\n{board}",Cell(row,col).ToString(),"Find the missing number in its row.",$"The blank is {Cell(row,col)}.",new[]{"1","2","3","4"});
            }
            case 108:
            {
                var cards=Enumerable.Range(1,13).OrderBy(_=>random.Next()).Take(4).Select(r=>new PuzzleCard(r,suit));
                var answer=new PuzzleCard(Enumerable.Range(1,13).Except(cards.Select(c=>c.Rank)).First(),suit);
                return Choice($"Which listed card completes a five-card flush (all same suit)? {CardList(cards)}",answer.Name,"Match the suit, regardless of rank.",$"All five cards must be {SuitName(suit)}.",Enumerable.Range(0,4).Where(x=>x!=suit).Select(x=>new PuzzleCard(answer.Rank,x).Name));
            }
            case 109:
            {
                bool[] lights=Enumerable.Range(0,5).Select(_=>random.Next(2)==1).ToArray();int click=random.Next(5);
                int count=lights.Select((on,i)=>Math.Abs(i-click)<=1?!on:on).Count(on=>on);
                return Choice($"Lights out: {string.Join(" ",lights.Select(on=>on?"ON":"OFF"))}. Toggle position {click+1} and its immediate neighbors (no wrap). How many lights are ON afterward?",count.ToString(),"Flip only the indicated cells.",$"{count} lights remain on.",Enumerable.Range(0,6).Where(n=>n!=count).OrderBy(_=>random.Next()).Take(3).Select(n=>n.ToString()));
            }
            case 110:
            {
                int target=hand[random.Next(hand.Length)].Rank;
                int count=hand.Count(c=>c.Rank==target);
                return Choice($"How many cards have rank value {target} (A=1, J=11, Q=12, K=13)? {CardList(hand)}",count.ToString(),"Ignore suits.",$"There are {count} cards of that rank.",new[]{"1","2","3","4"});
            }
            case 111:
            {
                int n=4*random.Next(1,8)+random.Next(1,4), take=n%4;
                return Choice($"Nim: {n} tokens. Players alternate taking 1, 2 or 3. Last token wins. How many should you take to leave a multiple of four?",take.ToString(),"Use the remainder after dividing by four.",$"Taking {take} leaves {n-take}.",new[]{"1","2","3"});
            }
            case 112:
            {
                var cards=Enumerable.Range(1,13).OrderBy(_=>random.Next()).Take(3).Select(r=>new PuzzleCard(r,suit)).ToArray();
                var winner=cards.MaxBy(c=>c.Rank);
                var offSuit=new PuzzleCard(random.Next(1,14),(suit+1)%4);
                return Choice($"Trick rule: highest rank of led suit wins, Ace low, no trump. Led suit is {SuitName(suit)}. Cards: {CardList(cards.Append(offSuit))}. Winner?",winner.Name,"Ignore off-suit cards.",$"{winner.Name} is highest in the led suit.",cards.Append(offSuit).Select(c=>c.Name));
            }
            case 113:
            {
                int[] board=Enumerable.Range(1,8).Append(0).ToArray();
                int empty=8;
                for (int move=0; move<12; move++)
                {
                    int neighbor=Enumerable.Range(0,9).Where(i=>Math.Abs(i/3-empty/3)+Math.Abs(i%3-empty%3)==1).OrderBy(_=>random.Next()).First();
                    (board[empty], board[neighbor])=(board[neighbor],board[empty]);
                    empty=neighbor;
                }
                int[] neighbors=Enumerable.Range(0,9).Where(i=>Math.Abs(i/3-empty/3)+Math.Abs(i%3-empty%3)==1).ToArray();
                int tile=board[neighbors[random.Next(neighbors.Length)]];
                string shown=string.Join("\n",Enumerable.Range(0,3).Select(r=>string.Join(" ",board.Skip(r*3).Take(3).Select(n=>n==0?"_":n.ToString()))));
                return Choice($"Sliding tiles (blank _). Slide tile {tile} into the blank. Which numbered position (1–9, row-major) is now blank?\n{shown}",(Array.IndexOf(board,tile)+1).ToString(),"The tile's original position becomes blank.",$"The blank moves to position {Array.IndexOf(board,tile)+1}.",positions.Where(p=>p!=(Array.IndexOf(board,tile)+1).ToString()).OrderBy(_=>random.Next()).Take(3));
            }
            case 114:
            {
                int removed=random.Next(hand.Length);
                return Choice($"Original cards: {CardList(hand)}\nAfter removal: {CardList(hand.Where((_,i)=>i!=removed))}\nWhich card disappeared?",hand[removed].Name,"Compare exact rank and suit.",$"{hand[removed].Name} is absent.",hand.Select(c=>c.Name));
            }
            case 115:
            {
                int[][] lines={new[]{0,1,2},new[]{3,4,5},new[]{6,7,8},new[]{0,3,6},new[]{1,4,7},new[]{2,5,8},new[]{0,4,8},new[]{2,4,6}};
                int[] line=lines[random.Next(lines.Length)];int blank=line[random.Next(3)];
                var cells=Enumerable.Repeat(".",9).ToArray();foreach(int cell in line.Where(i=>i!=blank))cells[cell]="X";
                foreach (int other in Enumerable.Range(0,9).Where(i=>!line.Contains(i)).OrderBy(_=>random.Next()).Take(2)) cells[other]="O";
                return Choice($"Tic-tac-toe: X to move. Which numbered square (1–9, row-major) completes three X in a line?\n{string.Join("\n",Enumerable.Range(0,3).Select(r=>string.Join(" ",cells.Skip(r*3).Take(3))))}",(blank+1).ToString(),"Complete the line with two X.",$"Square {blank+1} completes the line.",positions.Where((_,i)=>cells[i]=="."));
            }
            case 116:
            {
                int absent=13-rank;
                return Choice($"A complete suit contains 13 cards. If {rank} distinct {SuitName(suit)} are visible, how many of that suit remain unseen?",absent.ToString(),"Subtract from thirteen.",$"13 − {rank} = {absent}.",Enumerable.Range(0,14).Where(n=>n!=absent).OrderBy(_=>random.Next()).Take(3).Select(n=>n.ToString()));
            }
            case 117:
            {
                int[] heights=Enumerable.Range(0,7).Select(_=>random.Next(0,6)).ToArray();int col=random.Next(7);
                return Choice($"Connect-four gravity: seven columns have heights {string.Join(", ",heights)} from bottom. Drop a piece into column {col+1}. Which row from bottom (1-based) does it land in?",(heights[col]+1).ToString(),"It lands on top of the existing pieces.",$"The new piece occupies row {heights[col]+1}.",Enumerable.Range(1,6).Select(n=>n.ToString()));
            }
            case 118:
            {
                int shift=random.Next(1,12);
                return Choice($"Suit cycle: Hearts → Diamonds → Clubs → Spades → Hearts. Starting at {SuitName(suit)}, advance {shift} steps. Where do you land?",SuitName((suit+shift)%4),"Reduce steps modulo four.",$"The resulting suit is {SuitName((suit+shift)%4)}.",suitNames);
            }
            case 119:
            {
                int cell=random.Next(9);var mines=Enumerable.Range(0,9).Where(i=>i!=cell).OrderBy(_=>random.Next()).Take(random.Next(1,6)).ToHashSet();
                int count=mines.Count(i=>Math.Abs(i/3-cell/3)<=1&&Math.Abs(i%3-cell%3)<=1);
                string board=string.Join("\n",Enumerable.Range(0,3).Select(r=>string.Join(" ",Enumerable.Range(r*3,3).Select(i=>i==cell?"?":mines.Contains(i)?"*":"."))));
                return Choice($"Minesweeper: * is a mine. Count mines touching ? horizontally, vertically or diagonally.\n{board}",count.ToString(),"Only adjacent cells count.",$"{count} mines touch the target.",Enumerable.Range(0,9).Where(n=>n!=count).OrderBy(_=>random.Next()).Take(3).Select(n=>n.ToString()));
            }
            case 120:
            {
                var remove=hand[0];var add=DrawCards(random,52).First(c=>!hand.Contains(c));
                return Choice($"Hand: {CardList(hand)}. Trade {remove.Name} for {add.Name}, append the new card at the end. Which card is now last?",add.Name,"The replacement is appended.",$"{add.Name} is the final card.",hand.Select(c=>c.Name).OrderBy(_=>random.Next()).Take(3));
            }
            case 121:
            {
                string[] symbols={"SUN","MOON","STAR","LEAF","KEY","BELL","CUP","BOOK","KITE","RING","FISH","SHELL","ANCHOR","FEATHER","LANTERN","DRUM","CLOCK","BRUSH","LADDER","WHEEL","CROWN","BOAT","LOCK","SCARF","COIN","MAP","LAMP","BASKET","BROOM","KETTLE","TOWER","FAN", "LUTE", "IGLOO", "MURAL", "LOOM", "GOBLET", "PULLEY", "FIDDLE", "BELFRY", "TEAPOT", "SUNDIAL", "CANDLE", "BELLOWS", "TELESCOPE", "GLOBE", "TROWEL", "SATCHEL", "CANTEEN", "POTTERY", "TURNIP", "MEADOW", "WHALE", "SPINDLE", "GEYSER", "SCALLOP", "HERON", "SADDLE", "KILN", "VIADUCT", "THIMBLE", "CHISEL", "SPANNER", "BEEHIVE", "LINOCUT", "MASONRY" , "PENDULUM", "GIMBAL", "QUILL", "COMPASS", "HARMONICA", "SPECTACLES", "ANVIL", "CISTERN", "ORRERY", "SEXTANT", "ASTROLABE", "QUERN", "CARILLON", "TREBUCHET", "MALLET", "PEBBLE", "CHIME", "BEACON" , "CLARINET", "PITCHER", "ABACUS", "BALANCE", "CHESSBOARD", "HOURGLASS", "PADLOCK", "CALIPER", "HARPSICHORD", "MANDOLIN"};
                var chosen=symbols.OrderBy(_=>random.Next()).Take(4).ToArray();var board=chosen.Concat(chosen).OrderBy(_=>random.Next()).ToArray();int index=random.Next(8);
                int match=Enumerable.Range(0,8).Single(i=>i!=index&&board[i]==board[index]);
                return Choice($"Memory matching: {string.Join(" | ",board.Select((x,i)=>$"{i+1}:{x}"))}. Which other position matches tile {index+1}?",(match+1).ToString(),"Match the exact symbol.",$"Both positions show {board[index]}.",Enumerable.Range(1,8).Where(n=>n!=index+1).Select(n=>n.ToString()));
            }
            case 122:
            {
                int[] a=Enumerable.Range(1,13).OrderBy(_=>random.Next()).Take(3).ToArray();
                int[] b=Enumerable.Range(1,13).OrderBy(_=>random.Next()).Take(3).ToArray();
                if (a.Sum()==b.Sum()) b = a.Sum()==6 ? new[] { 11,12,13 } : new[] { 1,2,3 };
                return Choice($"Compare hands by total rank value (Ace low). Hand A: {string.Join(", ",a)}. Hand B: {string.Join(", ",b)}. Which has greater total?",a.Sum()>b.Sum()?"A":"B","Add each hand's three values.",$"A totals {a.Sum()}, B totals {b.Sum()}.",new[]{"A","B"});
            }
            case 123:
            {
                string[] colors={"red","blue","green","gold","violet","orange","silver","teal","white","black","pink","brown","navy","maroon","lime","indigo","coral","ochre","ivory","cyan","magenta","olive","plum","tan","mint","peach","lavender","burgundy","turquoise","mustard","salmon","beige", "cerulean", "aubergine", "chartreuse", "vermilion", "wisteria", "viridian", "celadon", "puce", "sienna", "amaranth", "umber", "mauve", "periwinkle", "carmine", "cerise", "ecru", "sable", "fuchsia", "glaucous", "smaragdine", "verdigris green", "smalt", "lapis blue", "ochre yellow", "cinnabar", "alizarin crimson", "saffron", "veronese green", "petrol green", "dove grey", "harvest gold", "peacock blue", "absinthe green", "cassis red" , "slate blue", "antique gold", "moss green", "oxblood red", "gamboge", "taupe", "gunmetal", "verdigris", "cobalt blue", "terracotta", "persimmon", "storm teal", "heliotrope", "citron", "auburn", "marigold", "aquamarine", "cobalt", "lilac", "sepia", "crimson", "scarlet", "charcoal", "cream", "mulberry", "jade green", "ultramarine", "byzantium"};var secret=Enumerable.Range(0,4).Select(_=>colors[random.Next(colors.Length)]).ToArray();var guess=Enumerable.Range(0,4).Select(_=>colors[random.Next(colors.Length)]).ToArray();
                int count=Enumerable.Range(0,4).Count(i=>secret[i]==guess[i]);
                return Choice($"Mastermind: secret {string.Join(" ",secret)}; guess {string.Join(" ",guess)}. How many pegs match both color and position?",count.ToString(),"Compare the two sequences position by position.",$"{count} exact matches.",Enumerable.Range(0,5).Select(n=>n.ToString()));
            }
            case 124:
            {
                var grid=DrawCards(random,9);int r=random.Next(3),c=random.Next(3);var answer=grid[r*3+c];
                return Choice($"Card grid (rows top to bottom, columns left to right):\n{string.Join("\n",Enumerable.Range(0,3).Select(i=>CardList(grid.Skip(i*3).Take(3))))}\nWhich card is at row {r+1}, column {c+1}?",answer.Name,"Find the row, then column.",$"The intersection is {answer.Name}.",grid.Select(x=>x.Name));
            }
            case 125:
            {
                // A perfect 3×3 maze: nine rooms, eight corridors, one route between every pair.
                var walls = new char[7,7];
                for (int r=0; r<7; r++) for (int c=0; c<7; c++) walls[r,c]='#';
                int[] parent=Enumerable.Repeat(-2,9).ToArray();
                int root=random.Next(9); parent[root]=-1;
                var pending=new Stack<int>(); pending.Push(root);
                int visited=1;
                while (pending.Count>0)
                {
                    int here=pending.Peek(), r=here/3, c=here%3;
                    walls[2*r+1,2*c+1]='.';
                    var neighbors=Enumerable.Range(0,9).Where(i=>parent[i]==-2 && Math.Abs(i/3-r)+Math.Abs(i%3-c)==1).ToArray();
                    if (neighbors.Length==0) { pending.Pop(); continue; }
                    int next=neighbors[random.Next(neighbors.Length)];
                    parent[next]=here; visited++;
                    walls[r+next/3+1,c+next%3+1]='.';
                    pending.Push(next);
                }
                if (visited!=9) throw new InvalidOperationException("Maze generation failed.");
                // Start at a room other than the goal (the DFS root); parent gives its unique first step.
                int startRoom=Enumerable.Range(0,9).Where(i=>i!=root).OrderBy(_=>random.Next()).First();
                int firstRoom=parent[startRoom];
                string answer=firstRoom/3<startRoom/3?"Up":firstRoom/3>startRoom/3?"Down":firstRoom%3<startRoom%3?"Left":"Right";
                walls[2*(startRoom/3)+1,2*(startRoom%3)+1]='S';
                walls[2*(root/3)+1,2*(root%3)+1]='E';
                string board=string.Join("\n",Enumerable.Range(0,7).Select(r=>string.Join(" ",Enumerable.Range(0,7).Select(c=>walls[r,c]))));
                return Choice($"Mini maze: # is wall, . is passage, S is start, E is exit. There is one route without backtracking. Which direction should you move first?\n{board}",answer,"Trace the unique open route to E.",$"The route starts by moving {answer.ToLowerInvariant()}.",new[]{"Up","Down","Left","Right"});
            }
            case 126:
            {
                int pos=random.Next(hand.Length);
                return Choice($"Stack top to bottom: {CardList(hand)}. Reverse the stack. Which card is now at position {pos+1} from top?",hand[hand.Length-1-pos].Name,"Read the original stack from the bottom.",$"The card is {hand[hand.Length-1-pos].Name}.",hand.Select(c=>c.Name));
            }
            case 127:
            {
                int value=1<<random.Next(1,9);int[] board=new int[4];
                int offset=random.Next(3);board[offset]=board[offset+1]=value;
                return Choice($"2048-style row: {string.Join(" ",board)} (0 means empty). Slide left; equal adjacent tiles merge once. What is the new leftmost value?",(value*2).ToString(),"Two equal tiles merge into their sum.",$"{value}+{value}={value*2}.",new[]{value.ToString(),(value*4).ToString(),"0"});
            }
            default: throw new ArgumentOutOfRangeException(nameof(family));
        }
    }


    /// <summary>Self-contained vanilla-inspired card-rule questions. Slider boards use the separate portable model.</summary>
    private static FocusExitPuzzleSpec GenerateInscryptionPuzzle(Random random, int family)
    {
        FocusExitPuzzleSpec Choice(string question, string answer, string hint, string explanation, IEnumerable<string> options) =>
            WithShuffledChoices(random, new FocusExitPuzzleSpec(question, answer, hint, explanation)
            { Choices = options.Append(answer).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() });
        FocusExitPuzzleSpec Number(string question, int value, string hint, string explanation) =>
            Choice(question, value.ToString(), hint, explanation, Enumerable.Range(Math.Max(0,value-2),5)
                .Where(n=>n!=value).OrderBy(_=>random.Next()).Take(3).Select(n=>n.ToString()));
        int a=random.Next(1,5), b=random.Next(1,5), c=random.Next(1,5);
        switch (family)
        {
            case 128:
            {
                var board=InscryptionSliderBoard.Practice(random);
                return new FocusExitPuzzleSpec("Arrange the four lanes to score at least five direct damage.\n" + board.Export(),
                    "Reach at least 5 direct damage", "Move attackers into the third row.", "Only the middle two rows participate in the attack.")
                    { SliderLayout = board.Export() };
            }
            case 129:
                return Number($"Three unblocked creatures have attack {a}, {b} and {c}. How much direct damage is dealt?", a+b+c, "Add the unblocked attack values.", $"{a}+{b}+{c}={a+b+c}.");
            case 130:
                return Number($"An Airborne creature with {a} attack faces a blocker with {b} health and no Mighty Leap. How much direct damage does it deal?", a, "Airborne bypasses ordinary blockers.", $"All {a} attack goes directly through.");
            case 131:
                return Number($"An Airborne creature with {a} attack faces a Mighty Leap blocker with {b} health. No other creatures attack. How much direct damage passes through?", 0, "Mighty Leap intercepts flying attackers.", "The blocker takes the strike; no direct damage is dealt.");
            case 132:
            {
                int lane=random.Next(1,5);
                string answer=string.Join(", ",new[]{lane-1,lane+1}.Where(n=>n>=1&&n<=4));
                return Choice($"A Bifurcated Strike creature is in lane {lane} of a four-lane board. Which opposing lanes are targeted?",answer,"Strike the adjacent lanes, not the opposing center.",$"The valid neighboring lanes are {answer}.",new[]{"1, 3","2, 4","2","3","1, 4"}.Where(x=>x!=answer).OrderBy(_=>random.Next()).Take(3));
            }
            case 133:
                return Number($"There are {a} Ant creatures on your active side. How much power does each Ant have before other modifiers?",a,"Ant power counts friendly active Ants.",$"Each Ant has {a} power.");
            case 134:
                return Number($"A creature with {b} health strikes a Sharp Quills defender for {a} damage. No other effects occur. How much health remains on the attacker?",b-1,"Sharp Quills deals one damage to the attacker.",$"{b} − 1 = {b-1}.");
            case 135:
            {
                int lane=random.Next(1,5);
                bool right=lane<4&&random.Next(2)==0, left=lane>1&&random.Next(2)==0;
                string answer=right?"Right":left?"Left":"No move";
                return Choice($"A Loose Tail creature in lane {lane} is struck. Right adjacent space: {(right?"empty":"unavailable")}; left adjacent space: {(left?"empty":"unavailable")}. Under the drawer model, it prefers right, then left. Which way does it move?",answer,"Only an empty adjacent slot permits escape.",$"The result is {answer}.",new[]{"Right","Left","No move"});
            }
            case 136:
            {
                int blood=random.Next(1,4), worth=random.Next(1,4);
                return Number($"A card costs {blood} blood. You have {worth} ordinary one-blood creatures available and no special sacrifice sigils. How many more one-blood sacrifices are needed at minimum?",Math.Max(0,blood-worth),"Subtract available sacrifices, with a floor of zero.",$"Additional sacrifices: {Math.Max(0,blood-worth)}.");
            }
            case 137:
                return Number($"You have {a} bones. {b} ordinary friendly creatures die, giving one bone each; then you spend {a} bones. How many remain?",b,"Add the deaths, then subtract the cost.",$"{a}+{b}−{a}={b}.");
            case 138:
            {
                int capacity=random.Next(1,7), spend=random.Next(0,capacity+1);
                return Number($"Your energy capacity is {capacity}. It refills to capacity before you spend {spend} energy. How much is left?",capacity-spend,"Subtract energy spent from the refilled amount.",$"{capacity}−{spend}={capacity-spend}.");
            }
            case 139:
            {
                string[] gems={"Orange","Green","Blue"};
                string required=gems[random.Next(3)], other=gems.Where(g=>g!=required).OrderBy(_=>random.Next()).First();
                return Choice($"A card requires a {required} Mox to be in play. Only a {other} Mox is present. Which gem must be added?",required,"Match the required gem color.",$"The required gem is {required}.",gems);
            }
            case 140:
                return Number($"You begin with {a} cards in hand, draw {b}, then play {c%a+1}. How many remain?",a+b-(c%a+1),"Draw adds cards; playing removes them.",$"{a}+{b}−{c%a+1}={a+b-(c%a+1)}.");
            case 141:
                return Number($"The scale starts balanced. You deal {a} direct damage and later receive {b}. What is the absolute difference between both sides?",Math.Abs(a-b),"Subtract and take the absolute value.",$"|{a}−{b}|={Math.Abs(a-b)}.");
            case 142:
            {
                int left=random.Next(1,4), right=random.Next(left+1,5);
                return Number($"Conduits occupy lanes {left} and {right} on a four-lane board. How many lanes lie strictly between them?",right-left-1,"Do not count the endpoints.",$"{right}−{left}−1={right-left-1}.");
            }
            case 143:
                return Number($"A deck contains {a+b+c} cards, including {b} copies of Wolf and {c} copies of Coyote. How many other cards are present?",a,"Subtract the two known card counts.",$"{a+b+c}−{b}−{c}={a}.");
            default: throw new ArgumentOutOfRangeException(nameof(family));
        }
    }


    /// <summary>One additional family per category, preserving historical IDs.</summary>
    private static FocusExitPuzzleSpec GenerateNineCategoryBatch(Random random, int family)
    {
        int a = random.Next(2,12), b = random.Next(2,12), c = random.Next(2,12);
        FocusExitPuzzleSpec Answer(string question,string answer,string hint,string explanation) => new(question,answer,hint,explanation);
        switch (family)
        {
            case 144:
                return Answer($"On a {c+3}-position wheel numbered from zero, start at {a%(c+3)} and advance {b} positions. Where do you land?",((a+b)%(c+3)).ToString(),"Wrap after the last position.","Reduce the sum modulo the wheel size.");
            case 145:
            {
                string[] words = FiveLetterWords.ToArray();
                string word = words[random.Next(words.Length)];
                char[] letters = word.ToCharArray(); (letters[1],letters[3])=(letters[3],letters[1]);
                return Answer($"Swap the second and fourth letters of {word}.",new string(letters),"Keep the other three positions unchanged.","Exchange positions two and four.");
            }
            case 146:
            {
                char letter=(char)('A'+random.Next(26)); int shift=random.Next(1,26);
                return Answer($"An alphabet wheel maps A to zero. Rotate {letter} forward {shift} positions. What letter results?",((char)('A'+(letter-'A'+shift)%26)).ToString(),"Wrap at Z.","Add the offset modulo 26.");
            }
            case 147:
            {
                int n=random.Next(3,9), excluded=random.Next(1,n);
                return Answer($"Seats 1 through {n} are numbered in order. All seats up to and including {excluded} are unavailable. Which is the first available seat?",(excluded+1).ToString(),"The excluded block ends at the stated number.","The next seat is the first available one.");
            }
            case 148:
            {
                int n=random.Next(3,8), r=random.Next(n), col=random.Next(n);
                return Answer($"A {n}×{n} grid uses zero-based (row,column). A clockwise quarter turn puts a tile at ({r},{col}). Where was it before the turn? Enter row,column.",$"{n-1-col},{r}","Reverse the clockwise rotation.","The inverse maps (r,c) to (n−1−c,r).");
            }
            case 149:
            {
                string[] words={"bank","bat","bark","spring","light","seal","pitch","draft","scale","crane","bloom","bowl","springboard","flute","drafting","mortar","palette","spindle","quarry","tack","trunk","cell","folio","socket","plume","beam","cask","cleat","shuttle","reel","chisel","plinth","gauge","stave","anvil","sieve","keel","quill", "sole", "gusset", "spine", "sound", "margin", "quire", "leaf", "proof", "gutter", "finial", "lintel", "mullion", "cornice", "pediment", "voussoir", "clerestory", "tracery", "balustrade", "colophon", "signature", "pitcher", "pupil", "bore", "mint", "capital", "frieze", "fret", "quoin", "fluke", "fan", "galley", "sealant", "frontispiece", "gesso" , "grommet", "tenon", "rabbet", "apron", "newel", "corbel", "crocket", "spandrel", "aperture", "cadence", "narthex", "chancel", "architrave", "quatrefoil" , "quay", "vellum", "belfry", "cloister", "trawler", "kiln" , "easel", "trellis", "pulley", "spinnaker", "pilaster", "brattice", "lectern", "metronome", "obelisk", "astrolabe"};
                string[] clues={"land beside a river","flying mammal","outer covering of a tree","season after winter","visible illumination","marine mammal with flippers","highness or lowness of a note","preliminary text","weighing device","lifting machine","flower","round open container","flexible diving platform","woodwind instrument played by blowing across an opening","technical drawing process","bowl used with a pestle","surface for mixing paint","rod used to spin fibers","open excavation for stone","small short nail","main stem of a tree","basic structural unit of life","sheet folded once to make two leaves","receptacle for a plug","large showy feather","long structural support","wooden barrel","fitting used to secure a rope","weaving tool carrying weft","cylinder for winding line","tool with a cutting edge","base supporting a column or statue","measuring instrument","curved wooden strip forming a barrel","metal block used for hammering metal","mesh utensil for separating particles","longitudinal structural member at the bottom of a boat","hollow feather shaft formerly used for writing", "underside of a shoe", "triangular insert in a garment", "bound edge of a book", "a narrow stretch of sea", "blank space beside printed text", "a gathering of folded manuscript sheets", "one sheet with two pages in a bound volume", "a trial impression for correction", "space at the binding between two facing pages", "ornamental terminal at the top of a structure", "horizontal structural member over an opening", "vertical division between window units", "projecting molding near the top of a wall", "triangular architectural feature above a classical portico", "a wedge-shaped stone forming part of an arch", "a high section of wall containing windows above eye level", "decorative intersecting bars in a window", "a railing supported by a row of small posts", "production statement at the end of a book", "a mark identifying a gathering of sheets", "a player who throws to the batter", "the opening in the iris", "the inner diameter of a pipe", "a place where coins are struck", "topmost part of a column", "horizontal decorative band on a wall", "raised bar on a stringed instrument's fingerboard", "dressed corner stone of a building", "a stroke of luck", "a devoted admirer", "a long proof sheet for correcting type", "material used to close a gap", "an illustration facing a title page", "a primer for a painting surface" , "a reinforced eyelet in fabric or sheet material", "a projecting part of a woodworking joint", "a recessed groove cut along an edge", "a protective garment worn over the front of clothing", "a central supporting post at the foot of a staircase", "a projecting bracket supporting an arch or ledge", "a carved ornament of curled foliage on a Gothic spire", "the triangular space between an arch and a rectangular frame", "the opening through which light enters a camera", "the rhythmic flow of a sequence of sounds", "an entrance hall in a church", "the area around the altar in a church", "the lowest horizontal beam resting on columns", "a decorative shape of four overlapping lobes" , "a paved platform beside water for loading ships", "a fine writing surface made from animal skin", "a bell tower", "a covered walk around a courtyard", "a fishing boat that drags a net", "a furnace for firing pottery or bricks" , "a stand used to support a painting while it is worked on", "a frame of crossed strips that supports climbing plants", "a grooved wheel used with a rope to lift loads", "a large light sail set forward of the mast on a racing yacht", "a shallow rectangular column projecting from a wall", "a temporary wooden partition used in a mine or construction", "a tall stand that supports an open book for reading", "a mechanical device that ticks at a steady tempo", "a tall pointed stone monument", "an ancient astronomical instrument"};
                int i=random.Next(words.Length);return Answer($"Which listed word fits this definition: {clues[i]}? Candidates: {string.Join(", ",words)}.",words[i],"Choose the word with the indicated meaning.","The definition uniquely selects the intended word.");
            }
            case 150:
                return Answer($"Treat Ace as 1, Jack 11, Queen 12 and King 13. What is the absolute rank distance between {a} and {b}?",Math.Abs(a-b).ToString(),"Subtract the lower rank from the higher.","Suits are irrelevant.");
            case 151:
            {
                string[] words = FiveLetterWords.ToArray();
                string answer=words[random.Next(words.Length)],guess=words[random.Next(words.Length)];
                return Answer($"Score the Wordle guess {guess} against {answer}. Use G for exact, Y for misplaced, X for absent.",ScoreWordGuess(answer,guess),"Allocate exact matches before remaining letter counts.","Each available letter may be matched once.");
            }
            case 152:
                return Answer($"A creature has {a} health and Armored. It receives {b} damage, then {c} damage. How much health remains (minimum zero)?",Math.Max(0,a-c).ToString(),"The first damage event is prevented completely.","Only the second strike reduces health.");
            default: throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Generates the additive migration batch; each ID has a distinct rule and preserves the old typed-answer format.</summary>
    /// <param name="random">Reproducible random source.</param>
    /// <param name="family">Stable generator ID (153 through 177).</param>
    /// <returns>A self-contained optional puzzle and its answer.</returns>
    private static FocusExitPuzzleSpec GenerateMigrationPuzzle(Random random, int family)
    {
        int a = random.Next(2, 10), b = random.Next(2, 10), c = random.Next(2, 8);
        FocusExitPuzzleSpec Answer(string question, object answer, string explanation) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", "Use the stated rule.", explanation);
        string[] words = FiveLetterWords.ToArray();
        string target = words[random.Next(words.Length)], guess = words[random.Next(words.Length)], second = words[random.Next(words.Length)];
        string marks = ScoreWordGuess(target, guess), other = ScoreWordGuess(target, second);
        string pair = $"Against {target}, the guess {guess} has Wordle feedback {marks} (G exact, Y misplaced, X absent).";
        string two = $"Against {target}, guesses {guess} and {second} have feedback {marks} and {other}. G is exact, Y misplaced, X absent.";
        string Sorted(IEnumerable<char> letters) => new(letters.OrderBy(letter => letter).ToArray());
        string Mask(Func<int, bool> predicate) => string.Concat(Enumerable.Range(0, 5).Select(i => predicate(i) ? "1" : "0"));
        switch (family)
        {
            case 153:
                return Answer($"What is {a}/{a + b} of {(a + b) * c}?", a * c, "Divide by the denominator then multiply by the numerator.");
            case 154:
            {
                const string vowels = "AEIOU";
                var reversed = new Queue<char>(target.Where(letter => vowels.Contains(letter)).Reverse());
                return Answer($"Reverse only the vowels of {target}, preserving consonant positions.", new string(target.Select(letter => vowels.Contains(letter) ? reversed.Dequeue() : letter).ToArray()), "Read vowels backwards and place them in their original slots.");
            }
            case 155:
                return Answer($"Decode the hexadecimal zero-based alphabet indices {string.Join(" ", target.Select(letter => (letter - 'A').ToString("X2")))}. A=00, B=01, through Z=19.", target, "Convert each hexadecimal value to its letter.");
            case 156:
                return Answer($"A box contains {a} blue and {b} red tokens. No token is both colors; {c} tokens are neither. How many tokens are there?", a + b + c, "The three sets are disjoint.");
            case 157:
                return Answer($"On a 10×10 grid with zero-based rows and columns, a tile at ({a},{b}) rotates 180 degrees. Enter row,column.", $"{9 - a},{9 - b}", "Subtract each coordinate from nine.");
            case 158:
            {
                string[] terms = { "barometer", "tachometer", "odometer", "hygrometer", "anemometer", "seismometer", "spectrometer", "micrometer", "altimeter", "thermometer", "voltmeter", "ammeter", "ohmmeter", "galvanometer", "dynamometer", "calorimeter", "densitometer", "pedometer", "speedometer", "chronometer", "sonometer", "lux meter", "rain gauge", "depth gauge", "flow meter", "pH meter", "clinometer", "manometer", "salinometer", "viscometer", "refractometer", "nephelometer", "radiometer", "torque wrench", "oximeter", "spirometer", "durometer", "polarimeter", "ceilometer", "pyrheliometer", "actinometer", "spherometer", "planimeter", "tachymeter", "osmometer", "saccharimeter", "potentiometer", "sphygmomanometer", "rheometer", "dilatometer", "tensiometer", "piezometer", "goniometer", "penetrometer", "sclerometer", "pycnometer", "audiometer", "turbidimeter", "bolometer", "pyranometer", "evaporimeter", "auxanometer", "magnetometer", "interferometer", "colorimeter", "stroboscope", "ombrometer", "nephometer", "actinograph", "ceiling projector", "Campbell–Stokes sunshine recorder", "disdrometer" , "gravimeter", "photometer", "conductivity meter", "sound level meter", "accelerometer", "diffractometer", "barograph", "hyetograph", "hypsometer", "porosimeter", "hydrometer", "psychrometer", "calorimeter", "densimeter" , "reflectometer", "interferometer", "dosimeter", "fluxmeter", "tintometer", "viscosimeter", "sacchimeter", "ebulliometer", "hygroscope", "pyrgeometer", "bolometer", "nephelometer", "thermoscope", "electrometer", "thermocouple", "strain gauge"};
                string[] uses = { "atmospheric pressure", "rotation speed", "distance traveled", "humidity", "wind speed", "ground motion", "a spectrum", "small lengths", "altitude", "temperature", "electric potential difference", "electric current", "electrical resistance", "small electric currents", "force produced by a motor on a test stand", "heat transferred", "optical density", "steps walked", "speed of travel", "precise time", "vibrating-string frequency relationships", "illuminance", "rainfall", "depth", "fluid flow rate", "acidity or alkalinity", "inclination angle", "pressure difference using a liquid column", "salt concentration", "viscosity", "refractive index", "light scattering by suspended particles", "radiant power", "applied fastening torque", "blood oxygen saturation", "volume of air exhaled during a breathing test", "indentation hardness of a material", "rotation of polarized light through a sample", "cloud base height", "direct solar irradiance", "radiant energy intensity", "radius of surface curvature", "area of a plane figure", "speed from elapsed travel time over a known distance", "osmotic pressure", "sugar concentration by optical rotation", "unknown voltage by balancing it against a known potential", "arterial blood pressure", "flow and deformation behavior of a material under applied stress", "dimensional change with temperature", "surface tension of a liquid", "pore-water pressure", "angles between two surfaces or lines", "resistance of material to penetration", "scratch hardness of a material", "density of a substance by known volume", "hearing thresholds across frequencies", "cloudiness of a liquid sample", "radiant power via heating", "solar irradiance on a plane", "rate of evaporation", "increase in plant length", "magnetic field strength or direction", "interference of waves to measure small differences", "color or concentration through optical absorption", "periodic motion by synchronized flashes", "precipitation depth", "cloud cover", "solar intensity plotted over time", "cloud base height by projecting a beam", "duration of bright sunshine on a recording card", "drop size distribution in precipitation" , "local gravitational acceleration", "visible-light intensity", "electrical conductivity of a solution", "sound pressure level", "acceleration or vibration", "crystal structure using diffraction angles", "atmospheric pressure plotted over time", "precipitation intensity plotted over time", "boiling point of a liquid", "porosity of a material", "specific gravity of a liquid", "relative humidity of air", "heat exchanged in a chemical reaction", "density of a substance" , "albedo of a surface", "wavelength by light interference", "cumulative radiation dose", "magnetic flux", "colour intensity of a solution", "viscosity of a liquid", "sucrose content of a solution", "boiling point elevation of a solution", "relative humidity", "net infrared radiation", "radiant energy", "turbidity of a liquid by light scattering", "temperature change without a numerical scale", "electric charge or potential difference", "temperature difference", "mechanical strain"};
                int index = random.Next(terms.Length);
                return Answer($"Which instrument measures {uses[index]}? Options: {string.Join(", ", terms)}.", terms[index], "Match the instrument to its measured quantity.");
            }
            case 159:
                return Answer($"A standard 52-card deck has 13 cards per suit. Remove {a} hearts and {b} spades. How many non-heart cards remain?", 39 - b, "Only the removal of spades reduces the non-heart count.");
            case 160:
                return Answer(pair + " How many positions are exact?", marks.Count(mark => mark == 'G'), "Count G marks.");
            case 161:
                return Answer(pair + " How many positions are misplaced?", marks.Count(mark => mark == 'Y'), "Count Y marks.");
            case 162:
                return Answer(pair + " How many positions are absent?", marks.Count(mark => mark == 'X'), "Count X marks.");
            case 163:
                return Answer(pair + " What is the first exact position (1–5, or 0 if none)?", marks.IndexOf('G') + 1, "Find the first G.");
            case 164:
                return Answer(pair + " What is the last exact position (1–5, or 0 if none)?", marks.LastIndexOf('G') + 1, "Find the last G.");
            case 165:
                return Answer(pair + " Write a five-digit mask, 1 for exact positions and 0 otherwise.", Mask(i => marks[i] == 'G'), "Mark every G with 1.");
            case 166:
                return Answer(pair + " List non-exact guess letters alphabetically, including repeats; enter NONE for an empty list.", marks.All(mark => mark == 'G') ? "NONE" : Sorted(guess.Where((_, i) => marks[i] != 'G')), "Remove exactly matched guess positions, then sort the remaining letters.");
            case 167:
                return Answer(pair + " List answer letters outside exact positions alphabetically, including repeats; enter NONE for an empty list.", marks.All(mark => mark == 'G') ? "NONE" : Sorted(target.Where((_, i) => marks[i] != 'G')), "Remove exact answer positions and sort the remaining letters.");
            case 168:
            {
                char letter = guess[random.Next(5)];
                return Answer(pair + $" How many occurrences of {letter} in the guess are confirmed by G or Y?", Enumerable.Range(0, 5).Count(i => guess[i] == letter && marks[i] != 'X'), "Only matched occurrences count.");
            }
            case 169:
                return Answer(two + " How many positions are exact in both rows?", Enumerable.Range(0, 5).Count(i => marks[i] == 'G' && other[i] == 'G'), "Count the intersection of exact positions.");
            case 170:
                return Answer(two + " How many positions are exact in either row?", Enumerable.Range(0, 5).Count(i => marks[i] == 'G' || other[i] == 'G'), "Count the union of exact positions once each.");
            case 171:
            {
                int index = random.Next(5);
                bool consistent = random.Next(2) == 0;
                char replacement = marks[index] == 'G' ? 'X' : 'G';
                string proposed = consistent ? marks : marks[..index] + replacement + marks[(index + 1)..];
                return Answer($"Wordle target {target}, guess {guess}: is the proposed feedback {proposed} correct? Enter YES or NO.", consistent ? "YES" : "NO", "Recompute feedback, allocating exact matches before misplaced letters.");
            }
            case 172:
            {
                string[] candidates = words.OrderBy(_ => random.Next()).Take(5).Append(target).Distinct().ToArray();
                string[] valid = candidates.Where(word => ScoreWordGuess(word, guess) == marks && ScoreWordGuess(word, second) == other).OrderBy(word => word, StringComparer.Ordinal).ToArray();
                return Answer($"Guesses {guess} and {second} produced {marks} and {other}. G exact, Y misplaced, X absent. Candidates: {string.Join(", ", candidates)}. List all compatible candidates alphabetically, separated by comma and space.", string.Join(", ", valid), "Both feedback rows must match a candidate exactly.");
            }
            case 173:
            {
                int left = a % 7, right = b % 7;
                return Answer($"A domino chain ends in {left}. Can a tile [{right}|{left}] be attached if tiles may rotate? Which value becomes the new end when its {left} end is attached?", right, "Attach the matching end; the other value remains exposed.");
            }
            case 174:
                return Answer($"In Othello, a row contains B, {string.Join(", ", Enumerable.Repeat("W", a))}, empty. Black places at the empty end. How many white discs flip along this row?", a, "The white run is bracketed by black discs.");
            case 175:
                return Answer($"How many moves are required at minimum to transfer {c} disks in standard three-peg Tower of Hanoi?", (1 << c) - 1, "The minimum is two to the disk count minus one.");
            case 176:
                return Answer($"A peg solitaire board has {a + b} pegs. After {b} legal jumps, each removing one jumped peg, how many pegs remain?", a, "Each jump reduces the total peg count by one.");
            case 177:
                return Answer($"A player completes {a} previously unclaimed boxes in Dots and Boxes, then completes {b} more. How many boxes did the player claim?", a + b, "Each newly completed box contributes one point.");
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Generates the nine-family follow-up batch without altering historical generator IDs.</summary>
    /// <param name="random">Seedable parameter source.</param>
    /// <param name="family">Stable ID 178 through 186.</param>
    /// <returns>A self-contained optional question and its answer.</returns>
    private static FocusExitPuzzleSpec GenerateEqualizedBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Answer(string question, object answer, string explanation) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", "Use the stated rule.", explanation);

        int a = random.Next(2, 20);
        int b = random.Next(2, 20);
        int c = random.Next(2, 20);
        string first = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        string second = FiveLetterWords[random.Next(FiveLetterWords.Length)];

        switch (family)
        {
            case 178:
            {
                int[] values = { a, b, c, random.Next(2, 20), random.Next(2, 20) };
                return Answer($"Find the median of these five values: {string.Join(", ", values)}.", values.OrderBy(value => value).ElementAt(2), "Sort the five values and take the third, including repeated values.");
            }
            case 179:
            {
                string[] candidates = FiveLetterWords.Where(word => word[0] != first[0]).ToArray();
                second = candidates[random.Next(candidates.Length)];
                return Answer($"Exchange the FIRST letters of {first} and {second}. Preserve all other letters. Enter both resulting strings separated by one space; they need not be words.", $"{second[0]}{first[1..]} {first[0]}{second[1..]}", "Exchange only the initial letters of the two strings.");
            }
            case 180:
            {
                string message = string.Concat(first.Select(letter => new string(letter, random.Next(1, 5))));
                var runs = new List<string>();
                for (int i = 0; i < message.Length;)
                {
                    int end = i + 1;
                    while (end < message.Length && message[end] == message[i])
                        end++;
                    runs.Add($"{message[i]}{end - i}");
                    i = end;
                }
                return Answer($"Decode this run-length encoded message: {string.Join(" ", runs)}. Each letter is followed by its repetition count.", message, "Expand each run in order, including all repeated letters.");
            }
            case 181:
            {
                int start = a;
                int end = start + b;
                int otherStart = start + random.Next(1, b);
                int otherEnd = otherStart + c;
                return Answer($"Two rooms are available at integer time slots. Room A: {start} through {end}, inclusive. Room B: {otherStart} through {otherEnd}, inclusive. What is the LAST slot available in both?", Math.Min(end, otherEnd), "The overlap ends at the earlier of the two inclusive end slots.");
            }
            case 182:
            {
                int row = random.Next(2, 6);
                int column = random.Next(2, 6);
                int dr = random.Next(2) == 0 ? -2 : 2;
                int dc = random.Next(2) == 0 ? -1 : 1;
                if (random.Next(2) == 0)
                    (dr, dc) = (dr / 2, dc * 2);
                return Answer($"On an 8×8 board numbered zero through seven, a knight at ({row},{column}) makes a legal move {Math.Abs(dr)} row(s) {(dr < 0 ? "up" : "down")} and {Math.Abs(dc)} column(s) {(dc < 0 ? "left" : "right")}. Enter destination row,column.", $"{row + dr},{column + dc}", "Apply the two specified signed coordinate offsets.");
            }
            case 183:
            {
                string[] examples = { "The [owl] flew silently.", "A [lantern] lit the hall.", "The [river] winds north.", "Their [courage] impressed us.", "The children [laughed].", "She [writes] daily.", "They [built] a bridge.", "We [waited] outside.", "A [bright] lamp glowed.", "The [narrow] path curved.", "A [gentle] breeze blew.", "The [wooden] chair creaked.", "He walked [slowly].", "She answered [politely].", "They arrived [early].", "He spoke [quietly].", "The book is [under] the desk.", "She walked [through] the gate.", "He sat [beside] me.", "We stood [behind] the fence.", "Tea [and] coffee are available.", "I stayed [because] it rained.", "He left [although] it was early.", "I waited [until] she arrived.", "The [harbor] was quiet.", "She [smiled] warmly.", "A [silver] cup stood nearby.", "She listened [carefully].", "She sat [beside] us.", "Tea [and] coffee arrived.", "The [peninsula] is rocky.", "We [sketched] quietly.", "The [nimble] cat climbed.", "A fox ran [swiftly].", "Rest [beneath] the tree.", "Will you walk [or] cycle?", "The [bridge] spans the river.", "She [folded] the map.", "The [patient] reader waited.", "He spoke [softly].", "He walked [past] the gate.", "She wrote [while] he read.", "The [lantern] glowed brightly.", "The bird [landed] quietly.", "The [luminous] pendant gleamed.", "They arrived [punctually].", "They sat [near] us.", "Stay [unless] it rains.", "The [otter] dives.", "Seabirds [glide] overhead.", "A [narrow] path winds uphill.", "He waited [quietly] nearby.", "She rested [against] the wall.", "We waited [because] the gate was locked.", "The [harp] sounded softly.", "They [wove] a mat.", "A [dusty] path winds uphill.", "He waited [patiently] nearby.", "She sat [beside] the stove.", "We left [although] it rained.", "The [folio] lay open.", "We [stitched] the seam." , "The [careful] archivist labelled the folio.", "She read [quietly] beside the window.", "He stood [within] the marked boundary.", "We stayed [because] the storm continued.", "The [archivist] sealed the box.", "They [polished] the brass.", "The [brisk] wind cooled the room.", "She answered [calmly].", "The keys rested [under] the lamp.", "We waited [although] the rain had stopped.", "The [compass] pointed north.", "They [gathered] the leaves.", "The [diligent] archivist checked the index.", "She [carefully] stacked the folios." , "The boots stood [beside] the door.", "We waited [while] the rain passed.", "The [lantern] swayed gently.", "They [whispered] during the film.", "A [fragrant] herb grew by the gate.", "They walked [briskly] along the shore." , "The [garden] stayed quiet at dusk.", "She listened [while] the kettle boiled.", "The [anchorage] sheltered the boats.", "The sailors [mended] the sail.", "The [careful] reader checked the index.", "She listened [quietly] while the kettle boiled.", "The notes rested [upon] the desk.", "She reviewed the cards [although] the room was noisy.", "The [garden] needs water.", "She [jogged] around the park."};
                string[] parts = { "noun", "verb", "adjective", "adverb", "preposition", "conjunction" };
                int index = random.Next(examples.Length);
                string answer = parts[index < 24 ? index / 4 : (index - 24) % parts.Length];
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Identify the part of speech of the bracketed word: {examples[index]}", answer, "Consider its role in this sentence.", $"In this sentence the word functions as a {answer}.") { Choices = parts });
            }
            case 184:
            {
                int[] values = { random.Next(2, 11), random.Next(2, 11), random.Next(2, 11) };
                int total = values.Sum() + 1;
                if (total + 10 <= 21)
                    total += 10;
                return Answer($"In blackjack, a hand has one ace and three other cards worth {string.Join(", ", values)} points. Ace counts as 1 or 11; choose the highest total not above 21 if possible, otherwise the lowest total. What is the hand total?", total, "Count the ace as eleven only when the resulting total is at most twenty-one.");
            }
            case 185:
            {
                string revealed = string.Concat(first.Select(letter => letter == first[0] ? letter : '_'));
                char absent = Enumerable.Range('A', 26).Select(value => (char)value).First(letter => !first.Contains(letter));
                string[] candidates = FiveLetterWords.OrderBy(_ => random.Next()).Take(7).Append(first).Distinct().OrderBy(word => word, StringComparer.Ordinal).ToArray();
                string[] matches = candidates.Where(word => !word.Contains(absent) && string.Concat(word.Select(letter => letter == first[0] ? letter : '_')) == revealed).ToArray();
                return Answer($"Hangman shows {revealed} after guessing {first[0]}; {absent} is confirmed absent. Candidates: {string.Join(", ", candidates)}. List ALL possible words alphabetically, separated by comma and space.", string.Join(", ", matches), "All occurrences of the guessed letter must appear at the displayed positions, and the missed letter cannot occur.");
            }
            case 186:
            {
                int row = random.Next(2, 5);
                int column = random.Next(2, 5);
                string[] directions = { "up", "right", "down", "left" };
                (int Row, int Column)[] offsets = { (-1, 0), (0, 1), (1, 0), (0, -1) };
                int direction = random.Next(4);
                var offset = offsets[direction];
                return Answer($"In Sokoban on an empty 7×7 grid (zero-based coordinates), a box is at ({row},{column}) and the player is at ({row - offset.Row},{column - offset.Column}). The player moves {directions[direction]} once, pushing the box. Enter the box's new row,column.", $"{row + offset.Row},{column + offset.Column}", "A push moves the box one square in the player's direction.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Generates the next nine-category balanced batch, preserving all earlier generator identities.</summary>
    /// <param name="random">Seedable parameter source.</param>
    /// <param name="family">Stable generator ID from 187 through 195.</param>
    /// <returns>Optional question with a computed answer and explanation.</returns>
    private static FocusExitPuzzleSpec GenerateStudyBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Answer(string question, object answer, string explanation) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", "Use the stated rule.", explanation);
        int a = random.Next(2, 20);
        int b = random.Next(2, 20);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 187:
            {
                int low = Math.Min(a, b);
                int high = Math.Max(a, b);
                int weight = random.Next(2, 6);
                int other = random.Next(2, 6);
                int first = low * (weight + other);
                int second = high * (weight + other);
                return Answer($"Find the weighted mean of {first} (weight {weight}) and {second} (weight {other}).",
                    low * weight + high * other, "Multiply each value by its weight, add the products, and divide by the total weight.");
            }
            case 188:
            {
                string second = FiveLetterWords[random.Next(FiveLetterWords.Length)];
                string combined = string.Concat(word.Zip(second, (x, y) => new string(new[] { x, y })));
                return Answer($"Read letters at even-numbered positions (counting from one): {combined}.", second,
                    "Take positions 2, 4, 6, 8 and 10.");
            }
            case 189:
            {
                string encoded = string.Join(" ", word.Select(letter => Convert.ToString(letter, 2).PadLeft(8, '0')));
                return Answer($"Decode the ASCII binary bytes: {encoded}. Each eight-bit value represents an uppercase English letter.", word,
                    "Convert each byte to its integer ASCII value, where A is 65.");
            }
            case 190:
            {
                int[] left = Enumerable.Range(1, 18).OrderBy(_ => random.Next()).Take(5).OrderBy(value => value).ToArray();
                int[] right = Enumerable.Range(1, 18).OrderBy(_ => random.Next()).Take(5).OrderBy(value => value).ToArray();
                int[] union = left.Union(right).OrderBy(value => value).ToArray();
                return Answer($"Set A: {string.Join(", ", left)}. Set B: {string.Join(", ", right)}. List all members of A UNION B in ascending order, separated by comma and space.",
                    string.Join(", ", union), "Include every member of either set, once.");
            }
            case 191:
            {
                int row = random.Next(8), column = random.Next(8), otherRow = random.Next(8), otherColumn = random.Next(8);
                return Answer($"On a grid without obstacles, move only horizontally or vertically. How many unit steps is the shortest route from ({row},{column}) to ({otherRow},{otherColumn})?",
                    Math.Abs(row - otherRow) + Math.Abs(column - otherColumn), "Add the absolute differences of the row and column coordinates.");
            }
            case 192:
            {
                (string Base, string Comparative, string Superlative)[] degrees =
                {
                    ("small","smaller","smallest"), ("large","larger","largest"), ("tall","taller","tallest"), ("short","shorter","shortest"),
                    ("fast","faster","fastest"), ("slow","slower","slowest"), ("wide","wider","widest"), ("narrow","narrower","narrowest"),
                    ("bright","brighter","brightest"), ("dark","darker","darkest"), ("cold","colder","coldest"), ("warm","warmer","warmest"),
                    ("deep","deeper","deepest"), ("shallow","shallower","shallowest"), ("young","younger","youngest"), ("strong","stronger","strongest"),
                    ("weak","weaker","weakest"), ("quiet","quieter","quietest"), ("hard","harder","hardest"), ("soft","softer","softest"),
                    ("sweet","sweeter","sweetest"), ("bitter","more bitter","most bitter"), ("good","better","best"), ("bad","worse","worst"),
                    ("careful","more careful","most careful"), ("useful","more useful","most useful"), ("high","higher","highest"), ("low","lower","lowest"), ("clean","cleaner","cleanest"), ("brave","braver","bravest"), ("long","longer","longest"), ("near","nearer","nearest"), ("loud","louder","loudest"), ("cheap","cheaper","cheapest"), ("ripe","riper","ripest"), ("fierce","fiercer","fiercest"), ("bold","bolder","boldest"), ("smooth","smoother","smoothest"), ("steady","steadier","steadiest"), ("gentle","gentler","gentlest"), ("dim","dimmer","dimmest"), ("thin","thinner","thinnest"), ("sour","sourer","sourest"), ("neat","neater","neatest"), ("crisp","crisper","crispest"), ("pale","paler","palest"), ("tame","tamer","tamest"), ("loose","looser","loosest"),
                    ("firm","firmer","firmest"), ("faint","fainter","faintest"),
                    ("fuzzy","fuzzier","fuzziest"), ("mild","milder","mildest"),
                    ("sharp","sharper","sharpest"), ("flat","flatter","flattest"), ("rough","rougher","roughest"), ("thick","thicker","thickest"),
                    ("dusty","dustier","dustiest"), ("thorny","thornier","thorniest"),
                    ("gritty","grittier","grittiest"), ("windy","windier","windiest"),
                    ("calm","calmer","calmest"), ("plain","plainer","plainest"),
                    ("bright-eyed","more bright-eyed","most bright-eyed"), ("patient","more patient","most patient"),
                    ("misty","mistier","mistiest"), ("stout","stouter","stoutest"),
                    ("tidy","tidier","tidiest"), ("humble","humbler","humblest"),
                    ("tender","tenderer","tenderest"), ("simple","simpler","simplest"),
                    ("busy","busier","busiest"), ("happy","happier","happiest"),
                    ("mellow","mellower","mellowest"), ("clever","cleverer","cleverest"),
                    ("tall","taller","tallest"), ("graceful","more graceful","most graceful"),
                    ("brave","braver","bravest"),
                    ("calm","calmer","calmest"),
                    ("kind","kinder","kindest"),
                    ("polite","politer","politest"),
                    ("fresh","fresher","freshest"),
                    ("sturdy","sturdier","sturdiest"),
                    ("thoughtful","more thoughtful","most thoughtful"),
                    ("lively","livelier","liveliest")
                    , ("curly","curlier","curliest"), ("hungry","hungrier","hungriest"), ("eager","more eager","most eager"), ("cheerful","more cheerful","most cheerful"), ("silly","sillier","silliest"), ("tiny","tinier","tiniest")};
                var item = degrees[random.Next(degrees.Length)];
                return Answer($"Complete the adjective series: {item.Base}, {item.Comparative}, ___. Enter the corresponding superlative.", item.Superlative,
                    "The final entry is the superlative degree corresponding to the given comparative.");
            }
            case 193:
            {
                int first = random.Next(1, 12);
                int last = random.Next(first + 1, 14);
                return Answer($"A standard 52-card deck has four cards of each rank, ace=1 through king=13. How many cards have ranks from {first} through {last}, inclusive?",
                    (last - first + 1) * 4, "Count the inclusive ranks, then multiply by four suits.");
            }
            case 194:
            {
                char[] misses = Enumerable.Range('A', 26).Select(value => (char)value).Where(letter => !word.Contains(letter))
                    .OrderBy(_ => random.Next()).Take(3).ToArray();
                string[] candidates = FiveLetterWords.OrderBy(_ => random.Next()).Take(6).Append(word).Distinct().OrderBy(value => value, StringComparer.Ordinal).ToArray();
                string[] matches = candidates.Where(value => !misses.Any(value.Contains)).ToArray();
                return Answer($"The answer contains NONE of these letters: {string.Join(", ", misses)}. Candidates: {string.Join(", ", candidates)}. List all remaining candidates alphabetically, comma and space separated.",
                    string.Join(", ", matches), "Remove every candidate containing at least one excluded letter.");
            }
            case 195:
            {
                int row = random.Next(1, 6), column = random.Next(1, 6);
                (int R, int C)[] neighbors = { (row-1,column), (row+1,column), (row,column-1), (row,column+1) };
                int free = random.Next(neighbors.Length);
                string blocked = string.Join("; ", neighbors.Where((_, index) => index != free).Select(cell => $"({cell.R},{cell.C})"));
                return Answer($"Tents puzzle on a zero-based 7×7 grid: one tree is at ({row},{column}). Its tent must occupy an orthogonally adjacent square. These three squares are blocked: {blocked}. Enter the only legal tent square as row,column.",
                    $"{neighbors[free].R},{neighbors[free].C}", "The remaining orthogonal neighbor is the only legal placement under the stated rules.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the nine optional agenda-pass families from reproducible input values.</summary>
    /// <param name="random">Source of the puzzle's parameters.</param>
    /// <param name="family">Stable generator identity from 214 to 222.</param>
    /// <returns>A question with its corresponding answer and solving rule.</returns>
    private static FocusExitPuzzleSpec GenerateAgendaBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        int a = random.Next(2, 18), b = random.Next(2, 18);
        switch (family)
        {
            case 214:
            {
                int minutes = a;
                while (minutes % b != 0) minutes += a;
                return Make($"Two bells ring now and repeat every {a} and {b} minutes. When do they next coincide, in minutes?",
                    minutes, "Look for a common multiple.", $"{minutes} is the first positive multiple of both intervals.");
            }
            case 215:
            {
                string other = FiveLetterWords[random.Next(FiveLetterWords.Length)];
                string result = string.Concat(word.Zip(other, (x, y) => $"{x}{y}"));
                return Make($"Weave {word} and {other} one letter at a time, starting with the first word. Enter the result.",
                    result, "Alternate between words.", "Read the two words column by column from left to right.");
            }
            case 216:
            {
                string split = $"{word[0]}{word[2]}{word[4]}{word[1]}{word[3]}";
                return Make($"Decode {split}. The sender wrote positions 1, 3, 5 followed by 2, 4.",
                    word, "Split after three letters.", "Place the last two symbols in the even positions.");
            }
            case 217:
            {
                int start = random.Next(8, 16), duration = random.Next(1, 5);
                return Make($"A room opens at {start}:00 and closes at {start + duration}:00. A meeting needs {duration} whole hours. Which starting hour works?",
                    start, "Use the entire booking window.", "The meeting must start when the room opens.");
            }
            case 218:
            {
                int size = Math.Max(a, b) + random.Next(1, 7);
                return Make($"On a {size} by {size} grid, a dot is at row {a}, column {b}. Rotate clockwise 90 degrees. What is its new column? Count from 1 at top left.",
                    size + 1 - a, "The top edge becomes the right edge.", "Subtract the old row from the grid size plus one.");
            }
            case 219:
            {
                var entries = FiveLetterWords.Where(value => value != word).OrderBy(_ => random.Next()).Take(5).OrderBy(value => value, StringComparer.Ordinal).ToArray();
                int rank = entries.Count(value => string.CompareOrdinal(value, word) < 0) + 1;
                return Make($"Insert {word} alphabetically into {string.Join(", ", entries)}. What position does it occupy, counting from 1?",
                    rank, "Compare the first differing letters.", $"{rank - 1} words come before the inserted word.");
            }
            case 220:
            {
                int removed = random.Next(1, 14), added = random.Next(1, 14);
                return Make($"Cards have face values 1–13. Your hand totals {a + b + removed}. Replace a {removed} with a {added}. What is the new total?",
                    a + b + added, "Remove the old value first.", $"Subtract {removed} and add {added}.");
            }
            case 221:
            {
                int index = random.Next(1, 4);
                var pattern = word.ToCharArray();
                pattern[index] = '?';
                int shift = (word[index] - word[index - 1] + 26) % 26;
                return Make($"In {new string(pattern)}, the missing letter is {shift} steps forward from its left neighbor, wrapping Z to A. Which letter?",
                    word[index], "Zero steps means the same letter.", $"Advance {shift} places from {word[index - 1]}.");
            }
            case 222:
            {
                int maximum = random.Next(2, 7);
                int tokens = random.Next(1, 10) * (maximum + 1) + random.Next(1, maximum + 1);
                return Make($"One pile has {tokens} tokens. Alternate taking 1 to {maximum}. Last token wins. How many must you take first to force a win?",
                    tokens % (maximum + 1), $"Leave a multiple of {maximum + 1}.", $"Make each pair of later turns remove {maximum + 1} tokens.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Constructs a voluntary puzzle from the journal cluster's nine category additions.</summary>
    /// <param name="random">Seedable input for reproducible prompts and answers.</param>
    /// <param name="family">Generator ID between 223 and 231.</param>
    /// <returns>Matching prompt, answer and reasoning for the selected family.</returns>
    private static FocusExitPuzzleSpec GenerateJournalBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object answer, string hint, string explanation) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, explanation);
        int a = random.Next(2, 25), b = random.Next(2, 25);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 223:
            {
                int mean = random.Next(18, 51);
                return Make($"The mean of {a}, {b} and a missing number is {mean}. What is missing?",
                    3 * mean - a - b, "Find the total first.", $"Subtract {a + b} from {3 * mean}.");
            }
            case 224:
            {
                char marker = Enumerable.Range('A', 26).Select(code => (char)code).First(c => !word.Contains(c));
                string encoded = word.Insert(random.Next(1, 5), new string(marker, 2));
                return Make($"In {encoded}, cancel the adjacent pair of {marker} letters. What five letters remain?",
                    word, "Keep all other letters in order.", $"Only the inserted {marker}{marker} pair is removed.");
            }
            case 225:
            {
                string code = string.Join(" ", word.Select(letter => 'Z' - letter + 1));
                return Make($"Read {code} using Z=1, Y=2 through A=26.", word,
                    "Count backwards from Z.", "Subtract each number from 27 to obtain its ordinary alphabet position.");
            }
            case 226:
            {
                int gap = random.Next(12, 90);
                int buffer = random.Next(1, gap / 2);
                return Make($"Two events are {gap} minutes apart. Reserve {buffer} minutes at each end of the gap. How many minutes can you use?",
                    gap - buffer * 2, "Allow both buffers.", $"The two buffers take {buffer * 2} minutes.");
            }
            case 227:
                return Make($"A rectangle on grid lines is {a} squares wide by {b} high. How many grid intersections are strictly inside?",
                    (a - 1) * (b - 1), "Exclude both edges on each axis.", $"There are {a - 1} interior columns and {b - 1} interior rows.");
            case 228:
            {
                int number = random.Next(1, 500);
                string ending = number % 100 is 11 or 12 or 13 ? "th" :
                    (number % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
                return Make($"Write {number} as an English ordinal using digits and the two-letter ending.",
                    $"{number}{ending}", "Check the final two digits before the units digit.", "11, 12 and 13 take th even in larger numbers.");
            }
            case 229:
            {
                int hearts = random.Next(1, 13), others = random.Next(1, 40);
                return Make($"From 52 cards remove {hearts} hearts and {others} non-hearts. What fraction of the remaining cards are hearts? Enter remaining hearts/remaining cards without simplifying.",
                    $"{13 - hearts}/{52 - hearts - others}", "Start with thirteen hearts.", "Remove hearts from the numerator and all removed cards from the denominator.");
            }
            case 230:
            {
                int position = random.Next(1, 4);
                string prefix = word[..(position + 1)], suffix = word[position..];
                return Make($"A five-letter word starts with {prefix} and ends with {suffix}. Which word fits both clues?",
                    word, "Overlap one letter.", $"The final letter of {prefix} is the first of {suffix}.");
            }
            case 231:
            {
                int steps = random.Next(a + 1, a * 5);
                int phase = steps % (2 * a);
                return Make($"Move from 0 toward {a} on a straight track, reversing instantly at either end. Where are you after {steps} unit steps?",
                    Math.Min(phase, 2 * a - phase), "A round trip ends back at zero.", $"A full trip takes {2 * a} steps. Reflect any remainder beyond {a}.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates a new optional challenge for each of the nine existing categories.</summary>
    /// <param name="random">Seedable source of parameters.</param>
    /// <param name="family">Stable generator ID from 277 through 285.</param>
    /// <returns>A question, canonical answer and explanation.</returns>
    private static FocusExitPuzzleSpec GenerateMorningBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object answer, string explanation) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", explanation, explanation);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        int a = random.Next(2, 16);
        switch (family)
        {
            case 277:
            {
                int initial = 10000 * a, p = random.Next(1, 30), q = random.Next(1, 30);
                int result = initial * (100 + p) / 100 * (100 + q) / 100;
                return Make($"Start with {initial} points. Increase by {p}% and then by {q}% of the new amount. What is the final whole-number total?", result,
                    "Apply each percentage to the current amount, not the original amount.");
            }
            case 278:
            {
                string other = FiveLetterWords[random.Next(FiveLetterWords.Length)];
                string interleaved = string.Concat(word.Zip(other, (left, right) => new string(new[] { left, right })));
                int count = interleaved.Where((letter, index) => index % 2 == 0 && "AEIOU".Contains(letter)).Count();
                return Make($"In {interleaved}, count vowels (A,E,I,O,U only) in odd-numbered positions, counting from 1.", count, "Inspect positions 1, 3, 5, 7 and 9.");
            }
            case 279:
            {
                int key = random.Next(1, 26);
                string encoded = string.Concat(word.Reverse().Select(letter => (char)('A' + (25 - (letter - 'A') + key) % 26)));
                return Make($"Decode {encoded}: shift each letter back {key} (wrapping), replace each with its opposite alphabet letter (A↔Z), then reverse the result.", word,
                    "Undo the shift, the alphabet complement and finally the reversal.");
            }
            case 280:
            {
                int total = random.Next(6, 30), before = random.Next(1, total - 2), after = random.Next(1, total - before);
                return Make($"There are {total} people in a line. Exactly {before} stand before Ada. Ben stands {after} positions after Ada. How many stand behind Ben?", total - before - after - 1,
                    "Ada occupies position before+1; add the offset and subtract that position from the total.");
            }
            case 281:
            {
                int width = random.Next(3, 25), height = random.Next(3, 25);
                int x = random.Next(width), y = random.Next(height), tx = random.Next(width), ty = random.Next(height);
                int dx = Math.Abs(tx - x), dy = Math.Abs(ty - y);
                return Make($"On a {width} by {height} grid with zero-based coordinates, move from ({x},{y}) to ({tx},{ty}). A move may travel one cell orthogonally or diagonally. What is the minimum number of moves?", Math.Max(dx, dy),
                    "Each move reduces each coordinate difference by at most one; diagonal steps reduce both.");
            }
            case 282:
            {
                string root = word.ToLowerInvariant();
                return Make($"In the compound word form {root}-like, identify the base word before the suffix-like combining element. Give only the base word.", root, "Remove the stated combining element -like and its hyphen.");
            }
            case 283:
            {
                int rank = random.Next(1, 14), target = random.Next(1, 14);
                return Make($"On a circular rank track Ace=1 through King=13, advancing from King returns to Ace. Starting at rank {rank}, how many forward steps reach rank {target} for the first time (0 if already there)?", (target - rank + 13) % 13,
                    "Subtract the starting rank and reduce the difference modulo thirteen.");
            }
            case 284:
            {
                int first = random.Next(4), second = random.Next(first + 1, 5);
                char[] clue = word.ToCharArray(); clue[first] = clue[second] = '?';
                return Make($"Complete {new string(clue)}. Reading the two blanks from right to left gives {word[second]}{word[first]}. Give the whole word.", word,
                    "Reverse the clue pair, and fill the two blanks left to right.");
            }
            case 285:
            {
                int left = random.Next(1, 9), right = random.Next(1, 9);
                string line = "B" + new string('W', left) + "." + new string('W', right) + "B";
                return Make($"In a straight line on a custom Reversi board {line} (B=black, W=white, .=empty), Black places a disc in the empty cell. Considering only this line, how many white discs flip in both directions combined?", left + right,
                    "Each run is bracketed by the new disc and a black disc at its far end.");
            }
            default: throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates one distinct seed-driven challenge in each existing category.</summary>
    /// <param name="random">Seedable source of puzzle values.</param>
    /// <param name="family">Stable family ID from 268 through 276.</param>
    /// <returns>Question with canonical text answer and explanation.</returns>
    private static FocusExitPuzzleSpec GenerateExitBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object answer, string explanation) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", explanation, explanation);
        int a = random.Next(2, 12), b = random.Next(2, 12), c = random.Next(2, 12);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 268:
            {
                int multiplier = random.Next(2, 20);
                return Make($"Three people share {multiplier * (a + b + c)} tokens in the ratio {a}:{b}:{c}. How many does the second person receive?", multiplier * b,
                    $"Each ratio unit is {multiplier} tokens. Multiply by {b}.");
            }
            case 269:
            {
                string pair = word[..2];
                string text = word + pair + FiveLetterWords[random.Next(FiveLetterWords.Length)] + pair;
                int count = Enumerable.Range(0, text.Length - 1).Count(i => text.AsSpan(i, 2).SequenceEqual(pair.AsSpan()));
                return Make($"Count occurrences of the adjacent letter pair {pair} in {text}. Count overlapping matches.", count, "Inspect each adjacent two-letter window, including overlaps.");
            }
            case 270:
            {
                int shift = random.Next(1, word.Length);
                string rotated = word[shift..] + word[..shift];
                string encoded = string.Concat(rotated.Select(letter => (char)('A' + (letter - 'A' + a) % 26)));
                return Make($"Decode {encoded}: shift every letter back {a} alphabet positions (wrap A to Z), then rotate right {shift} positions.", word,
                    $"The alphabet step yields {rotated}; reversing the rotation gives {word}.");
            }
            case 271:
            {
                int start = random.Next(1, 12), end = start + random.Next(2, 8);
                int p = random.Next(0, start), q = end + random.Next(1, 5);
                return Make($"Three people are available in inclusive hourly slots {p}–{end}, {start}–{q}, and {start + 1}–{end - 1}. What is the first slot all three can attend?", start + 1,
                    "Take the latest start and verify it does not exceed the earliest end.");
            }
            case 272:
            {
                int width = random.Next(3, 22), height = random.Next(3, 22);
                int x = random.Next(width), y = random.Next(height);
                return Make($"A {width} by {height} rectangular grid of cells uses zero-based coordinates. Start at ({x},{y}) and move one cell right and one cell up on each move. How many diagonal moves can you make before the next move would leave the grid?",
                    Math.Min(width - 1 - x, y), "The shorter remaining horizontal or vertical distance determines the number of moves.");
            }
            case 273:
            {
                string[] roots = { "certain", "able", "known", "clear", "fair", "safe", "kind", "even", "fit", "wise", "real", "seen", "heard", "done", "read", "told", "tied", "bent", "broken", "paid", "written", "named", "tested", "marked", "listed", "used", "locked", "covered", "opened", "packed", "folded", "washed", "cooked", "mixed", "sorted", "checked", "friendly", "pleasant", "tidy", "happy", "lucky", "steady", "usual", "willing", "fastened", "wrapped", "buttoned", "polished", "attended", "claimed", "addressed", "announced", "sealed", "plugged", "laced", "stitched", "invited", "charted", "funded", "painted", "furled", "bolted" , "tucked", "mended", "latched", "trimmed", "stamped", "sanded", "creased", "chipped", "cut", "glued", "carved", "forged", "afraid", "sure" , "bend", "wind", "ripe", "well", "clean", "true" , "tangled", "twisted", "easy", "equal", "finished", "common", "natural", "official", "hurt", "armed"};
                string root = roots[random.Next(roots.Length)];
                return Make($"Form the word by adding the negative or reversing prefix un- directly to {root} (no hyphen).", "un" + root,
                    "Join the stated prefix and base word.");
            }
            case 274:
            {
                int first = random.Next(1, 14), second = random.Next(1, 14), third = random.Next(1, 14), replacement = random.Next(1, 14);
                return Make($"A hand contains ranks {first}, {second}, {third} (Ace=1, Jack=11, Queen=12, King=13). Replace the second card with rank {replacement}. What is the new rank sum?", first + replacement + third,
                    "Retain the first and third rank and substitute the new second rank.");
            }
            case 275:
            {
                string Signature(string value) => string.Concat(value.Select(letter => (char)('A' + value.Distinct().ToList().IndexOf(letter))));
                string pattern = Signature(word);
                string[] options = FiveLetterWords.Where(candidate => Signature(candidate) != pattern)
                    .OrderBy(_ => random.Next()).Take(3).Append(word).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"Which word has repetition pattern {pattern}? The first distinct letter is A, the next new letter B, and so on. Repeated letters reuse their original symbol.",
                    word, "Compare which positions contain the same letter, not the actual letters.", $"{word} has structure {pattern}.") { Choices = options });
            }
            case 276:
            {
                int run = random.Next(3, 18);
                int width = random.Next(run + 1, run * 2 + 1);
                return Make($"A nonogram row of width {width} has exactly one filled run of length {run}. How many cells must be filled in every possible legal placement?",
                    Math.Max(0, 2 * run - width), "Intersect the leftmost and rightmost placements of the single run.");
            }
            default: throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates a seed-driven optional challenge in each category for the navigation pass.</summary>
    /// <param name="random">Source of variable challenge inputs.</param>
    /// <param name="family">Stable generator ID from 259 through 267.</param>
    /// <returns>Self-contained question with its canonical answer and reasoning.</returns>
    private static FocusExitPuzzleSpec GenerateNavigationBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object answer, string explanation) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", explanation, explanation);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        int a = random.Next(2, 20), b = random.Next(2, 20);
        switch (family)
        {
            case 259:
            {
                int[] values = Enumerable.Range(0, 8).Select(_ => random.Next(1, 90) * 2).OrderBy(value => value).ToArray();
                return Make($"Find the interquartile range of these eight ordered values: {string.Join(", ", values)}. Q1 is the median of the first four and Q3 the median of the last four. Subtract Q1 from Q3.", (values[5] + values[6] - values[1] - values[2]) / 2, "Average the middle two values in each half, then subtract the lower quartile from the upper.");
            }
            case 260:
            {
                int best = 1, run = 1;
                for (int index = 1; index < word.Length; index++)
                {
                    run = word[index] > word[index - 1] ? run + 1 : 1;
                    best = Math.Max(best, run);
                }
                return Make($"In {word}, what is the length of the longest contiguous run of letters in strictly increasing alphabetical order? A single letter counts as a run of length one.", best, "Start a new run whenever the next letter is equal or earlier in the alphabet.");
            }
            case 261:
            {
                int[] positions = Enumerable.Range(0, word.Length).OrderBy(_ => random.Next()).ToArray();
                string scrambled = new(positions.Select(index => word[index]).ToArray());
                return Make($"The letters {scrambled} were taken from original positions {string.Join(", ", positions.Select(index => index + 1))}, in that order. Reconstruct the original word.", word, "Put each displayed letter into its stated original position.");
            }
            case 262:
            {
                bool exception = random.Next(2) == 0, overrideRule = random.Next(2) == 0;
                return Make($"In a fictional code system, code {word} is admitted unless it has a restriction. An explicit override admits it even if restricted. Restriction: {(exception ? "present" : "absent")}. Override: {(overrideRule ? "present" : "absent")}. Is this code admitted? Answer YES or NO.", !exception || overrideRule ? "YES" : "NO", "A restriction blocks admission only when no explicit override applies.");
            }
            case 263:
            {
                int height = random.Next(2, 15), secondHeight = random.Next(1, height + 1);
                return Make($"Join a {a} by {height} rectangle and a {b} by {secondHeight} rectangle along a shared edge of length {secondHeight}, without overlap. What is their combined outer perimeter?", 2 * (a + height + b + secondHeight) - 2 * secondHeight, "Add the individual perimeters and subtract the common edge twice.");
            }
            case 264:
            {
                int pages = random.Next(2, 100);
                return Make($"Write the compound adjective for a book containing {pages} pages, using digits and a hyphen in standard English: a ___ book.", $"{pages}-page", "Use a singular unit noun in a hyphenated compound adjective before another noun.");
            }
            case 265:
            {
                int red = random.Next(0, 20), black = random.Next(0, 20);
                return Make($"A standard 52-card deck has had exactly {red} red cards and {black} black cards removed. How many ordered choices of one remaining red card followed by one remaining black card are possible?", (26 - red) * (26 - black), "Multiply the remaining red and black counts; their colors guarantee distinct cards.");
            }
            case 266:
            {
                int Vowels(string value) => value.Count(letter => "AEIOU".Contains(letter));
                int count = Vowels(word);
                char terminal = word[^1];
                string[] options = FiveLetterWords.Where(value => value != word && (Vowels(value) != count || value[^1] != terminal)).OrderBy(_ => random.Next()).Take(3).Append(word).OrderBy(_ => random.Next()).ToArray();
                return Make($"Choose the only word ending in {terminal} with exactly {count} letters from A,E,I,O,U (Y does not count): {string.Join(", ", options)}.", word, "Check the final letter and count the stated vowels, including repetitions.");
            }
            case 267:
            {
                int width = random.Next(6, 13), length = random.Next(2, 5);
                bool[] blocked = Enumerable.Range(0, width).Select(_ => random.Next(4) == 0).ToArray();
                int count = Enumerable.Range(0, width - length + 1).Count(start => !blocked.Skip(start).Take(length).Any(value => value));
                return Make($"A one-row ship-placement grid has {width} cells: {string.Join(" ", blocked.Select(value => value ? "X" : "."))}. X is blocked. How many different horizontal starting positions fit a ship of length {length} entirely on unblocked cells?", count, "Count each contiguous unblocked window of the required length once.");
            }
            default: throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Generates independent optional puzzle families for the documentation maintenance batch.</summary>
    /// <param name="random">Seedable random source for every variable input.</param>
    /// <param name="family">Stable family identifier, 250 through 258.</param>
    /// <returns>A question, canonical answer and explanation; no verification or recovery state is affected.</returns>
    private static FocusExitPuzzleSpec GenerateDocumentationBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object answer, string explanation) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", explanation, explanation);
        int a = random.Next(2, 20), b = random.Next(2, 20);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 250:
            {
                int unit = random.Next(3, 31), leftover = random.Next(1, a + b);
                int total = (a + b) * unit + leftover;
                return Make($"Distribute {total} whole counters into complete sets of {a + b}. Each complete set contributes {a} counters to the first pile and {b} to the second; incomplete sets are left aside. How many counters are in the second pile?", b * unit, "Divide by the set size, discard the remainder, then multiply by the second share.");
            }
            case 251:
            {
                char removed = word[random.Next(word.Length)];
                return Make($"Remove every {removed} from {word}, preserving the order of all other letters.", new string(word.Where(letter => letter != removed).ToArray()), "Scan every letter and omit only the specified one.");
            }
            case 252:
            {
                int offset = random.Next(26);
                string code = string.Join(" ", word.Select(letter => (5 * (letter - 'A') + offset) % 26));
                return Make($"Decode {code} using A=0 through Z=25. Each encoded value is (5 × original + {offset}) modulo 26. Subtract {offset}, multiply by 21, reduce modulo 26, then convert to letters.", word, "Five and twenty-one multiply to 105, which is 1 modulo 26.");
            }
            case 253:
            {
                int target = a + b;
                int second = b + random.Next(1, 8);
                return Make($"Choose exactly one number from each list. Left: {a}, {a + 10}. Right: {b}, {second}. The sum must be {target}. Enter the left number followed by a comma and the right number (no spaces).", $"{a},{b}", "The smallest entry from each list gives the target; any replacement increases it.");
            }
            case 254:
            {
                int x = random.Next(1, a), y = random.Next(1, b);
                int width = random.Next(a - x, a + 2), height = random.Next(b - y, b + 2);
                return Make($"On a cell grid, rectangle A occupies columns 1–{a}, rows 1–{b}. Rectangle B occupies columns {x + 1}–{x + width}, rows {y + 1}–{y + height}. How many cells belong to both rectangles?", (a - x) * (b - y), "Multiply the count of shared columns by the count of shared rows.");
            }
            case 255:
            {
                int count = random.Next(1, 101);
                string noun = count == 1 ? "committee" : "committees";
                return Make($"Use formal American English, treating each committee as a single unit. Complete '{count} {noun} ___ meeting today' with is or are.", count == 1 ? "is" : "are", "A singular committee takes is; plural committees take are.");
            }
            case 256:
            {
                int rank = random.Next(1, 14), product = rank * random.Next(1, 14);
                int count = Enumerable.Range(1, 13).Count(r => product % r == 0 && product / r <= 13);
                return Make($"From two separate standard decks, choose one card from each. A=1, J=11, Q=12, K=13. How many ordered rank pairs have product {product}? Ignore suits.", count, "Try each first rank from 1 to 13 and count it if the quotient is an integer from 1 to 13.");
            }
            case 257:
            {
                string other = FiveLetterWords.Where(value => value != word).OrderBy(_ => random.Next()).First();
                string shared = new string(word.Intersect(other).OrderBy(letter => letter).ToArray());
                return Make($"Compare {word} and {other}. List the distinct letters present in both, in alphabetical order without spaces, or NONE if there are no shared letters.", shared.Length == 0 ? "NONE" : shared, "Count a shared letter only once, regardless of repeated occurrences.");
            }
            case 258:
            {
                int column = random.Next(1, 8), occupied = random.Next(0, 6), otherColumn = column % 7 + 1, otherOccupied = random.Next(0, 7);
                return Make($"In a Connect Four board, column {column} already has {occupied} discs resting at the bottom and column {otherColumn} has {otherOccupied}. Rows are numbered 1 at the bottom through 6 at the top. A disc is dropped into column {column}. In which row does it land?", occupied + 1, "Gravity places the disc immediately above the existing stack in that column.");
            }
            default: throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Generates one new optional puzzle per selectable category in the corrective batch.</summary>
    /// <param name="random">Seeded source controlling all variable inputs.</param>
    /// <param name="family">Stable generator ID, 241 through 249.</param>
    /// <returns>A reproducible question and its answer, independent of exit verification.</returns>
    private static FocusExitPuzzleSpec GenerateRepairBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object answer, string explanation) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", explanation, explanation);
        int a = random.Next(2, 30), b = random.Next(2, 30);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 241:
                return Make($"An item costs {a * 10} credits. A 20% discount is applied, followed by a fixed {b}-credit delivery fee. What is the final cost?", a * 8 + b, "Subtract one fifth of the original price before adding the fee.");
            case 242:
            {
                char letter = (char)('A' + random.Next(26));
                return Make($"Insert {letter} into {word} immediately after its third character, without deleting anything. Enter the six-letter result.", word.Insert(3, letter.ToString()), "Keep the first three characters, insert the extra letter, then append the remaining two.");
            }
            case 243:
            {
                int key = random.Next(1, 32);
                string code = string.Join(" ", word.Select(letter => ((letter - 'A') ^ key).ToString()));
                return Make($"Decode {code} using A=0 through Z=25. Each value was XORed with the five-bit key {key}. Apply XOR with the same key again, then translate back to letters.", word, "XOR with the same key twice restores the original value.");
            }
            case 244:
            {
                int n = random.Next(3, 41);
                int threshold = random.Next(1, n);
                string[] statements = { $"The number is greater than {threshold}.", $"The number is less than {n + 1}.", $"The number is exactly {n + 2}." };
                int[] order = { 0, 1, 2 }; random.Shuffle(order.AsSpan());
                return Make($"The number is {n}. Exactly two statements are true. Which letter labels the false statement? {string.Join(" ", order.Select((i, j) => $"{(char)('A' + j)}: {statements[i]}"))}", ((char)('A' + Array.IndexOf(order, 2))).ToString(), "Compare each statement with the given number.");
            }
            case 245:
                return Make($"On a rectangular grid of {a} rows and {b} columns, a token starts at the top-left cell and moves diagonally one row down and one column right until either boundary is reached. How many moves does it make?", Math.Min(a, b) - 1, "The shorter side limits the diagonal; exclude the starting cell.");
            case 246:
            {
                int number = random.Next(2, 1000);
                bool plural = random.Next(2) == 0;
                string owner = plural ? "editors" : "editor";
                return Make($"There are {number} notes belonging to the {owner}. Rewrite as an English possessive noun followed by the number and the word notes (e.g. owner's 2 notes).", $"{owner}{(plural ? "'" : "'s")} {number} notes", "For a regular plural ending in s, append only an apostrophe; for a singular noun, append apostrophe-s.");
            }
            case 247:
            {
                int cards = random.Next(5, 53), start = random.Next(2);
                string first = start == 0 ? "hearts" : "spades", second = start == 0 ? "spades" : "hearts";
                return Make($"In a fictional unlimited pack, deal {cards} cards alternating {first}, {second}, beginning with {first}. How many are {second}?", cards / 2, "Each pair contains exactly one card of the second suit.");
            }
            case 248:
            {
                int i = random.Next(5), j = (i + random.Next(1, 5)) % 5;
                string[] candidates = FiveLetterWords.Where(value => value != word).OrderBy(_ => random.Next()).Take(7).Append(word).OrderBy(value => value, StringComparer.Ordinal).ToArray();
                // Include at least one match, without changing the stated rule.
                char forbidden = (char)('A' + (word[j] - 'A' + random.Next(1, 26)) % 26);
                string[] matches = candidates.Where(value => value[i] == word[i] && value[j] != forbidden).ToArray();
                return Make($"Candidates: {string.Join(", ", candidates)}. Keep words with {word[i]} at position {i + 1} and NOT {forbidden} at position {j + 1}. Enter matches alphabetically, separated by comma and space.", string.Join(", ", matches), "Apply both positional constraints to every candidate.");
            }
            case 249:
            {
                int open = random.Next(7);
                int[] ends = Enumerable.Range(0, random.Next(3, 7)).Select(_ => random.Next(7)).ToArray();
                var tiles = ends.Select((end, index) => (Left: index == 0 ? open : ends[index - 1], Right: end)).ToArray();
                string chain = string.Join(" ", tiles.Select(tile => random.Next(2) == 0 ? $"[{tile.Left}|{tile.Right}]" : $"[{tile.Right}|{tile.Left}]"));
                return Make($"A domino train has an open end of {open}. Attach these tiles in the listed order, rotating each as needed to match the current open end: {chain}. What is the open end after the final tile?", ends[^1], "At each step, match the current open value and expose the other end.");
            }
            default: throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Constructs a voluntary puzzle from the research cluster's nine category additions.</summary>
    /// <param name="random">Seedable input for reproducible prompts and answers.</param>
    /// <param name="family">Generator ID between 232 and 240.</param>
    /// <returns>Matching prompt, answer and reasoning for the selected family.</returns>
    private static FocusExitPuzzleSpec GenerateResearchBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object answer, string hint, string explanation) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, explanation);
        int a = random.Next(2, 25), b = random.Next(2, 25);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 232:
                return Make($"A shop packs {a * b + 1} sheets into packs of {a}. How many packs must it use?",
                    b + 1, "Count even the partially filled pack.", $"{b} full packs leave one extra sheet.");
            case 233:
                return Make($"Move the first two letters of {word} to the end in reverse order. What sequence results?",
                    word[2..] + word[1] + word[0], "Keep the final three together.", $"Start with {word[2..]} and append {word[1]}{word[0]}.");
            case 234:
            {
                string code = string.Join(" ", word.Select(c => $"{(c - 'A') / 6 + 1}{(c - 'A') % 6 + 1}"));
                return Make($"Read row then column in ABCDEF / GHIJKL / MNOPQR / STUVWX / YZ. Starting at 11, decode {code}.",
                    word, "11 is A and 21 is G.", "The tens digit picks a row and the units digit picks a position.");
            }
            case 235:
                return Make($"Out of {a + b + 8} readers, {a + 4} use print and {b + 4} use audio. Exactly {Math.Min(a, b)} use both. How many use neither?",
                    Math.Min(a, b), "Subtract overlap from the combined counts.", "The two counts sum to the total, so the overlap equals the number using neither.");
            case 236:
                return Make($"Fold a strip of {2 * a} cells in half. Which numbered cell touches cell {Math.Min(a, b)}? Number from 1.",
                    2 * a + 1 - Math.Min(a, b), "The first meets the last.", $"Paired numbers add to {2 * a + 1}.");
            case 237:
            {
                int number = random.Next(2, 500);
                bool singular = number % 2 == 0;
                const string noun = "analyses";
                return Make($"Edit the count phrase '{number} {noun}' after removing {(singular ? number - 1 : 1)}. Enter the new number and correct noun.",
                    singular ? "1 analysis" : $"{number - 1} analyses", "Use the singular only for one.", "The plural of analysis is analyses.");
            }
            case 238:
            {
                int players = random.Next(2, 9), card = random.Next(1, 53);
                return Make($"Deal cards clockwise to {players} players, beginning with player 1. Which player receives card {card}?",
                    (card - 1) % players + 1, "Count complete rounds first.", $"Each round contains {players} cards.");
            }
            case 239:
            {
                int i = random.Next(0, 4);
                string mask = word.Remove(i, 2).Insert(i, "??");
                return Make($"Complete {mask}. The missing pair has alphabet positions adding to {word[i] + word[i+1] - 128} and the first minus the second is {word[i] - word[i+1]} (A=1).",
                    word, "Add the sum and difference, then halve.", $"The two positions are {word[i] - 64} and {word[i+1] - 64}.");
            }
            case 240:
            {
                int goal = random.Next(10, 80), stride = random.Next(2, 9);
                int turns = (goal + stride - 3) / (stride - 1);
                return Make($"Climb {goal} spaces. Each turn rise {stride}, then slip one unless already at or above the goal. How many turns?",
                    turns, "The final turn avoids the slip.", $"Round ({goal} − 1) / {stride - 1} up.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Constructs one independent optional challenge in each of the nine categories.</summary>
    /// <param name="random">Seeded source shared with the existing puzzle catalogue.</param>
    /// <param name="family">Stable identifier from 205 through 213.</param>
    /// <returns>Prompt and exact answer derived from the same inputs.</returns>
    private static FocusExitPuzzleSpec GenerateReturnBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string prompt, object answer, string rule) =>
            new(prompt, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", rule, rule);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        int position = random.Next(word.Length);
        switch (family)
        {
            case 205:
            {
                int n = random.Next(100, 901), divisor = random.Next(4, 30);
                return Make($"What remains after dividing {n} by {divisor} into whole groups?", n % divisor,
                    "Subtract the largest multiple that fits.");
            }
            case 206:
                return Make($"Sort the letters in {word} A to Z, keeping duplicates. Which letter is at position {position + 1}?",
                    word.OrderBy(c => c).ElementAt(position), "Count from one after sorting.");
            case 207:
            {
                int shift = random.Next(1, 26);
                string encoded = new(word.Select(c => (char)('A' + ('Z' - c + shift) % 26)).ToArray());
                return Make($"Decode {encoded}. Encoding mirrored A to Z, B to Y and so on, then shifted forward {shift} with wraparound.",
                    word, "Shift back first, then mirror the alphabet.");
            }
            case 208:
            {
                int a = random.Next(1, 16), b = random.Next(a, 32), c = random.Next(1, 16), d = random.Next(c, 32);
                return Make($"Jo is in town on days {a}–{b}, Kim on days {c}–{d}, inclusive. How many days can they meet?",
                    Math.Max(0, Math.Min(b, d) - Math.Max(a, c) + 1), "Count from the later start through the earlier end, or zero if disjoint.");
            }
            case 209:
            {
                int width = random.Next(3, 21), height = random.Next(3, 21);
                return Make($"How many tiles touch the outer edge of a {width} by {height} tiled rectangle?",
                    2 * (width + height) - 4, "Count the four edges with each corner counted once.");
            }
            case 210:
            {
                var entries = FiveLetterWords.OrderBy(_ => random.Next()).Take(5).ToArray();
                var sorted = entries.OrderBy(value => value, StringComparer.Ordinal).ToArray();
                return Make($"Which entry lies strictly between guide words {sorted[1]} and {sorted[3]}? {string.Join(", ", entries)}",
                    sorted[2], "Compare each word from its first differing letter.");
            }
            case 211:
            {
                string[] suits = { "clubs", "diamonds", "hearts", "spades" };
                int suit = random.Next(4), rank = random.Next(1, 14);
                return Make($"Stack clubs, diamonds, hearts, spades in order, each rank 1–13 ascending. What position is rank {rank} of {suits[suit]}?",
                    13 * suit + rank, "Count from one and add thirteen for each earlier suit.");
            }
            case 212:
            {
                var letters = word.ToCharArray();
                letters[position] = '?';
                return Make($"With A=1 to Z=26, {new string(letters)} totals {word.Sum(c => c - 'A' + 1)}. Which letter is missing?",
                    word[position], "Subtract all visible values and map the remainder to a letter.");
            }
            case 213:
            {
                int size = random.Next(4, 19), step = random.Next(2, 8);
                int survivor = 0;
                for (int count = 2; count <= size; count++)
                    survivor = (survivor + step) % count;
                return Make($"Tokens 1 through {size} sit clockwise. Starting at 1, remove every {step}th token until one remains. Which number survives?",
                    survivor + 1, "Count the first token as one. After removal restart at one on the next surviving token.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Generates the next independently balanced batch of optional puzzles.</summary>
    /// <param name="random">Seedable source of question parameters.</param>
    /// <param name="family">Stable generator identifier from 196 through 204.</param>
    /// <returns>Question, answer and explanation from the same parameters.</returns>
    private static FocusExitPuzzleSpec GenerateWritingBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Answer(string question, object answer, string explanation) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", "Use the stated rule.", explanation);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 196:
            {
                int first = random.Next(1, 21), difference = random.Next(1, 10), count = random.Next(3, 11);
                int sum = count * (2 * first + (count - 1) * difference) / 2;
                return Answer($"An arithmetic sequence starts at {first} and increases by {difference} each term. What is the sum of its first {count} terms?", sum,
                    "Multiply the number of terms by the average of the first and last terms.");
            }
            case 197:
            {
                char[] letters = word.ToCharArray();
                (letters[0], letters[^1]) = (letters[^1], letters[0]);
                return Answer($"Exchange only the first and last letters of {word}; leave all inner letters unchanged.", new string(letters),
                    "Keep the middle three positions fixed and exchange the two end positions.");
            }
            case 198:
            {
                string key = FiveLetterWords[random.Next(FiveLetterWords.Length)];
                string cipher = new(word.Zip(key, (letter, shift) => (char)('A' + (letter - 'A' + shift - 'A') % 26)).ToArray());
                return Answer($"Vigenere decoding: ciphertext {cipher}, key {key}. With A=0 through Z=25, subtract each corresponding key letter modulo 26. What is the plaintext?", word,
                    "Subtract each key value from its ciphertext value, wrapping negative results around the alphabet.");
            }
            case 199:
            {
                int[] left = Enumerable.Range(1, 16).OrderBy(_ => random.Next()).Take(5).OrderBy(value => value).ToArray();
                int[] right = Enumerable.Range(1, 16).OrderBy(_ => random.Next()).Take(4).OrderBy(value => value).ToArray();
                int[] result = left.Except(right).Concat(right.Except(left)).OrderBy(value => value).ToArray();
                return Answer($"Set A: {string.Join(", ", left)}. Set B: {string.Join(", ", right)}. List the numbers belonging to exactly one of these sets, in ascending order separated by comma and space.",
                    string.Join(", ", result), "Keep elements in A or B, but discard every element shared by both.");
            }
            case 200:
            {
                int row = random.Next(1, 6), column = random.Next(1, 6);
                (int Dr, int Dc, string Name)[] directions = { (-1,0,"up"), (1,0,"down"), (0,-1,"left"), (0,1,"right") };
                var direction = directions[random.Next(directions.Length)];
                int limit = direction.Dr < 0 ? row : direction.Dr > 0 ? 6-row : direction.Dc < 0 ? column : 6-column;
                int blocker = random.Next(1, limit + 1);
                int wallRow = row + direction.Dr * blocker, wallColumn = column + direction.Dc * blocker;
                return Answer($"A token on a 7×7 zero-based grid is at ({row},{column}). Move {direction.Name} in a straight line without entering the obstacle at ({wallRow},{wallColumn}). How many additional squares can it reach before the obstacle?", blocker - 1,
                    "Count the squares between the starting cell and the blocked cell, excluding both endpoints.");
            }
            case 201:
            {
                (string Sentence, string Tense)[] examples =
                {
                    ("The shop opens at nine.", "simple present"), ("He studies every morning.", "simple present"), ("The river flows west.", "simple present"),
                    ("They walk to the library.", "simple present"), ("The cat sleeps upstairs.", "simple present"), ("The clock rings at noon.", "simple present"),
                    ("She writes letters on Sundays.", "simple present"),
                    ("We visited the gallery yesterday.", "simple past"), ("She wrote a letter.", "simple past"), ("They crossed the bridge.", "simple past"),
                    ("He found the missing key.", "simple past"), ("The lamp broke last night.", "simple past"), ("The dog ran across the yard.", "simple past"),
                    ("I finished the chapter yesterday.", "simple past"),
                    ("I will read the chapter tomorrow.", "simple future"), ("She will call at noon.", "simple future"), ("They will visit next week.", "simple future"),
                    ("He will finish the sketch tonight.", "simple future"), ("The train will arrive at six.", "simple future"), ("We will meet on Monday.", "simple future"),
                    ("The shop will open tomorrow.", "simple future"),
                    ("She is reading the journal.", "present progressive"), ("They are building a shelf.", "present progressive"), ("I am writing a note.", "present progressive"),
                    ("He is washing the cups.", "present progressive"), ("We are reviewing the draft.", "present progressive"), ("The children are playing outside.", "present progressive"),
                    ("The kettle is boiling.", "present progressive"), ("They will repair the gate.", "simple future"), ("We chose the blue ink.", "simple past"), ("They mend clocks.", "simple present"), ("I am tracing a map.", "present progressive"), ("The bell rang twice.", "simple past"), ("I will fetch a ladder.", "simple future"), ("They paint murals.", "simple present"), ("It is raining outside.", "present progressive"), ("The courier delivers parcels daily.", "simple present"), ("We are arranging the shelves.", "present progressive"), ("The mason lays bricks daily.", "simple present"), ("We will label the folders tomorrow.", "simple future"), ("The potter shapes clay.", "simple present"), ("The choir is rehearsing.", "present progressive"), ("The mason laid the bricks.", "simple past"), ("We will return the books.", "simple future"), ("They are carving the frame.", "present progressive"), ("I closed the gate before noon.", "simple past"), ("The boat drifted west.", "simple past"), ("We will plant mint.", "simple future"),
                    ("He will pack a compass.", "simple future"), ("They are weaving baskets.", "present progressive"),
                    ("The team will chart the coast.", "simple future"), ("I am shaping clay.", "present progressive"),
                    ("The librarian catalogs manuscripts.", "simple present"), ("We painted the fence yesterday.", "simple past"), ("She will tune the harp.", "simple future"), ("They are folding paper cranes.", "present progressive"),
                    ("She will stitch the quilt.", "simple future"), ("We are sorting pebbles.", "present progressive"),
                    ("I will fold the map.", "simple future"), ("They are tuning lutes.", "present progressive"),
                    ("The archivist checks the index.", "simple present"), ("We repaired the hinge yesterday.", "simple past"),
                    ("She will label the folio tomorrow.", "simple future"), ("They are polishing the brass.", "present progressive"),
                    ("I will bind a book.", "simple future"), ("We are stacking trays.", "present progressive"),
                    ("The birds sing at dawn.", "simple present"), ("He repaired the fence yesterday.", "simple past"),
                    ("She walks to the station every day.", "simple present"), ("They are painting the fence.", "present progressive"),
                    ("The bell rings at noon.", "simple present"), ("We will wash the brushes tomorrow.", "simple future"),
                    ("She baked the bread this morning.", "simple past"), ("They will gather the samples.", "simple future"),
                    ("The gardener waters the seedlings daily.", "simple present"), ("They visited the museum last week.", "simple past"),
                    ("She will call tomorrow.","simple future"),
                    ("They painted the fence.","simple past"),
                    ("We planted the bulbs.","simple past"),
                    ("The garden glows at dawn.","simple present"),
                    ("She mixed the paint carefully.","simple past"),
                    ("The mechanic checks the engine each month.","simple present")
                    , ("The study group meets every Thursday.", "simple present"), ("They reviewed the notes after dinner.", "simple past"), ("The tutor explains the rule clearly.", "simple present"), ("We reviewed the glossary after class.", "simple past"), ("The gardener watered the roses yesterday.", "simple past"), ("She is writing a letter now.", "present progressive")};
                var example = examples[random.Next(examples.Length)];
                string[] options = { "simple present", "simple past", "simple future", "present progressive" };
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Which tense is used in this sentence? {example.Sentence}", example.Tense,
                    "Use the time and verb form expressed in the sentence.", $"The verb construction is {example.Tense}.") { Choices = options });
            }
            case 202:
            {
                int first = random.Next(1, 10), last = random.Next(first + 1, 14);
                string color = random.Next(2) == 0 ? "red" : "black";
                int ranks = last - first + 1;
                int remaining = 26 - ranks * 2;
                return Answer($"A standard 52-card deck has two suits of each color and ranks ace=1 through king=13. Remove every {color} card and every card of ranks {first} through {last}, inclusive. How many cards remain?", remaining,
                    "After removing one color, 26 cards remain. Remove two cards per excluded rank from the remaining color.");
            }
            case 203:
            {
                char[] required = word.Distinct().OrderBy(_ => random.Next()).Take(2).ToArray();
                string[] candidates = FiveLetterWords.OrderBy(_ => random.Next()).Take(6).Append(word).Distinct().OrderBy(value => value, StringComparer.Ordinal).ToArray();
                string[] matching = candidates.Where(candidate => required.All(letter => candidate.Contains(letter))).ToArray();
                return Answer($"Keep only candidates containing BOTH letters {string.Join(" and ", required)}, in any positions. Candidates: {string.Join(", ", candidates)}. List the remaining words alphabetically, separated by comma and space.",
                    string.Join(", ", matching), "Each remaining candidate contains both required letters.");
            }
            case 204:
            {
                int[] runs = Enumerable.Range(0, random.Next(2, 5)).Select(_ => random.Next(1, 6)).ToArray();
                int minimum = runs.Sum() + runs.Length - 1;
                return Answer($"A nonogram row must contain consecutive filled runs of lengths {string.Join(", ", runs)} in that order. Adjacent runs need at least one empty cell between them. What is the minimum possible row length?", minimum,
                    "Add all filled run lengths and one separating cell for each gap.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Selects one curated puzzle using the supplied random source.</summary>
    private static FocusExitPuzzleSpec Pick(Random random, FocusExitPuzzleSpec[] puzzles) => puzzles[random.Next(puzzles.Length)];

    /// <summary>Returns a shuffled choice order without mutating the source puzzle.</summary>
    private static FocusExitPuzzleSpec WithShuffledChoices(Random random, FocusExitPuzzleSpec puzzle)
    {
        string[] choices = puzzle.Choices.ToArray();
        random.Shuffle(choices.AsSpan());
        return puzzle with { Choices = Array.AsReadOnly(choices) };
    }

    /// <summary>Normalizes whitespace without removing meaningful punctuation or symbols.</summary>
    private static string Normalize(string input) => string.Join(" ", input.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Checks whether a submission has the expected format, independently of correctness.</summary>
    internal bool IsValidSubmission(string input) => IsNumeric
        ? int.TryParse(input.Trim(), out _)
        : !string.IsNullOrWhiteSpace(input);

    /// <summary>Checks a submitted answer without changing any exit state.</summary>
    internal bool Matches(string input)
    {
        if (IsNumeric)
            return int.TryParse(input.Trim(), out int value) &&
                int.TryParse(Answer, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int expected) && value == expected;
        string normalized = Normalize(input);
        return normalized.Length > 0 && (string.Equals(normalized, Normalize(Answer), StringComparison.OrdinalIgnoreCase) ||
            Alternatives.Any(alternative => string.Equals(normalized, Normalize(alternative), StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>Builds the nine optional capture-pass families with stable IDs.</summary>
    /// <param name="random">Seeded variation source.</param>
    /// <param name="family">Stable ID 286–294.</param>
    /// <returns>Prompt, accepted response, hint and explanation.</returns>
    private static FocusExitPuzzleSpec GenerateCaptureBatch(Random random, int family)
    {
        int a = random.Next(3, 31), b = random.Next(3, 31);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        FocusExitPuzzleSpec Make(string question, object answer, string hint, string reason) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        switch (family)
        {
            case 286:
                return Make($"Choose digit d so 3 × {a} + 7 × {b} + d ends in zero.", (10 - (3*a + 7*b) % 10) % 10,
                    "Only the final digit matters.", $"Complete {3*a + 7*b} to a multiple of ten.");
            case 287:
                return Make($"Take letters from {word} alternating left end then right end until empty. What sequence results?",
                    string.Concat(word[0], word[4], word[1], word[3]) + word[2], "Cross out each used letter.", "Use positions 1, 5, 2, 4, 3.");
            case 288:
                string code = string.Join(" ", word.Select(c => $"{(c-'A'+1)/6}{(c-'A'+1)%6}"));
                return Make($"Read each pair in base six, then use A=1 through Z=26. Decode {code}.", word,
                    "The first digit counts sixes.", "Multiply the left digit by six and add the right digit.");
            case 289:
                return Make($"In a row, one guest is at seat {a} and another at seat {a+b}. How many seats lie strictly between them?",
                    b-1, "Exclude both occupied seats.", $"The positions differ by {b}. Exclude the last seat.");
            case 290:
                return Make($"Remove the one-tile outer frame from a {a} by {b} mosaic. How many tiles did you remove?",
                    2*(a+b)-4, "Avoid counting corners twice.", $"Two rows of {a} plus two sides of {b-2}.");
            case 291:
                char initial = word[0];
                string article = "AEFHILMNORSX".Contains(initial) ? "an" : "a";
                return Make($"Write a or an followed by {initial}-{a}. Pronounce the first letter by its English name (H is aitch).",
                    $"{article} {initial}-{a}", "Listen to the beginning of the letter name.", $"Use {article} before the sound of {initial}.");
            case 292:
                int position = random.Next(1, 53);
                return Make($"Move the top {a} cards of a 52-card deck to the bottom in order. Where is card {position}, counting from 1?",
                    (position+51-a)%52+1, "Wrap positions below one.", $"Subtract {a} and add 52 if needed.");
            case 293:
                string offsets = string.Join(", ", word.Skip(1).Select(c => c-word[0]));
                return Make($"A five-letter word starts with {word[0]}. Its remaining letters differ from the first by {offsets} alphabet steps. What word is it?",
                    word, "Each offset starts at the first letter.", "Positive steps advance, negative steps go backwards.");
            case 294:
                int distance = random.Next(20, 180);
                int jumps = (distance+a-1)/a;
                return Make($"Jump up to {a} spaces per turn for {distance} spaces. Rest one turn after each third jump unless finished. Minimum turns?",
                    jumps+(jumps-1)/3, "Count rests before the final jump.", $"{jumps} jumps and {(jumps-1)/3} rests.");
            default: throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Builds the reading queue batch without modifying legacy generator indices.</summary>
    /// <param name="random">Seeded source for the word and independent numerical operands.</param>
    /// <param name="family">Stable ID from 295 through 303.</param>
    /// <returns>A self-contained question with an independent hint and worked rule.</returns>
    private static FocusExitPuzzleSpec GenerateQueueBatch(Random random, int family)
    {
        int a = random.Next(3, 45);
        int b = random.Next(2, 19);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        FocusExitPuzzleSpec Make(string prompt, object answer, string hint, string explanation) =>
            new(prompt, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, explanation);
        switch (family)
        {
            case 295:
                return Make($"A square has side {a}. Increase its side by {b}. How much area is added?", b * (2 * a + b),
                    "Subtract the two areas.", $"Use {a+b} squared minus {a} squared.");
            case 296:
                return Make($"Read {word} from the center, then alternate nearest unused left and right letters. Enter the result.",
                    new string(new[] { word[2], word[1], word[3], word[0], word[4] }), "Start at letter three.", "Read positions 3, 2, 4, 1, 5.");
            case 297:
                string encoded = string.Join(" ", word.Select(letter => Convert.ToString((letter - 'A') ^ ((letter - 'A') >> 1), 2).PadLeft(5, '0')));
                return Make($"Decode five-bit Gray codes with A=0: {encoded}.", word, "Each binary bit is the parity of all Gray bits up to it from the left.",
                    "Convert each block to binary by cumulative XOR and map 0 through 25 to letters.");
            case 298:
                int locker = a * 7 + b;
                return Make($"Which locker from {locker-5} to {locker+5} leaves remainders {locker%3} and {locker%5} when divided by 3 and 5 respectively?",
                    locker, "Check every third number.", "The pair repeats every fifteen lockers, longer than this interval.");
            case 299:
                return Make($"A painted solid cube is cut into {a} equal parts per edge. How many small cubes have exactly two painted faces?",
                    12 * (a - 2), "Exclude corners.", $"Each of twelve edges contributes {a-2} cubes.");
            case 300:
                bool singular = a % 2 == 0;
                string subject = singular ? $"One of the {b} readers" : $"The {b} readers in one room";
                return Make($"{subject} ___ waiting for page {a}. Enter is or are.", singular ? "is" : "are",
                    "Identify the subject before the modifying phrase.", singular ? "One is singular." : "Readers is a plural noun.");
            case 301:
                return Make($"Deal {a} cards one by one clockwise to four seats starting at seat 1. How many go to teammates 1 and 3 together?",
                    (a + 1) / 2, "They take odd deals.", "Round half the number of deals upward.");
            case 302:
                int index = b % 5;
                return Make($"Restore {word.Remove(index, 1).Insert(index, "_")} using a total letter score of {word.Sum(c => c - 'A' + 1)} with A=1. Enter the whole word.",
                    word, "Subtract the visible letters.", "The remainder uniquely fixes the missing letter.");
            case 303:
                int cost = random.Next(2, a);
                int target = a * b;
                return Make($"Start at zero. Gain {a} per round, then pay {cost} unless you already reached {target} before paying. Minimum rounds?",
                    1 + (target - a + a - cost - 1) / (a - cost), "The final gain is untaxed.", $"Cover {target-a} with net gains of {a-cost} before the final round.");
            default: throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the nine source-review families without reassigning existing variants.</summary>
    /// <param name="random">Seeded sampling source.</param>
    /// <param name="family">Stable generator ID 304 through 312.</param>
    /// <returns>Optional puzzle with a worked rule.</returns>
    private static FocusExitPuzzleSpec GenerateSourceBatch(Random random, int family)
    {
        int a = random.Next(3, 52), b = random.Next(2, 25);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        FocusExitPuzzleSpec Make(string question, object answer, string hint, string reason) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        switch (family)
        {
            case 304:
                return Make($"Split {a*b+b} into two numbers that differ by {a*b-b}. Find the smaller number.",
                    b, "Subtract the difference from the sum.", "Half the remainder is the smaller number.");
            case 305:
                string doubled = string.Concat(word.Select((letter, index) => new string(letter, index + 1)));
                return Make($"Decode {doubled}. Each successive letter is written once more than the last, starting with one copy.",
                    word, "Keep the first letter of each block.", "Use block lengths 1, 2, 3, 4, 5 even for adjacent identical letters.");
            case 306:
                int shift = b % 5 + 1;
                string message = string.Join(" ", word.Select(c => ((c - 'A' + 1) * 7 + shift).ToString()));
                return Make($"Each letter number A=1 is multiplied by seven then increased by {shift}. Decode {message}.",
                    word, "Undo addition before multiplication.", "Subtract the given shift and divide by seven for each letter.");
            case 307:
                int lost = random.Next(1, a + 1);
                return Make($"Labels 1 through {a} occur once each except one missing label. The others total {a*(a+1)/2-lost}. Which is missing?",
                    lost, "Find the intact total.", $"Subtract the reported sum from {a*(a+1)/2}.");
            case 308:
                return Make($"How many unit edges are shared by neighboring cells inside a rectangular grid of {a} rows and {b} columns?",
                    a*(b-1)+b*(a-1), "Count horizontal and vertical contacts once each.",
                    $"There are {a*(b-1)} side contacts and {b*(a-1)} vertical contacts.");
            case 309:
                bool mass = a % 2 == 0;
                string unit = mass ? "water" : "bottles";
                return Make($"After serving {a} guests, we had ___ {unit} left than before. Use the traditional count distinction: fewer or less?",
                    mass ? "less" : "fewer", "Decide if individual items are counted.", mass ? "Water here is a mass noun." : "Bottles are countable.");
            case 310:
                int slot = random.Next(1, 53);
                int value = slot <= 26 ? slot * 2 - 1 : (slot - 26) * 2;
                return Make($"Split a 52-card deck into equal halves. Interleave starting with the first half, preserving both orders. Where is original card {slot}, counting from one?",
                    value, "The first half takes odd slots.", "Double the position within its half and subtract one only for the first half.");
            case 311:
                var sorted = word.OrderBy(c => c).ToArray();
                string order = string.Join(" ", word.Select(c => Array.IndexOf(sorted, c) + 1));
                return Make($"Rebuild a word from sorted letters {new string(sorted)}. Read the one-based positions {order}. Reuse a position for repeated letters.",
                    word, "Keep the sorted letters in place.", "Look up each index in the original sorted list.");
            case 312:
                int moves = 0;
                for (int pile = a*b; pile > 1; pile = pile % 2 == 0 ? pile / 2 : pile - 1) moves++;
                return Make($"Start with {a*b} tokens. Halve an even pile, or take one from an odd pile. How many turns until exactly one remains?",
                    moves, "Stop before removing the final token.", "Each odd step makes an even pile and each even step halves it.");
            default: throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates two additional balanced sets of optional puzzles without changing historical IDs.</summary>
    /// <param name="random">Seedable source of question parameters.</param>
    /// <param name="family">Stable generator ID from 313 through 330.</param>
    /// <returns>A question, its canonical answer, and a worked rule.</returns>
    private static FocusExitPuzzleSpec GenerateCatalogueTaxBatch(Random random, int family)
    {
        int a = random.Next(3, 30), b = random.Next(2, 20);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        FocusExitPuzzleSpec Make(string question, object answer, string hint, string explanation) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, explanation);
        switch (family)
        {
            case 313:
            {
                int denominator = random.Next(5, 35);
                return Make($"A measuring cup is filled with {a}/{denominator} litres and then {b}/{denominator} litres. Express the sum with denominator {denominator}; give just the numerator.", a + b,
                    "The units and denominators already agree.", "Add the numerators without changing the requested denominator.");
            }
            case 314:
            {
                int offset = random.Next(1, 20);
                int sum = word.Select((letter, index) => "AEIOU".Contains(letter) ? index + offset : 0).Sum();
                return Make($"Label the letters of {word} with consecutive numbers starting at {offset}. Add only the labels of A, E, I, O or U.", sum,
                    "Label every position before selecting the vowels.", "Sum the labels of vowel positions, not their alphabet indices.");
            }
            case 315:
            {
                string message = string.Join(" ", word.Select(letter =>
                {
                    int value = letter - 'A' + 1;
                    return $"{value / 9}{value / 3 % 3}{value % 3}";
                }));
                return Make($"Decode {message}. Every three-digit base-three group represents a letter number, A=1 through Z=26.", word,
                    "The place values are 9, 3 and 1.", "Convert each ternary group to decimal, then map its value to the alphabet.");
            }
            case 316:
            {
                int threshold = a + b + random.Next(1, 10);
                int remaining = threshold - a - b;
                return Make($"A proposal passes at {threshold} votes or more. Two groups have committed {a} and {b} votes. What is the smallest additional number of votes needed?", remaining,
                    "Only committed votes count in this puzzle.", "Subtract both committed groups from the inclusive threshold.");
            }
            case 317:
            {
                int width = random.Next(2, 10), height = random.Next(2, 10);
                int paths = 1;
                for (int k = 1; k <= height; k++) paths = paths * (width + k) / k;
                // Blocking the first rightward step leaves exactly the paths beginning upward.
                int allowed = paths * height / (width + height);
                return Make($"Travel from (0,0) to ({width},{height}) using only right and up unit steps. The first rightward edge is blocked; all other edges are clear. How many shortest paths remain?", allowed,
                    "Every allowed path starts by going up.", $"Of the {paths} unrestricted paths, the fraction {height}/{width + height} begins upward.");
            }
            case 318:
            {
                string[] subjects = { "runner", "swimmer", "reader", "cyclist", "typist", "speaker", "skater", "walker", "climber", "diver", "hiker", "rower", "painter", "glider" , "editor", "sailor", "potter", "weaver", "dancer", "skier", "juggler", "archer", "gardener", "baker", "carpenter", "glassblower", "sculptor", "printer" , "proofreader", "engraver", "librarian", "guitarist", "cartographer", "calligrapher" , "researcher", "translator"};
                string[] names = { "Ari", "Bea", "Cai", "Dee", "Eli", "Fay", "Gus", "Hana", "Ines", "Jon", "Ola", "Wes", "Zed", "Uli" , "Mara", "Noa", "Pax", "Rin", "Tess", "Owen", "Mina", "Zane", "Nell", "Tobin", "Elin", "Soren", "Dara", "Vito" , "Nadia", "Tobias", "Juno", "Remy", "Maren", "Devon" , "Tessa", "Rohan"};
                string subject = subjects[random.Next(subjects.Length)], name = names[random.Next(names.Length)];
                bool comparative = random.Next(2) == 0;
                return Make(comparative ? $"Complete: Of the two {subject}s, {name} moved ___ (more steadily / most steadily)." :
                    $"Complete: Of all {a} {subject}s, {name} moved ___ (more steadily / most steadily).",
                    comparative ? "more steadily" : "most steadily", "Compare two versus a group of three or more.",
                    comparative ? "Use the comparative adverb for two." : "Use the superlative adverb for a whole group.");
            }
            case 319:
            {
                int[] ranks = Enumerable.Range(0, 5).Select(_ => random.Next(1, 14)).ToArray();
                return Make($"Five cards show ranks {string.Join(", ", ranks)} (Ace=1, Jack=11, Queen=12, King=13). What is the middle rank after sorting, retaining duplicates?",
                    ranks.OrderBy(rank => rank).ElementAt(2), "Sort all five ranks.", "The third sorted rank is the median.");
            }
            case 320:
            {
                string Vowels(string value) => string.Concat(value.Where(letter => "AEIOU".Contains(letter)));
                string clue = Vowels(word);
                string[] options = FiveLetterWords.Where(candidate => Vowels(candidate) != clue).OrderBy(_ => random.Next()).Take(3)
                    .Append(word).OrderBy(_ => random.Next()).ToArray();
                return Make($"Which candidate has exactly the vowel sequence {(clue.Length == 0 ? "(no vowels)" : clue)} in order (A,E,I,O,U only)? {string.Join(", ", options)}.",
                    word, "Discard all consonants from each candidate.", "Only the answer preserves the stated ordered vowel sequence.");
            }
            case 321:
            {
                int limit = random.Next(2, 9);
                int pile = random.Next(limit + 2, 120);
                int take = (pile - 1) % (limit + 1);
                return Make($"Two players alternate removing 1 to {limit} tokens from {pile}. Taking the last token loses. Give the smallest winning first removal with perfect play, or 0 if none exists.",
                    take, "Leave a pile congruent to 1 modulo the maximum removal plus one.",
                    "A pile of one is losing, and every pile with the same residue is losing under perfect play.");
            }
            case 322:
            {
                int depth = random.Next(2, 25);
                return Make($"A rectangular box has volume {a * b * depth} cubic units, length {a} and width {b}. What is its height in units?",
                    depth, "Divide volume by base area.", "The product of length, width and height equals volume.");
            }
            case 323:
            {
                string text = word + FiveLetterWords[random.Next(FiveLetterWords.Length)] + word;
                string answer = string.Concat(text.Distinct());
                return Make($"Read {text} from left to right, keeping only the first occurrence of each letter. What remains?", answer,
                    "A later occurrence of any already seen letter is discarded.", "Keep the original order of first appearances.");
            }
            case 324:
            {
                int key = random.Next(1, 10);
                string message = string.Join(" ", word.Select(letter =>
                {
                    int n = letter - 'A' + 1;
                    return $"{(n / 10 + key) % 10}{(n % 10 + key) % 10}";
                }));
                return Make($"Encode each A=01 through Z=26 letter as two decimal digits, adding {key} to each digit modulo 10. Decode {message}.",
                    word, "Subtract the key from each digit separately, wrapping at zero.",
                    "Restore each two-digit letter number before mapping it to a letter.");
            }
            case 325:
            {
                int target = a + b;
                int[] stocks = { target - 1, target, target + 1, target + 2 };
                return Make($"Four bins hold {string.Join(", ", stocks)} identical tokens. A bin must supply exactly {a} to one desk and {b} to another, leaving no tokens. Which initial count qualifies?",
                    target, "Both deliveries must come from the same bin.", "Only a bin containing the sum is emptied exactly.");
            }
            case 326:
            {
                int divisor = random.Next(2, 9);
                int width = divisor * random.Next(2, 8), height = divisor * random.Next(2, 8);
                int x = width, y = height;
                while (y != 0) { int remainder = x % y; x = y; y = remainder; }
                return Make($"A segment runs from (0,0) to ({width},{height}). How many integer-coordinate points lie strictly between its endpoints?",
                    x - 1, "Find the greatest common divisor of the coordinate differences.", "The segment divides into gcd equal primitive lattice steps; exclude both endpoints.");
            }
            case 327:
            {
                string[] people = { "Ari", "Bea", "Cai", "Dee", "Eli", "Fay", "Gus", "Hana", "Kei", "Lee", "Tia", "Rob", "Pia", "Gio" , "Mara", "Noa", "Pax", "Rin", "Nora", "Gideon", "Mina", "Zane", "Alden", "Briar", "Tessa", "Oren", "Dara", "Vito" , "Kira", "Tobias", "Juno", "Remy", "Elin", "Soren" , "Sage", "Ravi"};
                string[] objects = { "books", "pencils", "notes", "folders", "maps", "cards", "keys", "letters", "coins", "stamps", "cups", "shells", "spools", "pears" , "folios", "brushes", "ribbons", "tiles", "pens", "rulers", "notebooks", "erasers", "markers", "binders", "protractors", "clipboards", "bookmarks", "calendars" , "globes", "inkpads", "magnets", "trowels", "clips", "pouches" , "index cards", "glue sticks"};
                string person = people[random.Next(people.Length)], item = objects[random.Next(objects.Length)];
                bool plural = random.Next(2) == 0;
                return Make(plural ? $"Complete the sentence using they or it: {person} sorted the {item}. ___ were on the desk." :
                    $"Complete the sentence using they or it: {person} sorted one of the {item}. The chosen item was small; ___ was on the desk.",
                    plural ? "they" : "it", "Identify the explicitly referenced plural or singular item.",
                    plural ? "The plural subject takes they." : "One inanimate item takes it.");
            }
            case 328:
            {
                int[] ranks = Enumerable.Range(0, 6).Select(_ => random.Next(1, 14)).ToArray();
                int changes = Enumerable.Range(1, ranks.Length - 1).Count(i => ranks[i] % 2 != ranks[i - 1] % 2);
                return Make($"Read card ranks {string.Join(", ", ranks)} in order, with Ace=1 and face ranks 11–13. How often does rank parity change between adjacent cards?",
                    changes, "Mark each rank odd or even.", "Count adjacent transitions between different parity labels.");
            }
            case 329:
            {
                string Signature(string value) => string.Join(",", Enumerable.Range(0, value.Length)
                    .SelectMany(i => Enumerable.Range(i + 1, value.Length - i - 1).Where(j => value[i] == value[j]).Select(j => $"{i + 1}-{j + 1}")));
                string clue = Signature(word);
                string[] options = FiveLetterWords.Where(candidate => Signature(candidate) != clue).OrderBy(_ => random.Next()).Take(3)
                    .Append(word).OrderBy(_ => random.Next()).ToArray();
                return Make($"Which candidate has exactly these equal-letter position pairs (one-based): {(clue.Length == 0 ? "none" : clue)}? {string.Join(", ", options)}.",
                    word, "Compare positions, not the letters themselves.", "Only the answer has precisely the stated equality pairs.");
            }
            case 330:
            {
                int node = random.Next(16, 1024);
                int ancestor = node, steps = 0;
                while (ancestor > 1) { ancestor /= 2; steps++; }
                return Make($"In a binary heap numbered from root 1, the parent of node n is floor(n/2). Starting at node {node}, how many parent moves reach the root?",
                    steps, "Repeatedly divide by two, discarding the remainder.", "Count each parent move until the index is one.");
            }
            default: throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Builds one optional puzzle per category without renumbering earlier generators.</summary>
    /// <param name="random">Seeded practice or reflection sampler.</param>
    /// <param name="family">Stable appended ID, 331 through 339.</param>
    /// <returns>Question, accepted answer, hint and worked rule.</returns>
    private static FocusExitPuzzleSpec GenerateDialogBatch(Random random, int family)
    {
        int a = random.Next(3, 73), b = random.Next(2, 16);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        switch (family)
        {
            case 331:
                return Make($"A till rounds each purchase UP to a multiple of {b}. Total for separate purchases of {a} and {a + 1}?",
                    ((a + b - 1) / b + (a + b) / b) * b, "Exact multiples stay put.", "Round each bill separately before adding.");
            case 332:
            {
                string weave = string.Concat(word.Select((letter, i) => $"{letter}{word[4 - i]}"));
                return Make($"A word and its reverse alternate letters in {weave}. Find the reverse strand.",
                    new string(word.Reverse().ToArray()), "Start at position two.", "Read positions 2, 4, 6, 8 and 10.");
            }
            case 333:
            {
                string cipher = string.Join(" ", word.Select(c => (c - 'A' + 1) * b + a));
                return Make($"Decode {cipher}. Encode A=1 through Z=26 by multiplying by {b} then adding {a}.",
                    word, "Undo the addition first.", $"Subtract {a}, divide by {b} and read the alphabet positions.");
            }
            case 334:
                return Make($"A shelf holds {a * b} files. Every {b}th file starting at {b} is flagged. The first {b + 1} files are archived. How many flags remain?",
                    a - 1, "Only one flag is archived.", $"There are {a} complete blocks. The second flag is beyond the cutoff.");
            case 335:
                return Make($"How many pieces result from {a} distinct vertical cuts and {b} distinct horizontal cuts all the way across a rectangular sheet without stacking?",
                    (a + 1) * (b + 1), "Count gaps including the edges.", $"Multiply {a + 1} columns by {b + 1} rows.");
            case 336:
                return Make($"Meetings are fortnightly starting today. How many days from today is meeting number {a}?",
                    (a - 1) * 14, "Fortnightly means every two weeks.", $"Meeting one is today. Count {a - 1} intervals of fourteen days.");
            case 337:
            {
                int piles = random.Next(2, 9), card = random.Next(1, 53);
                return Make($"Deal 52 cards cyclically into {piles} piles. How many later cards cover card number {card} in deal order in its own pile?",
                    (52 - card) / piles, "Return to that pile once per round.", $"Count complete groups of {piles} among {52 - card} later cards.");
            }
            case 338:
            {
                int hole = random.Next(1, 4);
                return Make($"Restore the five-letter word {word.Remove(hole, 1).Insert(hole, "_")}. The two letters beside the gap and the missing one total {word[hole - 1] + word[hole] + word[hole + 1] - 192} with A=1.",
                    word, "Deduct the two known neighbors.", $"The missing letter is {word[hole]}.");
            }
            case 339:
                return Make($"Score {b} per turn but spend one whole turn resting after every three scoring turns. Points after {a} turns from a fresh start?",
                    (a - a / 4) * b, "Turn four earns zero.", $"Skip {a / 4} rest turns and multiply the others by {b}.");
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the writing review pass's optional practice set in stable category order.</summary>
    /// <param name="random">Seeded practice source.</param>
    /// <param name="family">Appended IDs 340 through 348.</param>
    /// <returns>Self-contained question with a hint and an independently checkable explanation.</returns>
    private static FocusExitPuzzleSpec GenerateWritingReview(Random random, int family)
    {
        int a = random.Next(4, 72), b = random.Next(2, 14);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        FocusExitPuzzleSpec Make(string question, object answer, string hint, string reason) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        switch (family)
        {
            case 340:
                return Make($"A staircase has {a} flights of {b} steps each. Every odd-numbered flight adds one extra step. Total steps?",
                    a * b + (a + 1) / 2, "Count the odd flights.", $"Add {(a + 1) / 2} extra steps to {a * b}.");
            case 341:
                string folded = new string(new[] { word[0], word[4], word[1], word[3], word[2] });
                return Make($"Reading a word alternately from its left and right ends gives {folded}. Restore it.",
                    word, "Place the first two letters at opposite ends.", "Take positions 1, 3, 5, 4, 2.");
            case 342:
                string grid = string.Join(" ", word.Select(c => $"{(c - 'A') / 6 + 1}{(c - 'A') % 6 + 1}"));
                return Make($"Fill a grid six across with A through Z in order. Decode row-column pairs {grid} starting at 11.",
                    word, "Row two starts with G.", "Count six places per completed row, then add the column.");
            case 343:
                return Make($"Two editors alternate {a} shifts, Jo first. Every fourth shift is cancelled without changing the schedule. How many shifts does the other editor work?",
                    a / 2 - a / 4, "The other editor has even shifts.", "Subtract multiples of four from the number of even shifts.");
            case 344:
                return Make($"A {a} by {b} rectangle of tiles has its outermost ring removed. How many tiles were removed?",
                    2 * (a + b) - 4, "Count each corner once.", $"Two rows of {a} and two columns of {b - 2}.");
            case 345:
                return Make($"A warehouse has {a} gross of pins and {b} loose pins. Total pins?",
                    a * 144 + b, "One gross is twelve dozen.", $"Multiply {a} by 144 and add {b}.");
            case 346:
                int ranks = random.Next(2, 14), suits = random.Next(2, 5);
                return Make($"A deck has {ranks} ranks and {suits} suits, one of each combination. How many draws without replacement guarantee every suit of some rank?",
                    ranks * (suits - 1) + 1, "Leave one card of each rank unseen.", "One more draw after that fills a rank.");
            case 347:
                int slot = random.Next(0, 5);
                string clue = word.Remove(slot, 1).Insert(slot, "_");
                char after = (char)('A' + (word[slot] - 'A' + b) % 26);
                return Make($"Restore {clue}. Advance its missing letter by {b} circular alphabet steps to reach {after}.",
                    word, "Walk backward, wrapping A to Z.", $"The gap holds {word[slot]}.");
            case 348:
                int turns = random.Next(2, a);
                return Make($"Take one token per turn. The first pays {a}, then each pays one less. Score after {turns} turns?",
                    turns * (2 * a - turns + 1) / 2, "Average the first and last rewards.", $"Multiply the average of {a} and {a - turns + 1} by {turns}.");
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the checkpoint pass's optional practice set in stable category order.</summary>
    /// <param name="random">Seeded practice source.</param>
    /// <param name="family">Appended IDs 349 through 357.</param>
    /// <returns>Self-contained question with a hint and an independently checkable explanation.</returns>

    /// <summary>Builds the compensating double-tax pair for every current puzzle category.</summary>
    /// <param name="random">Seeded sampler.</param>
    /// <param name="family">Stable appended ID, 358 through 375.</param>
    /// <returns>A generated optional puzzle without changing any earlier family ID.</returns>
    private static FocusExitPuzzleSpec GenerateDoubleTaxBatch(Random random, int family)
    {
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        int a = random.Next(3, 31), b = random.Next(2, 11), d = random.Next(2, 8);
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        switch (family)
        {
            case 358:
            {
                int count = random.Next(3, 8);
                int total = count * (2 * a + (count - 1) * b) / 2;
                return Make($"An invoice has {count} lines: {a}, then each next line costs {b} more. What is the total?", total,
                    "This is an arithmetic progression.", "Add the first value through the final stepped value.");
            }
            case 359:
            {
                string other = FiveLetterWords[random.Next(FiveLetterWords.Length)];
                return Make($"Splice the first two letters of {word} to the last three letters of {other}.", word[..2] + other[2..],
                    "Keep positions 1-2 from the first word and 3-5 from the second.", "Join the two requested slices without reordering them.");
            }
            case 360:
            {
                int shift = random.Next(1, 13);
                string encoded = string.Concat(word.Select((ch, index) => (char)('A' + ((ch - 'A' + (index % 2 == 0 ? shift : 26 - shift)) % 26))));
                return Make($"Decode {encoded}. Letters in odd positions were shifted forward {shift}; even positions backward {shift}.", word,
                    "Undo the shift in the opposite direction at each position.", "Alternating inverse Caesar shifts restore the source word.");
            }
            case 361:
            {
                string[] labels = { "amber", "birch", "cobalt", "dune", "ember", "fern", "garnet", "hazel", "juniper", "linen", "meadow", "quartz", "rowan", "slate", "olive", "sorrel" , "willow", "saffron", "laurel", "tamarind", "clover", "cedar" , "moss", "flint"};
                string[] chosen = labels.OrderBy(_ => random.Next()).Take(4).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"{chosen[0]} is before {chosen[1]}; {chosen[1]} is before {chosen[2]}; {chosen[2]} is before {chosen[3]}. Which is last?",
                    chosen[3], "Read the three relations as one chain.", "The final item in the chain is last.")
                { Choices = chosen });
            }
            case 362:
            {
                int width = random.Next(2, 15), height = random.Next(2, 15);
                return Make($"A token traces the outside edge of a {width} by {height} rectangle in unit steps and returns to its starting corner. How many steps?", 2 * (width + height),
                    "Count both horizontal and both vertical sides.", "The rectangular perimeter is twice width plus twice height.");
            }
            case 363:
            {
                (string Informal, string Formal)[] pairs =
                {
                    ("help","assist"),("buy","purchase"),("ask","inquire"),("start","commence"),
                    ("end","conclude"),("show","demonstrate"),("fix","repair"),("use","utilize"),
                    ("need","require"),("try","attempt"),("get","obtain"),("tell","inform"),
                    ("check","verify"),("keep","retain"),("choose","select"),("build","construct"),
                    ("leave","depart"),("give","provide"),("finish","complete"),("hide","conceal"),
                    ("talk","converse"),("think","consider"),
                    ("find","locate"),("enough","sufficient"),
                    ("send","dispatch"),
                    ("mend","restore")
                    , ("explain","clarify"),("gather","collect")};
                var pair = pairs[random.Next(pairs.Length)];
                bool formal = random.Next(2) == 0;
                return Make(formal ? $"Choose the more formal equivalent of {pair.Informal}." : $"Choose the plainer equivalent of {pair.Formal}.",
                    formal ? pair.Formal : pair.Informal, "Match meaning while changing register.", "The two words share the requested meaning at different registers.");
            }
            case 364:
            {
                int low = random.Next(1, 9), high = random.Next(low + 1, 14);
                int[] ranks = Enumerable.Range(0, 8).Select(_ => random.Next(1, 14)).ToArray();
                int count = ranks.Count(rank => rank >= low && rank <= high);
                return Make($"Card ranks are {string.Join(", ", ranks)}. How many lie from {low} through {high}, inclusive?", count,
                    "Check each rank against both endpoints.", "Count only ranks inside the inclusive window.");
            }
            case 365:
            {
                int first = random.Next(0, 4), second = random.Next(first + 1, 5);
                string[] choices = FiveLetterWords.Where(candidate => candidate[first] != word[first] || candidate[second] != word[second])
                    .OrderBy(_ => random.Next()).Take(3).Append(word).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"Which candidate has {word[first]} in position {first + 1} and {word[second]} in position {second + 1}?",
                    word, "Check the two indexed positions only.", "Only the answer satisfies both position clues.")
                { Choices = choices });
            }
            case 366:
            {
                int limit = random.Next(2, 7), pile = random.Next(5, 80);
                int winning = pile % (limit + 1);
                return Make($"Two players take 1 to {limit} pebbles from a pile of {pile}; taking the last wins. Give the smallest winning first take, or 0 if the position is losing.",
                    winning, "Winning play leaves a multiple of the move cycle.", winning == 0 ? "The pile is already a losing multiple." : $"Take {winning} to leave a multiple of {limit + 1}.");
            }
            case 367:
            {
                int count = random.Next(4, 10);
                int total = Enumerable.Range(0, count).Sum(index => index % 2 == 0 ? a : b);
                return Make($"A machine alternates charges of {a} and {b} for {count} charges, starting with {a}. What is the total?", total,
                    "Count how many odd and even positions occur.", "Add the alternating rates across the stated number of positions.");
            }
            case 368:
            {
                string other = FiveLetterWords[random.Next(FiveLetterWords.Length)];
                int split = random.Next(1, 5);
                return Make($"Join the first {split} letters of {word} to the final {5 - split} letters of {other}.", word[..split] + other[split..],
                    "Cut both five-letter words at the same seam.", "Prefix from the first plus suffix from the second gives the result.");
            }
            case 369:
            {
                string encoded = string.Concat(word.Where((_, index) => index % 2 == 0)) + string.Concat(word.Where((_, index) => index % 2 == 1));
                return Make($"Decode rail weave {encoded}. The encoder wrote positions 1,3,5 first, then 2,4.", word,
                    "Separate the first three and last two letters, then interleave them.", "Reweaving odd and even positions restores the source word.");
            }
            case 370:
            {
                string[] labels = { "atlas", "brush", "compass", "folio", "ledger", "ribbon", "spool", "tile", "stamp", "vial", "brooch", "candle", "easel", "inkwell", "divider", "quill" , "globes", "inkpads", "abacus", "locket", "sextant", "chronometer" , "stylus", "paperweight"};
                string[] chosen = labels.OrderBy(_ => random.Next()).Take(4).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"Exactly one item may occupy the left tray. {chosen[0]} cannot; {chosen[1]} cannot; {chosen[2]} cannot. Which listed item can?",
                    chosen[3], "Eliminate the three explicitly forbidden items.", "The remaining item is the only permitted choice.")
                { Choices = chosen });
            }
            case 371:
            {
                int size = random.Next(4, 13), x = random.Next(1, size + 1), y = random.Next(1, size + 1);
                return Make($"In a {size} by {size} tile grid, reflect ({x},{y}) across the vertical centre line. Give x,y.", $"{size + 1 - x},{y}",
                    "Only the x-coordinate changes.", "A vertical reflection maps x to size + 1 - x.");
            }
            case 372:
            {
                (string Word, string Definition)[] pairs =
                {
                    ("lucid","clear and easy to understand"),("terse","brief in wording"),("diligent","careful and persistent"),
                    ("placid","calm and undisturbed"),("vivid","strong and clear in appearance"),("frugal","careful with resources"),
                    ("nimble","quick and light in movement"),("sturdy","strongly built"),("opaque","not transparent"),
                    ("scarce","limited in supply"),("ample","more than enough"),("subtle","not immediately obvious"),
                    ("arduous","requiring great effort"),("methodical","orderly and systematic"),("concise","brief but complete"),
                    ("resilient","able to recover after difficulty"),
                    ("astute","clearly perceptive"),("tenacious","persistent and determined"),
                    ("pragmatic","practical rather than theoretical"),("eloquent","fluent and persuasive in speaking"),
                    ("laconic","using very few words"),("gregarious","sociable and fond of company"),
                    ("ephemeral","lasting for a very short time"),("ubiquitous","present everywhere"),
                    ("meticulous","showing great attention to detail"),
                    ("luminous","giving off light"),
                    ("urbane","suave and refined in manner"),
                    ("taciturn","habitually quiet and reserved")
                    , ("perspicacious","having a ready insight into things"),("magnanimous","generous and forgiving toward others")};
                var pair = pairs[random.Next(pairs.Length)];
                bool askWord = random.Next(2) == 0;
                return Make(askWord ? $"Which word means {pair.Definition}?" : $"Give the plain definition of {pair.Word}.",
                    askWord ? pair.Word : pair.Definition, "Match the word and definition exactly.", "The selected pair supplies the requested side.");
            }
            case 373:
            {
                int low = random.Next(1, 9), high = random.Next(low + 1, 14);
                int ranks = high - low + 1;
                return Make($"A four-suit deck has one card of each suit at ranks {low} through {high}. Remove every heart in that interval. How many cards remain?", ranks * 3,
                    "Each rank began with four suits.", "Removing one suit leaves three cards per rank.");
            }
            case 374:
            {
                string mask = string.Concat(word.Select(letter => "AEIOU".Contains(letter) ? 'V' : 'C'));
                string[] choices = FiveLetterWords.Where(candidate => string.Concat(candidate.Select(letter => "AEIOU".Contains(letter) ? 'V' : 'C')) != mask)
                    .OrderBy(_ => random.Next()).Take(3).Append(word).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"Which candidate has vowel/consonant mask {mask}?", word, "Mark A,E,I,O,U as V and every other letter C.",
                    "Only the answer has the stated vowel-position pattern.") { Choices = choices });
            }
            case 375:
            {
                int p1 = random.Next(1, 16), p2 = random.Next(1, 16), p3 = random.Next(1, 16);
                return Make($"Three Nim piles contain {p1}, {p2}, and {p3} tokens. What is their bitwise nim-sum?", p1 ^ p2 ^ p3,
                    "XOR the three pile sizes.", "The Nim position value is the bitwise exclusive-or of all pile sizes.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    private static FocusExitPuzzleSpec GenerateCheckpointPractice(Random random, int family)
    {
        int a = random.Next(4, 72), b = random.Next(2, 14);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        FocusExitPuzzleSpec Make(string question, object answer, string hint, string reason) =>
            new(question, Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        switch (family)
        {
            case 349:
                return Make($"Pack {a} notebooks into crates of {b}. Each crate costs 3 coins, even if partly full. Total cost?",
                    3 * ((a + b - 1) / b), "Round up the crate count.", $"Pay for {(a + b - 1) / b} crates.");
            case 350:
                string stencil = string.Join(" ", word.Select((c, i) => new string((char)('A' + (c - 'A' + b) % 26), i + 1) + c +
                    new string((char)('A' + (c - 'A' + b) % 26), 5 - i)));
                return Make($"Read the odd letter in each block: {stencil}. What word appears?",
                    word, "Find the one letter that appears once in each block.", "Each block hides one original letter among six identical decoys.");
            case 351:
                string coded = string.Join(" ", word.Select((c, i) => (char)('A' + (c - 'A' + i + b) % 26)));
                return Make($"Decode {coded}. The first letter advanced {b} alphabet places, each following letter one place more. Wrap at Z.",
                    word, "Subtract increasing shifts.", $"Walk back {b} to {b + 4} places respectively.");
            case 352:
                return Make($"Tickets 1 through {a} are blue if divisible by {b}, and white otherwise. The final ticket is lost. How many white tickets remain?",
                    a - 1 - (a - 1) / b, "Count through the penultimate ticket.", $"Remove {(a - 1) / b} blue tickets from {a - 1}.");
            case 353:
                int side = a + b;
                return Make($"Fold a square sheet of side {side} exactly in half vertically. Punch {b} separate holes on the crease and {a} away from it through both layers. Holes when opened?",
                    b + 2 * a, "The fold reflects only off-crease holes.", $"Count {b} single and {a} mirrored holes.");
            case 354:
                return Make($"A printer orders {a} quires of 25 sheets, then discards {b} sheets in total. Sheets left?",
                    a * 25 - b, "A quire here means 25 sheets.", $"Subtract {b} from {a * 25}.");
            case 355:
                int ranks = random.Next(4, 14), suits = random.Next(2, 7);
                return Make($"Choose two cards of one rank but different suits from {ranks} ranks and {suits} suits, one card per combination. How many unordered pairs?",
                    ranks * suits * (suits - 1) / 2, "Count suit pairs per rank.", $"Each rank gives {suits * (suits - 1) / 2} suit pairs.");
            case 356:
                int missing = random.Next(0, 5);
                int letter = word[missing] - 'A' + 1;
                return Make($"Restore {word.Remove(missing, 1).Insert(missing, "_")}. With A=1 to Z=26 the missing number leaves remainders {letter % 5} and {letter % 6} on division by 5 and 6 respectively.",
                    word, "List numbers with the first remainder and test the second.", $"Only {letter} fits both within 1 to 26.");
            case 357:
                int stock = a, rounds = 0;
                while (stock > 0)
                {
                    stock -= Math.Min(stock, stock % b == 0 ? b : 1);
                    rounds++;
                }
                return Make($"Clear {a} stones. Take {b} when the remaining count is divisible by {b}, otherwise take one. How many turns?",
                    rounds, "Remove the remainder first.", $"Take {a % b} singles and {a / b} full groups.");
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the document-minimap pass's optional practice set in stable category order.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 385 through 393.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GenerateMinimapTaxBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 385:
            {
                int left = random.Next(12, 100), right = random.Next(11, 100);
                int product = left * right;
                int digitSum = 0;
                for (int value = product; value > 0; value /= 10) digitSum += value % 10;
                return Make($"A desk has {left} rows of {right} tiles. Add the digits of the total tile count. What is the digit sum?", digitSum,
                    "Multiply first, then add each decimal digit.", $"{left} × {right} = {product}; its digits sum to {digitSum}.");
            }
            case 386:
            {
                char[] letters = word.ToCharArray();
                (letters[0], letters[1]) = (letters[1], letters[0]);
                (letters[2], letters[3]) = (letters[3], letters[2]);
                string answer = new(letters);
                return Make($"Swap letters 1 and 2, and swap letters 3 and 4, in {word}. Keep letter 5 in place.", answer,
                    "Exchange positions 1↔2 and 3↔4 only.", $"The fifth letter stays put; the first four become {answer[..4]}.");
            }
            case 387:
            {
                string encoded = string.Join(" ", word.Select(letter => Convert.ToString(letter - 'A', 2).PadLeft(5, '0').Replace('0', 'A').Replace('1', 'B')));
                return Make($"Decode the Baconian A/B cipher: {encoded}. Each five-symbol group uses A=0, B=1 in binary and maps 0–25 to A–Z.", word,
                    "Translate each group of five symbols to a binary number, then to a letter.", $"The binary groups spell {word}.");
            }
            case 388:
            {
                string[] names = { "Ari", "Bea", "Cai", "Dee", "Eli", "Fay", "Gus", "Hana", "Ines", "Jon", "Kai", "Lia", "Mina", "Nora", "Owen", "Pax", "Rin", "Sara", "Tess", "Zane", "Mara", "Tobin", "Orla", "Vik", "Dara", "Vito" , "Nadia", "Soren", "Juno", "Remy", "Thea", "Rohan" , "Tessa", "Nico"};
                string name = names[random.Next(names.Length)];
                int age = random.Next(12, 31);
                bool hasPass = random.Next(2) == 0;
                bool requireBoth = random.Next(2) == 0;
                bool admitted = requireBoth ? age >= 18 && hasPass : age >= 18 || hasPass;
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"A club admits a person only if they are at least 18 years old {(requireBoth ? "and" : "or")} have a pass. {name} is {age} years old and {(hasPass ? "has a pass" : "does not have a pass")}. Is {name} admitted?",
                    admitted ? "Yes" : "No", requireBoth ? "Both stated conditions must hold." : "At least one stated condition must hold.",
                    $"The rule uses {(requireBoth ? "AND" : "OR")}; {(admitted ? "the conditions satisfy it" : "the conditions do not satisfy it")}.") { Choices = new[] { "Yes", "No" } });
            }
            case 389:
            {
                int size = random.Next(3, 9);
                int perimeter = 4 * (size - 1);
                int steps = random.Next(1, perimeter);
                int position = steps % perimeter, row, column;
                if (position < size) { row = 0; column = position; }
                else if (position < 2 * size - 1) { row = position - (size - 1); column = size - 1; }
                else if (position < 3 * size - 2) { row = size - 1; column = size - 1 - (position - (2 * size - 2)); }
                else { row = size - 1 - (position - (3 * size - 3)); column = 0; }
                string answer = $"{row},{column}";
                return Make($"A token starts at (0,0) on a {size}×{size} grid and moves clockwise around the outer border, one cell per step. After {steps} steps, where is it? Enter row,column.", answer,
                    "Walk the top row, right column, bottom row, then left column.", $"The border has {perimeter} steps; step {steps} lands at ({row},{column}).");
            }
            case 390:
            {
                string[][] groups =
                {
                    new[] { "cat", "dog", "book", "tree", "house", "bird", "lamp", "cup", "pen", "hat", "sun", "moon", "star", "cloud", "rain", "snow", "wind", "leaf", "rock", "sand", "chair", "boat", "ship", "bell", "crane", "frog", "pear", "drum", "spoon", "brick" , "map", "storm", "moth", "plum", "desk", "chalk", "chess", "creek", "fox", "mint"},
                    new[] { "table", "pencil", "window", "garden", "river", "mountain", "forest", "rabbit", "tiger", "apple", "orange", "button", "carpet", "island", "market", "silver", "summer", "winter", "letter", "number", "bucket", "candle", "pocket", "signal", "cable", "puzzle", "basket", "mirror", "teapot", "pillow" , "garnet", "bamboo", "hammock", "pebble", "margin", "chapter", "ladder", "muffin", "comet", "planet"},
                    new[] { "banana", "elephant", "computer", "umbrella", "butterfly", "dinosaur", "telephone", "bicycle", "family", "hospital", "holiday", "magazine", "potato", "tomato", "calendar", "adventure", "important", "beautiful", "wonderful", "animal", "kangaroo", "museum", "orchestra", "chocolate", "camera", "syllable", "veranda", "buttercup", "pineapple", "crocodile" , "gorilla", "pottery", "marigold", "lavender", "exercise", "furniture", "violin", "volcano", "saxophone", "tangerine"}
                };
                int count = random.Next(1, 4);
                string answer = groups[count - 1][random.Next(groups[count - 1].Length)];
                string[] other = Enumerable.Range(0, groups.Length).Where(index => index != count - 1).SelectMany(index => groups[index]).OrderBy(_ => random.Next()).Take(3).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"Which word has exactly {count} {(count == 1 ? "syllable" : "syllables")}?", answer, "Say each candidate aloud and count the vowel sounds.",
                    $"{answer} has {count} {(count == 1 ? "syllable" : "syllables")}.") { Choices = other.Append(answer).ToArray() });
            }
            case 391:
            {
                int[] ranks = Enumerable.Range(0, 6).Select(_ => random.Next(1, 14)).ToArray();
                int even = ranks.Count(rank => rank % 2 == 0);
                return Make($"A hand has six cards with ranks {string.Join(", ", ranks)}. Ace is 1, Jack 11, Queen 12 and King 13. How many cards have an even rank?", even,
                    "Even ranks are 2, 4, 6, 8, 10 and 12.", $"{even} of the six ranks are even.");
            }
            case 392:
            {
                string answerWord = word;
                string guess = FiveLetterWords.Where(candidate => candidate != answerWord).OrderBy(_ => random.Next()).First();
                string marks = ScoreWordGuess(answerWord, guess);
                int present = marks.Count(mark => mark is 'G' or 'Y');
                return Make($"Against {answerWord}, the guess {guess} receives Wordle feedback {marks}. G is exact, Y is misplaced and X is absent. How many letters of the guess occur in the answer at least once?", present,
                    "Count both G and Y marks.", $"The feedback contains {present} letters marked G or Y.");
            }
            case 393:
            {
                int[][] lines =
                {
                    new[] { 0, 1, 2 }, new[] { 3, 4, 5 }, new[] { 6, 7, 8 },
                    new[] { 0, 3, 6 }, new[] { 1, 4, 7 }, new[] { 2, 5, 8 },
                    new[] { 0, 4, 8 }, new[] { 2, 4, 6 }
                };
                char[] board = new char[9];
                int answerCell;
                while (true)
                {
                    Array.Fill(board, ' ');
                    int[] threat = lines[random.Next(lines.Length)];
                    int emptyIndex = random.Next(3);
                    for (int index = 0; index < 3; index++)
                        if (index != emptyIndex) board[threat[index]] = 'O';
                    int[] remaining = Enumerable.Range(0, 9).Where(index => board[index] == ' ' && index != threat[emptyIndex]).ToArray();
                    foreach (int index in remaining) board[index] = random.Next(2) == 0 ? 'X' : 'O';
                    if (lines.Any(line => line.All(index => board[index] == 'X'))) continue;
                    if (lines.Any(line => line.All(index => board[index] == 'O'))) continue;
                    int[] blocks = Enumerable.Range(0, 9).Where(index => board[index] == ' ' && lines.Any(line => line.Contains(index) && line.Count(cell => board[cell] == 'O') == 2)).ToArray();
                    if (blocks.Length != 1) continue;
                    if (lines.Any(line => line.Count(cell => board[cell] == 'X') == 2 && line.Any(cell => board[cell] == ' '))) continue;
                    answerCell = blocks[0];
                    break;
                }
                string boardText = string.Join(" ", Enumerable.Range(0, 9).Select(index => board[index] == ' ' ? $"[{index + 1}]" : board[index].ToString()));
                return Make($"Tic-tac-toe board (1–9 left to right, top to bottom): {boardText}. O threatens to win. Which cell must X play to block it?", (answerCell + 1).ToString(),
                    "Find the line with two O marks and one empty cell.", $"Cell {answerCell + 1} is the only empty cell that completes three O marks in a row.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the cabinet-pass optional practice set in stable category order.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 394 through 402.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GenerateCabinetPassBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 394:
            {
                int first = random.Next(3, 19), second = random.Next(3, 19);
                int count = 2 * Math.Min(first, second) - 1;
                return Make($"Two sides of a triangle have lengths {first} and {second}. How many positive integer lengths can the third side have?", count,
                    "The third side must be greater than the difference and less than the sum.",
                    $"The third side is between {Math.Abs(first - second)} and {first + second}; {count} integer lengths work.");
            }
            case 395:
                return Make($"How many distinct letters appear in the word {word}?", word.Distinct().Count(),
                    "Count each different letter once, ignoring repeats.", $"{word} contains {word.Distinct().Count()} distinct letters.");
            case 396:
            {
                string[] morse = { ".-", "-...", "-.-.", "-..", ".", "..-.", "--.", "....", "..", ".---", "-.-", ".-..", "--", "-.", "---", ".--.", "--.-", ".-.", "...", "-", "..-", "...-", ".--", "-..-", "-.--", "--.." };
                string encoded = string.Join(" ", word.Select(letter => morse[letter - 'A']));
                int dots = encoded.Count(character => character == '.');
                return Make($"How many dots appear in the Morse encoding {encoded}?", dots,
                    "Count only the dot symbols in each letter group.", $"The encoding of {word} contains {dots} dots.");
            }
            case 397:
            {
                string[] days = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
                int start = random.Next(days.Length), offset = random.Next(3, 31);
                string answer = days[(start + offset) % days.Length];
                return Make($"If today is {days[start]}, what day of the week is {offset} days later?", answer,
                    "Move forward through the seven-day week and wrap after Sunday.", $"Starting on {days[start]} and advancing {offset} days lands on {answer}.");
            }
            case 398:
            {
                int size = random.Next(4, 13), row = random.Next(size), column = random.Next(size);
                int distance = Math.Min(size - 1 - row, size - 1 - column);
                string answer = $"{row + distance},{column + distance}";
                return Make($"On a {size}×{size} grid with zero-based row,column coordinates, a token at ({row},{column}) moves diagonally down-right one cell at a time until it reaches the right or bottom edge. Where does it stop? Enter row,column.", answer,
                    "Advance both coordinates together until one reaches the last index.", $"It stops at ({answer}) after {distance} diagonal steps.");
            }
            case 399:
            {
                (string Base, string Opposite, string Prefix)[] pairs =
                {
                    ("active", "inactive", "in-"), ("visible", "invisible", "in-"), ("possible", "impossible", "im-"), ("polite", "impolite", "im-"),
                    ("mature", "immature", "im-"), ("patient", "impatient", "im-"), ("proper", "improper", "im-"), ("modest", "immodest", "im-"),
                    ("logical", "illogical", "il-"), ("literate", "illiterate", "il-"), ("legal", "illegal", "il-"), ("regular", "irregular", "ir-"),
                    ("responsible", "irresponsible", "ir-"), ("reversible", "irreversible", "ir-"), ("honest", "dishonest", "dis-"), ("appear", "disappear", "dis-"),
                    ("agree", "disagree", "dis-"), ("approve", "disapprove", "dis-"), ("obey", "disobey", "dis-"), ("like", "dislike", "dis-"),
                    ("lead", "mislead", "mis-"), ("inform", "misinform", "mis-"), ("understand", "misunderstand", "mis-"), ("sense", "nonsense", "non-"),
                    ("fiction", "nonfiction", "non-"), ("violent", "nonviolent", "non-"), ("stop", "nonstop", "non-"), ("complete", "incomplete", "in-"),
                    ("belief", "disbelief", "dis-"), ("advantage", "disadvantage", "dis-"),
                    ("tie", "untie", "un-"), ("lock", "unlock", "un-"),
                    ("obey","disobey","dis-"),
                    ("approve","disapprove","dis-"),
                    ("flexible","inflexible","in-"),
                    ("moral","immoral","im-")
                    , ("comfortable","uncomfortable","un-"),("usual","unusual","un-")};
                var pair = pairs[random.Next(pairs.Length)];
                return Make($"Which word means the opposite of '{pair.Base}'?", pair.Opposite,
                    $"Use the negative prefix {pair.Prefix}.", $"{pair.Base} becomes {pair.Opposite} with the prefix {pair.Prefix}.");
            }
            case 400:
            {
                int threshold = random.Next(2, 13);
                string suit = SuitName(random.Next(4));
                int count = (13 - threshold) * 3;
                return Make($"A standard 52-card deck has four suits and ranks Ace=1 through King=13. How many cards have rank strictly higher than {threshold} and are not {suit}?", count,
                    "Count the higher ranks, then remove one suit's card for each rank.", $"There are {13 - threshold} ranks above {threshold}; excluding {suit} leaves three suits per rank, giving {count}.");
            }
            case 401:
            {
                string target = FiveLetterWords[random.Next(FiveLetterWords.Length)], guess = FiveLetterWords[random.Next(FiveLetterWords.Length)];
                string marks = ScoreWordGuess(target, guess);
                string answer = marks.Any(mark => mark == 'Y') ? new string(guess.Where((_, index) => marks[index] == 'Y').ToArray()) : "NONE";
                return Make($"Against {target}, the guess {guess} has Wordle feedback {marks} (G exact, Y misplaced, X absent). List the guess letters marked Y in their original order; enter NONE if there are none.", answer,
                    "Keep only Y positions in guess order.", $"Reading the Y marks in order gives {answer}.");
            }
            case 402:
            {
                int[] heights = Enumerable.Range(0, 4).Select(_ => random.Next(0, 7)).ToArray();
                int column = Array.FindIndex(heights, height => height < 6);
                if (column < 0) heights[0] = 0;
                column = Array.FindIndex(heights, height => height < 6);
                int row = heights[column] + 1;
                return Make($"A Connect Four board has columns with {string.Join(", ", heights)} discs from left to right (capacity 6 per column). A disc is dropped into the leftmost column that is not full. In which row from the bottom does it land?", row,
                    "Find the leftmost column below six discs, then add one.", $"Column {column + 1} is the first open column; its next disc lands in row {row}.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the notebook-references pass's optional practice set in stable category order.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 412 through 420.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GenerateReferencesPassBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 412:
            {
                int first = random.Next(3, 45), count = random.Next(3, 9);
                int last = first + count - 1;
                int sum = (first + last) * count / 2;
                return Make($"What is the sum of the {count} consecutive integers starting at {first}?", sum,
                    "Add the first and last terms, multiply by the count, and divide by two.",
                    $"The integers run from {first} to {last}; {count} × ({first} + {last}) ÷ 2 = {sum}.");
            }
            case 413:
            {
                int shift = random.Next(1, 5);
                string rotated = word[shift..] + word[..shift];
                return Make($"Rotate {word} left by {shift} position(s). What five-letter string results?", rotated,
                    "Move the first letters to the end in their original order.",
                    $"Moving the first {shift} letter(s) of {word} to the end gives {rotated}.");
            }
            case 414:
            {
                string code = string.Concat(word.Select(letter => letter <= 'M' ? 'L' : 'R'));
                return Make($"Using A–M = L and N–Z = R, encode {word}. Return the five-letter L/R code.", code,
                    "Compare each letter with M.", $"Encoding each letter of {word} gives {code}.");
            }
            case 415:
            {
                string[] names = { "Nora", "Omar", "Priya", "Quinn", "Rosa", "Sam", "Tara", "Umar", "Vera", "Wes", "Xena", "Yara" , "Kian", "Lena", "Juno", "Remy", "Maren", "Devon" , "Tessa", "Rohan"};
                var chosen = names.OrderBy(_ => random.Next()).Take(4).ToArray();
                return Make($"{chosen[0]} is before {chosen[1]}; {chosen[1]} is before {chosen[2]}; {chosen[2]} is before {chosen[3]}. Who is last?", chosen[3],
                    "Read the three relations as one chain.", $"The chain ends with {chosen[3]}.");
            }
            case 416:
            {
                int size = random.Next(3, 7), row = random.Next(size), column = random.Next(size);
                int newRow = column, newColumn = size - 1 - row;
                return Make($"A {size}×{size} grid uses zero-based (row,column). Rotate ({row},{column}) 90 degrees clockwise. Enter the new row,column.", $"{newRow},{newColumn}",
                    "A clockwise turn maps (row,column) to (column,size−1−row).",
                    $"({row},{column}) maps to ({newRow},{newColumn}).");
            }
            case 417:
            {
                (string Root, string Meaning)[] roots =
                {
                    ("aqua", "water"), ("terra", "earth"), ("bio", "life"), ("graph", "write"), ("phon", "sound"),
                    ("chron", "time"), ("photo", "light"), ("therm", "heat"), ("tele", "far"), ("rupt", "break"),
                    ("port", "carry"), ("dict", "say"), ("spect", "look"), ("cred", "believe"), ("vis", "see"),
                    ("aud", "hear"), ("man", "hand"), ("ped", "foot"), ("mit", "send"), ("duc", "lead"),
                    ("lev","lift"),
                    ("mort","death"),
                    ("tend","stretch"),
                    ("press","squeeze")
                    , ("mater", "mother"), ("pater", "father")};
                var entry = roots[random.Next(roots.Length)];
                bool askMeaning = random.Next(2) == 0;
                string answer = askMeaning ? entry.Meaning : entry.Root;
                string[] choices = roots.Where(candidate => candidate.Root != entry.Root).OrderBy(_ => random.Next()).Take(3)
                    .Select(candidate => askMeaning ? candidate.Meaning : candidate.Root).Append(answer).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    askMeaning ? $"What does the classical root '{entry.Root}' mean?" : $"Which classical root means '{entry.Meaning}'?",
                    answer, "Recall the common root meaning.", $"{entry.Root} means {entry.Meaning}.") { Choices = choices });
            }
            case 418:
            {
                int first = random.Next(2, 15), second = random.Next(2, 15);
                if (second == first) second = first == 14 ? 2 : first + 1;
                int low = Math.Min(first, second), high = Math.Max(first, second);
                string[] rankNames = { "", "", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K", "A" };
                int between = Math.Max(0, high - low - 1);
                return Make($"Using Ace high and bridge rank order 2 through A, how many ranks lie strictly between {rankNames[low]} and {rankNames[high]}?", between,
                    "Count the ranks after the lower one and before the higher one.",
                    $"{rankNames[low]} and {rankNames[high]} have {between} rank(s) between them.");
            }
            case 419:
            {
                int missing = random.Next(5);
                string pattern = string.Join(" ", word.Select((letter, index) => index == missing ? "_" : letter.ToString()));
                return Make($"Hangman shows {pattern} for the word {word}. Which letter is missing?", word[missing],
                    "Compare the displayed pattern with the word.", $"The missing letter in {word} is {word[missing]}.");
            }
            case 420:
            {
                int mask = random.Next(1, 512);
                string board = string.Join(" / ", Enumerable.Range(0, 3).Select(row =>
                    string.Concat(Enumerable.Range(0, 3).Select(column => ((mask >> (row * 3 + column)) & 1) == 1 ? '1' : '0'))));
                // Pressing all four corners toggles the four corners once and each orthogonal neighbour twice.
                int result = mask ^ 341;
                int on = Enumerable.Range(0, 9).Count(cell => ((result >> cell) & 1) == 1);
                return Make($"A 3×3 Lights Out board starts as rows {board}, where 1 is on and 0 is off. Pressing a cell toggles it and orthogonally adjacent cells. Press the four corner cells once each. How many lights are on afterward?", on,
                    "Each corner toggles itself and two edges; neighbouring edge cells are toggled twice.",
                    $"Only the four corners change state; {on} light(s) remain on.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the notebook-writing-aids pass's optional practice set in stable category order.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 421 through 429.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GenerateWritingAidsPassBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 421:
            {
                int start = random.Next(2, 30), step = random.Next(2, 12), position = random.Next(4, 13);
                int term = start + (position - 1) * step;
                return Make($"An arithmetic progression starts at {start} with common difference {step}. What is term {position}?", term,
                    "Add the common difference once for each step after the first term.",
                    $"Term {position} is {start} + ({position} − 1) × {step} = {term}.");
            }
            case 422:
            {
                string consonants = string.Concat(word.Where(letter => "AEIOU".IndexOf(letter) < 0).Reverse());
                return Make($"Remove the vowels from {word}, then write the remaining consonants in reverse order. What string results?", consonants,
                    "Keep the consonant order, then read that consonant string backward.",
                    $"The consonants of {word} reversed spell {consonants}.");
            }
            case 423:
            {
                int shift = random.Next(1, 4);
                string encoded = string.Concat(word.Select((letter, index) => (char)('A' + (letter - 'A' + (index % 2 == 0 ? shift : 26 - shift)) % 26)));
                return Make($"Encode {word} by shifting odd-position letters forward by {shift} and even-position letters backward by {shift}, wrapping within A–Z. What code results?", encoded,
                    "Treat the first letter as position one; wrap letters around the alphabet.",
                    $"Applying alternating shifts of +{shift} and −{shift} to {word} produces {encoded}.");
            }
            case 424:
            {
                string[] names = { "Ava", "Ben", "Cara", "Drew", "Eli", "Fay", "Gus", "Hana", "Ivo", "Jules", "Nina", "Otto", "Kira", "Tobias" , "Tessa", "Ravi"};
                var chosen = names.OrderBy(_ => random.Next()).Take(4).ToArray();
                int places = random.Next(1, 4);
                string answer = chosen[places % 4];
                return Make($"Four friends sit around a circle facing inward in clockwise order: {string.Join(", ", chosen)}. Who sits {places} place(s) clockwise after {chosen[0]}?", answer,
                    "Follow the listed clockwise order and wrap from the fourth person back to the first.",
                    $"Moving {places} place(s) clockwise from {chosen[0]} in the listed circle reaches {answer}.");
            }
            case 425:
            {
                int rows = random.Next(3, 9), columns = random.Next(3, 9);
                int inner = (rows - 1) * (columns - 1);
                return Make($"A rectangular grid of unit squares has {rows} rows and {columns} columns. How many interior grid corner points lie strictly inside the outer border?", inner,
                    "Ignore the outer border lines; count crossing points inside.",
                    $"There are {rows - 1} interior horizontal lines and {columns - 1} interior vertical lines, giving {inner} crossings.");
            }
            case 426:
            {
                (string Merged, string First, string Second)[] blends =
                {
                    ("smog", "smoke", "fog"), ("brunch", "breakfast", "lunch"), ("motel", "motor", "hotel"),
                    ("podcast", "iPod", "broadcast"), ("chortle", "chuckle", "snort"), ("emoticon", "emotion", "icon"),
                    ("internet", "international", "network"), ("infomercial", "information", "commercial"),
                    ("malware", "malicious", "software"), ("netiquette", "network", "etiquette"),
                    ("staycation", "stay", "vacation"), ("webinar", "web", "seminar"),
                    ("workaholic", "work", "alcoholic"), ("guesstimate", "guess", "estimate"),
                    ("frenemy", "friend", "enemy"), ("spork", "spoon", "fork"),
                    ("chunnel", "channel", "tunnel"), ("telethon", "television", "marathon")
                    , ("blog", "web", "log"), ("sitcom", "situation", "comedy")};
                var blend = blends[random.Next(blends.Length)];
                bool first = random.Next(2) == 0;
                string source = first ? blend.First : blend.Second;
                return Make($"Which {(first ? "first" : "second")} source word combines to form the portmanteau \"{blend.Merged}\"?", source,
                    "Split the blended word into the two words that contributed its sound and meaning.",
                    $"\"{blend.Merged}\" combines \"{blend.First}\" and \"{blend.Second}\".");
            }
            case 427:
            {
                string[] ranks = { "2", "3", "4", "5", "6", "7", "8", "9", "10", "Jack", "Queen", "King", "Ace" };
                int low = random.Next(0, 11), high = random.Next(low + 1, 13);
                if ((low + high) % 2 != 0)
                {
                    if (high < 12) high++;
                    else low--;
                }
                int lowValue = low + 2, highValue = high + 2, midpoint = (lowValue + highValue) / 2;
                return Make($"Standard ranks count 2 through 10, Jack 11, Queen 12, King 13 and Ace 14. What numeric rank is halfway between the {ranks[low]} and the {ranks[high]}?", midpoint,
                    "Convert both card names to their numeric values, then average them.",
                    $"The {ranks[low]} is {lowValue} and the {ranks[high]} is {highValue}; their midpoint is {midpoint}.");
            }
            case 428:
            {
                string target = FiveLetterWords[random.Next(FiveLetterWords.Length)];
                string guess = FiveLetterWords.Where(candidate => candidate != target).OrderBy(_ => random.Next()).First();
                int exact = Enumerable.Range(0, 5).Count(index => target[index] == guess[index]);
                return Make($"In Wordle, a guess is checked against a secret five-letter word. Secret: {target}. Guess: {guess}. How many positions are exact green matches?", exact,
                    "Compare each position separately and count equal letters.",
                    $"Comparing {guess} with {target} position by position gives {exact} exact match(es).");
            }
            case 429:
            {
                int pits = random.Next(4, 8), stones = random.Next(9, 26), target = random.Next(pits);
                int each = stones / pits, extra = stones % pits;
                int answer = each + (target < extra ? 1 : 0);
                return Make($"A row of {pits} empty mancala pits receives {stones} stones sown one at a time, starting at pit 1 and moving left to right repeatedly. How many stones end in pit {target + 1}?", answer,
                    "Divide the stones by the number of pits, then see how many leftover stones reach the target pit.",
                    $"{stones} ÷ {pits} gives {each} per pit with {extra} extra stone(s); pit {target + 1} receives {answer}.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the accessibility-feedback tax's optional practice set in stable category order.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 439 through 447.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GenerateFeedbackPassBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 439:
            {
                int[] values = Enumerable.Range(0, 4).Select(_ => random.Next(10, 100)).ToArray();
                int[] gaps = Enumerable.Range(1, 3).Select(index => Math.Abs(values[index] - values[index - 1])).ToArray();
                int total = gaps.Sum();
                return Make($"What is the sum of the absolute differences between adjacent terms in the sequence {string.Join(", ", values)}?", total,
                    "Subtract each neighbouring pair, ignore negative signs, then add the three differences.",
                    $"{values[0]}, {values[1]}, {values[2]}, {values[3]} gives {gaps[0]} + {gaps[1]} + {gaps[2]} = {total}.");
            }
            case 440:
            {
                const string vowels = "AEIOU";
                string rotated = string.Concat(word.Select(letter =>
                {
                    int index = vowels.IndexOf(letter);
                    return index >= 0 ? vowels[(index + 1) % vowels.Length] : letter;
                }));
                return Make($"Replace every vowel in {word} with the next vowel in the cycle A → E → I → O → U → A. Leave consonants unchanged. What string results?", rotated,
                    "Move A to E, E to I, I to O, O to U, and U to A.", $"Rotating the vowels in {word} gives {rotated}.");
            }
            case 441:
            {
                string[] rows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
                string encoded = string.Concat(word.Select(letter =>
                {
                    foreach (string row in rows)
                    {
                        int index = row.IndexOf(letter);
                        if (index >= 0) return row[(index + 1) % row.Length];
                    }
                    return letter;
                }));
                return Make($"Using the QWERTY rows QWERTYUIOP, ASDFGHJKL and ZXCVBNM, replace each letter of {word} with the key immediately to its right in the same row, wrapping from the row end to its start. What code results?", encoded,
                    "Find each letter in its keyboard row, then move one key right.", $"Applying the keyboard shift to {word} gives {encoded}.");
            }
            case 442:
            {
                int front = random.Next(2, 10), back = random.Next(2, 10);
                int answer = front + back - 1;
                return Make($"In a single-file queue, Mira is at position {front} from the front and position {back} from the back. How many people are in the queue?", answer,
                    "Add the two positions and subtract one because Mira is counted from both ends.", $"{front} + {back} - 1 = {answer} people are in the queue.");
            }
            case 443:
            {
                int size = random.Next(4, 10);
                int row = random.Next(size), column = random.Next(size), targetRow = random.Next(size), targetColumn = random.Next(size);
                if (row == targetRow && column == targetColumn) targetColumn = (targetColumn + 1) % size;
                int answer = Math.Max(Math.Abs(row - targetRow), Math.Abs(column - targetColumn));
                return Make($"On a {size}×{size} chessboard with zero-based coordinates, a king starts at ({row},{column}) and wants to reach ({targetRow},{targetColumn}). Moving one square in any direction counts as one move. What is the minimum number of moves?", answer,
                    "A king can change each coordinate by at most one per move; take the larger coordinate difference.",
                    $"Row difference {Math.Abs(row - targetRow)} and column difference {Math.Abs(column - targetColumn)} give a minimum of {answer} king move(s).");
            }
            case 444:
            {
                (string Adult, string Young)[] pairs =
                {
                    ("bear", "cub"), ("cat", "kitten"), ("dog", "puppy"), ("deer", "fawn"), ("duck", "duckling"), ("eagle", "eaglet"),
                    ("frog", "tadpole"), ("goat", "kid"), ("goose", "gosling"), ("hare", "leveret"), ("horse", "foal"), ("kangaroo", "joey"),
                    ("lion", "cub"), ("owl", "owlet"), ("pig", "piglet"), ("rabbit", "kit"), ("seal", "pup"), ("sheep", "lamb"),
                    ("swan", "cygnet"), ("turkey", "poult"), ("fox", "cub"), ("elk", "calf"), ("whale", "calf"), ("crow", "chick"),
                    ("hawk", "eyas"), ("fish", "fry"), ("butterfly", "caterpillar"), ("chicken", "chick"), ("mouse", "pinky"), ("otter", "pup"),
                    ("badger", "cub"), ("beaver", "kit"), ("camel", "calf"), ("donkey", "foal"), ("hedgehog", "hoglet"), ("squirrel", "kitten")
                , ("ferret", "kit"), ("mink", "kit")};
                var chosen = pairs[random.Next(pairs.Length)];
                string[] options = pairs.Select(pair => pair.Young).Where(value => value != chosen.Young).Distinct().OrderBy(_ => random.Next()).Take(3).Append(chosen.Young).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"What is a young {chosen.Adult} called?", chosen.Young,
                    "Choose the conventional name for the young animal.", $"A young {chosen.Adult} is called a {chosen.Young}.") { Choices = options });
            }
            case 445:
            {
                int red = random.Next(1, 13), black = random.Next(1, 13);
                int redLeft = 26 - red, blackLeft = 26 - black, answer = Math.Abs(redLeft - blackLeft);
                return Make($"A standard deck starts with 26 red cards and 26 black cards. Remove {red} red cards and {black} black cards. What is the absolute difference between the number of red cards and black cards that remain?", answer,
                    "Subtract each removal from 26, then subtract the smaller remaining count from the larger.", $"{redLeft} red and {blackLeft} black cards remain; their absolute difference is {answer}.");
            }
            case 446:
            {
                int first = word[0] - 'A' + 1, last = word[^1] - 'A' + 1, answer = Math.Abs(first - last);
                return Make($"Using A=1 through Z=26, what is the positive difference between the values of the first letter and the last letter of {word}?", answer,
                    "Convert the first and last letters to numbers and subtract the smaller from the larger.", $"{word[0]} is {first} and {word[^1]} is {last}; the difference is {answer}.");
            }
            case 447:
            {
                int tokens = random.Next(4, 41), answer = tokens % 4 == 0 ? 0 : tokens % 4;
                return Make($"A pile has {tokens} tokens. Two players alternate taking 1, 2 or 3 tokens; whoever takes the last token wins. What is the smallest first move that guarantees a win, or 0 if the first player cannot force a win?", answer,
                    "Leave a multiple of four tokens for the opponent; if the pile is already a multiple of four, answer 0.",
                    answer == 0 ? $"{tokens} is already a multiple of four, so there is no winning first move." : $"Taking {answer} token(s) leaves {tokens - answer}, a multiple of four; then make each pair of moves total four.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the session-planning pass's optional practice set in stable category order.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 448 through 456.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GeneratePlanningPassBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 448:
            {
                int red = random.Next(2, 13), blue = random.Next(2, 13), count = random.Next(2, 8), bonus = random.Next(0, 6);
                int total = count * (red + blue) + bonus;
                return Make($"Each red token is worth {red} points and each blue token is worth {blue} points. A bag contains {count} red tokens and {count} blue tokens, plus a bonus card worth {bonus} points. What is the total score?", total,
                    $"Multiply the combined token value by {count}, then add {bonus}.",
                    $"{count} × ({red} + {blue}) + {bonus} = {total}.");
            }
            case 449:
            {
                string sorted = new(word.OrderBy(letter => letter).ToArray());
                return Make($"A five-letter word starts with {word[0]}. Its letters in alphabetical order are {sorted}. Which word is it?", word,
                    "Read the starting letter, then check which word contains exactly those letters.",
                    $"{word} starts with {word[0]} and has alphabetically sorted letters {sorted}.");
            }
            case 450:
            {
                int shift = random.Next(1, 26);
                string encoded = new(word.Select(letter => (char)('A' + (letter - 'A' - shift + 26) % 26)).ToArray());
                return Make($"A five-letter word was encrypted by shifting each letter forward {shift} places through the alphabet, wrapping Z to A, to make {encoded}. What was the original word?", word,
                    $"Move each letter {shift} places backwards.",
                    $"Undoing the shift gives {word}.");
            }
            case 451:
            {
                int a = random.Next(1, 21), b = random.Next(1, 21), c = random.Next(1, 21);
                while (a == b || b == c || a == c)
                {
                    b = random.Next(1, 21);
                    c = random.Next(1, 21);
                }
                string answer = (a > b && a < c) || (a > c && a < b) ? "Ari" :
                    (b > a && b < c) || (b > c && b < a) ? "Bea" : "Cy";
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Ari scored {a} points, Bea scored {b} points and Cy scored {c} points. Who scored the median total?", answer,
                    "Order the three totals and choose the middle one.",
                    $"The ordered totals are {string.Join(", ", new[] { a, b, c }.OrderBy(value => value))}; {answer} has the middle total.") { Choices = new[] { "Ari", "Bea", "Cy" } });
            }
            case 452:
            {
                int rows = random.Next(2, 9), columns = random.Next(2, 9), row = random.Next(rows), column = random.Next(columns);
                int answer = rows + columns - 2;
                return Make($"On a {rows}×{columns} grid with zero-based rows and columns, one marked cell is at ({row},{column}). How many other cells share its row or its column?", answer,
                    "Count the other cells in that row and in that column, then add them.",
                    $"The row has {columns - 1} other cells and the column has {rows - 1} other cells, for {answer} total.");
            }
            case 453:
            {
                (string Animal, string Home)[] homes =
                {
                    ("bee", "hive"), ("ant", "mound"), ("beaver", "lodge"), ("bird", "nest"), ("rabbit", "warren"),
                    ("fox", "earth"), ("lion", "den"), ("spider", "web"), ("squirrel", "drey"), ("bear", "cave"),
                    ("bat", "roost"), ("frog", "pond"), ("otter", "holt"), ("badger", "sett"), ("mouse", "hole"),
                    ("mole", "burrow"), ("termite", "termite mound"), ("eagle", "eyrie"), ("wasp", "paper nest"), ("hermit crab", "shell"),
                    ("caddisfly", "case"), ("owl", "hollow"), ("hare", "form"), ("deer", "thicket"), ("clownfish", "anemone"),
                    ("salmon", "redd"), ("snake", "hibernaculum"), ("swallow", "culvert"), ("dormouse", "nest ball"), ("chimpanzee", "sleeping nest"),
                    ("gorilla", "day nest"), ("orangutan", "tree nest")
                , ("muskrat", "lodge"), ("puffin", "burrow")};
                var chosen = homes[random.Next(homes.Length)];
                string[] options = homes.Select(item => item.Home)
                    .Where(home => !string.Equals(home, chosen.Home, StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(_ => random.Next()).Take(3)
                    .Append(chosen.Home).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec($"Which home is commonly associated with the {chosen.Animal}?", chosen.Home,
                    "Choose the conventional name for the animal's home.",
                    $"The home commonly associated with the {chosen.Animal} is the {chosen.Home}.") { Choices = options });
            }
            case 454:
            {
                var hand = DrawCards(random, 5);
                int answer = hand.Count(card => card.Red && card.Rank >= 11);
                return Make($"A hand contains {string.Join(", ", hand.Select(card => card.Name))}. How many cards are both red and a face card (jack, queen or king)?", answer,
                    "Count only hearts and diamonds whose rank is jack, queen or king.",
                    $"{answer} card(s) meet both conditions.");
            }
            case 455:
            {
                int position = random.Next(word.Length);
                char target = word[position];
                int remaining = word.Count(letter => letter != target);
                return Make($"Remove every {target} from {word}. How many letters remain?", remaining,
                    $"Count the letters in {word} that are not {target}.",
                    $"{word} has {remaining} letter(s) remaining after removing every {target}.");
            }
            case 456:
            {
                int tokens = random.Next(5, 41), answer = tokens % 3 == 1 ? 0 : tokens % 3 == 2 ? 1 : 2;
                return Make($"A pile has {tokens} tokens. Two players alternate taking 1 or 2 tokens. The player who takes the last token loses. What is the smallest first move that guarantees a win, or 0 if the first player cannot force a win?", answer,
                    "Leave the opponent a pile whose size is one more than a multiple of three; a pile already of that size is losing for the player to move.",
                    answer == 0 ? $"{tokens} is one more than a multiple of three, so the first player cannot force a win." : $"Taking {answer} token(s) leaves {tokens - answer}, which is one more than a multiple of three; then make each pair of moves total three.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the note-handoff pass's optional practice set in stable category order.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 457 through 465.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GenerateHandoffBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 457:
            {
                int perDay = random.Next(4, 21), days = random.Next(2, 8), read = random.Next(0, 60);
                int total = read + perDay * days;
                return Make($"A reading plan has {total} pages. After reading {read} pages, you plan to finish the rest evenly over {days} days. How many pages should you read each day?", perDay,
                    $"Subtract {read} from {total}, then divide by {days}.",
                    $"({total} − {read}) ÷ {days} = {perDay} pages per day.");
            }
            case 458:
            {
                int answer = Enumerable.Range(0, word.Length - 1).Count(index => Math.Abs(word[index] - word[index + 1]) == 1);
                return Make($"In the word {word}, how many adjacent letter pairs are consecutive letters of the alphabet (for example AB or SR)? Count each pair once.", answer,
                    "Compare each letter with the next one and check whether their alphabet positions differ by one.",
                    $"{word} has {answer} adjacent pair(s) whose letters differ by one alphabet position.");
            }
            case 459:
            {
                string encoded = $"{word[0]}{word[2]}{word[4]}{word[1]}{word[3]}";
                return Make($"A five-letter word was split by listing positions 1, 3 and 5 first, then positions 2 and 4, to make {encoded}. What was the original word?", word,
                    "Put the first three letters into positions 1, 3 and 5, then the last two into positions 2 and 4.",
                    $"Restoring the odd-position letters and then the even-position letters gives {word}.");
            }
            case 460:
            {
                int shelves = random.Next(3, 16), chairs = random.Next(2, 12), extra = random.Next(2, 12);
                int answer = shelves + extra + 3 * chairs;
                return Make($"On Monday a workshop made {shelves} shelves and repaired {chairs} chairs. On Tuesday it made {extra} shelves and twice as many chairs as Monday. How many shelves and chairs in total did the workshop handle over the two days?", answer,
                    "Add the shelves, then add Monday's chairs plus twice Monday's chairs for Tuesday.",
                    $"{shelves} + {extra} shelves plus {chairs} + {2 * chairs} chairs gives {answer} items.");
            }
            case 461:
            {
                int rows = random.Next(3, 10), columns = random.Next(3, 10), row = random.Next(rows), column = random.Next(columns);
                int answer = (row > 0 && column > 0 ? 1 : 0) + (row > 0 && column < columns - 1 ? 1 : 0) +
                    (row < rows - 1 && column > 0 ? 1 : 0) + (row < rows - 1 && column < columns - 1 ? 1 : 0);
                return Make($"On a {rows}×{columns} grid, a cell is in row {row + 1} and column {column + 1} (rows count from the top, columns from the left). How many other cells touch it diagonally?", answer,
                    "Only the four diagonal neighbours exist; count the ones that stay inside the grid.",
                    $"The cell has {answer} diagonal neighbour(s) inside the {rows}×{columns} grid.");
            }
            case 462:
            {
                int first = random.Next(ClassificationCategories.Length);
                int second = random.Next(ClassificationCategories.Length - 1);
                if (second >= first) second++;
                string[] same = ClassificationCategories[first].OrderBy(_ => random.Next()).Take(3).ToArray();
                string odd = ClassificationCategories[second][random.Next(ClassificationCategories[second].Length)];
                string[] choices = same.Append(odd).OrderBy(_ => random.Next()).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"Three of these four words belong to one category. Which word does not fit with the other three? {string.Join(", ", choices)}",
                    odd, "Look for the category shared by three words; the remaining word belongs to a different category.",
                    $"The other three are examples of {ClassificationCategoryNames[first]}; {odd} belongs to {ClassificationCategoryNames[second]}.")
                    { Choices = choices });
            }
            case 463:
            {
                int hearts = random.Next(1, 10), spades = random.Next(1, 10);
                int good = 13 - hearts, left = 52 - hearts - spades;
                int a = good, b = left;
                while (b != 0)
                {
                    int remainder = a % b;
                    a = b;
                    b = remainder;
                }
                return Make($"A standard deck starts with 13 hearts and 13 spades. Remove {hearts} hearts and {spades} spades. What fraction of the remaining cards are hearts? Give the reduced fraction p/q.", $"{good / a}/{left / a}",
                    $"The remaining deck has {left} cards and {good} hearts; reduce the fraction by its greatest common divisor.",
                    $"{good}/{left} reduces to {good / a}/{left / a}.");
            }
            case 464:
            {
                char[] once = word.GroupBy(letter => letter).Where(group => group.Count() == 1).Select(group => group.Key).OrderBy(letter => letter).ToArray();
                char answer = once.Length > 0 ? once[^1] : word[0];
                return Make($"In the word {word}, which letter appears exactly once and comes last alphabetically among the letters that appear exactly once?", answer.ToString(),
                    "Cross out letters that repeat, then choose the alphabetically last remaining letter.",
                    $"The answer is {answer}.");
            }
            case 465:
            {
                int[] tiles = Enumerable.Range(1, 5).ToArray();
                for (int index = tiles.Length - 1; index > 0; index--)
                {
                    int swap = random.Next(index + 1);
                    (tiles[index], tiles[swap]) = (tiles[swap], tiles[index]);
                }
                int answer = 0;
                for (int first = 0; first < tiles.Length; first++)
                    for (int second = first + 1; second < tiles.Length; second++)
                        if (tiles[first] > tiles[second]) answer++;
                return Make($"A row of five numbered tiles is arranged as {string.Join(" ", tiles)}. In a sorting game you may swap two adjacent tiles in one move. What is the minimum number of adjacent swaps needed to arrange them as 1 2 3 4 5?", answer,
                    "Count each pair that appears in the wrong relative order; each adjacent swap fixes at most one inversion.",
                    $"The row has {answer} inversion(s), so {answer} adjacent swaps are needed.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the study-tools pass's optional practice set in stable category order.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 466 through 474.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GenerateStudyCardsBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 466:
            {
                int baseMinutes = 3 * random.Next(8, 28);
                int first = baseMinutes + 3 * random.Next(1, 11), second = baseMinutes + 3 * random.Next(1, 17);
                int total = baseMinutes + first + second, answer = total / 3;
                return Make($"Ava studies for {baseMinutes} minutes on Monday, {first} minutes on Tuesday and {second} minutes on Wednesday. What is the mean study time per day in minutes?", answer,
                    "Add the three times and divide by three.", $"{baseMinutes} + {first} + {second} = {total}; divided by 3 gives {answer} minutes.");
            }
            case 467:
            {
                string answer = new(word.Substring(1, 3).Reverse().ToArray());
                return Make($"Remove the first and last letters of {word}, then reverse the three middle letters. What is the result?", answer,
                    "Keep positions two through four, then read them backward.", $"The middle three letters reversed give {answer}.");
            }
            case 468:
            {
                string[] code = { "Alfa", "Bravo", "Charlie", "Delta", "Echo", "Foxtrot", "Golf", "Hotel", "India", "Juliett", "Kilo", "Lima", "Mike", "November", "Oscar", "Papa", "Quebec", "Romeo", "Sierra", "Tango", "Uniform", "Victor", "Whiskey", "X-ray", "Yankee", "Zulu" };
                string encoded = string.Join(" ", word.Select(letter => code[letter - 'A']));
                return Make($"Decode these spelling-alphabet code words: {encoded}.", word,
                    "Take the first letter of each code word.", $"The initial letters spell {word}.");
            }
            case 469:
            {
                string[] activities = { "reading", "notes", "recall", "practice", "review", "quiz", "summary", "examples", "flashcards", "diagrams" , "mind maps", "teach-back" };
                string[] chosen = activities.OrderBy(_ => random.Next()).Take(4).ToArray();
                string[] positions = { "first", "second", "third", "last" };
                int asked = random.Next(positions.Length);
                string answer = chosen[asked];
                return Make($"{chosen[0]} comes before {chosen[1]}; {chosen[1]} comes before {chosen[2]}; {chosen[2]} comes before {chosen[3]}. Which study activity is {positions[asked]}?", answer,
                    "Read the three relations as one ordered chain.", $"The chain is {chosen[0]}, {chosen[1]}, {chosen[2]}, {chosen[3]}; the {positions[asked]} is {answer}.");
            }
            case 470:
            {
                int rows = random.Next(2, 11), columns = random.Next(2, 11);
                int answer = rows * (columns - 1) + (rows - 1) * columns;
                return Make($"A study room has a rectangular grid of desks with {rows} rows and {columns} columns. How many pairs of desks share a side?", answer,
                    "Count horizontal neighbours and vertical neighbours separately.", $"{rows} × {columns - 1} horizontal pairs plus {columns} × {rows - 1} vertical pairs give {answer}.");
            }
            case 471:
            {
                (string Term, string Definition)[] terms =
                {
                    ("spacing", "spreading review sessions over time"),
                    ("interleaving", "mixing different topics within a study session"),
                    ("retrieval practice", "trying to recall information before looking at the answer"),
                    ("elaboration", "explaining how new ideas connect to what you already know"),
                    ("concrete examples", "using specific instances to illustrate an abstract idea"),
                    ("dual coding", "combining words with diagrams or other visual representations"),
                    ("self-explanation", "describing to yourself why a solution works"),
                    ("metacognition", "thinking about and monitoring your own learning"),
                    ("chunking", "grouping separate pieces of information into larger units"),
                    ("mnemonic", "using a memory aid such as a phrase or image"),
                    ("overlearning", "continuing practice after initial correct recall"),
                    ("feedback", "using information about your answer to improve the next attempt"),
                    ("transfer", "applying knowledge learned in one setting to a new problem"),
                    ("priming", "preparing attention with a brief cue before a task"),
                    ("rehearsal", "repeating information to keep it active in memory"),
                    ("desirable difficulty", "practice that feels harder yet improves long-term learning")
                };
                var chosen = terms[random.Next(terms.Length)];
                bool askTerm = random.Next(2) == 0;
                return Make(askTerm ? $"Which study strategy means {chosen.Definition}?" : $"What does {chosen.Term} mean in study?",
                    askTerm ? chosen.Term : chosen.Definition, "Match the study term and its definition exactly.",
                    $"{chosen.Term} means {chosen.Definition}.");
            }
            case 472:
            {
                var hand = DrawCards(random, 5);
                int answer = hand.Count(card => !card.Red && card.Rank % 2 == 0);
                return Make($"A hand contains {string.Join(", ", hand.Select(card => card.Name))}. How many cards are both black and an even-numbered rank (Ace=1, Jack=11, Queen=12, King=13)?", answer,
                    "Count only spades and clubs whose rank is 2, 4, 6, 8, 10 or 12.", $"{answer} card(s) meet both conditions.");
            }
            case 473:
            {
                int position = random.Next(word.Length);
                char replacement = (char)('A' + random.Next(26));
                while (replacement == word[position])
                    replacement = (char)('A' + random.Next(26));
                string changed = word.Remove(position, 1).Insert(position, replacement.ToString());
                string answer = $"{position + 1} {replacement}";
                return Make($"A study note changed exactly one letter in {word} to make {changed}. Which one-based position changed, and what new letter replaced it? Enter position and letter, for example 2 K.", answer,
                    "Compare the two words character by character.", $"Position {position + 1} changed from {word[position]} to {replacement}.");
            }
            case 474:
            {
                int size = random.Next(4, 9);
                int row = random.Next(size), column = random.Next(size), targetRow = random.Next(size), targetColumn = random.Next(size);
                if (row == targetRow && column == targetColumn) targetColumn = (targetColumn + 1) % size;
                int moves = row == targetRow || column == targetColumn ? 1 : 2;
                return Make($"On a {size}×{size} chessboard with zero-based coordinates, a rook starts at ({row},{column}) and must reach ({targetRow},{targetColumn}). It may move any distance along a row or column. What is the minimum number of rook moves?", moves,
                    "One move covers any distance in a straight line.", row == targetRow || column == targetColumn ? "The squares share a row or column, so one move is enough." : "Two moves suffice by turning once at a shared corner.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the study-tools pass's optional practice set in stable category order.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 475 through 483.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GenerateStudyToolsBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 475:
            {
                int total = random.Next(18, 46);
                int correct = random.Next(2, total - 2);
                int incorrect = random.Next(1, total - correct);
                int unanswered = total - correct - incorrect;
                return Make($"A practice test has {total} questions. {correct} answers are correct and {incorrect} are incorrect. The rest are unanswered. How many questions are unanswered?", unanswered,
                    "Subtract the correct and incorrect counts from the total.", $"{total} − {correct} − {incorrect} = {unanswered} unanswered question(s).");
            }
            case 476:
            {
                string shortened = word.Remove(2, 1);
                string answer = new(shortened.Reverse().ToArray());
                return Make($"A cloze card hides the middle letter of {word}. Reverse the remaining four letters. What four-letter string appears?", answer,
                    "Drop the third letter, then read the remaining letters backward.", $"Removing the middle letter gives {shortened}; reversing it gives {answer}.");
            }
            case 477:
            {
                string encoded = string.Concat(word.Select((letter, index) => (char)('A' + (letter - 'A' + index + 1) % 26)));
                return Make($"A study note encodes {word} by moving the first letter forward by 1, the second by 2, and so on through the fifth letter by 5, wrapping Z to A. What code appears?", encoded,
                    "Shift each letter by its position number, counting from one.", $"The position shifts turn {word} into {encoded}.");
            }
            case 478:
            {
                string[] tools = { "cloze cards", "vocabulary lists", "practice tests", "review notes" };
                random.Shuffle(tools.AsSpan());
                return Make($"Ava used {tools[0]}. Ben did not use {tools[2]}; Cara used {tools[2]}; Dev used {tools[3]}. Each person used one different study tool. Which tool did Ben use?", tools[1],
                    "Eliminate the tools assigned to Ava, Cara and Dev.", $"Ava, Cara and Dev used the other three tools, so Ben used {tools[1]}.");
            }
            case 479:
            {
                int rows = random.Next(2, 11), columns = random.Next(2, 11);
                int inner = Math.Max(0, rows - 2) * Math.Max(0, columns - 2);
                int border = rows * columns - inner;
                return Make($"A study board is a rectangular grid of cards with {rows} rows and {columns} columns. How many cards are on the outer border?", border,
                    "Subtract the interior grid from the full grid.", $"{rows} × {columns} − {Math.Max(0, rows - 2)} × {Math.Max(0, columns - 2)} = {border} border card(s).");
            }
            case 480:
            {
                (string Term, string Meaning)[] terms =
                {
                    ("cloze", "a passage with selected words hidden for recall"),
                    ("flashcard", "a card with a prompt on one side and an answer on the other"),
                    ("vocabulary notebook", "a local list of words, meanings and context excerpts"),
                    ("practice test", "a set of authored questions reviewed without time pressure"),
                    ("answer key", "the separate record of correct answers for each question"),
                    ("distractor", "a plausible wrong option in a multiple-choice question"),
                    ("explanation", "the stated reason for the correct answer"),
                    ("section feedback", "a summary of results grouped by test section"),
                    ("excerpt", "exact text selected from a source passage"),
                    ("source reference", "the page identity and title attached to captured text"),
                    ("due queue", "cards whose next review date has arrived"),
                    ("review stage", "the schedule position that sets the next interval"),
                    ("capture", "an explicit copy of selected text into a study tool"),
                    ("unanswered", "a question left without a selected response"),
                    ("rubric", "a stated set of criteria used to judge a response"),
                    ("prompt", "the question or cue presented for recall"),
                    ("context clue", "words around a term that help explain its meaning"),
                    ("self-check", "comparing your own answer with the accepted answer")
                };
                var chosen = terms[random.Next(terms.Length)];
                bool askTerm = random.Next(2) == 0;
                return Make(askTerm ? $"Which study-tool term means {chosen.Meaning}?" : $"What does {chosen.Term} mean in a study tool?",
                    askTerm ? chosen.Term : chosen.Meaning, "Match the study-tool term and its meaning.", $"The match is {chosen.Term}: {chosen.Meaning}.");
            }
            case 481:
            {
                string[] suits = { "spades", "hearts", "diamonds", "clubs" };
                int rank = random.Next(2, 13);
                string suit = suits[random.Next(suits.Length)];
                int answer = (13 - rank) * 3;
                return Make($"In a standard deck, how many cards have a rank strictly above {rank} (Ace low) and are not {suit}?", answer,
                    "Count ranks above the selected rank, then keep three suits.", $"Ranks {rank + 1} through 13 give {13 - rank} ranks in each of the other three suits: {answer} cards.");
            }
            case 482:
            {
                int position;
                string remaining;
                do
                {
                    word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
                    position = random.Next(5);
                    remaining = word.Remove(position, 1);
                }
                while (FiveLetterWords.Count(other => other.Remove(position, 1) == remaining) != 1);
                return Make($"A vocabulary card removes letter {position + 1} from a five-letter word and shows {remaining}. Which five-letter word was on the card?", word,
                    "Try each word in the shared list and remove the stated letter position.", $"{word} without its letter {position + 1} is {remaining}.");
            }
            case 483:
            {
                int squares = random.Next(12, 41), start = random.Next(1, squares + 1), steps = random.Next(1, 13);
                int landing = (start - 1 + steps) % squares + 1;
                return Make($"A study board game has {squares} squares in a loop numbered 1 through {squares}. A token starts on square {start} and moves forward {steps} squares, wrapping after the last square. Where does it land?", landing,
                    "Count forward and wrap from the last square back to 1.", $"{start} plus {steps} wraps modulo {squares} to square {landing}.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the workspace-settings pass's optional practice set in stable category order.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 430 through 438.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GenerateSettingsPassBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 430:
            {
                int even = random.Next(2, 40) * 2, next = even + 2;
                return Make($"What is the product of the consecutive even integers {even} and {next}?", even * next,
                    "Multiply the first even integer by the next even integer.", $"{even} × {next} = {even * next}.");
            }
            case 431:
            {
                string shortened = word.Remove(2, 1);
                return Make($"Remove the middle letter from {word}. What four-letter string remains?", shortened,
                    "Drop the third letter of the five-letter word.", $"Removing the middle letter from {word} gives {shortened}.");
            }
            case 432:
            {
                string cipher = string.Concat(word.Select((letter, index) => (char)('A' + ((letter - 'A' + (index % 2 == 0 ? 1 : 25)) % 26))));
                return Make($"Using A=1 through Z=26, shift the first, third and fifth letters forward by one and the second and fourth letters backward by one. Encode {word}.", cipher,
                    "Alternate +1 and -1 around the alphabet.", $"Alternating shifts on {word} give {cipher}.");
            }
            case 433:
            {
                string[] names = { "Ava", "Ben", "Cara", "Drew", "Eli", "Fay", "Gus", "Hana", "Ivo", "Jules", "Kira", "Tobias" , "Nora", "Owen"};
                string[] chosen = names.OrderBy(_ => random.Next()).Take(4).ToArray();
                return Make($"{chosen[0]} is shorter than {chosen[1]}; {chosen[1]} is shorter than {chosen[2]}; {chosen[2]} is shorter than {chosen[3]}. Who is second shortest?", chosen[1],
                    "Read the chain from shortest to tallest.", $"{chosen[0]} is shortest, {chosen[1]} is second shortest, {chosen[2]} is third and {chosen[3]} is tallest.");
            }
            case 434:
            {
                int rows = random.Next(3, 9), columns = random.Next(3, 9), row = random.Next(rows), column = random.Next(columns);
                int rowChoices = (row > 0 ? 1 : 0) + (row < rows - 1 ? 1 : 0);
                int columnChoices = (column > 0 ? 1 : 0) + (column < columns - 1 ? 1 : 0);
                int answer = rowChoices * columnChoices;
                return Make($"In a {rows}×{columns} grid of cells using zero-based coordinates, how many cells share a corner diagonally with ({row},{column})?", answer,
                    "A cell has up to four diagonal neighbours; edges and corners have fewer.", $"There are {rowChoices} valid row direction(s) and {columnChoices} valid column direction(s), giving {answer} diagonal neighbour(s).");
            }
            case 435:
            {
                (string Animal, string Collective)[] groups =
                {
                    ("lions", "pride"), ("wolves", "pack"), ("bees", "swarm"), ("fish", "school"),
                    ("ants", "colony"), ("geese", "gaggle"), ("crows", "murder"), ("finches", "charm")
                , ("starlings", "murmuration"), ("peacocks", "ostentation")};
                var chosen = groups[random.Next(groups.Length)];
                string[] collectives = groups.Select(item => item.Collective).ToArray();
                string[] options = collectives.Where(value => value != chosen.Collective).OrderBy(_ => random.Next()).Take(3).Append(chosen.Collective).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    $"What is the collective noun for a group of {chosen.Animal}? Options: {string.Join(", ", options)}.", chosen.Collective,
                    "A collective noun names a group of animals.", $"A group of {chosen.Animal} is called a {chosen.Collective}.") { Choices = options });
            }
            case 436:
            {
                string[] suits = { "spades", "hearts", "diamonds", "clubs" };
                string suit = suits[random.Next(suits.Length)];
                int threshold = random.Next(2, 14), answer = threshold - 1;
                return Make($"In a standard deck, how many {suit} have a rank strictly below {threshold} when Ace counts as 1 and Jack, Queen and King count as 11, 12 and 13?", answer,
                    "Count the ranks 1 through one less than the threshold.", $"The ranks below {threshold} are 1 through {answer}, giving {answer} {suit}.");
            }
            case 437:
            {
                char cut = (char)('A' + random.Next(1, 25));
                int answer = word.Where(letter => letter < cut).Distinct().Count();
                return Make($"How many distinct letters in {word} come before {cut} alphabetically?", answer,
                    "List the distinct letters and compare each with the cut letter.", $"Only the distinct letters in {word} earlier than {cut} are counted, giving {answer}.");
            }
            case 438:
            {
                int rows = random.Next(3, 7), columns = random.Next(3, 7), row = random.Next(rows), column = random.Next(columns);
                int removed = (row + 1) * (columns - column), remaining = rows * columns - removed;
                return Make($"A {rows}×{columns} chocolate bar is a Chomp game board. A bite at row {row + 1} from the top and column {column + 1} from the left removes that square and every square above it and to its right. How many squares remain?", remaining,
                    "Count removed rows from the top through the bitten row and columns from the bitten column through the right edge.", $"Removed {row + 1} row(s) multiplied by {columns - column} column(s) equals {removed}; {rows * columns} - {removed} = {remaining} remain.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the notebook-structure pass's optional practice set in stable category order.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 403 through 411.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GenerateStructurePassBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 403:
            {
                int tens = random.Next(1, 10), ones = random.Next(0, 10);
                if (ones == tens) ones = (ones + 3) % 10;
                int value = tens * 10 + ones, reversed = ones * 10 + tens;
                int difference = Math.Abs(value - reversed);
                return Make($"What is the positive difference between {value} and its two-digit reversal?", difference,
                    "Reverse the digits, subtract the smaller number from the larger, and ignore any leading zero in the reversed value.",
                    $"{value} reversed is {reversed:00}; |{value} − {reversed}| = {difference}.");
            }
            case 404:
            {
                string inserted = "MNRS"[random.Next(4)].ToString();
                int position = random.Next(1, 5);
                string result = word.Insert(position, inserted);
                return Make($"Insert the letter {inserted} after position {position} in {word}. What string results?", result,
                    "Count positions from the left, then place the new letter immediately after that position.",
                    $"Inserting {inserted} after letter {position} of {word} gives {result}.");
            }
            case 405:
            {
                string digits = string.Concat(word.Select(letter => letter <= 'C' ? '2' : letter <= 'F' ? '3' : letter <= 'I' ? '4' : letter <= 'L' ? '5' : letter <= 'O' ? '6' : letter <= 'S' ? '7' : letter <= 'V' ? '8' : '9'));
                return Make($"Encode {word} with a telephone keypad: ABC=2, DEF=3, GHI=4, JKL=5, MNO=6, PQRS=7, TUV=8 and WXYZ=9. What numeric code results?", digits,
                    "Map each letter to the digit on its telephone keypad key.",
                    $"The letters of {word} map to the digits {digits}.");
            }
            case 406:
            {
                var stack = new Stack<int>();
                var operations = new List<string>();
                int next = random.Next(1, 10), count = random.Next(4, 8);
                for (int index = 0; index < count; index++)
                {
                    if (stack.Count == 0 || random.Next(3) != 0)
                    {
                        stack.Push(next);
                        operations.Add($"push {next++}");
                    }
                    else
                    {
                        stack.Pop();
                        operations.Add("pop");
                    }
                }
                string answer = stack.Count == 0 ? "empty" : stack.Peek().ToString(System.Globalization.CultureInfo.InvariantCulture);
                return Make($"Start with an empty stack. Perform these operations in order: {string.Join("; ", operations)}. What value is on top at the end? Enter empty if the stack is empty.", answer,
                    "Apply each push and pop in sequence; a pop removes the most recently pushed value.",
                    $"After all operations the stack holds {stack.Count} value(s), with {answer} on top.");
            }
            case 407:
            {
                int rows = random.Next(2, 8), columns = random.Next(2, 8);
                int horizontal = (rows + 1) * rows / 2, vertical = (columns + 1) * columns / 2;
                return Make($"A grid has {rows} rows and {columns} columns of square cells. How many axis-aligned rectangles of any size can be formed along the grid lines?", horizontal * vertical,
                    "Choose two of the horizontal grid lines and two of the vertical grid lines.",
                    $"({rows + 1} choose 2) × ({columns + 1} choose 2) = {horizontal} × {vertical} = {horizontal * vertical}.");
            }
            case 408:
            {
                (string Device, string Definition)[] devices =
                {
                    ("simile", "a comparison using like or as"), ("metaphor", "a direct comparison without like or as"),
                    ("alliteration", "repetition of initial consonant sounds"), ("onomatopoeia", "a word imitating a sound"),
                    ("personification", "giving human qualities to nonhuman things"), ("hyperbole", "deliberate exaggeration for effect"),
                    ("oxymoron", "a phrase joining contradictory terms"), ("pun", "a play on words with multiple meanings"),
                    ("irony", "a contrast between expectation and reality"), ("allusion", "an indirect reference to another work or event"),
                    ("euphemism", "a mild expression replacing a harsh one"), ("paradox", "a statement that seems contradictory but may reveal truth"),
                    ("symbolism", "using an object to represent a larger idea"), ("foreshadowing", "a hint about events to come"),
                    ("juxtaposition", "placing contrasting ideas side by side"), ("anaphora", "repetition at the beginning of successive clauses"),
                    ("allegory", "a story with a hidden moral or political meaning"), ("satire", "using humour to criticize"),
                    ("motif", "a recurring idea or image"), ("flashback", "a scene set earlier than the main narrative"),
                    ("soliloquy", "a character speaking thoughts aloud alone"), ("assonance", "repetition of vowel sounds"),
                    ("epithet", "a descriptive phrase attached to a name"), ("understatement", "deliberately stating something as less important"),
                    ("metonymy","naming a thing by something closely associated with it"),
                    ("asyndeton","omission of conjunctions between clauses"),
                    ("caesura","a pause or break within a line of verse"),
                    ("cacophony","a harsh discordant mixture of sounds")
                    , ("chiasmus", "reversal of grammatical structures in successive clauses"), ("apostrophe", "direct address to an absent person or abstract idea")};
                var selected = devices[random.Next(devices.Length)];
                bool askDevice = random.Next(2) == 0;
                string answer = askDevice ? selected.Device : selected.Definition;
                string[] choices = devices.Where(item => item.Device != selected.Device).OrderBy(_ => random.Next()).Take(3)
                    .Select(item => askDevice ? item.Device : item.Definition).Append(answer).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    askDevice ? $"Which literary device is {selected.Definition}?" : $"Which description matches the literary device {selected.Device}?",
                    answer, askDevice ? "Think of the rhetorical technique being described." : "Recall the definition of the named technique.",
                    $"{selected.Device} means {selected.Definition}.") { Choices = choices });
            }
            case 409:
            {
                string[] ranks = { "A", "K", "Q", "J", "10", "9", "8", "7", "6", "5", "4", "3", "2" };
                string[] suits = { "♠", "♥", "♦", "♣" };
                var deck = ranks.SelectMany(rank => suits.Select(suit => (Rank: rank, Card: rank + suit))).ToArray();
                var hand = deck.OrderBy(_ => random.Next()).Take(random.Next(4, 8)).ToArray();
                int points = hand.Sum(card => card.Rank switch { "A" => 4, "K" => 3, "Q" => 2, "J" => 1, _ => 0 });
                return Make($"In bridge, high-card points are ace 4, king 3, queen 2 and jack 1. What is the total for this hand: {string.Join(", ", hand.Select(card => card.Card))}?", points,
                    "Add points for aces, kings, queens and jacks only; number cards score zero.",
                    $"The hand scores {points} high-card points.");
            }
            case 410:
            {
                string secret = word;
                var guesses = Enumerable.Range('A', 26).Select(value => (char)value).OrderBy(_ => random.Next()).Take(random.Next(3, 7)).ToArray();
                int misses = guesses.Count(letter => !secret.Contains(letter));
                return Make($"The Hangman secret is {secret}. The distinct guessed letters are {string.Join(", ", guesses)}. How many of those guesses are wrong?", misses,
                    "Count only guessed letters that do not appear anywhere in the secret word.",
                    $"{misses} guessed letter(s) are absent from {secret}.");
            }
            case 411:
            {
                int disks = random.Next(3, 7);
                int totalMoves = (1 << disks) - 1;
                int moves = random.Next(1, totalMoves + 1);
                int tracked = random.Next(1, disks + 1);
                char[] positions = Enumerable.Repeat('A', disks).ToArray();
                var sequence = new List<(int Disk, char To)>();
                void Plan(int count, char from, char to, char spare)
                {
                    if (count == 0) return;
                    Plan(count - 1, from, spare, to);
                    sequence.Add((count, to));
                    Plan(count - 1, spare, to, from);
                }
                Plan(disks, 'A', 'C', 'B');
                for (int index = 0; index < moves; index++) positions[sequence[index].Disk - 1] = sequence[index].To;
                string answer = positions[tracked - 1].ToString();
                return Make($"In the optimal Tower of Hanoi solution with {disks} disks, moving all disks from peg A to peg C using peg B, where is disk {tracked} (disk 1 is smallest) after {moves} moves? Enter A, B or C.", answer,
                    "Simulate the recursive optimal move sequence or track how often the chosen disk moves.",
                    $"After {moves} optimal moves, disk {tracked} rests on peg {answer}.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the next nine-category batch of optional puzzle families without changing earlier IDs.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 376 through 384.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GenerateWorkloadTaxBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 376:
            {
                int limit = random.Next(20, 200);
                int divisor = random.Next(2, 10);
                int excluded = divisor * random.Next(2, 6);
                int count = limit / divisor - limit / excluded;
                return Make($"How many integers from 1 through {limit} are divisible by {divisor} but not by {excluded}?", count,
                    "Count the multiples of each number and subtract the shared ones.",
                    $"{limit / divisor} multiples of {divisor} minus {limit / excluded} shared multiples gives {count}.");
            }
            case 377:
            {
                int shift = random.Next(1, 4);
                string rotated = word[shift..] + word[..shift];
                string answer = new(rotated.Reverse().ToArray());
                return Make($"Move the first {shift} {(shift == 1 ? "letter" : "letters")} of {word} to the end, then reverse the whole result.", answer,
                    "Rotate left first, then reverse every letter.", $"Rotating gives {rotated}; reversing gives {answer}.");
            }
            case 378:
            {
                List<char>[] rails = { new List<char>(), new List<char>(), new List<char>() };
                int rail = 0, direction = 1;
                foreach (char letter in word)
                {
                    rails[rail].Add(letter);
                    if (rail == 0) direction = 1;
                    else if (rail == 2) direction = -1;
                    rail += direction;
                }
                string railPattern = $"{rails[0].Count}, {rails[1].Count} and {rails[2].Count}";
                string cipher = new string(rails[0].ToArray()) + new string(rails[1].ToArray()) + new string(rails[2].ToArray());
                return Make($"Decode the three-rail fence {cipher}. Write the letters in a zigzag across three rails, starting on rail 1 and moving 1-2-3-2-1, one letter per step.", word,
                    $"The cipher joins rail 1, rail 2 and rail 3; their lengths are {railPattern}.",
                    $"Reading the rails along the zigzag path restores {word}.");
            }
            case 379:
            {
                string[] labels = new[] { "Ava", "Ben", "Cora", "Dev", "Eli", "Fay", "Gus", "Hana", "Iris", "Jon", "Kai", "Lia", "Mina", "Zane", "Mara", "Tobin", "Willa", "Dax", "Gale", "Hugo" , "Zara", "Nico", "Juno", "Remy", "Elin", "Rohan" , "Tessa", "Orion"}
                    .OrderBy(_ => random.Next()).Take(4).ToArray();
                return Make($"Four runners finish in a line. {labels[0]} finishes immediately before {labels[1]}. {labels[2]} finishes immediately before {labels[3]}. {labels[0]} finishes before {labels[2]}. Who finishes second?",
                    labels[1], "Two pairs are locked together; put the pair starting with the earlier runner first.",
                    $"The only order is {labels[0]}, {labels[1]}, {labels[2]}, {labels[3]}.");
            }
            case 380:
            {
                int x = 0, y = 0, heading = 0;
                List<string> commands = new();
                int count = random.Next(3, 6);
                for (int index = 0; index < count; index++)
                {
                    int turn = random.Next(2) == 0 ? 1 : -1;
                    heading = (heading + turn + 4) % 4;
                    int step = random.Next(1, 6);
                    if (heading == 0) y += step;
                    else if (heading == 1) x += step;
                    else if (heading == 2) y -= step;
                    else x -= step;
                    commands.Add($"turn {(turn == 1 ? "right" : "left")} and move {step}");
                }
                string answer = $"{x},{y}";
                return Make($"A token starts at (0,0) facing north. It follows these moves in order: {string.Join("; ", commands)}. Coordinates are x east and y north. Where does it finish? Enter x,y.",
                    answer, "Update the heading before each move; north adds y, east adds x, south subtracts y, west subtracts x.",
                    $"Following the headings from (0,0) ends at ({answer}).");
            }
            case 381:
            {
                (string Root, string Meaning)[] roots =
                {
                    ("aqua", "water"), ("terra", "earth"), ("bio", "life"), ("graph", "write"), ("phon", "sound"),
                    ("chron", "time"), ("photo", "light"), ("therm", "heat"), ("tele", "far"), ("rupt", "break"),
                    ("port", "carry"), ("dict", "say"), ("spect", "look"), ("cred", "believe"), ("vis", "see"),
                    ("aud", "hear"), ("man", "hand"), ("ped", "foot"), ("lev", "lift"), ("mort", "death"),
                    ("ject", "throw"), ("tract", "pull"),
                    ("morph", "shape"), ("scrib", "write"),
                    ("mit", "send"), ("duc", "lead"),
                    ("lev","lift"),
                    ("mort","death"),
                    ("tend","stretch"),
                    ("press","squeeze")
                    , ("mater", "mother"), ("pater", "father")};
                var entry = roots[random.Next(roots.Length)];
                bool askMeaning = random.Next(2) == 0;
                string answer = askMeaning ? entry.Meaning : entry.Root;
                string[] options = roots.Where(candidate => candidate.Root != entry.Root).OrderBy(_ => random.Next())
                    .Select(candidate => askMeaning ? candidate.Meaning : candidate.Root).Take(3).Append(answer).ToArray();
                return WithShuffledChoices(random, new FocusExitPuzzleSpec(
                    askMeaning ? $"What does the root '{entry.Root}' mean?" : $"Which root means '{entry.Meaning}'?",
                    answer, askMeaning ? "Think of a common English word built from this root." : "Think of a word that begins with this root.",
                    $"The root {entry.Root} means {entry.Meaning}.") { Choices = options });
            }
            case 382:
            {
                int hearts = random.Next(0, 6), spades = random.Next(0, 6), target = random.Next(2, 8);
                int[] remaining = { 13 - hearts, 13 - spades, 13, 13 };
                int safe = remaining.Sum(cards => Math.Min(cards, target - 1));
                int needed = safe + 1;
                return Make($"A standard deck has 4 suits of 13. You have already drawn {hearts} hearts and {spades} spades, with no other cards drawn. How many more cards must you draw without looking to guarantee at least {target} cards of one suit?",
                    needed, "Add the largest safe total across all four suits, then draw one more.",
                    $"At most {safe} more cards can be drawn without reaching {target} in any suit; one more guarantees it.");
            }
            case 383:
            {
                string[] candidates = FiveLetterWords.Where(candidate => candidate.Distinct().Count() == candidate.Length).ToArray();
                string source = candidates[random.Next(candidates.Length)];
                int removed = random.Next(source.Length);
                char missing = source[removed];
                string sorted = new(source.Remove(removed, 1).OrderBy(letter => letter).ToArray());
                return Make($"Remove one letter from {source} and rearrange the remaining letters alphabetically to get {sorted}. Which letter was removed?",
                    missing.ToString(), "Compare the five letters of the source with the four sorted letters.",
                    $"The letters of {source} minus {missing} rearrange to {sorted}.");
            }
            case 384:
            {
                int p1, p2, p3, nimSum;
                do
                {
                    p1 = random.Next(1, 16);
                    p2 = random.Next(1, 16);
                    p3 = random.Next(1, 16);
                    nimSum = p1 ^ p2 ^ p3;
                } while (nimSum == 0);
                int[] piles = { p1, p2, p3 };
                int index = 0, reduced = 0;
                for (; index < piles.Length; index++)
                {
                    reduced = piles[index] ^ nimSum;
                    if (reduced < piles[index]) break;
                }
                return Make($"Three Nim piles contain {p1}, {p2}, and {p3} tokens. On the first move, reduce the first pile (left to right) that can make the bitwise nim-sum zero. What size should that pile become?",
                    reduced, "XOR all three piles, then XOR a pile with that total; choose the first result smaller than the pile.",
                    $"The nim-sum is {nimSum}. Reducing pile {index + 1} from {piles[index]} to {reduced} makes the new XOR zero.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }

    /// <summary>Creates the research-synthesis pass's optional practice set in stable category order.</summary>
    /// <param name="random">Seedable source of puzzle parameters.</param>
    /// <param name="family">Stable generator ID from 484 through 492.</param>
    /// <returns>A self-contained question, canonical answer, hint and worked explanation.</returns>
    private static FocusExitPuzzleSpec GenerateSynthesisBatch(Random random, int family)
    {
        FocusExitPuzzleSpec Make(string question, object value, string hint, string reason) =>
            new(question, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "", hint, reason);
        string word = FiveLetterWords[random.Next(FiveLetterWords.Length)];
        switch (family)
        {
            case 484:
            {
                int total = random.Next(12, 50), read = random.Next(1, total - 1), annotated = random.Next(0, read + 1);
                int unread = total - read;
                return Make($"A research packet has {total} pages. {read} pages are read, and {annotated} of those pages are annotated. How many pages remain unread?", unread,
                    "Subtract the read pages from the total; annotations do not change the count.", $"{total} − {read} = {unread} unread page(s).");
            }
            case 485:
            {
                string other = FiveLetterWords[random.Next(FiveLetterWords.Length)];
                while (other == word)
                    other = FiveLetterWords[random.Next(FiveLetterWords.Length)];
                string first = other[..1] + word[1..], second = word[..1] + other[1..];
                return Make($"Swap the first letters of {word} and {other}. Enter the two resulting words in the same order, separated by one space.", second + " " + first,
                    "Keep each word's remaining four letters unchanged.", $"Swapping first letters gives {second} for {word} and {first} for {other}.");
            }
            case 486:
            {
                int shift = random.Next(1, 26);
                string encoded = new(word.Select(letter => (char)('A' + (letter - 'A' + shift) % 26)).ToArray());
                return Make($"Decode {encoded}. Each letter was shifted forward {shift} alphabet place(s), wrapping Z to A.", word,
                    "Move each letter backward by the stated shift.", $"Undoing the {shift}-place shift gives {word}.");
            }
            case 487:
            {
                var cards = FiveLetterWords.OrderBy(_ => random.Next()).Take(4).ToArray();
                return Make($"Four evidence cards are ordered left to right: {cards[0]}, {cards[1]}, {cards[2]}, {cards[3]}. Move the leftmost card to the far right. Which card is now second from the left?", cards[2],
                    "After moving the leftmost card to the right, read the new order.", $"The new order is {cards[1]}, {cards[2]}, {cards[3]}, {cards[0]}, so the second card is {cards[2]}.");
            }
            case 488:
            {
                int rows = random.Next(3, 11), columns = random.Next(3, 11);
                int count = rows + columns - 1;
                return Make($"A study board has {rows} rows and {columns} columns. How many cards lie in the top row or the leftmost column combined? Count any card in both only once.", count,
                    "Add the two edges and subtract the shared corner card.", $"{rows} + {columns} − 1 = {count} card(s).");
            }
            case 489:
            {
                (string Term, string Meaning)[] terms =
                {
                    ("hypothesis", "a testable proposed explanation"),
                    ("citation", "a reference to a source used in writing"),
                    ("bibliography", "a list of sources consulted for a work"),
                    ("abstract", "a short summary at the start of a paper"),
                    ("methodology", "the stated approach used to study a question"),
                    ("evidence", "information offered to support a claim"),
                    ("counterevidence", "information that challenges a claim"),
                    ("paraphrase", "a restatement of a source in your own words"),
                    ("quotation", "exact words copied from a source with attribution"),
                    ("appendix", "supplementary material placed at the end of a work"),
                    ("peer review", "evaluation of a work by other specialists"),
                    ("primary source", "a first-hand record from the period or event"),
                    ("secondary source", "an account that interprets primary material"),
                    ("footnote", "a note placed at the bottom of a page"),
                    ("manuscript", "a handwritten or unpublished draft"),
                    ("archive", "a collection of preserved records"),
                    ("variable", "a factor that can change in a study"),
                    ("sample", "a selected subset examined in a study"),
                    ("correlation", "a measured association between two factors"),
                    ("paraphrasing", "restating an idea in different words")
                };
                var chosen = terms[random.Next(terms.Length)];
                bool askTerm = random.Next(2) == 0;
                return Make(askTerm ? $"Which research term means {chosen.Meaning}?" : $"What does {chosen.Term} mean in research?", askTerm ? chosen.Term : chosen.Meaning,
                    "Match the research term to its definition.", $"The match is {chosen.Term}: {chosen.Meaning}.");
            }
            case 490:
            {
                var hand = DrawCards(random, 5);
                int count = hand.Count(card => !card.Red && card.Rank % 2 == 1);
                return Make($"A study deck hand contains {string.Join(", ", hand.Select(card => card.Name))}. How many cards are both black (clubs or spades) and odd-ranked (Ace=1, Jack=11, Queen=12, King=13)?", count,
                    "Keep only black cards whose rank is 1, 3, 5, 7, 9 or 11.", $"{count} card(s) meet both conditions.");
            }
            case 491:
            {
                string target = FiveLetterWords[random.Next(FiveLetterWords.Length)], guess = FiveLetterWords[random.Next(FiveLetterWords.Length)];
                string marks = ScoreWordGuess(target, guess);
                int misplaced = marks.Count(mark => mark == 'Y');
                return Make($"A word puzzle compares target {target} with guess {guess}. Feedback is {marks} (G exact, Y misplaced, X absent). How many positions are marked Y?", misplaced,
                    "Count only the Y characters in the feedback string.", $"Feedback {marks} contains {misplaced} Y mark(s).");
            }
            case 492:
            {
                int first = random.Next(1, 7), target = random.Next(2, 13);
                int needed = Math.Clamp(7 - Math.Max(1, target - first), 0, 6);
                return Make($"In a board game, one die shows {first}. A second standard six-sided die is rolled. How many faces on the second die make the total at least {target}?", needed,
                    "Count second-die faces whose value reaches the remaining total.", $"With the first die at {first}, {needed} face(s) on the second die reach a total of at least {target}.");
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family));
        }
    }
}
