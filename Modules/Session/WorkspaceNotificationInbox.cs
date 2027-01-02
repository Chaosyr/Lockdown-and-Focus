namespace Lockdown_and_Focus.Session;

/// <summary>Local, memory-only notification entries. Windows entries are an explicitly requested read-only snapshot.</summary>
/// <param name="Source">Displayed sender or workspace source.</param>
/// <param name="Title">Notification heading text.</param>
/// <param name="Body">Notification message text.</param>
/// <param name="Time">Original notification timestamp.</param>
/// <param name="IsWindows">True for a read-only Windows snapshot entry.</param>
internal sealed record WorkspaceNotification(string Source, string Title, string Body, DateTimeOffset Time, bool IsWindows = false)
{
    /// <summary>Combined source and title for the inbox row.</summary>
    public string Heading => Source + " · " + Title;
    /// <summary>Original message body displayed without interpretation.</summary>
    public string Detail => Body;
    /// <summary>Timestamp displayed in the current local time zone and culture.</summary>
    public string TimeLabel => Time.ToLocalTime().ToString("g");
}

/// <summary>Optional, transient search scope in the notification review projection.</summary>
internal enum NotificationSearchField { All, Sender, Title, Body }

/// <summary>Retains voluntary workspace reminders in memory until explicitly cleared.</summary>
internal sealed class WorkspaceNotificationInbox
{
    /// <summary>Session-owned voluntary workspace reminders.</summary>
    private readonly List<WorkspaceNotification> local = new();
    /// <summary>Explicitly requested Windows snapshot, replaced rather than appended.</summary>
    private readonly List<WorkspaceNotification> windows = new();
    /// <summary>Count of local reminders added since the last acknowledgement.</summary>
    internal int Unread { get; private set; }

    /// <summary>Retains a new local reminder and increments the unread count.</summary>
    /// <param name="item">Workspace reminder to append.</param>
    internal void Add(WorkspaceNotification item)
    {
        local.Add(item);
        Unread = checked(Unread + 1);
    }

    /// <summary>Replaces the read-only Windows snapshot without affecting local reminders.</summary>
    /// <param name="items">Current explicitly retrieved snapshot.</param>
    internal void SetWindows(IEnumerable<WorkspaceNotification> items)
    {
        windows.Clear();
        windows.AddRange(items);
    }

    /// <summary>Returns a detached newest-first view of both in-memory sources.</summary>
    /// <returns>Combined snapshot without changing unread state.</returns>
    internal WorkspaceNotification[] Snapshot() => local.Concat(windows).OrderByDescending(item => item.Time).ToArray();
    /// <summary>Filters the current in-memory snapshot without clearing it or modifying unread counts.</summary>
    /// <param name="query">Whitespace-separated search terms; null or empty matches every entry.</param>
    /// <param name="windowsOnly">Optional source restriction; true selects Windows, false selects local.</param>
    /// <returns>Filtered snapshot with retained data and unread state unchanged.</returns>
    internal WorkspaceNotification[] Filter(string? query, bool? windowsOnly = null) => Filter(Snapshot(), query, windowsOnly);

    /// <summary>Filters an existing snapshot without repeatedly sorting the inbox.</summary>
    /// <param name="snapshot">Existing snapshot to filter.</param>
    /// <param name="query">Whitespace-separated terms matched against source, title and body.</param>
    /// <param name="windowsOnly">Optional source restriction; null includes both sources.</param>
    /// <param name="field">Field to search, or all three fields.</param>
    /// <param name="matchCase">Whether matching is case-sensitive.</param>
    /// <param name="phrase">Whether the trimmed query is a contiguous phrase.</param>
    /// <returns>Detached projection containing only matching entries.</returns>
    internal static WorkspaceNotification[] Filter(IEnumerable<WorkspaceNotification> snapshot, string? query, bool? windowsOnly = null,
        NotificationSearchField field = NotificationSearchField.All, bool matchCase = false, bool phrase = false)
    {
        string[] terms = (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (phrase && !string.IsNullOrWhiteSpace(query)) terms = new[] { query.Trim() };
        var comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return snapshot.Where(item =>
        {
            if (windowsOnly.HasValue && item.IsWindows != windowsOnly.Value) return false;
            string searchable = field switch
            {
                NotificationSearchField.Sender => item.Source,
                NotificationSearchField.Title => item.Title,
                NotificationSearchField.Body => item.Body,
                _ => item.Source + " " + item.Title + " " + item.Body
            };
            return terms.All(term => searchable.Contains(term, comparison));
        }).ToArray();
    }

    /// <summary>Returns a sorted projection without changing the retained notifications.</summary>
    /// <param name="entries">Existing filtered or complete projection.</param>
    /// <param name="order">One for oldest first, two for source then newest, three for title, four for longest message, five for Windows first; otherwise newest first.</param>
    /// <returns>New array in the selected order.</returns>
    internal static WorkspaceNotification[] Sort(IEnumerable<WorkspaceNotification> entries, int order) => order switch
    {
        1 => entries.OrderBy(item => item.Time).ToArray(),
        2 => entries.OrderBy(item => item.Source, StringComparer.OrdinalIgnoreCase).ThenByDescending(item => item.Time).ToArray(),
        3 => entries.OrderBy(item => item.Title, StringComparer.OrdinalIgnoreCase).ThenByDescending(item => item.Time).ToArray(),
        4 => entries.OrderByDescending(item => item.Body.Length).ThenByDescending(item => item.Time).ToArray(),
        5 => entries.OrderByDescending(item => item.IsWindows).ThenByDescending(item => item.Time).ToArray(),
        _ => entries.OrderByDescending(item => item.Time).ToArray()
    };

    /// <summary>Clears workspace reminders while retaining any explicitly read Windows snapshot.</summary>
    internal void ClearLocal()
    {
        local.Clear();
        Unread = 0;
    }

    /// <summary>Acknowledges all local unread reminders without deleting them.</summary>
    internal void MarkRead() => Unread = 0;
    /// <summary>Clears both session-local sources and the unread count during workspace cleanup.</summary>
    internal void Clear()
    {
        local.Clear();
        windows.Clear();
        Unread = 0;
    }
}
