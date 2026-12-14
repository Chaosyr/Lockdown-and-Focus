namespace Lockdown_and_Focus;

/// <summary>One independent retained Markdown page. The original notebook uses the empty identifier.</summary>
internal sealed record NotebookPage(Guid Id, string Title, string Text)
{
    internal bool IsValid => !string.IsNullOrWhiteSpace(Title) && Title.Length <= 100 &&
        Text is not null && Text.Length <= 100000;
}

/// <summary>A previous accepted page version retained locally for recovery, not session activity history.</summary>
internal sealed record NotebookRevision(NotebookPage Page, DateTimeOffset SavedAt)
{
    internal bool IsValid => Page is { IsValid: true };
    public string Label => $"{SavedAt.ToLocalTime():g} · {Page.Title} · {Page.Text.Length:N0} source units";
}

/// <summary>Bounded, immutable notebook page and revision operations.</summary>
internal static class NotebookWorkspace
{
    internal const int MaximumExtraPages = 12;
    internal const int MaximumRevisions = 20;

    /// <summary>Lists the original notes and additional pages without changing their identity or text.</summary>
    internal static NotebookPage[] Pages(FocusCompanion companion) =>
        new[] { new NotebookPage(Guid.Empty, "Notes", companion.Notebook) }.Concat(companion.NotebookPages).ToArray();

    /// <summary>Returns a companion with one page edited, preserving every other field.</summary>
    internal static FocusCompanion SetText(FocusCompanion companion, Guid id, string text)
    {
        if (text.Length > 100000)
            throw new ArgumentException("Notebook page is full.", nameof(text));
        if (id == Guid.Empty)
            return companion with { Notebook = text };
        if (!companion.NotebookPages.Any(page => page.Id == id))
            throw new ArgumentException("Notebook page no longer exists.", nameof(id));
        return companion with { NotebookPages = companion.NotebookPages.Select(page => page.Id == id ? page with { Text = text } : page).ToArray() };
    }

    /// <summary>Validates bounded, unique additional page identities and non-null content.</summary>
    internal static bool ValidPages(NotebookPage[]? pages) => pages is not null &&
        pages.Length <= MaximumExtraPages && pages.All(page => page is { IsValid: true } && page.Id != Guid.Empty) &&
        pages.Select(page => page.Id).Distinct().Count() == pages.Length;

    /// <summary>Records previous saved content for changed or removed pages, newest first.</summary>
    internal static NotebookRevision[] Capture(NotebookPage[] previous, NotebookPage[] current, NotebookRevision[] existing, DateTimeOffset at)
    {
        var result = existing.ToList();
        foreach (NotebookPage page in previous)
        {
            if (current.Any(candidate => candidate == page))
                continue;
            if (result.FirstOrDefault(item => item.Page.Id == page.Id)?.Page == page)
                continue;
            result.Insert(0, new NotebookRevision(page, at));
        }
        return result.Take(MaximumRevisions).ToArray();
    }
}

/// <summary>Independent local notebook presentation settings; no task content or history.</summary>
internal sealed record NotebookLayoutPreferences(double Width = 340, double PreviewRatio = 0.5, bool SyncScroll = false)
{
    internal bool IsValid => double.IsFinite(Width) && Width is >= 220 and <= 4096 &&
        double.IsFinite(PreviewRatio) && PreviewRatio is >= 0.15 and <= 0.85;

    /// <summary>Maps a scroll position proportionally between two differently sized views.</summary>
    internal static double MapScroll(double offset, double fromExtent, double toExtent) =>
        fromExtent > 0 && toExtent > 0 ? Math.Clamp(offset / fromExtent, 0, 1) * toExtent : 0;
}

/// <summary>Portable six-role palette; no task data, behavior preferences or executable content.</summary>
internal sealed record WorkspacePalette(string Background, string Toolbar, string Selection, string TextColor, string Accent, string Separator)
{
    internal static WorkspacePalette From(WorkspacePreferences value) =>
        new(value.Background, value.Toolbar, value.Selection, value.TextColor, value.Accent, value.Separator);

    /// <summary>Applies only colors, preserving all other settings.</summary>
    internal WorkspacePreferences Apply(WorkspacePreferences value) => value with
    {
        Background = Background, Toolbar = Toolbar, Selection = Selection, TextColor = TextColor, Accent = Accent, Separator = Separator
    };

    internal bool IsValid => Apply(WorkspacePreferences.Default).IsValid;
}
