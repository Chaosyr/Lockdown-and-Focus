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
        return string.Format(Templates[index], name, task, action);
    }
}

/// <summary>A generated, integer-answer focus puzzle, independent of exit permission.</summary>
internal sealed record FocusExitPuzzleSpec(string Question, int Answer, string Hint, string Explanation)
{
    /// <summary>Generates a new parameterized puzzle using the supplied random source.</summary>
    internal static FocusExitPuzzleSpec Generate(Random random)
    {
        int a = random.Next(6, 25), b = random.Next(3, 12), c = random.Next(2, 10);
        switch (random.Next(5))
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
            default:
                int units = a * 10;
                int percent = (b % 8 + 1) * 10;
                int discounted = units * (100 - percent) / 100;
                return new($"A value starts at {units}. Reduce it by {percent}%, then add {c}. What is the result?",
                    discounted + c, "First calculate the percentage reduction.",
                    $"{units} × {(100 - percent) / 10}/10 + {c} = {discounted + c}.");
        }
    }

    /// <summary>Checks a submitted integer without changing any exit state.</summary>
    internal bool Matches(string input) => int.TryParse(input.Trim(), out int answer) && answer == Answer;
}
