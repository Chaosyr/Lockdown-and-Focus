using System.IO;
using System.Text;

namespace Lockdown_and_Focus.Tasks;

/// <summary>
/// A named website or explicitly launched desktop executable in a focus workspace.
/// </summary>
/// <param name="Name">Visible tool name.</param>
/// <param name="Target">HTTP(S) URL or absolute executable path.</param>
/// <param name="IsWebsite">Whether to open the tool in WebView2.</param>
public sealed record FocusTool(string Name, string Target, bool IsWebsite);

/// <summary>
/// A configured focus task and its available tools.
/// </summary>
/// <param name="TaskName">Task name.</param>
/// <param name="Tools">Configured tools in display order.</param>
/// <param name="Instructions">Task instructions.</param>
/// <param name="BrowserIcon">Optional browser executable or icon path used for website tabs.</param>
public sealed record FocusTask(string TaskName, IReadOnlyList<FocusTool> Tools, string Instructions, string BrowserIcon)
{
    /// <summary>Readable count for local task selection and configuration views.</summary>
    public string ToolSummary => Tools.Count switch
    {
        0 => "No tools",
        1 => Tools[0].IsWebsite ? "1 website" : "1 desktop app",
        _ => $"{Tools.Count} tools · {Tools.Count(tool => tool.IsWebsite)} web · {Tools.Count(tool => !tool.IsWebsite)} desktop"
    };
}

/// <summary>Local task selector categories; mixed tasks match both applicable filters.</summary>
internal enum TaskToolFilter
{
    All,
    Websites,
    Desktop,
    NoTools,
    WebOnly,
    DesktopOnly,
    Mixed,
    SharedTarget,
    MissingInstructions,
    Personalized,
    MultipleHosts,
    AmbiguousLabels,
    HttpLinks,
    SingleTool
}

/// <summary>
/// Reads the legacy Contexts.csv format as well as ordinary quoted CSV fields.
/// </summary>
internal static class FocusTasks
{
    /// <summary>Selects the remembered task from the current valid configuration, falling back to the first available task.</summary>
    /// <param name="tasks">Currently valid configured tasks.</param>
    /// <param name="preferredName">Active or last confirmed task name.</param>
    /// <returns>A current task record, or null when none are available.</returns>
    internal static FocusTask? PreferredTask(IReadOnlyList<FocusTask> tasks, string? preferredName) =>
        tasks.FirstOrDefault(task => string.Equals(task.TaskName, preferredName, StringComparison.OrdinalIgnoreCase)) ?? tasks.FirstOrDefault();

    /// <summary>Returns tasks whose configured names contain the requested text, in original order.</summary>
    /// <param name="tasks">All valid tasks.</param>
    /// <param name="query">Optional task-name search text.</param>
    /// <returns>Matching task records, without choosing a replacement selection.</returns>
    internal static FocusTask[] FilterTasks(IEnumerable<FocusTask> tasks, string? query)
    {
        string term = query?.Trim() ?? "";
        return tasks.Where(task => task.TaskName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    /// <summary>Groups quoted phrases while keeping incomplete searches editable.</summary>
    /// <param name="query">Live search field text.</param>
    /// <returns>Terms outside whitespace, with paired quotes removed.</returns>
    private static IEnumerable<string> SearchTerms(string query)
    {
        var term = new System.Text.StringBuilder();
        bool quoted = false;
        foreach (char character in query)
        {
            if (character == '"') quoted = !quoted;
            else if (quoted || !char.IsWhiteSpace(character)) term.Append(character);
            else if (term.Length > 0)
            {
                yield return term.ToString();
                term.Clear();
            }
        }
        if (term.Length > 0) yield return term.ToString();
    }

    /// <summary>Finds the original website host without exposing a path, login or query string.</summary>
    /// <param name="tool">Configured website or desktop application.</param>
    /// <returns>Host name or empty text for a local or invalid target.</returns>
    internal static string WebsiteHost(FocusTool tool) =>
        tool.IsWebsite && Uri.TryCreate(tool.Target, UriKind.Absolute, out var site) ? site.Host : "";

    /// <summary>Checks one optional field restriction, falling back to ordinary text for unknown syntax.</summary>
    /// <param name="task">Candidate task.</param>
    /// <param name="label">Fields enabled by the ordinary search scope.</param>
    /// <param name="term">Search term with optional exclusion and qualifier.</param>
    /// <returns>Whether the task satisfies this term.</returns>
    private static bool MatchesTerm(FocusTask task, string label, string term)
    {
        bool exclude = term.Length > 1 && term[0] == '-';
        string token = exclude ? term[1..] : term;
        int split = token.IndexOf(':');
        string field = split > 0 && split < token.Length - 1 ? token[..split].ToLowerInvariant() : "";
        string value = token[(split + 1)..];
        bool Has(string text) => text.Contains(value, StringComparison.OrdinalIgnoreCase);
        bool match = field switch
        {
            "name" => Has(task.TaskName),
            "notes" => Has(task.Instructions),
            "tool" => task.Tools.Any(tool => Has(tool.Name)),
            "site" => task.Tools.Any(tool => tool.IsWebsite && Has(WebsiteHost(tool))),
            "app" => task.Tools.Any(tool => !tool.IsWebsite && (Has(tool.Name) || Has(tool.Target))),
            "host" => task.Tools.Any(tool => WebsiteHost(tool).Equals(value, StringComparison.OrdinalIgnoreCase)),
            "path" => task.Tools.Any(tool => tool.IsWebsite &&
                Uri.TryCreate(tool.Target, UriKind.Absolute, out var uri) && Has(uri.AbsolutePath)),
            "exe" => task.Tools.Any(tool => !tool.IsWebsite &&
                tool.Target.Replace('\\', '/').Split('/').Last().Equals(value, StringComparison.OrdinalIgnoreCase)),
            "url" => task.Tools.Any(tool => tool.IsWebsite && Has(tool.Target)),
            "tools" when int.TryParse(value, out int count) => task.Tools.Count == count,
            _ => label.Contains(token, StringComparison.OrdinalIgnoreCase)
        };
        return match != exclude;
    }

    /// <summary>Projects the original task records without changing the configured order or identity.</summary>
    /// <param name="tasks">Current valid configuration.</param>
    /// <param name="query">Whitespace-separated search words.</param>
    /// <param name="includeDetails">Include authored instructions and configured tool names and targets.</param>
    /// <param name="filter">Required tool kind, if any.</param>
    /// <param name="alphabetical">Sort the result by task name.</param>
    /// <returns>Matching original records.</returns>
    internal static FocusTask[] FilterTaskSelection(IEnumerable<FocusTask> tasks, string? query, bool includeDetails, TaskToolFilter filter, bool alphabetical)
    {
        string[] words = SearchTerms(query ?? "").ToArray();
        var matches = tasks.Where(task =>
        {
            bool eligible = filter switch
            {
                TaskToolFilter.Websites => task.Tools.Any(tool => tool.IsWebsite),
                TaskToolFilter.Desktop => task.Tools.Any(tool => !tool.IsWebsite),
                TaskToolFilter.NoTools => task.Tools.Count == 0,
                TaskToolFilter.WebOnly => task.Tools.Count > 0 && task.Tools.All(tool => tool.IsWebsite),
                TaskToolFilter.DesktopOnly => task.Tools.Count > 0 && task.Tools.All(tool => !tool.IsWebsite),
                TaskToolFilter.Mixed => task.Tools.Any(tool => tool.IsWebsite) && task.Tools.Any(tool => !tool.IsWebsite),
                TaskToolFilter.SharedTarget => task.Tools.GroupBy(tool => tool.Target, StringComparer.Ordinal).Any(group => group.Skip(1).Any()),
                TaskToolFilter.MissingInstructions => string.IsNullOrWhiteSpace(task.Instructions),
                TaskToolFilter.Personalized => task.Instructions.Contains("%PreficedToBeCalled%", StringComparison.Ordinal),
                TaskToolFilter.MultipleHosts => task.Tools.Select(WebsiteHost).Where(host => host.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase).Skip(1).Any(),
                TaskToolFilter.AmbiguousLabels => task.Tools.GroupBy(tool => tool.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Any(group => group.Skip(1).Any()),
                TaskToolFilter.HttpLinks => task.Tools.Any(tool => tool.IsWebsite &&
                    Uri.TryCreate(tool.Target, UriKind.Absolute, out var address) && address.Scheme == Uri.UriSchemeHttp),
                TaskToolFilter.SingleTool => task.Tools.Count == 1,
                _ => true
            };
            if (!eligible) return false;
            string label = includeDetails && words.Length > 0
                ? task.TaskName + "\n" + task.Instructions + "\n" + string.Join("\n", task.Tools.Select(tool => tool.Name + " " + tool.Target))
                : task.TaskName;
            return words.All(word => MatchesTerm(task, label, word));
        });
        return (alphabetical ? matches.OrderBy(task => task.TaskName, StringComparer.OrdinalIgnoreCase) : matches).ToArray();
    }

    /// <summary>Creates an independent draft copy with a unique task name; no session state is copied.</summary>
    /// <param name="task">Original authored task configuration.</param>
    /// <param name="existing">Current draft tasks, including unsaved names.</param>
    /// <returns>Copy with a new identity and independent tool collection.</returns>
    internal static FocusTask DuplicateDraft(FocusTask task, IEnumerable<FocusTask> existing)
    {
        var names = existing.Select(item => item.TaskName.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string stem = (string.IsNullOrWhiteSpace(task.TaskName) ? "New task" : task.TaskName.Trim()) + " copy";
        string label = stem;
        for (int index = 2; names.Contains(label); index++)
            label = stem + " " + index;
        return task with { TaskName = label, Tools = task.Tools.Select(tool => tool with { }).ToArray() };
    }

    /// <summary>Default display name when the operator does not supply one.</summary>
    internal const string DefaultDisplayName = "Someone";

    /// <summary>Resolves an optional display name consistently throughout the workspace.</summary>
    /// <param name="name">User-entered name, which may be empty or whitespace.</param>
    /// <returns>The trimmed name or the default display name.</returns>
    internal static string ResolveDisplayName(string? name) => string.IsNullOrWhiteSpace(name) ? DefaultDisplayName : name.Trim();

    /// <summary>Expands the legacy display-name placeholder without modifying the authored task.</summary>
    /// <param name="text">Original task text.</param>
    /// <param name="name">Optional display name.</param>
    /// <returns>Personalized text.</returns>
    internal static string Personalize(string text, string? name) => text.Replace("%PreficedToBeCalled%", ResolveDisplayName(name));

    /// <summary>
    /// A useful initial configuration that does not launch programs automatically.
    /// </summary>
    internal const string Example = "Task Type,Tools,Task To Do,Browser Icon Path\n" +
        "Study,[Dictionary:https://en.langenscheidt.com/],Choose one lesson and work through it.,\n" +
        "Reading,[],Read a few pages and make a note of what you learned.,\n";

    /// <summary>Saves validated configuration with conflict detection and an atomic backup.</summary>
    /// <param name="path">Configuration file path.</param>
    /// <param name="original">Original contents or null when absent.</param>
    /// <param name="text">Proposed configuration.</param>
    /// <returns>Failure diagnostic or null on success.</returns>
    internal static string? SaveConfiguration(string path, string? original, string text)
    {
        var result = Parse(text);
        if (result.Problems.Count > 0)
            return string.Join(Environment.NewLine, result.Problems);
        if (result.Tasks.Count == 0)
            return "Add at least one valid task before saving.";
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            string? current = File.Exists(path) ? File.ReadAllText(path) : null;
            if (!string.Equals(current, original, StringComparison.Ordinal))
                return "Configuration changed outside this editor. Cancel and reopen it before saving.";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(temporary, text);
            if (File.Exists(path))
                File.Replace(temporary, path, path + ".bak");
            else
                File.Move(temporary, path);
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return "Save failed: " + exception.Message;
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// Parses each task independently, reporting malformed records without losing valid ones.
    /// </summary>
    /// <param name="source">Configuration text; each record occupies one line.</param>
    /// <returns>Valid tasks and line-specific diagnostics.</returns>
    internal static (List<FocusTask> Tasks, List<string> Problems) Parse(string source)
    {
        var tasks = new List<FocusTask>();
        var problems = new List<string>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var reader = new StringReader(source);
        string? line;
        int number = 0;
        while ((line = reader.ReadLine()) is not null)
        {
            number++;
            if (string.IsNullOrWhiteSpace(line))
                continue;
            try
            {
                List<string> fields = Split(line.TrimStart('\uFEFF'), ',');
                if (fields[0].Trim().TrimStart('\uFEFF').Equals("Task Type", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (fields.Count != 4 || string.IsNullOrWhiteSpace(fields[0]))
                    throw new FormatException("Expected four fields and a nonempty task name.");
                string name = fields[0].Trim();
                string entries = fields[1].Trim();
                if (!entries.StartsWith('[') || !entries.EndsWith(']'))
                    throw new FormatException("Tool list must be enclosed in square brackets.");
                var tools = new List<FocusTool>();
                foreach (string entry in Split(entries[1..^1], ';'))
                {
                    if (string.IsNullOrWhiteSpace(entry))
                        continue;
                    int colon = entry.IndexOf(':');
                    if (colon <= 0)
                        throw new FormatException("Each tool needs a name followed by a colon and target.");
                    string toolName = entry[..colon].Trim();
                    string target = entry[(colon + 1)..].Trim().Trim('"');
                    if (toolName.Length == 0 || target.Length == 0)
                        throw new FormatException("A tool name or target is empty.");
                    bool web = TryWebUri(target, out _);
                    if (!web && (!Path.IsPathFullyQualified(target) ||
                        !Path.GetExtension(target).Equals(".exe", StringComparison.OrdinalIgnoreCase)))
                        throw new FormatException("Tool targets must be HTTP(S) URLs or absolute .exe paths.");
                    tools.Add(new FocusTool(toolName, target, web));
                }
                if (!names.Add(name))
                    throw new FormatException("Duplicate task name: " + name);
                tasks.Add(new FocusTask(name, tools, fields[2], fields[3]));
            }
            catch (Exception exception) when (exception is FormatException or ArgumentException)
            {
                problems.Add($"Line {number}: {exception.Message}");
            }
        }
        return (tasks, problems);
    }

    /// <summary>Serializes structured tasks to the existing four-column CSV format.</summary>
    /// <param name="tasks">Tasks in display order.</param>
    /// <returns>Validated CSV that round-trips through the legacy parser.</returns>
    internal static string Serialize(IEnumerable<FocusTask> tasks)
    {
        static string Quote(string value)
        {
            if (value.Contains('\r') || value.Contains('\n'))
                throw new FormatException("Task fields must occupy one line in the legacy format.");
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        var output = new StringBuilder("Task Type,Tools,Task To Do,Browser Icon Path\n");
        var expected = tasks.ToArray();
        foreach (var task in expected)
        {
            if (task.TaskName.Trim().Equals("Task Type", StringComparison.OrdinalIgnoreCase))
                throw new FormatException("Task Type is reserved for the CSV header.");
            var tools = task.Tools.Select(tool =>
            {
                if (tool.Name.Contains(':') || tool.Name.Contains(';') || tool.Name.Contains('"') || tool.Target.Contains('"'))
                    throw new FormatException("Tool names cannot contain colon, semicolon or quotes; targets cannot contain quotes.");
                return tool.Name + ":" + (tool.Target.Contains(';') || tool.Target.Contains(',') ? Quote(tool.Target) : tool.Target);
            });
            output.AppendLine(string.Join(",", Quote(task.TaskName), Quote("[" + string.Join(";", tools) + "]"),
                Quote(task.Instructions), Quote(task.BrowserIcon)));
        }
        string csv = output.ToString();
        var parsed = Parse(csv);
        if (parsed.Problems.Count != 0)
            throw new FormatException(string.Join(Environment.NewLine, parsed.Problems));
        if (parsed.Tasks.Count != expected.Length || parsed.Tasks.Where((task, index) =>
            task.TaskName != expected[index].TaskName || task.Instructions != expected[index].Instructions ||
            task.BrowserIcon != expected[index].BrowserIcon || !task.Tools.SequenceEqual(expected[index].Tools)).Any())
            throw new FormatException("These fields cannot round-trip through the legacy CSV format. Check leading/trailing spaces and tool separators.");
        return csv;
    }

    /// <summary>
    /// Validates a normal web target without treating file or custom protocols as websites.
    /// </summary>
    /// <param name="target">Candidate URL.</param>
    /// <param name="uri">Parsed HTTP(S) URI, when valid.</param>
    /// <returns>True for an absolute HTTP(S) URI.</returns>
    internal static bool TryWebUri(string target, out Uri? uri)
    {
        return Uri.TryCreate(target, UriKind.Absolute, out uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
            !string.IsNullOrEmpty(uri.Host);
    }

    /// <summary>Validates an explicitly entered URL suitable for a retained workspace tab.</summary>
    /// <param name="target">Entered address, optionally surrounded by whitespace.</param>
    /// <param name="uri">Normalized HTTP(S) address without embedded credentials.</param>
    /// <returns>True for a supported, bounded address.</returns>
    internal static bool TryWorkspaceWebUri(string target, out Uri? uri)
    {
        uri = null;
        string address = target.Trim();
        if (address.Length > 65536 || address.Any(char.IsControl) ||
            !TryWebUri(address, out Uri? candidate) || candidate is null ||
            !string.IsNullOrEmpty(candidate.UserInfo) || candidate.AbsoluteUri.Length > 65536)
            return false;
        uri = candidate;
        return true;
    }

    /// <summary>
    /// Resolves a user-entered website address, using HTTPS for a bare host and preserving explicit HTTP(S).
    /// </summary>
    /// <param name="target">Explicit address entered in the Open URL prompt.</param>
    /// <param name="uri">Validated absolute web address, when successful.</param>
    /// <returns>True for an explicit web URL or a recognizable bare host with optional port, path, query and fragment.</returns>
    /// <remarks>Does not broaden the strict URL validator used for retained tabs and other navigation boundaries.</remarks>
    internal static bool TryEnteredWorkspaceWebUri(string target, out Uri? uri)
    {
        uri = null;
        string address = target.Trim();
        if (address.Length == 0 || address.Length > 65536 || address.Any(char.IsControl))
            return false;
        if (address.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            address.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            return TryWorkspaceWebUri(address, out uri);

        // Only infer a scheme for a recognizable host, not a search phrase, file path or custom protocol.
        if (address.Any(char.IsWhiteSpace) || address.Contains('\\'))
            return false;
        int end = address.IndexOfAny(new[] { '/', '?', '#' });
        string authority = end < 0 ? address : address[..end];
        if (authority.Length == 0 || authority.Contains('@') || authority.Contains('%'))
            return false;

        string host = authority;
        string? port = null;
        if (authority.StartsWith("[", StringComparison.Ordinal))
        {
            int close = authority.IndexOf(']');
            if (close < 0) return false;
            host = authority[..(close + 1)];
            string suffix = authority[(close + 1)..];
            if (suffix.Length > 0)
            {
                if (!suffix.StartsWith(":", StringComparison.Ordinal)) return false;
                port = suffix[1..];
            }
        }
        else
        {
            int colon = authority.IndexOf(':');
            if (colon >= 0)
            {
                host = authority[..colon];
                port = authority[(colon + 1)..];
            }
        }
        if (port is not null && (port.Length == 0 || port.Any(character => character is < '0' or > '9')))
            return false;

        UriHostNameType type = Uri.CheckHostName(host);
        bool recognizable = type is UriHostNameType.IPv4 or UriHostNameType.IPv6 ||
            (type == UriHostNameType.Dns && (host.Contains('.') || host.Equals("localhost", StringComparison.OrdinalIgnoreCase)));
        if (!recognizable || !TryWorkspaceWebUri("https://" + address, out Uri? candidate))
            return false;
        uri = candidate;
        return true;
    }

    /// <summary>
    /// Splits a record while respecting standard quoted fields and legacy embedded path quotes.
    /// </summary>
    /// <param name="line">Record or nested tool list.</param>
    /// <param name="delimiter">Field separator.</param>
    /// <returns>Unescaped outer fields with legacy embedded quotes preserved.</returns>
    private static List<string> Split(string line, char delimiter)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        bool quoted = false, outer = false, closed = false;
        for (int index = 0; index < line.Length; index++)
        {
            char character = line[index];
            if (character == '"')
            {
                if (quoted && index + 1 < line.Length && line[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                    continue;
                }
                if (!quoted)
                {
                    if (closed)
                        throw new FormatException("Unexpected quote after a quoted field.");
                    outer = field.ToString().Trim().Length == 0;
                    if (outer)
                        field.Clear();
                    else
                        field.Append('"');
                    quoted = true;
                }
                else
                {
                    quoted = false;
                    if (outer)
                        closed = true;
                    else
                        field.Append('"');
                }
                continue;
            }
            if (character == delimiter && !quoted)
            {
                fields.Add(field.ToString().Trim());
                field.Clear();
                outer = false;
                closed = false;
                continue;
            }
            if (closed && !char.IsWhiteSpace(character))
                throw new FormatException("Unexpected text after a quoted field.");
            if (!closed)
                field.Append(character);
        }
        if (quoted)
            throw new FormatException("Unclosed quoted field.");
        fields.Add(field.ToString().Trim());
        return fields;
    }
}
