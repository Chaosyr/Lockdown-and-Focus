namespace Lockdown_and_Focus;

/// <summary>Pure dashboard helpers for local resource filtering and optional companion messages.</summary>
internal static class FocusDashboardTools
{
    /// <summary>Matches independent resource state, toolbar visibility and resource-kind choices.</summary>
    /// <param name="state">All, loaded, retained, not open, pinned, hidden or current.</param>
    /// <param name="visibility">All, shown or hidden.</param>
    /// <param name="kind">All, web or desktop.</param>
    /// <param name="open">Whether the resource has a loaded or retained view.</param>
    /// <param name="retained">Whether the resource is retained but not loaded.</param>
    /// <param name="pinned">Whether the resource has a pin assignment.</param>
    /// <param name="hidden">Whether its toolbar button is hidden.</param>
    /// <param name="current">Whether its view is currently displayed.</param>
    /// <param name="resourceKind">Existing tab-manager kind.</param>
    /// <returns>Whether all selected filters match.</returns>
    internal static bool Matches(int state, int visibility, int kind, bool open, bool retained, bool pinned, bool hidden, bool current, string resourceKind)
    {
        bool stateMatches = state switch
        {
            1 => open && !retained,
            2 => retained,
            3 => !open,
            4 => pinned,
            5 => hidden,
            6 => current,
            _ => true
        };
        bool visibilityMatches = visibility switch { 1 => !hidden, 2 => hidden, _ => true };
        bool kindMatches = kind switch
        {
            1 => resourceKind is "Website" or "Web popup",
            2 => resourceKind is "Application" or "Document window",
            _ => true
        };
        return stateMatches && visibilityMatches && kindMatches;
    }

    /// <summary>Named, optional, local puppy companions. Messages never assess activity or gate rewards.</summary>
    internal static IReadOnlyList<(string Name, string Message)> Puppies { get; } = Array.AsReadOnly(new[]
    {
        ("Biscuit the beagle", "Pick a tiny next step. The rest can wait."),
        ("Pixel the corgi", "One tab at a time is plenty."),
        ("Mochi the shiba", "A break is allowed whenever you need one."),
        ("Pippin the dachshund", "A rough draft is still a draft."),
        ("Juniper the collie", "You can change your plan if it stops being useful."),
        ("Orbit the husky", "Park that thought; you can come back to it later."),
        ("Maple the retriever", "You get to choose what a satisfactory stopping point means."),
        ("Pebble the terrier", "No timer required. Work at your own pace.")
    });

    /// <summary>Wraps manual companion navigation in either direction.</summary>
    /// <param name="index">Current companion index.</param>
    /// <param name="direction">Signed navigation offset.</param>
    /// <returns>Valid companion index.</returns>
    internal static int PuppyIndex(int index, int direction) =>
        (int)(((long)index + direction) % Puppies.Count + Puppies.Count) % Puppies.Count;
}
