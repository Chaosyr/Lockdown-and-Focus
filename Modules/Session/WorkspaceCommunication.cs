using System.Globalization;

namespace Lockdown_and_Focus.Session;

/// <summary>High-level category for concise UI Automation status announcements.</summary>
internal enum StatusAnnouncementKind
{
    SavedState,
    Error,
    Reminder,
    PuzzleFeedback,
    Undo,
    Navigation
}

/// <summary>Result of applying announcement verbosity and repeat coalescing.</summary>
/// <param name="Announce">Whether the caller should raise a live-region announcement.</param>
/// <param name="Text">Concise sanitized announcement text.</param>
/// <param name="Reason">Short diagnostic reason used by tests and callers.</param>
internal sealed record StatusAnnouncementDecision(bool Announce, string Text, string Reason);

/// <summary>Pure formatting and verbosity rules for concise accessible status announcements.</summary>
internal static class WorkspaceAnnouncements
{
    /// <summary>Repeat window during which an identical category and message is coalesced.</summary>
    internal const int RepeatWindowMilliseconds = 2000;

    /// <summary>Maximum concise announcement length in characters.</summary>
    internal const int MaximumTextLength = 160;

    /// <summary>Supported persisted verbosity choices in increasing detail order.</summary>
    internal static readonly string[] Levels = { "Off", "Important", "Standard", "All" };

    /// <summary>Whether a verbosity level permits a category.</summary>
    /// <param name="level">Persisted verbosity label.</param>
    /// <param name="kind">Announcement category.</param>
    /// <returns>True when announcements of this category are allowed.</returns>
    internal static bool Allows(string? level, StatusAnnouncementKind kind) => level switch
    {
        "Off" => false,
        "Important" => kind is StatusAnnouncementKind.Error or StatusAnnouncementKind.Reminder,
        "Standard" => kind is StatusAnnouncementKind.Error or StatusAnnouncementKind.Reminder or
            StatusAnnouncementKind.SavedState or StatusAnnouncementKind.PuzzleFeedback or StatusAnnouncementKind.Undo,
        "All" => true,
        _ => Allows("Standard", kind)
    };

    /// <summary>Collapses whitespace, removes control-only line breaks and bounds announcement length.</summary>
    /// <param name="message">Caller-supplied concise status text.</param>
    /// <returns>Sanitized text, or empty when no message was supplied.</returns>
    internal static string Concise(string? message)
    {
        if (string.IsNullOrWhiteSpace(message)) return "";
        string collapsed = string.Join(" ", message.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return collapsed.Length <= MaximumTextLength ? collapsed : collapsed[..(MaximumTextLength - 1)] + "…";
    }
}

/// <summary>Tracks user verbosity and coalesces repetitive announcements without reading private content.</summary>
internal sealed class StatusAnnouncementPolicy
{
    private string level = "Standard";
    private string lastSignature = "";
    private long lastAt = long.MinValue;

    /// <summary>Currently accepted announcement verbosity.</summary>
    internal string Level
    {
        get => level;
        set => level = WorkspaceAnnouncements.Levels.Contains(value, StringComparer.Ordinal) ? value : "Standard";
    }

    /// <summary>Evaluates whether a category and message should produce a live-region event now.</summary>
    /// <param name="kind">Announcement category.</param>
    /// <param name="message">Concise caller-supplied status text.</param>
    /// <param name="nowMilliseconds">Monotonic timestamp in milliseconds.</param>
    /// <returns>Decision with sanitized text and a reason.</returns>
    internal StatusAnnouncementDecision Evaluate(StatusAnnouncementKind kind, string? message, long nowMilliseconds)
    {
        string text = WorkspaceAnnouncements.Concise(message);
        if (text.Length == 0) return new StatusAnnouncementDecision(false, text, "empty");
        if (!WorkspaceAnnouncements.Allows(level, kind)) return new StatusAnnouncementDecision(false, text, "verbosity");
        string signature = kind.ToString() + "|" + text;
        if (signature == lastSignature && nowMilliseconds >= lastAt && nowMilliseconds - lastAt < WorkspaceAnnouncements.RepeatWindowMilliseconds)
            return new StatusAnnouncementDecision(false, text, "repeat");
        lastSignature = signature;
        lastAt = nowMilliseconds;
        return new StatusAnnouncementDecision(true, text, "allowed");
    }

    /// <summary>Clears repeat-coalescing state, for example when a task session ends.</summary>
    internal void ResetCoalescing()
    {
        lastSignature = "";
        lastAt = long.MinValue;
    }
}

/// <summary>One nonmodal undo offer bound to an exact action and state token.</summary>
/// <param name="Token">Monotonic identity for exact-state validation.</param>
/// <param name="ActionLabel">Short description of the reversible action.</param>
/// <param name="Detail">Visible concise detail, without notebook or task text.</param>
/// <param name="UndoLabel">Short label for the Undo button.</param>
internal sealed record UndoNotice(long Token, string ActionLabel, string Detail, string UndoLabel)
{
    /// <summary>Visible bar text.</summary>
    public string Display => Detail.Length == 0 ? ActionLabel + " changed." : Detail;
}

/// <summary>Holds at most one latest undo offer so every Undo button binds to one exact action.</summary>
internal sealed class UndoNoticeController
{
    private UndoNotice? active;
    private long nextToken;

    /// <summary>Current undo offer, or null when no action is available.</summary>
    internal UndoNotice? Active => active;

    /// <summary>Replaces any older offer with a new exact-token offer.</summary>
    /// <param name="actionLabel">Short description of the reversible action.</param>
    /// <param name="detail">Visible concise detail.</param>
    /// <param name="undoLabel">Short Undo button label.</param>
    /// <returns>The newly active offer.</returns>
    internal UndoNotice Offer(string actionLabel, string detail, string undoLabel)
    {
        string safeAction = WorkspaceAnnouncements.Concise(actionLabel);
        string safeDetail = WorkspaceAnnouncements.Concise(detail);
        string safeUndo = WorkspaceAnnouncements.Concise(undoLabel);
        nextToken++;
        active = new UndoNotice(nextToken, safeAction.Length == 0 ? "action" : safeAction,
            safeDetail, safeUndo.Length == 0 ? "Undo" : safeUndo);
        return active;
    }

    /// <summary>Consumes the active offer only when its exact token still matches.</summary>
    /// <param name="token">Token captured by the clicking Undo action.</param>
    /// <returns>The consumed offer, or null when it was replaced or dismissed.</returns>
    internal UndoNotice? Consume(long token)
    {
        if (active?.Token != token) return null;
        var notice = active;
        active = null;
        return notice;
    }

    /// <summary>Whether a token still identifies the active offer.</summary>
    /// <param name="token">Token to compare.</param>
    /// <returns>True only for the active offer.</returns>
    internal bool IsActive(long token) => active?.Token == token;

    /// <summary>Clears the active offer.</summary>
    internal void Clear() => active = null;
}

/// <summary>One focusable workspace region in the keyboard navigation map.</summary>
/// <param name="Id">Stable region identity.</param>
/// <param name="Name">Readable region name.</param>
/// <param name="ActionId">Local keybinding action identity.</param>
/// <param name="Shortcut">Effective saved shortcut, or Unbound.</param>
/// <param name="Description">What moves and how navigation works inside the region.</param>
/// <param name="Available">Whether the region can currently receive focus.</param>
/// <param name="Current">Whether this region currently contains keyboard focus.</param>
internal sealed record KeyboardRegion(string Id, string Name, string ActionId, string Shortcut, string Description, bool Available, bool Current)
{
    /// <summary>Readable one-line region row with current and availability markers.</summary>
    public string Display => (Current ? "● " : "○ ") + Name + " · " + Shortcut +
        (Available ? "" : " · unavailable") + (Current ? " · current focus" : "");

    /// <summary>Detailed region description for the map detail pane and clipboard summary.</summary>
    public string SummaryLine => (Current ? "Current: " : "") + Name + " — " + Shortcut + " — " +
        (Available ? Description : "Unavailable in the current layout. " + Description);

    /// <summary>Uses the readable display line for list controls.</summary>
    public override string ToString() => Display;
}

/// <summary>Read-only keyboard navigation map for the main workspace focus path.</summary>
/// <param name="Regions">Ordered focus regions.</param>
/// <param name="Summary">Plain-text map summary including policy and recovery notes.</param>
/// <param name="PolicyNote">Local-input and native/recovery preservation note.</param>
internal sealed record KeyboardNavigationMap(KeyboardRegion[] Regions, string Summary, string PolicyNote);

/// <summary>Builds discoverable focus-region shortcuts without touching OS or foreign input.</summary>
internal static class WorkspaceNavigationMap
{
    /// <summary>Fixed emergency exit shortcut shown outside local rebinding.</summary>
    internal const string RecoveryShortcut = "Ctrl+Shift+F12";

    /// <summary>Detects the focused region id from mutually exclusive region flags.</summary>
    /// <param name="toolbarFocused">Whether focus is in the task toolbar.</param>
    /// <param name="resourceFocused">Whether focus is in the resource content area.</param>
    /// <param name="notebookFocused">Whether focus is in the notebook dock.</param>
    /// <param name="footerFocused">Whether focus is in the footer.</param>
    /// <returns>Stable region id, or null when focus is elsewhere.</returns>
    internal static string? DetectFocusedRegion(bool toolbarFocused, bool resourceFocused, bool notebookFocused, bool footerFocused) =>
        notebookFocused ? "notebook" : footerFocused ? "footer" : resourceFocused ? "resource" : toolbarFocused ? "toolbar" : null;

    /// <summary>Builds the visible focus path with saved local shortcuts and availability state.</summary>
    /// <param name="notebookAvailable">Whether the notebook dock and an editor are open.</param>
    /// <param name="focusedRegion">Current region id from focus detection, or null.</param>
    /// <param name="effectiveBindings">Effective saved local keybindings.</param>
    /// <returns>Map with four focus regions, policy note and copyable summary.</returns>
    internal static KeyboardNavigationMap Build(bool notebookAvailable, string? focusedRegion, IReadOnlyDictionary<string, string>? effectiveBindings)
    {
        string Shortcut(string actionId, string fallback)
        {
            if (effectiveBindings is null || !effectiveBindings.TryGetValue(actionId, out string? value)) return fallback;
            return value.Length == 0 ? "Unbound" : value;
        }
        string policy = "Shortcuts work only inside the foreground workspace window. Native editing, foreign applications, embedded web content and Windows recovery shortcuts keep their own input. " +
            "Emergency exit remains fixed at " + RecoveryShortcut + " from every focus region.";
        var regions = new[]
        {
            new KeyboardRegion("toolbar", "Task toolbar and tabs", "focus-toolbar",
                Shortcut("focus-toolbar", "Ctrl+Shift+F3"),
                "Moves to the first visible task or tab control. Use Tab and arrow keys within the toolbar; task resource shortcuts follow tab order.",
                true, focusedRegion == "toolbar"),
            new KeyboardRegion("resource", "Resource content", "focus-resource",
                Shortcut("focus-resource", "Ctrl+Shift+F4"),
                "Moves to the first focusable control in the active workspace page or WPF tool. For a hosted website or native application, use its own Tab order after focusing the area.",
                true, focusedRegion == "resource"),
            new KeyboardRegion("notebook", "Notebook editor", "focus-notebook",
                Shortcut("focus-notebook", "Ctrl+Shift+F5"),
                "Moves to the visible notebook editor when the notebook dock is open. Formatting, selection and split-pane focus stay unchanged.",
                notebookAvailable, focusedRegion == "notebook"),
            new KeyboardRegion("footer", "Footer actions", "focus-footer",
                Shortcut("focus-footer", "Ctrl+Shift+F6"),
                "Moves to the first visible footer action. Progress, break, notebook, checklist and emergency controls remain keyboard reachable.",
                true, focusedRegion == "footer")
        };
        string summary = string.Join(Environment.NewLine, regions.Select(region => region.SummaryLine)) +
            Environment.NewLine + "Fixed recovery: " + RecoveryShortcut + " opens emergency exit from any region." +
            Environment.NewLine + "Policy: " + policy;
        return new KeyboardNavigationMap(regions, summary, policy);
    }
}
