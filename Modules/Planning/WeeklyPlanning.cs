using System.Globalization;

namespace Lockdown_and_Focus.Planning;

/// <summary>One user-chosen dated assignment on the local weekly planning board.</summary>
/// <param name="Id">Stable assignment identity used while editing the board.</param>
/// <param name="Title">User-entered assignment title; never blank.</param>
/// <param name="TaskName">Optional exact configured task name to associate, or empty for a general assignment.</param>
/// <param name="Date">User-selected calendar date for the assignment.</param>
/// <param name="Priority">One of the explicit Low, Normal or High priorities.</param>
internal sealed record WeeklyAssignment(Guid Id, string Title, string TaskName, DateOnly Date, string Priority)
{
    /// <summary>Whether identity, title, task association, date and priority are all valid.</summary>
    internal bool IsValid => Id != Guid.Empty && Title is not null && Title.Length > 0 && Title == Title.Trim() &&
        TaskName is not null && TaskName == TaskName.Trim() && Date != default &&
        WeeklyPlanning.NormalizePriority(Priority).Length > 0;

    /// <summary>Readable date in invariant ISO form for lists and copied Markdown.</summary>
    public string DateLabel => Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>One-line label for the planning list and summaries.</summary>
    public string Label => DateLabel + " · " + Priority + " · " + Title +
        (!string.IsNullOrEmpty(TaskName) ? " · Task: " + TaskName : " · General assignment");

    /// <summary>Plain Markdown list line preserving the user's title and order.</summary>
    internal string MarkdownLine => "- " + DateLabel + " · " + Priority + " · " + Title +
        (!string.IsNullOrEmpty(TaskName) ? " · Task: " + TaskName : " · General assignment");
}

/// <summary>Pure validation, ordering and copy helpers for dated task planning. Nothing launches or schedules automatically.</summary>
internal static class WeeklyPlanning
{
    /// <summary>Explicit priority choices in display order.</summary>
    internal static readonly string[] Priorities = { "Low", "Normal", "High" };

    /// <summary>Maximum accepted assignment title or task association length.</summary>
    internal const int MaximumTextLength = 240;

    /// <summary>Returns the canonical priority name, or empty for an unknown or blank value.</summary>
    /// <param name="priority">Requested priority text.</param>
    /// <returns>Canonical priority, or empty when invalid.</returns>
    internal static string NormalizePriority(string? priority)
    {
        if (string.IsNullOrWhiteSpace(priority))
            return "";
        string trimmed = priority.Trim();
        foreach (string known in Priorities)
            if (string.Equals(known, trimmed, StringComparison.OrdinalIgnoreCase))
                return known;
        return "";
    }

    /// <summary>Creates a validated dated assignment with a fresh identity.</summary>
    /// <param name="id">Fresh assignment identity.</param>
    /// <param name="title">Assignment title; outer whitespace is trimmed.</param>
    /// <param name="taskName">Optional exact configured task name, or blank for a general assignment.</param>
    /// <param name="date">User-selected calendar date.</param>
    /// <param name="priority">Low, Normal or High.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Valid assignment, or null with an explanation.</returns>
    internal static WeeklyAssignment? Create(Guid id, string? title, string? taskName, DateOnly? date,
        string? priority, out string error)
    {
        error = "";
        if (id == Guid.Empty)
        {
            error = "A new assignment needs a fresh identity.";
            return null;
        }
        if (!TryReadFields(title, taskName, date, priority, out string cleanTitle, out string cleanTask,
                out DateOnly cleanDate, out string cleanPriority, out error))
            return null;
        return new WeeklyAssignment(id, cleanTitle, cleanTask, cleanDate, cleanPriority);
    }

    /// <summary>Edits an existing assignment while preserving its identity and board position.</summary>
    /// <param name="original">Existing valid assignment.</param>
    /// <param name="title">Replacement title; outer whitespace is trimmed.</param>
    /// <param name="taskName">Optional exact configured task name, or blank for a general assignment.</param>
    /// <param name="date">Replacement calendar date.</param>
    /// <param name="priority">Low, Normal or High.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Updated assignment, or null with an explanation.</returns>
    internal static WeeklyAssignment? Edit(WeeklyAssignment? original, string? title, string? taskName,
        DateOnly? date, string? priority, out string error)
    {
        error = "";
        if (original is null || !original.IsValid)
        {
            error = "The selected assignment is invalid. Reopen the planning board.";
            return null;
        }
        if (!TryReadFields(title, taskName, date, priority, out string cleanTitle, out string cleanTask,
                out DateOnly cleanDate, out string cleanPriority, out error))
            return null;
        return original with { Title = cleanTitle, TaskName = cleanTask, Date = cleanDate, Priority = cleanPriority };
    }

    /// <summary>Moves one assignment by one position in the explicit draft order.</summary>
    /// <param name="board">Current assignment array in planned order.</param>
    /// <param name="index">Index to move.</param>
    /// <param name="direction">Negative for earlier, positive for later.</param>
    /// <param name="moved">New array in the requested order; empty when the move is not possible.</param>
    /// <returns>True when the index exists and the destination is within the board.</returns>
    internal static bool Move(WeeklyAssignment[]? board, int index, int direction, out WeeklyAssignment[] moved)
    {
        moved = Array.Empty<WeeklyAssignment>();
        if (board is null || index < 0 || index >= board.Length || direction == 0)
            return false;
        int target = index + Math.Sign(direction);
        if (target < 0 || target >= board.Length)
            return false;
        moved = board.ToArray();
        (moved[index], moved[target]) = (moved[target], moved[index]);
        return true;
    }

    /// <summary>Validates every entry and requires unique assignment identities.</summary>
    /// <param name="board">Candidate persisted board.</param>
    /// <returns>True for a complete valid board with distinct identities.</returns>
    internal static bool ValidBoard(WeeklyAssignment[]? board) =>
        board is not null && board.All(assignment => assignment is { IsValid: true }) &&
        board.Select(assignment => assignment.Id).Distinct().Count() == board.Length;

    /// <summary>Compares every persisted assignment field for stale-write detection.</summary>
    /// <param name="left">Stored assignment.</param>
    /// <param name="right">Candidate assignment.</param>
    /// <returns>True when all fields are equal.</returns>
    internal static bool SameAssignment(WeeklyAssignment left, WeeklyAssignment right) =>
        left.Id == right.Id && left.Title == right.Title && left.TaskName == right.TaskName &&
        left.Date == right.Date && left.Priority == right.Priority;

    /// <summary>Compares two boards in their user-chosen order.</summary>
    /// <param name="left">Stored board.</param>
    /// <param name="right">Candidate board.</param>
    /// <returns>True when every record and position match.</returns>
    internal static bool SameBoard(WeeklyAssignment[]? left, WeeklyAssignment[]? right) =>
        left is not null && right is not null && left.Length == right.Length &&
        left.Select((assignment, index) => SameAssignment(assignment, right[index])).All(value => value);

    /// <summary>Builds a concise count and date-range summary for the planning board.</summary>
    /// <param name="board">Assignments in planned order.</param>
    /// <returns>Readable summary, or an empty-board message.</returns>
    internal static string Summary(IEnumerable<WeeklyAssignment>? board)
    {
        var valid = (board ?? Array.Empty<WeeklyAssignment>()).Where(item => item.IsValid).ToArray();
        if (valid.Length == 0)
            return "No dated assignments planned.";
        int high = valid.Count(item => item.Priority == "High");
        int normal = valid.Count(item => item.Priority == "Normal");
        int low = valid.Count(item => item.Priority == "Low");
        DateOnly first = valid.Min(item => item.Date);
        DateOnly last = valid.Max(item => item.Date);
        string range = first == last ? first.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : first.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " to " + last.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return $"{valid.Length} assignment{(valid.Length == 1 ? "" : "s")} · {high} high · {normal} normal · {low} low · {range}";
    }

    /// <summary>Formats the full board as copyable Markdown in the user's explicit order.</summary>
    /// <param name="board">Assignments in planned order.</param>
    /// <returns>Markdown with one list line per assignment and a clear local-only note.</returns>
    internal static string Markdown(IEnumerable<WeeklyAssignment>? board)
    {
        var valid = (board ?? Array.Empty<WeeklyAssignment>()).Where(item => item.IsValid).ToArray();
        var lines = new List<string> { "# Weekly planning board", "" };
        if (valid.Length == 0)
            lines.Add("No dated assignments planned.");
        else
            lines.AddRange(valid.Select(item => item.MarkdownLine));
        lines.Add("");
        lines.Add("Dates, priorities and order are user-entered. Nothing was scheduled, timed, launched or switched automatically.");
        return string.Join(Environment.NewLine, lines);
    }

    private static bool TryReadFields(string? title, string? taskName, DateOnly? date, string? priority,
        out string cleanTitle, out string cleanTask, out DateOnly cleanDate, out string cleanPriority, out string error)
    {
        cleanTitle = (title ?? "").Trim();
        cleanTask = (taskName ?? "").Trim();
        cleanDate = date ?? default;
        cleanPriority = NormalizePriority(priority);
        error = "";
        if (cleanTitle.Length == 0)
        {
            error = "Enter a title for the assignment.";
            return false;
        }
        if (cleanTitle.Length > MaximumTextLength)
        {
            error = $"Keep the assignment title to {MaximumTextLength} characters or fewer.";
            return false;
        }
        if (cleanTask.Length > MaximumTextLength)
        {
            error = $"Keep the task association to {MaximumTextLength} characters or fewer.";
            return false;
        }
        if (date is null || cleanDate == default)
        {
            error = "Choose a valid calendar date for the assignment.";
            return false;
        }
        if (cleanPriority.Length == 0)
        {
            error = "Choose Low, Normal or High priority.";
            return false;
        }
        return true;
    }
}
