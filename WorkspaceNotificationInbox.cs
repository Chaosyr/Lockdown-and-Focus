namespace Lockdown_and_Focus;

/// <summary>Local, memory-only notification entries. Windows entries are an explicitly requested read-only snapshot.</summary>
internal sealed record WorkspaceNotification(string Source, string Title, string Body, DateTimeOffset Time, bool IsWindows = false)
{
    public string Heading => Source + " · " + Title;
    public string Detail => Body;
    public string TimeLabel => Time.ToLocalTime().ToString("g");
}

/// <summary>Retains voluntary workspace reminders in memory until explicitly cleared.</summary>
internal sealed class WorkspaceNotificationInbox
{
    private readonly List<WorkspaceNotification> local = new();
    private readonly List<WorkspaceNotification> windows = new();
    internal int Unread { get; private set; }

    internal void Add(WorkspaceNotification item)
    {
        local.Add(item);
        Unread = checked(Unread + 1);
    }

    internal void SetWindows(IEnumerable<WorkspaceNotification> items)
    {
        windows.Clear();
        windows.AddRange(items);
    }

    internal WorkspaceNotification[] Snapshot() => local.Concat(windows).OrderByDescending(item => item.Time).ToArray();
    /// <summary>Filters the current in-memory snapshot without clearing it or modifying unread counts.</summary>
    internal WorkspaceNotification[] Filter(string? query, bool? windowsOnly = null) => Filter(Snapshot(), query, windowsOnly);

    /// <summary>Filters an existing snapshot without repeatedly sorting the inbox.</summary>
    internal static WorkspaceNotification[] Filter(IEnumerable<WorkspaceNotification> snapshot, string? query, bool? windowsOnly = null)
    {
        string[] terms = (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return snapshot.Where(item =>
        {
            if (windowsOnly.HasValue && item.IsWindows != windowsOnly.Value) return false;
            string searchable = item.Source + " " + item.Title + " " + item.Body;
            return terms.All(term => searchable.Contains(term, StringComparison.OrdinalIgnoreCase));
        }).ToArray();
    }

    /// <summary>Returns a sorted projection without changing the retained notifications.</summary>
    internal static WorkspaceNotification[] Sort(IEnumerable<WorkspaceNotification> entries, int order) => order switch
    {
        1 => entries.OrderBy(item => item.Time).ToArray(),
        2 => entries.OrderBy(item => item.Source, StringComparer.OrdinalIgnoreCase).ThenByDescending(item => item.Time).ToArray(),
        _ => entries.OrderByDescending(item => item.Time).ToArray()
    };

    /// <summary>Clears workspace reminders while retaining any explicitly read Windows snapshot.</summary>
    internal void ClearLocal()
    {
        local.Clear();
        Unread = 0;
    }

    internal void MarkRead() => Unread = 0;
    internal void Clear()
    {
        local.Clear();
        windows.Clear();
        Unread = 0;
    }
}
