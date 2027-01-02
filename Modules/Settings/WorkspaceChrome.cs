namespace Lockdown_and_Focus.Settings;

/// <summary>One optional secondary command available for the composed workspace toolbar.</summary>
/// <param name="Id">Stable persisted command identity.</param>
/// <param name="Label">Short button label.</param>
/// <param name="Description">Accessible help and tooltip text.</param>
/// <param name="Glyph">Workspace icon role.</param>
internal sealed record WorkspaceCommandDefinition(string Id, string Label, string Description, string Glyph);

/// <summary>Persisted optional secondary command composition in user-chosen order.</summary>
/// <param name="SchemaVersion">Format version for validated loading.</param>
/// <param name="Commands">Known unique command identities in display order.</param>
internal sealed record WorkspaceCommandToolbarState(int SchemaVersion, string[] Commands)
{
    /// <summary>Current file format version.</summary>
    internal const int CurrentSchemaVersion = 1;

    /// <summary>Empty optional command bar, which leaves every primary control unchanged.</summary>
    internal static WorkspaceCommandToolbarState Empty => new(CurrentSchemaVersion, Array.Empty<string>());

    /// <summary>True when the state contains only known, unique commands within the catalogue.</summary>
    internal bool IsValid => SchemaVersion == CurrentSchemaVersion && Commands is not null &&
        Commands.Length <= WorkspaceCommandToolbar.Catalogue.Length &&
        Commands.All(WorkspaceCommandToolbar.IsKnown) &&
        Commands.Distinct(StringComparer.Ordinal).Count() == Commands.Length;
}

/// <summary>Pure command catalogue, order editing and summary rules for the optional secondary toolbar.</summary>
internal static class WorkspaceCommandToolbar
{
    /// <summary>Stable supported secondary commands. Primary task, resources and recovery controls are never listed.</summary>
    internal static readonly WorkspaceCommandDefinition[] Catalogue =
    {
        new("focus-tools", "Focus tools…", "Open focus tools for progress, checklist and parked items.", "Tasks"),
        new("quick-progress", "Progress +1", "Record one completed unit without opening Focus Tools.", "Add"),
        new("quick-decrement", "Progress −1", "Correct recorded progress by one unit.", "Minus"),
        new("park-thought", "Park thought…", "Save a distracting thought for later without leaving the task.", "Note"),
        new("plan", "Plan…", "Open the study plan for the active task.", "Calendar"),
        new("find-actions", "Find actions…", "Search workspace actions and task resources.", "Search"),
        new("tools-actions", "Tools & actions…", "Open additional focus and workspace actions.", "Menu"),
        new("history", "History…", "Review opted-in local session history.", "History"),
        new("compact", "Compact view", "Toggle compact presentation without changing the session.", "Expand"),
        new("local-data", "Local data safety…", "Review interruption recovery, selective backup, restore, storage and revisions.", "History")
    };

    /// <summary>Returns a catalogue definition by stable identity.</summary>
    /// <param name="id">Command identity.</param>
    /// <returns>Matching definition, or null.</returns>
    internal static WorkspaceCommandDefinition? Find(string? id) =>
        Catalogue.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.Ordinal));

    /// <summary>True when an identity is in the supported catalogue.</summary>
    /// <param name="id">Candidate identity.</param>
    internal static bool IsKnown(string? id) => Find(id) is not null;

    /// <summary>Validates a state and returns an empty fallback for corrupt input.</summary>
    /// <param name="state">Candidate state.</param>
    /// <returns>Valid normalized state.</returns>
    internal static WorkspaceCommandToolbarState Normalize(WorkspaceCommandToolbarState? state) =>
        state is { IsValid: true } ? new WorkspaceCommandToolbarState(state.SchemaVersion, state.Commands.ToArray()) : WorkspaceCommandToolbarState.Empty;

    /// <summary>Adds or removes one command while preserving the order of other commands.</summary>
    /// <param name="state">Current composition.</param>
    /// <param name="id">Known command identity.</param>
    /// <param name="included">True to append the command, false to remove it.</param>
    /// <returns>Updated valid state; unknown commands leave the state unchanged.</returns>
    internal static WorkspaceCommandToolbarState SetIncluded(WorkspaceCommandToolbarState state, string id, bool included)
    {
        WorkspaceCommandToolbarState current = Normalize(state);
        if (!IsKnown(id)) return current;
        var commands = current.Commands.Where(command => !string.Equals(command, id, StringComparison.Ordinal)).ToList();
        if (included) commands.Add(id);
        return new WorkspaceCommandToolbarState(WorkspaceCommandToolbarState.CurrentSchemaVersion, commands.ToArray());
    }

    /// <summary>Moves one selected command by a signed number of positions, clamped to the list ends.</summary>
    /// <param name="state">Current composition.</param>
    /// <param name="id">Command identity to move.</param>
    /// <param name="offset">Negative moves earlier, positive moves later.</param>
    /// <returns>Updated valid state; missing or unmoved commands keep their order.</returns>
    internal static WorkspaceCommandToolbarState Move(WorkspaceCommandToolbarState state, string id, int offset)
    {
        WorkspaceCommandToolbarState current = Normalize(state);
        var commands = current.Commands.ToList();
        int index = commands.IndexOf(id);
        if (index < 0 || offset == 0) return current;
        int destination = Math.Clamp(index + offset, 0, commands.Count - 1);
        if (destination == index) return current;
        commands.RemoveAt(index);
        commands.Insert(destination, id);
        return new WorkspaceCommandToolbarState(WorkspaceCommandToolbarState.CurrentSchemaVersion, commands.ToArray());
    }

    /// <summary>Resets the optional command bar to empty without changing any primary control.</summary>
    /// <returns>Empty state.</returns>
    internal static WorkspaceCommandToolbarState Reset() => WorkspaceCommandToolbarState.Empty;

    /// <summary>Compares command order explicitly because record equality keeps array references.</summary>
    /// <param name="left">First state.</param>
    /// <param name="right">Second state.</param>
    /// <returns>True when schema and ordered commands match exactly.</returns>
    internal static bool Same(WorkspaceCommandToolbarState? left, WorkspaceCommandToolbarState? right) =>
        left is not null && right is not null && left.SchemaVersion == right.SchemaVersion &&
        left.Commands is not null && right.Commands is not null && left.Commands.SequenceEqual(right.Commands, StringComparer.Ordinal);

    /// <summary>Readable summary of the selected commands and unchanged primary controls.</summary>
    /// <param name="state">Composition to describe.</param>
    /// <returns>Boundary-aware summary text.</returns>
    internal static string Summary(WorkspaceCommandToolbarState state)
    {
        WorkspaceCommandToolbarState current = Normalize(state);
        if (current.Commands.Length == 0)
            return "No optional secondary commands. Primary footer, task, resource and recovery controls are unchanged.";
        string labels = string.Join(" · ", current.Commands.Select(id => Find(id)?.Label ?? id));
        return $"{current.Commands.Length} optional secondary command(s): {labels}. Primary footer, task, resource and recovery controls remain reachable.";
    }
}
