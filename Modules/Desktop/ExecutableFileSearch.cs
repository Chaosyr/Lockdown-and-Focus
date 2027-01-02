using System.IO;

namespace Lockdown_and_Focus.Desktop;

/// <summary>Performs bounded, cancellable searches for an exact executable filename under arbitrary directories.</summary>
internal static class ExecutableFileSearch
{
    /// <summary>Whether a name is a single executable filename rather than a path or wildcard.</summary>
    /// <param name="name">Requested executable filename.</param>
    /// <returns>True for an ordinary .exe filename.</returns>
    internal static bool IsName(string name) => !string.IsNullOrWhiteSpace(name) &&
        name.Length > 4 && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) &&
        name.IndexOfAny(new[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|' }) < 0 &&
        !name.Any(char.IsControl) && name == name.Trim();

    /// <summary>Search result, including information about incomplete coverage.</summary>
    /// <param name="Paths">Existing matching files.</param>
    /// <param name="Visited">Directories visited.</param>
    /// <param name="Skipped">Inaccessible directories or directory links skipped.</param>
    /// <param name="Limited">Whether the directory budget was reached.</param>
    internal sealed record Result(string[] Paths, int Visited, int Skipped, bool Limited);

    /// <summary>Searches exact names without following directory junctions or symbolic links.</summary>
    /// <param name="name">Exact executable filename.</param>
    /// <param name="roots">Explicit search roots.</param>
    /// <param name="budget">Maximum directories to visit.</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>Matching paths and search coverage.</returns>
    internal static Result Find(string name, IEnumerable<string> roots, int budget, CancellationToken token)
    {
        if (!IsName(name) || budget < 1)
            throw new ArgumentException("Specify an executable filename and positive search budget.");
        token.ThrowIfCancellationRequested();
        var matches = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>(roots.Where(Path.IsPathFullyQualified));
        int visited = 0, skipped = 0;
        while (pending.Count > 0 && visited < budget)
        {
            token.ThrowIfCancellationRequested();
            string directory = Path.GetFullPath(pending.Pop());
            if (!seen.Add(directory))
                continue;
            visited++;
            try
            {
                if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
                {
                    skipped++;
                    continue;
                }
                foreach (string file in Directory.EnumerateFiles(directory, name, new EnumerationOptions
                {
                    MatchCasing = MatchCasing.CaseInsensitive,
                    AttributesToSkip = 0,
                    IgnoreInaccessible = false
                }))
                {
                    token.ThrowIfCancellationRequested();
                    if (string.Equals(Path.GetFileName(file), name, StringComparison.OrdinalIgnoreCase))
                        matches.Add(file);
                }
                foreach (string child in Directory.EnumerateDirectories(directory))
                {
                    token.ThrowIfCancellationRequested();
                    pending.Push(child);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                skipped++;
            }
        }
        return new Result(matches.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray(), visited, skipped, pending.Count > 0);
    }
}
