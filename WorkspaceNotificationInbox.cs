namespace Lockdown_and_Focus;

/// <summary>Local, memory-only notification entries. Windows entries are an explicitly requested read-only snapshot.</summary>
internal sealed record WorkspaceNotification(string Source, string Title, string Body, DateTimeOffset Time, bool IsWindows = false)
{
    public string Heading => Source + " · " + Title;
    public string Detail => Body;
    public string TimeLabel => Time.ToLocalTime().ToString("g");
}

/// <summary>Retains recent voluntary workspace reminders independently of the current focus state.</summary>
internal sealed class WorkspaceNotificationInbox
{
    private readonly List<WorkspaceNotification> local = new();
    private readonly List<WorkspaceNotification> windows = new();
    internal int Unread { get; private set; }

    internal void Add(WorkspaceNotification item)
    {
        local.Insert(0, item);
        if (local.Count > 100) local.RemoveAt(local.Count - 1);
        Unread = Math.Min(100, Unread + 1);
    }

    internal void SetWindows(IEnumerable<WorkspaceNotification> items)
    {
        windows.Clear();
        windows.AddRange(items.OrderByDescending(item => item.Time).Take(100));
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

    internal void MarkRead() => Unread = 0;
    internal void Clear()
    {
        local.Clear();
        windows.Clear();
        Unread = 0;
    }
}
