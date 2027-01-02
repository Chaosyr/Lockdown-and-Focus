using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Writing;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Lockdown_and_Focus.Research;

/// <summary>One selected retained resource with its stable key, display name, group and research metadata.</summary>
/// <param name="Key">Opaque stable retained-resource key.</param>
/// <param name="Name">User-visible resource name from the retained tab, or a short key fallback.</param>
/// <param name="Group">Existing resource group name, or empty when ungrouped.</param>
/// <param name="Note">Saved research metadata for the resource.</param>
internal sealed record ResearchExportResource(string Key, string Name, string Group, ResearchNote Note);

/// <summary>Explicit user choices and task-local data selected for one research ZIP bundle.</summary>
/// <param name="TaskName">Configured task identity.</param>
/// <param name="Pages">All current notebook pages used for titles and selected note export.</param>
/// <param name="SelectedPageIds">Notebook page identities explicitly chosen for export.</param>
/// <param name="Resources">All retained resources with saved research metadata.</param>
/// <param name="SelectedResourceKeys">Resource keys explicitly chosen for metadata and citation export.</param>
/// <param name="CitationPassages">Saved citation-to-passage links.</param>
/// <param name="ResearchQuestions">Saved research questions with optional captured passages.</param>
/// <param name="Comments">Saved private passage comments; exported only when IncludeComments is true.</param>
/// <param name="IncludeGroupMetadata">Whether selected resource group metadata is included.</param>
/// <param name="IncludeCitations">Whether selected resource citations are included.</param>
/// <param name="IncludeExcerpts">Whether captured citation and research passages are included.</param>
/// <param name="IncludeComments">Whether private passage comments are included; defaults to false.</param>
internal sealed record ResearchExportRequest(
    string TaskName,
    NotebookPage[] Pages,
    Guid[] SelectedPageIds,
    ResearchExportResource[] Resources,
    string[] SelectedResourceKeys,
    CitationPassageLink[] CitationPassages,
    ResearchQuestion[] ResearchQuestions,
    PassageComment[] Comments,
    bool IncludeGroupMetadata,
    bool IncludeCitations,
    bool IncludeExcerpts,
    bool IncludeComments);

/// <summary>One text file planned for a local research export ZIP.</summary>
/// <param name="Path">Relative archive path using forward slashes.</param>
/// <param name="Category">User-visible content category.</param>
/// <param name="MediaType">Text media type.</param>
/// <param name="Content">Exact UTF-8 text content.</param>
internal sealed record ResearchExportFile(string Path, string Category, string MediaType, string Content)
{
    /// <summary>Whether the path is a safe relative archive path and the content is present.</summary>
    internal bool IsValid => Path is not null && Path.Length > 0 && Path == Path.Trim() &&
        !Path.StartsWith('/') && !Path.StartsWith('\\') && !Path.Contains("..") &&
        !Path.Contains('\\') && Category is not null && MediaType is not null && Content is not null;

    /// <summary>UTF-8 byte count of the text content.</summary>
    public int ByteCount => Encoding.UTF8.GetByteCount(Content ?? "");
}

/// <summary>Validated manifest, text files and ZIP bytes for one local research export.</summary>
/// <param name="TaskName">Configured task identity.</param>
/// <param name="ExportedAt">Explicit local export timestamp.</param>
/// <param name="Files">Payload files followed by manifest.json.</param>
/// <param name="Manifest">Formatted JSON manifest also included as manifest.json.</param>
/// <param name="ZipBytes">Complete local ZIP archive bytes.</param>
internal sealed record ResearchExportBundleResult(
    string TaskName,
    DateTimeOffset ExportedAt,
    ResearchExportFile[] Files,
    string Manifest,
    byte[] ZipBytes)
{
    /// <summary>Whether the result contains valid archive entries, a manifest and ZIP bytes.</summary>
    internal bool IsValid => TaskName is not null && TaskName.Length > 0 && Files is not null &&
        Files.Length > 0 && Files.All(file => file is { IsValid: true }) && Manifest is not null &&
        ZipBytes is not null && ZipBytes.Length > 0;

    /// <summary>Number of archive entries including manifest.json.</summary>
    public int FileCount => Files.Length;

    /// <summary>Total UTF-8 bytes of all archive entries before compression.</summary>
    public long TotalBytes => Files.Sum(file => (long)file.ByteCount);

    /// <summary>Concise summary of entry count, uncompressed bytes and excluded content categories.</summary>
    public string Summary => $"{FileCount} file{(FileCount == 1 ? "" : "s")} · {TotalBytes:N0} bytes · manifest.json included · cookies, secrets, unrelated local files and private annotations excluded";
}

/// <summary>Pure research export manifest and ZIP builder that never reads unrelated local files.</summary>
internal static class ResearchExportBundle
{
    /// <summary>Manifest schema identifier for this text-only bundle format.</summary>
    internal const string Schema = "lockdown-research-export-v1";

    /// <summary>Archive path of the generated manifest.</summary>
    internal const string ManifestPath = "manifest.json";

    private sealed record ManifestFile(string Path, string Category, string MediaType, int Bytes, string Sha256);

    private sealed record ManifestModel(string Schema, string Task, string ExportedAt, string Note,
        string[] Excluded, ManifestFile[] Files);

    private sealed record MetadataRow(string Resource, string Group, string Category, string ReadingStatus,
        string QueueStage, string CitationState, string Locator, bool Reviewed, string PageId,
        string SourceStyle, string SourceTitle, string SourceAuthor, string SourceSite, string SourcePublisher,
        string SourcePublished, string SourceAccessed, string SourceEdition, string SourceRevision,
        string SourceNumber, bool HasPrivateAnnotation);

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>Builds a validated local ZIP from explicitly selected task-local research data.</summary>
    /// <param name="request">Explicit user choices and task-local source data.</param>
    /// <param name="exportedAt">Local export time, also used as archive entry timestamp when valid.</param>
    /// <param name="error">Visible validation reason on failure.</param>
    /// <returns>Complete bundle result, or null with an explanation.</returns>
    internal static ResearchExportBundleResult? Build(ResearchExportRequest? request, DateTimeOffset exportedAt, out string error)
    {
        error = "";
        if (request is null)
        {
            error = "No research export data was supplied.";
            return null;
        }
        string task = (request.TaskName ?? "").Trim();
        if (task.Length == 0)
        {
            error = "Open a configured task before building a research export bundle.";
            return null;
        }
        if (request.Pages is null || request.SelectedPageIds is null || request.Resources is null ||
            request.SelectedResourceKeys is null || request.CitationPassages is null ||
            request.ResearchQuestions is null || request.Comments is null)
        {
            error = "The research export selection is incomplete.";
            return null;
        }
        if (request.Pages.Any(page => page is not { IsValid: true }) ||
            request.Pages.Select(page => page.Id).Distinct().Count() != request.Pages.Length)
        {
            error = "A notebook page is invalid or duplicated and cannot be exported.";
            return null;
        }
        if (request.SelectedPageIds.Distinct().Count() != request.SelectedPageIds.Length ||
            request.SelectedPageIds.Any(id => request.Pages.All(page => page.Id != id)))
        {
            error = "A selected notebook page is missing or duplicated.";
            return null;
        }
        if (request.Resources.Any(resource => resource is null || string.IsNullOrWhiteSpace(resource.Key) ||
            resource.Note is not { Valid: true }))
        {
            error = "A selected resource note is invalid and cannot be exported.";
            return null;
        }
        if (request.Resources.Select(resource => resource.Key).Distinct(StringComparer.Ordinal).Count() != request.Resources.Length)
        {
            error = "A saved resource key is duplicated and cannot be exported.";
            return null;
        }
        if (request.SelectedResourceKeys.Distinct(StringComparer.Ordinal).Count() != request.SelectedResourceKeys.Length ||
            request.SelectedResourceKeys.Any(key => request.Resources.All(resource => resource.Key != key)))
        {
            error = "A selected resource key is missing or duplicated.";
            return null;
        }
        if (request.CitationPassages.Any(link => link is not { IsValid: true }))
        {
            error = "A saved citation passage is invalid and cannot be exported.";
            return null;
        }
        if (request.ResearchQuestions.Any(question => question is not { IsValid: true }))
        {
            error = "A saved research question is invalid and cannot be exported.";
            return null;
        }
        if (request.Comments.Any(comment => comment is not { IsValid: true }))
        {
            error = "A saved passage comment is invalid and cannot be exported.";
            return null;
        }

        var files = new List<ResearchExportFile>();
        var usedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pageTitles = request.Pages.ToDictionary(page => page.Id, page => page.Title);
        var resourceNames = request.Resources.ToDictionary(resource => resource.Key, resource => resource.Name, StringComparer.Ordinal);
        var selectedPages = request.Pages.Where(page => request.SelectedPageIds.Contains(page.Id)).ToArray();
        var selectedResources = request.Resources
            .Where(resource => request.SelectedResourceKeys.Contains(resource.Key, StringComparer.Ordinal)).ToArray();

        if (selectedPages.Length > 0)
        {
            for (int index = 0; index < selectedPages.Length; index++)
            {
                var page = selectedPages[index];
                string path = UniquePath($"notes/{index + 1:00}-{SafeSegment(page.Title, "page")}.md", usedPaths);
                files.Add(new(path, "Notebook page", "text/markdown", page.Text));
            }
        }

        if (request.IncludeGroupMetadata && selectedResources.Length > 0)
        {
            var rows = selectedResources.Select(resource => new MetadataRow(
                resource.Name, resource.Group, resource.Note.Category, resource.Note.Status,
                resource.Note.QueueStage, resource.Note.Completeness, resource.Note.Locator,
                resource.Note.Reviewed, resource.Note.Page?.ToString() ?? "", resource.Note.Source.Style,
                resource.Note.Source.Title, resource.Note.Source.Author, resource.Note.Source.Site,
                resource.Note.Source.Publisher, resource.Note.Source.Published, resource.Note.Source.Accessed,
                resource.Note.Source.Edition, resource.Note.Source.Revision, resource.Note.Source.Number,
                !string.IsNullOrWhiteSpace(resource.Note.Annotation))).ToArray();
            string json = JsonSerializer.Serialize(rows, JsonOptions);
            files.Add(new(UniquePath("metadata/resources.json", usedPaths), "Group metadata", "application/json", json));
        }

        if (request.IncludeCitations && selectedResources.Length > 0)
        {
            var cited = selectedResources.Where(resource => !string.IsNullOrWhiteSpace(resource.Note.Citation.Trim())).ToArray();
            if (cited.Length > 0)
            {
                var builder = new StringBuilder();
                builder.Append("# Citations").AppendLine().AppendLine();
                builder.Append("Task: ").AppendLine(task);
                builder.AppendLine("Exact user-entered citation text with review state. Private annotations are excluded.");
                foreach (var resource in cited)
                {
                    builder.AppendLine();
                    builder.Append("## ").Append(resource.Name);
                    if (!string.IsNullOrWhiteSpace(resource.Group)) builder.Append(" · ").Append(resource.Group);
                    builder.AppendLine();
                    builder.Append("State: ").AppendLine(resource.Note.Completeness);
                    builder.Append("Citation: ").AppendLine(resource.Note.Citation.Trim());
                    if (!string.IsNullOrWhiteSpace(resource.Note.Locator))
                        builder.Append("Locator: ").AppendLine(resource.Note.Locator.Trim());
                }
                files.Add(new(UniquePath("citations/citations.md", usedPaths), "Citations", "text/markdown", builder.ToString()));
            }
        }

        if (request.IncludeExcerpts)
        {
            var excerptBuilder = new StringBuilder();
            excerptBuilder.Append("# Captured excerpts").AppendLine().AppendLine();
            excerptBuilder.Append("Task: ").AppendLine(task);
            bool any = false;
            if (request.CitationPassages.Length > 0)
            {
                excerptBuilder.AppendLine().AppendLine("## Citation passages");
                any = true;
            }
            foreach (var link in request.CitationPassages)
            {
                excerptBuilder.AppendLine().Append("### ").AppendLine(link.CitationUse);
                excerptBuilder.Append("- Resource: ").AppendLine(resourceNames.TryGetValue(link.ResourceKey, out string? name)
                    ? name : "Resource " + ShortKey(link.ResourceKey));
                excerptBuilder.Append("- Page: ").AppendLine(pageTitles.TryGetValue(link.PageId, out string? pageTitle)
                    ? pageTitle : "Missing page");
                if (link.Anchor.Length > 0) excerptBuilder.Append("- Heading anchor: ").AppendLine(link.Anchor);
                if (link.Notes.Length > 0) excerptBuilder.Append("- Notes: ").AppendLine(link.Notes);
                excerptBuilder.AppendLine("Exact excerpt:");
                foreach (string line in link.Excerpt.ReplaceLineEndings("\n").Split('\n'))
                    excerptBuilder.Append("> ").AppendLine(line);
            }
            var questionPassages = request.ResearchQuestions.Where(item => item.Passages.Length > 0).ToArray();
            if (questionPassages.Length > 0)
            {
                excerptBuilder.AppendLine().AppendLine("## Research question passages");
                any = true;
            }
            foreach (var question in questionPassages)
            {
                excerptBuilder.AppendLine().Append("### ").AppendLine(question.Text);
                excerptBuilder.Append("Status: ").AppendLine(question.Status);
                foreach (var passage in question.Passages)
                {
                    excerptBuilder.Append("- Page: ").AppendLine(pageTitles.TryGetValue(passage.PageId, out string? pageTitle)
                        ? pageTitle : "Missing page");
                    if (passage.Anchor.Length > 0) excerptBuilder.Append("  Heading anchor: ").AppendLine(passage.Anchor);
                    if (passage.Excerpt.Length > 0)
                    {
                        excerptBuilder.AppendLine("  Exact excerpt:");
                        foreach (string line in passage.Excerpt.ReplaceLineEndings("\n").Split('\n'))
                            excerptBuilder.Append("  > ").AppendLine(line);
                    }
                }
            }
            if (any)
                files.Add(new(UniquePath("excerpts/captured-excerpts.md", usedPaths), "Captured excerpts", "text/markdown", excerptBuilder.ToString()));
        }

        if (request.IncludeComments)
        {
            var commentBuilder = new StringBuilder();
            commentBuilder.Append("# Passage comments").AppendLine().AppendLine();
            commentBuilder.Append("Task: ").AppendLine(task);
            commentBuilder.AppendLine("Private comments were explicitly included for this export. They are not part of ordinary page Markdown.");
            bool anyComment = false;
            foreach (var page in request.Pages.Where(page => request.SelectedPageIds.Contains(page.Id)))
            {
                string section = PassageComments.ExportMarkdown(request.Comments, request.Pages, page.Id, true);
                if (section.Length == 0) continue;
                if (!anyComment) commentBuilder.AppendLine();
                anyComment = true;
                commentBuilder.Append(section);
            }
            if (anyComment)
                files.Add(new ResearchExportFile(UniquePath("comments/passage-comments.md", usedPaths),
                    "Passage comments", "text/markdown", commentBuilder.ToString()));
        }

        if (files.Count == 0)
        {
            error = "Select at least one note, resource metadata entry, citation, excerpt or explicit comment option to export.";
            return null;
        }

        var manifestFiles = files.Select(file => new ManifestFile(file.Path, file.Category, file.MediaType,
            file.ByteCount, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(file.Content))))).ToArray();
        var manifest = new ManifestModel(Schema, task, exportedAt.ToString("O"), ResearchExportBundleResultNote,
            new[]
            {
                "Cookies and browser storage",
                "Secrets, credentials and unrelated local files",
                "Private resource annotations",
                "Passage comments unless explicitly selected"
            }, manifestFiles);
        string manifestJson = JsonSerializer.Serialize(manifest, JsonOptions);
        files.Add(new ResearchExportFile(ManifestPath, "Manifest", "application/json", manifestJson));

        if (files.Any(file => !file.IsValid))
        {
            error = "The export bundle contains an invalid archive path.";
            return null;
        }

        byte[] zip;
        try
        {
            using var memory = new MemoryStream();
            using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, true))
            {
                foreach (var file in files)
                {
                    var entry = archive.CreateEntry(file.Path, CompressionLevel.Optimal);
                    if (exportedAt.Year >= 1980) entry.LastWriteTime = exportedAt;
                    using var stream = entry.Open();
                    using var writer = new StreamWriter(stream, new UTF8Encoding(false));
                    writer.Write(file.Content);
                }
            }
            zip = memory.ToArray();
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException)
        {
            error = "Could not build the local ZIP archive: " + exception.Message;
            return null;
        }
        return new ResearchExportBundleResult(task, exportedAt, files.ToArray(), manifestJson, zip);
    }

    /// <summary>Creates a safe archive file path with a fallback segment and no traversal.</summary>
    /// <param name="value">User-visible file or title segment.</param>
    /// <param name="fallback">Fallback when the trimmed segment is empty.</param>
    /// <returns>Sanitized segment without path separators or invalid filename characters.</returns>
    internal static string SafeSegment(string? value, string fallback)
    {
        var invalid = Path.GetInvalidFileNameChars();
        string text = new((value ?? "").Trim().Select(character =>
            invalid.Contains(character) || character is '/' or '\\' or ':' or '*' or '?' or '"' or '<' or '>' or '|' ? '_' : character).ToArray());
        text = text.Trim().TrimEnd('.', ' ');
        if (text.Length == 0) text = fallback;
        return text.Length <= 80 ? text : text[..80].Trim();
    }

    private const string ResearchExportBundleResultNote =
        "Text-only local research bundle. Only explicitly selected task-local data is included. Private annotations, cookies, secrets and unrelated local files are excluded.";

    private static string ShortKey(string key) => key.Length <= 10 ? key : key[..10] + "…";

    private static string UniquePath(string path, HashSet<string> used)
    {
        if (used.Add(path)) return path;
        string directory = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "";
        string name = Path.GetFileNameWithoutExtension(path);
        string extension = Path.GetExtension(path);
        for (int suffix = 2; ; suffix++)
        {
            string candidate = (directory.Length == 0 ? "" : directory + "/") + name + "-" + suffix + extension;
            if (used.Add(candidate)) return candidate;
        }
    }
}
