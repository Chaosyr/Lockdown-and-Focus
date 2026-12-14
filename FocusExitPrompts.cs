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
    };

    /// <summary>Most recently selected template index.</summary>
    private int previous = -1;

    /// <summary>Number of available ordinary exit templates.</summary>
    internal static int Count => Templates.Length;

    /// <summary>Chooses a fresh statement, retaining the existing action and task identity.</summary>
    /// <param name="name">Display name.</param>
    /// <param name="task">Task name.</param>
    /// <param name="action">Exit or end-session action.</param>
    /// <returns>One fixed statement for the lifetime of the prompt.</returns>
    internal string Next(string name, string task, string action)
    {
        int index = Random.Shared.Next(Templates.Length - (previous < 0 ? 0 : 1));
        if (previous >= 0 && index >= previous)
            index++;
        previous = index;
        return string.Format(Templates[index], name, task, action);
    }
}
