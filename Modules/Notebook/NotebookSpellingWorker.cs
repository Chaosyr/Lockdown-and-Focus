using Lockdown_and_Focus.Markdown;
using System.Collections.Concurrent;
using System.Globalization;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Threading;

namespace Lockdown_and_Focus.Notebook;

/// <summary>Native locale probes belong to the thread that created them. Vocabulary results are reusable between workers.</summary>
internal sealed class NativeEnglishLexicon
{
    private static readonly ConcurrentDictionary<string, bool> Accepted = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<TextBox> probes = new();
    private IEnumerator<CultureInfo>? remaining;
    private bool initialized;

    /// <summary>Checks known locales first and discovers further supported locales only when needed.</summary>
    internal bool Accepts(string word, Func<bool>? current = null)
    {
        if (Accepted.TryGetValue(word, out bool accepted))
            return accepted;
        current ??= () => true;
        if (!initialized)
        {
            initialized = true;
            string[] priority = { "en-GB", "en-CA", "en-AU", "en-NZ", "en-IE", "en-ZA", "en-IN" };
            remaining = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
                .Where(culture => culture.TwoLetterISOLanguageName == "en" && culture.Name != "en-US")
                .OrderBy(culture =>
                {
                    int index = Array.IndexOf(priority, culture.Name);
                    return index < 0 ? priority.Length : index;
                }).GetEnumerator();
        }
        foreach (TextBox probe in probes)
        {
            if (!current()) return false;
            if (Recognizes(probe, word)) return Accepted.GetOrAdd(word, true);
        }
        while (remaining is not null && current())
        {
            if (!remaining.MoveNext())
            {
                remaining.Dispose();
                remaining = null;
                break;
            }
            try
            {
                var probe = new TextBox { Language = XmlLanguage.GetLanguage(remaining.Current.Name), AcceptsReturn = true };
                probe.SpellCheck.IsEnabled = true;
                // Reject unsupported/no-op dictionaries, rather than accepting every spelling.
                if (!Recognizes(probe, "hello"))
                {
                    probe.SpellCheck.IsEnabled = false;
                    continue;
                }
                probes.Add(probe);
                if (Recognizes(probe, word)) return Accepted.GetOrAdd(word, true);
            }
            catch (Exception exception) { System.Diagnostics.Debug.WriteLine(exception.Message); }
        }
        return current() && Accepted.GetOrAdd(word, false);
    }

    private static bool Recognizes(TextBox probe, string word)
    {
        try
        {
            probe.Text = word + " qzxvfjkqzxv";
            int error = probe.GetNextSpellingErrorCharacterIndex(0, LogicalDirection.Forward);
            return error >= word.Length + 1 && error < probe.Text.Length;
        }
        catch (Exception exception) { System.Diagnostics.Debug.WriteLine(exception.Message); return false; }
    }
}

/// <summary>Single local STA worker for automatic spelling. No editor control crosses the thread boundary.</summary>
internal sealed class NotebookSpellingWorker : IDisposable
{
    /// <summary>Immutable source and vocabulary snapshot for one viewport.</summary>
    internal sealed record Request(int Pane, string Source, int Start, int End, ISet<string> Personal, ISet<string> Ignored);
    internal sealed record Suggestion(int Start, int Length, string Word, string[] Replacements);
    internal sealed record Result((int Start, int Length)[] Errors, string? Error = null)
    {
        internal Suggestion[] Suggestions { get; init; } = Array.Empty<Suggestion>();
    }
    private sealed record Job(Request Request, Action<Result> Complete);

    private readonly object gate = new();
    private readonly Dictionary<int, Job> pending = new();
    private readonly Dictionary<int, Job> latest = new();
    private readonly Dictionary<int, (string Source, string Mask)> masks = new();
    private Dispatcher? dispatcher;
    private bool started, scheduled, disposed;
    private TextBox? primary;
    private readonly NativeEnglishLexicon lexicon = new();

    /// <summary>Coalesces superseded viewport requests and starts the worker only when spelling is needed.</summary>
    internal void Queue(Request request, Action<Result> complete)
    {
        lock (gate)
        {
            if (disposed) return;
            var job = new Job(request, complete);
            latest[request.Pane] = pending[request.Pane] = job;
            if (!started)
            {
                started = true;
                var thread = new Thread(Run) { IsBackground = true, Name = "Notebook spelling" };
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
            }
            ScheduleLocked();
        }
    }

    /// <summary>Invalidates one pane; late results are not published.</summary>
    internal void Cancel(int pane)
    {
        lock (gate)
        {
            latest.Remove(pane);
            pending.Remove(pane);
        }
    }

    private void Run()
    {
        lock (gate)
        {
            if (disposed) return;
            dispatcher = Dispatcher.CurrentDispatcher;
            ScheduleLocked();
        }
        Dispatcher.Run();
    }

    private void ScheduleLocked()
    {
        if (disposed || scheduled || dispatcher is null || pending.Count == 0) return;
        scheduled = true;
        dispatcher.BeginInvoke(new Action(Drain), DispatcherPriority.Background);
    }

    private bool Current(Job job)
    {
        lock (gate)
            return !disposed && latest.TryGetValue(job.Request.Pane, out var item) && ReferenceEquals(job, item);
    }

    private void Drain()
    {
        Job? job = null;
        lock (gate)
        {
            if (!disposed && pending.Count > 0)
            {
                var item = pending.First();
                job = item.Value;
                pending.Remove(item.Key);
            }
        }
        try
        {
            if (job is not null && Current(job))
            {
                Result result;
                try { result = Check(job); }
                catch (Exception exception) { result = new Result(Array.Empty<(int, int)>(), exception.Message); }
                if (Current(job)) job.Complete(result);
            }
        }
        finally
        {
            lock (gate)
            {
                scheduled = false;
                ScheduleLocked();
            }
        }
    }

    /// <summary>Parses prose on the worker, then passes only the visible slice to native spelling.</summary>
    private Result Check(Job job)
    {
        var request = job.Request;
        if (!masks.TryGetValue(request.Pane, out var cached) || cached.Source != request.Source)
        {
            cached = (request.Source, NotebookMarkdownParser.SpellingText(request.Source));
            masks[request.Pane] = cached;
        }
        if (!Current(job)) return new Result(Array.Empty<(int, int)>());
        string mask = cached.Mask;
        int start = Math.Clamp(request.Start, 0, mask.Length), end = Math.Clamp(request.End, start, mask.Length);
        // Include complete words that straddle wrapped viewport boundaries.
        while (start > 0 && !char.IsWhiteSpace(mask[start - 1])) start--;
        while (end < mask.Length && !char.IsWhiteSpace(mask[end])) end++;
        if (start == end) return new Result(Array.Empty<(int, int)>());
        if (primary is null)
        {
            primary = new TextBox { Language = XmlLanguage.GetLanguage("en-US"), AcceptsReturn = true };
            primary.SpellCheck.IsEnabled = true;
        }
        string slice = mask.Substring(start, end - start);
        primary.Text = slice;
        var errors = new List<(int Start, int Length)>();
        var suggestions = new List<Suggestion>();
        for (int index = 0; index < slice.Length && Current(job);)
        {
            int next = primary.GetNextSpellingErrorCharacterIndex(index, LogicalDirection.Forward);
            if (next < 0 || next >= slice.Length) break;
            int length = primary.GetSpellingErrorLength(next);
            if (length > 0 && next <= slice.Length - length)
            {
                string word = NotebookDictionary.WordAt(slice, next, length);
                bool accepted = NotebookDictionary.IsWord(word) &&
                    (NotebookDictionary.Accepts(word, request.Personal) ||
                     request.Ignored.Contains(NotebookDictionary.Normalize(word)) ||
                     lexicon.Accepts(word, () => Current(job)));
                if (!accepted && start + next < request.End && start + next + length > request.Start)
                {
                    errors.Add((start + next, length));
                    // Native suggestions are enumerated on the owning STA, never on menu opening.
                    if (suggestions.Count < 48 && Current(job))
                    {
                        try
                        {
                            var replacements = primary.GetSpellingError(next)?.Suggestions.ToArray() ?? Array.Empty<string>();
                            suggestions.Add(new Suggestion(start + next, length, word, replacements));
                        }
                        catch (Exception exception) { System.Diagnostics.Debug.WriteLine(exception.Message); }
                    }
                }
            }
            index = next + Math.Max(1, length);
        }
        return new Result(errors.ToArray()) { Suggestions = suggestions.ToArray() };
    }

    /// <summary>Stops accepting work; the background thread never delays window shutdown.</summary>
    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            latest.Clear();
            pending.Clear();
            dispatcher?.BeginInvokeShutdown(DispatcherPriority.Background);
        }
    }
}
