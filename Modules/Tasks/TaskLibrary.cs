using System.Globalization;
using System.IO;

namespace Lockdown_and_Focus.Tasks;

/// <summary>Reusable task setup with cadence and checklist defaults for explicit new task instances.</summary>
/// <param name="Id">Stable library identity.</param>
/// <param name="Name">Visible template name.</param>
/// <param name="TaskName">Default task name used when creating an instance.</param>
/// <param name="Instructions">Task instructions copied into new instances.</param>
/// <param name="BrowserIcon">Optional browser icon path copied into new instances.</param>
/// <param name="Tools">Configured resource descriptors copied into new instances.</param>
/// <param name="ChecklistItems">Unchecked checklist defaults stored as a reusable task checklist.</param>
/// <param name="Cadence">Explicit repeat cadence label; never schedules or starts sessions.</param>
/// <param name="UsedPeriods">Period keys already issued from this template to avoid duplicate instances.</param>
/// <param name="SavedAt">Time this template definition was saved.</param>
internal sealed record TaskLibraryTemplate(Guid Id, string Name, string TaskName, string Instructions, string BrowserIcon,
    FocusTool[] Tools, string[] ChecklistItems, string Cadence, string[] UsedPeriods, DateTimeOffset SavedAt)
{
    /// <summary>Whether every field is bounded, valid and compatible with the legacy task CSV.</summary>
    internal bool IsValid
    {
        get
        {
            if (Id == Guid.Empty || SavedAt == default) return false;
            if (!TaskLibrary.ValidLabel(Name) || !TaskLibrary.ValidLabel(TaskName)) return false;
            if (!TaskLibrary.Cadences.Contains(Cadence, StringComparer.Ordinal)) return false;
            if (Tools is null || ChecklistItems is null || UsedPeriods is null) return false;
            if (ChecklistItems.Any(item => !TaskLibrary.ValidChecklistItem(item))) return false;
            if (UsedPeriods.Any(item => !TaskLibrary.ValidLabel(item)) ||
                UsedPeriods.Distinct(StringComparer.OrdinalIgnoreCase).Count() != UsedPeriods.Length) return false;
            FocusTask definition = TaskDefinition;
            if (!TaskLibrary.ValidTaskRoundTrip(definition)) return false;
            return true;
        }
    }

    /// <summary>Independent task definition produced from this template.</summary>
    internal FocusTask TaskDefinition => new(TaskName, Tools?.Select(tool => tool with { }).ToArray() ?? Array.Empty<FocusTool>(), Instructions ?? "", BrowserIcon ?? "");
}

/// <summary>Reusable named group of configured resource descriptors for copying into a task definition.</summary>
/// <param name="Id">Stable library identity.</param>
/// <param name="Name">Visible resource set name.</param>
/// <param name="Tools">Configured resource descriptors in copy order; never launched by applying the set.</param>
/// <param name="SavedAt">Time this set was saved.</param>
internal sealed record TaskLibraryResourceSet(Guid Id, string Name, FocusTool[] Tools, DateTimeOffset SavedAt)
{
    /// <summary>Whether this set has a name, time and bounded nonempty resource descriptors.</summary>
    internal bool IsValid =>
        Id != Guid.Empty && SavedAt != default && TaskLibrary.ValidLabel(Name) && Tools is { Length: > 0 } &&
        TaskLibrary.ValidTools(Tools);
}

/// <summary>Task definition hidden from the active configuration while its local data stays in place.</summary>
/// <param name="Id">Stable archive identity.</param>
/// <param name="Task">Archived task definition; never contains notebook, history or private note content.</param>
/// <param name="Reason">Optional user-entered archive note.</param>
/// <param name="ArchivedAt">Time this definition was archived.</param>
internal sealed record TaskArchivedTask(Guid Id, FocusTask Task, string Reason, DateTimeOffset ArchivedAt)
{
    /// <summary>Whether the archive entry has a valid definition and bounded single-line note.</summary>
    internal bool IsValid =>
        Id != Guid.Empty && ArchivedAt != default && Task is not null && TaskLibrary.ValidTaskDefinition(Task) &&
        Reason is not null && !Reason.Any(char.IsControl);
}

/// <summary>Workspace-level task library containing explicit recurring templates, resource sets and archived definitions.</summary>
/// <param name="Templates">Recurring task templates in saved order.</param>
/// <param name="ResourceSets">Reusable resource template sets in saved order.</param>
/// <param name="ArchivedTasks">Archived task definitions in archive order.</param>
internal sealed record TaskLibraryData(TaskLibraryTemplate[] Templates, TaskLibraryResourceSet[] ResourceSets,
    TaskArchivedTask[] ArchivedTasks)
{
    /// <summary>Empty library used when no explicit task library file exists yet.</summary>
    internal static TaskLibraryData Empty { get; } = new(Array.Empty<TaskLibraryTemplate>(), Array.Empty<TaskLibraryResourceSet>(), Array.Empty<TaskArchivedTask>());

    /// <summary>Whether all collections are valid, uniquely identified and uniquely named within their kind.</summary>
    internal bool IsValid =>
        Templates is not null && ResourceSets is not null && ArchivedTasks is not null &&
        Templates.All(item => item is { IsValid: true }) &&
        ResourceSets.All(item => item is { IsValid: true }) &&
        ArchivedTasks.All(item => item is { IsValid: true }) &&
        Templates.Select(item => item.Id).Distinct().Count() == Templates.Length &&
        ResourceSets.Select(item => item.Id).Distinct().Count() == ResourceSets.Length &&
        ArchivedTasks.Select(item => item.Id).Distinct().Count() == ArchivedTasks.Length &&
        Templates.Select(item => item.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Templates.Length &&
        ResourceSets.Select(item => item.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == ResourceSets.Length &&
        ArchivedTasks.Select(item => item.Task.TaskName).Distinct(StringComparer.OrdinalIgnoreCase).Count() == ArchivedTasks.Length;
}

/// <summary>Pure rules for recurring task templates, resource template sets and task archive restore without implicit sessions.</summary>
internal static class TaskLibrary
{
    /// <summary>Supported explicit template cadence labels.</summary>
    internal static readonly string[] Cadences = { "Manual", "Daily", "Weekly", "Monthly" };

    /// <summary>Reserved CSV header name that cannot be a task identity.</summary>
    internal const string ReservedTaskName = "Task Type";

    /// <summary>Checks a single-line visible label without control characters.</summary>
    /// <param name="value">Candidate name or period key.</param>
    /// <returns>True for a nonempty trimmed single-line label.</returns>
    internal static bool ValidLabel(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.Any(char.IsControl);

    /// <summary>Checks a single-line checklist default without trimming away authored interior spaces.</summary>
    /// <param name="value">Candidate checklist item.</param>
    /// <returns>True for a nonempty single-line checklist item.</returns>
    internal static bool ValidChecklistItem(string? value) =>
        !string.IsNullOrWhiteSpace(value) && !value.Any(character => character is '\r' or '\n' || char.IsControl(character));

    /// <summary>Checks that a task definition round-trips through the legacy four-column CSV without loss.</summary>
    /// <param name="task">Candidate configured task.</param>
    /// <returns>True when the definition is compatible with the legacy format.</returns>
    internal static bool ValidTaskDefinition(FocusTask? task)
    {
        if (task is null || string.IsNullOrWhiteSpace(task.TaskName) || task.Tools is null || task.Instructions is null || task.BrowserIcon is null)
            return false;
        if (task.TaskName.Trim().Equals(ReservedTaskName, StringComparison.OrdinalIgnoreCase)) return false;
        return ValidTaskRoundTrip(task);
    }

    /// <summary>Checks that resource descriptors can round-trip in a task definition without changing rules.</summary>
    /// <param name="tools">Candidate configured resource descriptors.</param>
    /// <returns>True when every descriptor and name/target boundary is supported.</returns>
    internal static bool ValidTools(FocusTool[]? tools) =>
        tools is { Length: > 0 } && ValidTaskRoundTrip(new FocusTask("Resource set check", tools.Select(tool => tool with { }).ToArray(), "", ""));

    internal static bool ValidTaskRoundTrip(FocusTask task)
    {
        try
        {
            string csv = FocusTasks.Serialize(new[] { task });
            var parsed = FocusTasks.Parse(csv);
            return parsed.Problems.Count == 0 && parsed.Tasks.Count == 1 &&
                parsed.Tasks[0].TaskName == task.TaskName && parsed.Tasks[0].Instructions == task.Instructions &&
                parsed.Tasks[0].BrowserIcon == task.BrowserIcon && parsed.Tasks[0].Tools.SequenceEqual(task.Tools);
        }
        catch (FormatException) { return false; }
    }

    /// <summary>Creates a validated recurring task template from an existing configured definition.</summary>
    /// <param name="id">New stable identity.</param>
    /// <param name="name">Template display name.</param>
    /// <param name="task">Configured task definition and resources to copy.</param>
    /// <param name="checklistItems">Optional checklist defaults; blank lines are ignored and no marks are stored.</param>
    /// <param name="cadence">Manual, Daily, Weekly or Monthly label; never schedules work.</param>
    /// <param name="savedAt">Explicit creation time.</param>
    /// <param name="error">Visible validation message or empty on success.</param>
    /// <returns>Validated template, or null when an input is unsupported.</returns>
    internal static TaskLibraryTemplate? CreateTemplate(Guid id, string? name, FocusTask? task, IEnumerable<string>? checklistItems,
        string? cadence, DateTimeOffset savedAt, out string error)
    {
        string label = (name ?? "").Trim();
        string cadenceValue = Cadences.FirstOrDefault(item => string.Equals(item, (cadence ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) ?? "";
        if (!ValidLabel(label))
        {
            error = "Enter a nonempty single-line template name without control characters.";
            return null;
        }
        if (cadenceValue.Length == 0)
        {
            error = "Choose Manual, Daily, Weekly or Monthly for this template. Cadence is an explicit label and never creates sessions automatically.";
            return null;
        }
        if (task is null || !ValidTaskDefinition(task))
        {
            error = "Choose a valid configured task whose instructions and resources round-trip through the legacy CSV format.";
            return null;
        }
        string[] items = (checklistItems ?? Array.Empty<string>()).Select(item => (item ?? "").Trim()).Where(item => item.Length > 0).ToArray();
        if (items.Any(item => !ValidChecklistItem(item)))
        {
            error = "Checklist defaults must be single-line text without control characters.";
            return null;
        }
        var value = new TaskLibraryTemplate(id, label, task.TaskName, task.Instructions, task.BrowserIcon,
            task.Tools.Select(tool => tool with { }).ToArray(), items, cadenceValue, Array.Empty<string>(), savedAt);
        if (!value.IsValid)
        {
            error = "The template fields are not valid for the task library.";
            return null;
        }
        error = "";
        return value;
    }

    /// <summary>Creates a validated reusable resource template set from selected configured descriptors.</summary>
    /// <param name="id">New stable identity.</param>
    /// <param name="name">Visible set name.</param>
    /// <param name="tools">Selected configured resource descriptors; never launched or attached by saving.</param>
    /// <param name="savedAt">Explicit creation time.</param>
    /// <param name="error">Visible validation message or empty on success.</param>
    /// <returns>Validated resource set, or null when unsupported.</returns>
    internal static TaskLibraryResourceSet? CreateResourceSet(Guid id, string? name, IEnumerable<FocusTool>? tools,
        DateTimeOffset savedAt, out string error)
    {
        string label = (name ?? "").Trim();
        FocusTool[] selected = (tools ?? Array.Empty<FocusTool>()).Select(tool => tool with { }).ToArray();
        if (!ValidLabel(label))
        {
            error = "Enter a nonempty single-line resource set name without control characters.";
            return null;
        }
        if (selected.Length == 0 || !ValidTools(selected))
        {
            error = "Select at least one configured website or absolute .exe resource. Resource sets store descriptors only and never launch or attach them.";
            return null;
        }
        if (selected.Select(tool => tool.Name + "\n" + tool.Target).Distinct(StringComparer.OrdinalIgnoreCase).Count() != selected.Length)
        {
            error = "A resource set cannot contain duplicate resource name and target pairs.";
            return null;
        }
        var value = new TaskLibraryResourceSet(id, label, selected, savedAt);
        if (!value.IsValid)
        {
            error = "The resource set fields are not valid for the task library.";
            return null;
        }
        error = "";
        return value;
    }

    /// <summary>Creates a validated archived task definition without copying any local notebook or history content.</summary>
    /// <param name="id">New stable archive identity.</param>
    /// <param name="task">Configured task definition to hide from the active task list.</param>
    /// <param name="reason">Optional single-line archive note.</param>
    /// <param name="archivedAt">Explicit archive time.</param>
    /// <param name="error">Visible validation message or empty on success.</param>
    /// <returns>Validated archive entry, or null when unsupported.</returns>
    internal static TaskArchivedTask? CreateArchivedTask(Guid id, FocusTask? task, string? reason, DateTimeOffset archivedAt, out string error)
    {
        string note = (reason ?? "").Trim();
        if (task is null || !ValidTaskDefinition(task))
        {
            error = "Only a valid configured task definition can be archived. Associated notebooks and history are never copied into the archive.";
            return null;
        }
        if (note.Any(char.IsControl))
        {
            error = "The archive note must be single-line text without control characters.";
            return null;
        }
        var value = new TaskArchivedTask(id, new FocusTask(task.TaskName, task.Tools.Select(tool => tool with { }).ToArray(), task.Instructions, task.BrowserIcon), note, archivedAt);
        if (!value.IsValid)
        {
            error = "The archive entry fields are not valid.";
            return null;
        }
        error = "";
        return value;
    }

    /// <summary>Normalizes a cadence input or returns an empty string when unsupported.</summary>
    /// <param name="cadence">Candidate cadence label.</param>
    /// <returns>Canonical cadence label or empty.</returns>
    internal static string NormalizeCadence(string? cadence) =>
        Cadences.FirstOrDefault(item => string.Equals(item, (cadence ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) ?? "";

    /// <summary>Computes the explicit period key for a cadence at a local date; Manual returns empty.</summary>
    /// <param name="cadence">Canonical or case-insensitive cadence label.</param>
    /// <param name="at">Occurrence date and time.</param>
    /// <returns>Stable period key for Daily, Weekly or Monthly, or empty for Manual.</returns>
    internal static string PeriodKey(string? cadence, DateTimeOffset at)
    {
        string value = NormalizeCadence(cadence);
        DateTime date = at.Date;
        return value switch
        {
            "Daily" => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            "Weekly" => $"{ISOWeek.GetYear(date):0000}-W{ISOWeek.GetWeekOfYear(date):00}",
            "Monthly" => date.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            _ => ""
        };
    }

    /// <summary>Checks whether a proposed task instance name and period conflict with active tasks or prior template issues.</summary>
    /// <param name="template">Template definition.</param>
    /// <param name="existing">Current active task definitions, including unsaved draft names in the library dialog.</param>
    /// <param name="proposedName">Proposed instance task name; defaults to the template task name when blank.</param>
    /// <param name="at">Occurrence date used for explicit period tracking.</param>
    /// <param name="periodKey">Computed period key for the occurrence, empty for Manual.</param>
    /// <returns>Visible conflict message, or null when an explicit instance can be created.</returns>
    internal static string? InstanceProblem(TaskLibraryTemplate? template, IEnumerable<FocusTask>? existing, string? proposedName,
        DateTimeOffset at, out string periodKey)
    {
        periodKey = "";
        if (template is null || !template.IsValid)
            return "Choose a valid recurring task template first.";
        string label = string.IsNullOrWhiteSpace(proposedName) ? template.TaskName : proposedName.Trim();
        if (!ValidLabel(label))
            return "Enter a nonempty single-line instance task name without control characters.";
        if (label.Trim().Equals(ReservedTaskName, StringComparison.OrdinalIgnoreCase))
            return "Task Type is reserved for the legacy CSV header.";
        FocusTask candidate = InstanceFromTemplate(template, label);
        if (!ValidTaskDefinition(candidate))
            return "This task name and template cannot round-trip through the legacy CSV format.";
        if (existing is not null && existing.Any(task => string.Equals(task.TaskName.Trim(), label, StringComparison.OrdinalIgnoreCase)))
            return "An active task already uses this name. Choose a distinct instance name; no task or session was created.";
        periodKey = PeriodKey(template.Cadence, at);
        if (periodKey.Length > 0 && template.UsedPeriods.Contains(periodKey, StringComparer.OrdinalIgnoreCase))
            return $"This template already issued its {template.Cadence.ToLowerInvariant()} instance for period {periodKey}. Choose a different period or remove that instance before creating a duplicate.";
        return null;
    }

    /// <summary>Builds an independent task definition from a template with the chosen name; never includes session or private data.</summary>
    /// <param name="template">Valid template definition.</param>
    /// <param name="taskName">Chosen instance task name.</param>
    /// <returns>Independent task definition with copied resources and no completion or history fields.</returns>
    internal static FocusTask InstanceFromTemplate(TaskLibraryTemplate template, string taskName) =>
        new(taskName.Trim(), template.Tools.Select(tool => tool with { }).ToArray(), template.Instructions, template.BrowserIcon);

    /// <summary>Records an issued non-manual period in the template to prevent duplicate instances in that period.</summary>
    /// <param name="template">Template used for the explicit instance.</param>
    /// <param name="at">Occurrence date used for the period key.</param>
    /// <returns>Updated template, or the original template for Manual or an already recorded period.</returns>
    internal static TaskLibraryTemplate MarkPeriodUsed(TaskLibraryTemplate template, DateTimeOffset at)
    {
        string key = PeriodKey(template.Cadence, at);
        if (key.Length == 0 || template.UsedPeriods.Contains(key, StringComparer.OrdinalIgnoreCase)) return template;
        return template with { UsedPeriods = template.UsedPeriods.Append(key).ToArray() };
    }

    /// <summary>Copies selected resource descriptors into a task definition without launching or attaching anything.</summary>
    /// <param name="task">Target configured task definition.</param>
    /// <param name="set">Valid resource template set.</param>
    /// <param name="selectedIndices">Selected zero-based indexes in the set; null or duplicates are rejected.</param>
    /// <param name="updated">Resulting task definition, or null when no resource was added.</param>
    /// <param name="added">Number of newly appended resource descriptors.</param>
    /// <param name="skipped">Number of selected descriptors already present in the task.</param>
    /// <returns>Visible validation message, or null on success.</returns>
    internal static string? ApplyResourceSet(FocusTask? task, TaskLibraryResourceSet? set, IEnumerable<int>? selectedIndices,
        out FocusTask? updated, out int added, out int skipped)
    {
        updated = null;
        added = skipped = 0;
        if (task is null || !ValidTaskDefinition(task))
            return "Choose a valid target task first.";
        if (set is null || !set.IsValid)
            return "Choose a valid resource template set first.";
        int[] indexes = (selectedIndices ?? Array.Empty<int>()).Distinct().OrderBy(index => index).ToArray();
        if (indexes.Length == 0 || indexes.Any(index => index < 0 || index >= set.Tools.Length))
            return "Select one or more resources from this set to copy into the task.";
        var tools = task.Tools.Select(tool => tool with { }).ToList();
        foreach (int index in indexes)
        {
            FocusTool candidate = set.Tools[index];
            bool present = tools.Any(tool => string.Equals(tool.Name, candidate.Name, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(tool.Target, candidate.Target, StringComparison.OrdinalIgnoreCase));
            if (present)
            {
                skipped++;
                continue;
            }
            tools.Add(candidate with { });
            added++;
        }
        if (added == 0)
            return "All selected resources are already configured for this task. Nothing was added or launched.";
        FocusTask result = task with { Tools = tools.ToArray() };
        if (!ValidTaskDefinition(result))
            return "The updated task definition cannot round-trip through the legacy CSV format.";
        updated = result;
        return null;
    }

    /// <summary>Finds the current active task with the same name as an archive entry, if any.</summary>
    /// <param name="archive">Archived definition.</param>
    /// <param name="active">Current active task definitions.</param>
    /// <returns>Conflicting active task, or null when the name is free.</returns>
    internal static FocusTask? RestoreConflict(TaskArchivedTask? archive, IEnumerable<FocusTask>? active) =>
        archive is null || active is null ? null :
        active.FirstOrDefault(task => string.Equals(task.TaskName.Trim(), archive.Task.TaskName.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Selects a unique active task name for restoring an archived task as a new definition.</summary>
    /// <param name="desired">Requested nonempty name.</param>
    /// <param name="active">Current active task definitions.</param>
    /// <returns>Available single-line task name.</returns>
    internal static string UniqueTaskName(string? desired, IEnumerable<FocusTask>? active)
    {
        var names = (active ?? Array.Empty<FocusTask>()).Select(task => task.TaskName.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string stem = string.IsNullOrWhiteSpace(desired) ? "Restored task" : desired.Trim();
        string label = stem;
        for (int index = 2; names.Contains(label); index++) label = stem + " " + index;
        return label;
    }

    /// <summary>Filters archived definitions by literal words across name, instructions, tools and archive note.</summary>
    /// <param name="archive">Archived definitions in stored order.</param>
    /// <param name="query">Optional whitespace-separated search words.</param>
    /// <returns>Matching archived definitions in original order.</returns>
    internal static TaskArchivedTask[] FilterArchives(IEnumerable<TaskArchivedTask> archive, string? query)
    {
        string[] words = (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return archive.Where(item => item is { IsValid: true } && words.All(word =>
            (item.Task.TaskName + "\n" + item.Task.Instructions + "\n" + item.Reason + "\n" +
             string.Join("\n", item.Task.Tools.Select(tool => tool.Name + " " + tool.Target)))
            .Contains(word, StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    /// <summary>Filters recurring templates by literal words across name, task name, instructions and resources.</summary>
    /// <param name="templates">Templates in stored order.</param>
    /// <param name="query">Optional whitespace-separated search words.</param>
    /// <returns>Matching templates in original order.</returns>
    internal static TaskLibraryTemplate[] FilterTemplates(IEnumerable<TaskLibraryTemplate> templates, string? query)
    {
        string[] words = (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return templates.Where(item => item is { IsValid: true } && words.All(word =>
            (item.Name + "\n" + item.TaskName + "\n" + item.Instructions + "\n" + item.Cadence + "\n" +
             string.Join("\n", item.Tools.Select(tool => tool.Name + " " + tool.Target)))
            .Contains(word, StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    /// <summary>Filters resource template sets by literal words across set name and resource names or targets.</summary>
    /// <param name="sets">Resource sets in stored order.</param>
    /// <param name="query">Optional whitespace-separated search words.</param>
    /// <returns>Matching resource sets in original order.</returns>
    internal static TaskLibraryResourceSet[] FilterResourceSets(IEnumerable<TaskLibraryResourceSet> sets, string? query)
    {
        string[] words = (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return sets.Where(item => item is { IsValid: true } && words.All(word =>
            (item.Name + "\n" + string.Join("\n", item.Tools.Select(tool => tool.Name + " " + tool.Target)))
            .Contains(word, StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    /// <summary>Formats a configured task definition for preview without reading private notes or history.</summary>
    /// <param name="task">Task definition to describe.</param>
    /// <returns>Readable definition and resource list.</returns>
    internal static string FormatTask(FocusTask task) =>
        $"Task: {task.TaskName}\nInstructions: {(task.Instructions.Length == 0 ? "(none)" : task.Instructions)}\n" +
        $"Browser icon: {(string.IsNullOrWhiteSpace(task.BrowserIcon) ? "(default)" : task.BrowserIcon)}\n" +
        $"Resources ({task.Tools.Count}):\n" +
        (task.Tools.Count == 0 ? "  (none)\n" : string.Join("\n", task.Tools.Select(tool => $"  · {tool.Name} — {tool.Target} ({(tool.IsWebsite ? "website" : "desktop")})")) + "\n");

    /// <summary>Formats an archived definition and its boundary note for preview.</summary>
    /// <param name="archive">Archived definition to describe.</param>
    /// <returns>Readable archived definition without local notebook or history content.</returns>
    internal static string FormatArchivedTask(TaskArchivedTask archive) =>
        $"Archived: {archive.ArchivedAt.LocalDateTime:g}\nArchive note: {(archive.Reason.Length == 0 ? "(none)" : archive.Reason)}\n" +
        FormatTask(archive.Task) +
        "Associated notebooks, checkpoints, revisions, checklist defaults and history stay in task-local storage and are never copied into this archive or deleted by archiving.";

    /// <summary>Formats a recurring template with cadence, resources, checklist defaults and current period conflict status.</summary>
    /// <param name="template">Template to describe.</param>
    /// <param name="existing">Current active task definitions for duplicate preview.</param>
    /// <param name="at">Occurrence date for current period preview.</param>
    /// <returns>Readable template preview and duplicate guidance.</returns>
    internal static string FormatTemplate(TaskLibraryTemplate template, IEnumerable<FocusTask> existing, DateTimeOffset at)
    {
        string key = PeriodKey(template.Cadence, at);
        string problem = InstanceProblem(template, existing, template.TaskName, at, out _) ?? "No duplicate conflict for the default task name and current period.";
        int used = template.UsedPeriods.Length;
        return $"Template: {template.Name}\nCadence: {template.Cadence}" +
            (key.Length == 0 ? " (manual; no automatic scheduling)" : $" · current period {key}") + "\n" +
            $"Task name: {template.TaskName}\nSaved: {template.SavedAt.LocalDateTime:g}\n" +
            FormatTask(template.TaskDefinition) +
            $"Checklist defaults ({template.ChecklistItems.Length}):\n" +
            (template.ChecklistItems.Length == 0 ? "  (none)\n" : string.Join("\n", template.ChecklistItems.Select(item => "  ☐ " + item)) + "\n") +
            $"Periods already issued ({used}): {(used == 0 ? "(none)" : string.Join(", ", template.UsedPeriods))}\n" +
            $"Instance preview: {problem}";
    }

    /// <summary>Formats a resource template set with its configured resource descriptors.</summary>
    /// <param name="set">Resource set to describe.</param>
    /// <returns>Readable set preview with no launch or attach claim.</returns>
    internal static string FormatResourceSet(TaskLibraryResourceSet set) =>
        $"Set: {set.Name}\nSaved: {set.SavedAt.LocalDateTime:g}\nResources ({set.Tools.Length}):\n" +
        string.Join("\n", set.Tools.Select((tool, index) => $"  {index + 1}. {tool.Name} — {tool.Target} ({(tool.IsWebsite ? "website" : "desktop")})")) +
        "\nApplying copies selected descriptors only; it never launches, attaches, discovers or opens them.";

    /// <summary>Compares two task definitions field by field, including resource arrays.</summary>
    /// <param name="left">First definition.</param>
    /// <param name="right">Second definition.</param>
    /// <returns>True when every field and ordered resource matches.</returns>
    internal static bool TaskEquals(FocusTask? left, FocusTask? right) =>
        left is not null && right is not null && left.TaskName == right.TaskName && left.Instructions == right.Instructions &&
        left.BrowserIcon == right.BrowserIcon && left.Tools.SequenceEqual(right.Tools);

    /// <summary>Compares two template records field by field, including checklist and used-period arrays.</summary>
    /// <param name="left">First template.</param>
    /// <param name="right">Second template.</param>
    /// <returns>True when every field matches.</returns>
    internal static bool TemplateEquals(TaskLibraryTemplate? left, TaskLibraryTemplate? right) =>
        left is not null && right is not null && left.Id == right.Id && left.Name == right.Name && left.TaskName == right.TaskName &&
        left.Instructions == right.Instructions && left.BrowserIcon == right.BrowserIcon && left.Tools.SequenceEqual(right.Tools) &&
        left.ChecklistItems.SequenceEqual(right.ChecklistItems) && left.Cadence == right.Cadence &&
        left.UsedPeriods.SequenceEqual(right.UsedPeriods) && left.SavedAt == right.SavedAt;

    /// <summary>Compares two resource sets field by field, including ordered resources.</summary>
    /// <param name="left">First set.</param>
    /// <param name="right">Second set.</param>
    /// <returns>True when every field matches.</returns>
    internal static bool ResourceSetEquals(TaskLibraryResourceSet? left, TaskLibraryResourceSet? right) =>
        left is not null && right is not null && left.Id == right.Id && left.Name == right.Name &&
        left.SavedAt == right.SavedAt && left.Tools.SequenceEqual(right.Tools);

    /// <summary>Compares two archive entries field by field.</summary>
    /// <param name="left">First entry.</param>
    /// <param name="right">Second entry.</param>
    /// <returns>True when every field matches.</returns>
    internal static bool ArchiveEquals(TaskArchivedTask? left, TaskArchivedTask? right) =>
        left is not null && right is not null && left.Id == right.Id && left.Reason == right.Reason &&
        left.ArchivedAt == right.ArchivedAt && TaskEquals(left.Task, right.Task);

    /// <summary>Checks that two library snapshots are valid and identical field by field for stale-save detection.</summary>
    /// <param name="first">First snapshot.</param>
    /// <param name="second">Second snapshot.</param>
    /// <returns>True when both snapshots are valid and equal.</returns>
    internal static bool SameDeck(TaskLibraryData? first, TaskLibraryData? second) =>
        first is { IsValid: true } && second is { IsValid: true } &&
        first.Templates.Length == second.Templates.Length && first.ResourceSets.Length == second.ResourceSets.Length &&
        first.ArchivedTasks.Length == second.ArchivedTasks.Length &&
        first.Templates.Zip(second.Templates, TemplateEquals).All(equal => equal) &&
        first.ResourceSets.Zip(second.ResourceSets, ResourceSetEquals).All(equal => equal) &&
        first.ArchivedTasks.Zip(second.ArchivedTasks, ArchiveEquals).All(equal => equal);
}
