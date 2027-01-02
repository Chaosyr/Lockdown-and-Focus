using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Session;
using Lockdown_and_Focus.Settings;
using Lockdown_and_Focus.Storage;
using Lockdown_and_Focus.Writing;

namespace Lockdown_and_Focus.Tests;

/// <summary>Regression cases for document operations using synthetic notebook and workspace data.</summary>
internal static class DocumentChecks
{
    /// <summary>Runs the document cases independently or as part of the full suite.</summary>
    /// <param name="check">Shared assertion reporter.</param>
    internal static void Run(Action<bool, string> check)
    {
        Compare(check);
        Snapshots(check);
        Transfer(check);
        Reorder(check);
        Headings(check);
    }

    /// <summary>Checks logical line and word alignment without changing source text.</summary>
    /// <param name="check">Shared assertion reporter.</param>
    private static void Compare(Action<bool, string> check)
    {
        check(string.Join("\n", DocumentComparison.Lines("a\n\nb")) == "a\n\nb" && DocumentComparison.Lines("").Length == 0, "document comparison line splitter keeps blank lines and empty text");
        var comparisonLeft = new DocumentComparisonSide("Left (read-only)", "alpha beta\ngamma\ndelta", true, null);
        var comparisonRight = new DocumentComparisonSide("Right (read-only)", "alpha beta\ngamma changed\ndelta\nepsilon", false, null);
        var lineComparison = DocumentComparison.Compare(comparisonLeft, comparisonRight, DocumentComparisonMode.Line);
        check(lineComparison.AddedLines == 1 && lineComparison.RemovedLines == 0 && lineComparison.ChangedRows == 1 && lineComparison.Rows.Any(row => row.Marker == "~" && row.Left == "gamma" && row.Right == "gamma changed") && lineComparison.Rows.Any(row => row.Marker == "+" && row.Right == "epsilon"), "line comparison reports paired changes and additions");
        var wordComparison = DocumentComparison.Compare(comparisonLeft, comparisonRight, DocumentComparisonMode.Word);
        check(wordComparison.Rows.Count(row => row.Marker == "~") == 1 && wordComparison.ChangedWords == 2 && wordComparison.Summary.Contains("word") && wordComparison.Rows.Single(row => row.Marker == "~").Left == "gamma" && wordComparison.Rows.Single(row => row.Marker == "~").Right.Contains("[-changed-]"), "word comparison marks changed tokens on both read-only sides");
        var identicalComparison = DocumentComparison.Compare(comparisonLeft, new DocumentComparisonSide("Same", "alpha beta\ngamma\ndelta", true, null), DocumentComparisonMode.Word);
        check(identicalComparison.Rows.All(row => row.Marker == "=") && !identicalComparison.Rows.Any(row => row.Changed) && identicalComparison.ChangedWords == 0 && identicalComparison.Summary.Contains("Documents are identical") && identicalComparison.CopyText().Contains("Left (read-only)"), "identical comparison is clean and never presents an edit target");
        var editedSideCopy = comparisonLeft with { Label = "Another label" };
        check(comparisonLeft.IsNotebookPage && !comparisonRight.IsNotebookPage && comparisonLeft.Label == "Left (read-only)" && editedSideCopy.Label == "Another label" &&
            !comparisonLeft.GetType().GetProperties().Any(property => property.Name.Contains("Handle", StringComparison.OrdinalIgnoreCase) || property.Name.Contains("Process", StringComparison.OrdinalIgnoreCase)), "comparison sides are immutable read-only snapshots with no native handles or edit target");
    }

    /// <summary>Checks snapshot isolation, stale writes and backups in a temporary directory.</summary>
    /// <param name="check">Shared assertion reporter.</param>
    private static void Snapshots(Action<bool, string> check)
    {
        var sampleSnapshot = new WorkspaceSnapshot("Desk", new[] { new WorkspaceSnapshotTab("Research", "https://example.org/research", true, false, "Study", "Research", 240) }, true, true, false, 320, 0.5, 0.4, false, true, false, true, true);
        check(WorkspaceSnapshots.Preview(sampleSnapshot, new WorkspaceSnapshotSelection(true, true, true)).Contains("Restore selection: tabs and groups; panel arrangement; presentation;"), "snapshot preview explains selected restore sections");
        var snapshotTabs = new[] { new WorkspaceSnapshotTab("Research", "https://example.org/research", true, false, "Study", "Research", 240), new WorkspaceSnapshotTab("Draft", "https://example.org/draft", false, false, "Study", "Draft", null) };
        var retainedTabs = snapshotTabs.Select(tab => new RetainedWorkspaceTab("configured", tab.Name, tab.Target, false, null, tab.Width) { Pinned = tab.Pinned, Hidden = tab.Hidden, Group = tab.Group, DisplayName = tab.DisplayName }).ToArray();
        var snapshot = WorkspaceSnapshots.Capture("Focus desk", retainedTabs, true, true, false, 320, new NotebookLayoutPreferences(320, 0.5, true) { SideBySide = false, DockLeft = false, HorizontalRatio = 0.4 }, false, true);
        check(snapshot.IsValid && new WorkspaceSnapshotSelection(true, true, true).Any && snapshot.Tabs.Length == 2 && WorkspaceSnapshots.MatchCount(snapshot, new[] { retainedTabs[0] }).Matched == 1 && WorkspaceSnapshots.MatchCount(snapshot, new[] { retainedTabs[0] }).Skipped == 1, "snapshot captures configured tabs and matches current task without launching them");
        var updatedSnapshots = WorkspaceSnapshots.Upsert(new[] { snapshot }, snapshot with { NotebookWidth = 360 });
        check(updatedSnapshots.Length == 1 && updatedSnapshots[0].NotebookWidth == 360 && WorkspaceSnapshots.Same(new[] { snapshot }, new[] { snapshot with { Name = "Focus desk" } }) && !WorkspaceSnapshots.Remove(updatedSnapshots, "Focus desk").Any(), "snapshot upsert replaces by name and delete removes only requested snapshot");
        check(!new WorkspaceSnapshot("", Array.Empty<WorkspaceSnapshotTab>(), true, true, false, 320, 0.5, 0.4, false, true, false, true, true).IsValid && !new WorkspaceSnapshotTab("", "https://example.org/", true, false, "", "", null).IsValid && !WorkspaceSnapshots.Valid(new[] { snapshot, null! }), "snapshot validation rejects empty names and null entries");
        string snapshotTemp = Path.Combine(Path.GetTempPath(), "laf-snapshots-" + Guid.NewGuid().ToString("N"));
        try
        {
            var snapshotStore = new FocusLocalStore(snapshotTemp);
            check(snapshotStore.LoadWorkspaceSnapshots("Private Task").Length == 0 && !Directory.Exists(snapshotTemp), "workspace snapshot store reads defaults without creating files");
            snapshotStore.SaveWorkspaceSnapshots("Private Task", Array.Empty<WorkspaceSnapshot>(), new[] { snapshot });
            var reloadedStore = new FocusLocalStore(snapshotTemp);
            var reloadedSnapshots = reloadedStore.LoadWorkspaceSnapshots("Private Task");
            check(reloadedSnapshots.Length == 1 && reloadedSnapshots[0].Name == "Focus desk" && reloadedSnapshots[0].Tabs.Length == 2 &&
                !reloadedSnapshots[0].Tabs.Any(tab => tab.GetType().GetProperties().Any(property => property.Name.Contains("Handle", StringComparison.OrdinalIgnoreCase) || property.Name.Contains("Process", StringComparison.OrdinalIgnoreCase))), "workspace snapshots round trip tab metadata without native handles or process IDs");
            reloadedStore.SaveWorkspaceSnapshots("Private Task", reloadedSnapshots, updatedSnapshots);
            bool snapshotStale = false;
            try { snapshotStore.SaveWorkspaceSnapshots("Private Task", Array.Empty<WorkspaceSnapshot>(), Array.Empty<WorkspaceSnapshot>()); }
            catch (IOException) { snapshotStale = true; }
            check(snapshotStale && Directory.EnumerateFiles(snapshotTemp, "workspace-snapshots-v1-*.json*").Any(path => path.EndsWith(".bak", StringComparison.Ordinal)) &&
                LocalDataSafety.TaskFileKinds.Contains("workspace-snapshots-v1"), "workspace snapshot store keeps backups, rejects stale writes and joins the backup allowlist");
        }
        finally
        {
            try { Directory.Delete(snapshotTemp, true); } catch (IOException) { }
        }
    }

    /// <summary>Checks exact section ranges across notebook pages and merged documents.</summary>
    /// <param name="check">Shared assertion reporter.</param>
    private static void Transfer(Action<bool, string> check)
    {
        var mergePages = new[] { new NotebookPage(Guid.NewGuid(), "One", "Alpha\r\nline"), new NotebookPage(Guid.NewGuid(), "Two", "Beta\n") };
        var mergeRequest = new NotebookMergeRequest(" Merged ", mergePages, true, true);
        check(NotebookPageMerge.Valid(mergeRequest, mergePages) && !NotebookPageMerge.Valid(mergeRequest with { Sources = new[] { mergePages[0], mergePages[0] } }, mergePages) && !NotebookPageMerge.Valid(mergeRequest with { Title = " " }, mergePages), "merged page validation requires a title and distinct sources");
        var mergedText = NotebookPageMerge.Build(mergePages, true, true);
        check(mergedText.Contains("## One\n\nAlpha\r\nline") && mergedText.Contains("\n\n---\n\n## Two\n\nBeta\n") && NotebookPageMerge.TitleExists(" one ", mergePages) &&
            NotebookPageMerge.CountLabel(mergePages).Contains("2 source page(s)") && NotebookPageMerge.CountLabel(new[] { mergePages[0] }).Contains("at least two"), "merged page preview preserves exact source and warns about duplicate titles");
        var mergedPage = NotebookPageMerge.CreatePage(mergeRequest, mergePages);
        check(mergedPage.Id != Guid.Empty && mergePages.All(page => page.Id != mergedPage.Id) && mergedPage.Title == "Merged" && mergedPage.Text == mergedText &&
            mergePages[0].Text == "Alpha\r\nline" && NotebookPageMerge.Build(mergePages, false, false) == "Alpha\r\nline\n\nBeta\n", "merged page creation uses fresh identity and leaves source pages unchanged");
        var extractSourceText = "# Overview\r\nIntro\r\n## Details\r\nA\r\n```md\r\n# not a heading\r\n```\r\n### Nested\r\nB\r\n## Tail\r\nC\r\n";
        var extractSource = new NotebookPage(Guid.NewGuid(), "Source", extractSourceText);
        var extractSections = NotebookSectionExtract.Sections(extractSource);
        check(extractSections.Length == 4 && extractSections.Select(section => section.Heading).SequenceEqual(new[] { "Overview", "Details", "Nested", "Tail" }) &&
            extractSections.Select(section => section.Level).SequenceEqual(new[] { 1, 2, 3, 2 }) &&
            extractSections[0].Markdown == extractSourceText && extractSections[1].StartLine == 2 && extractSections[1].EndLine == 9 &&
            extractSections[1].Markdown == "## Details\r\nA\r\n```md\r\n# not a heading\r\n```\r\n### Nested\r\nB\r\n" &&
            extractSections[2].Markdown == "### Nested\r\nB\r\n" && extractSections[3].Markdown == "## Tail\r\nC\r\n" &&
            NotebookSectionExtract.Sections("## Closed ##\r\n# C#\r\n").Select(section => section.Heading).SequenceEqual(new[] { "Closed", "C#" }) &&
            NotebookSectionExtract.Sections((string?)null).Length == 0 && NotebookSectionExtract.Summary("plain", Array.Empty<NotebookSection>()).Contains("No Markdown headings"),
            "heading section extraction preserves exact source, nested ranges, closing hashes and ignores fenced headings");
        var extractPage = NotebookSectionExtract.CreatePage(extractSource, extractSections[3], " Tail copy ", new[] { extractSource });
        check(extractPage.Id != Guid.Empty && extractPage.Id != extractSource.Id && extractPage.Title == "Tail copy" && extractPage.Text == "## Tail\r\nC\r\n" &&
            extractSource.Text == extractSourceText && NotebookSectionExtract.TitleExists(" tail copy ", new[] { extractPage }) &&
            NotebookSectionExtract.DefaultTitle(extractSections[3]) == "Tail" && NotebookSectionExtract.SelectedLabel(extractSections[3]).Contains("Level 2") &&
            NotebookSectionExtract.SelectedLabel(null).Contains("Select"), "extracted heading section creates a fresh page without changing source");
        bool staleSectionRejected = false;
        try { NotebookSectionExtract.CreatePage(extractSource with { Text = extractSourceText.Replace("C\r\n", "C changed\r\n") }, extractSections[3], "Tail", new[] { extractSource }); }
        catch (ArgumentException) { staleSectionRejected = true; }
        check(staleSectionRejected && NotebookSectionExtract.BelongsTo(extractSource, extractSections[2]) &&
            !NotebookSectionExtract.BelongsTo(extractSource, extractSections[3] with { Markdown = "## Tail\r\nchanged\r\n" }),
            "stale or altered heading sections are rejected");
        check(NotebookSectionExport.OutputText(extractSource, extractSections[3]) == "## Tail\r\nC\r\n" &&
            NotebookSectionExport.SuggestedFileName(extractSource, extractSections[3]) == "Source - Tail.md" &&
            NotebookSectionExport.SuggestedFileName(new NotebookPage(Guid.NewGuid(), "A:B/C", "## H?* \"x\""), new NotebookSection("H?* \"x\"", 2, 0, 1, "## H?* \"x\"\n")) == "A B C - H x.md" &&
            NotebookSectionExport.SuggestedFileName(new NotebookPage(Guid.Empty, "", " "), null) == "notebook-section.md" &&
            NotebookSectionExport.ValidFileName("Source - Tail.md") && !NotebookSectionExport.ValidFileName("A/B.md") &&
            !NotebookSectionExport.ValidFileName("A\\B.md") && !NotebookSectionExport.ValidFileName("A.txt") &&
            NotebookSectionExport.Summary(extractSource, extractSections[3]).Contains("Tail") &&
            NotebookSectionExport.Summary(extractSource, null).Contains("Select"),
            "heading section export validates exact output, safe filename suggestion and preview summary");
        bool staleExportRejected = false;
        try { NotebookSectionExport.OutputText(extractSource with { Text = extractSourceText.Replace("C\r\n", "C changed\r\n") }, extractSections[3]); }
        catch (ArgumentException) { staleExportRejected = true; }
        check(staleExportRejected, "heading section export rejects stale source text");
        var appendTarget = new NotebookPage(Guid.NewGuid(), "Target", "Lead\r\n");
        var appendedPage = NotebookSectionAppend.Append(extractSource, extractSections[3], appendTarget, true);
        check(appendedPage.Id == appendTarget.Id && appendedPage.Title == "Target" &&
            appendedPage.Text == "Lead\r\n\n\n---\n\n## Tail\r\nC\r\n" && appendTarget.Text == "Lead\r\n" &&
            extractSource.Text == extractSourceText &&
            NotebookSectionAppend.ResultText(appendTarget, extractSections[3], false) == "Lead\r\n\n\n## Tail\r\nC\r\n" &&
            NotebookSectionAppend.ResultText(new NotebookPage(Guid.NewGuid(), "Empty", ""), extractSections[3], true) == "## Tail\r\nC\r\n" &&
            NotebookSectionAppend.Summary(appendTarget, extractSections[3], true).Contains("Target") &&
            NotebookSectionAppend.Summary(appendTarget, extractSections[3], true).Contains("preserved") &&
            NotebookSectionAppend.Summary(null, null, true).Contains("Select"),
            "heading section append preserves target text and section source with an optional rule separator");
        bool staleAppendRejected = false, invalidAppendTargetRejected = false;
        try { NotebookSectionAppend.Append(extractSource with { Text = extractSourceText.Replace("C\r\n", "C changed\r\n") }, extractSections[3], appendTarget, true); }
        catch (ArgumentException) { staleAppendRejected = true; }
        try { NotebookSectionAppend.Append(extractSource, extractSections[3], new NotebookPage(Guid.Empty, "", "x"), true); }
        catch (ArgumentException) { invalidAppendTargetRejected = true; }
        check(staleAppendRejected && invalidAppendTargetRejected, "heading section append rejects stale source text and invalid targets");
        var insertTarget = new NotebookPage(Guid.NewGuid(), "Target", "# Lead\r\nOpen\r\n## Middle\r\nMid\r\n## End\r\nLast\r\n");
        var insertAnchors = NotebookSectionExtract.Sections(insertTarget);
        var insertedBefore = NotebookSectionInsert.Insert(extractSource, extractSections[3], insertTarget, insertAnchors[1], false, true);
        var insertedAfter = NotebookSectionInsert.Insert(extractSource, extractSections[3], insertTarget, insertAnchors[1], true, false);
        check(insertedBefore.Id == insertTarget.Id && insertedBefore.Title == "Target" &&
            insertTarget.Text == "# Lead\r\nOpen\r\n## Middle\r\nMid\r\n## End\r\nLast\r\n" && extractSource.Text == extractSourceText &&
            insertedBefore.Text == "# Lead\r\nOpen\r\n\n\n---\n\n## Tail\r\nC\r\n## Middle\r\nMid\r\n## End\r\nLast\r\n" &&
            insertedAfter.Text == "# Lead\r\nOpen\r\n## Middle\r\nMid\r\n\n\n## Tail\r\nC\r\n## End\r\nLast\r\n" &&
            NotebookSectionInsert.ResultText(insertTarget, extractSections[3], insertAnchors[0], false, false).StartsWith("## Tail\r\nC\r\n\n\n# Lead", StringComparison.Ordinal) &&
            NotebookSectionInsert.Summary(insertTarget, extractSections[3], insertAnchors[1], false, true).Contains("before") &&
            NotebookSectionInsert.Summary(insertTarget, extractSections[3], insertAnchors[1], true, false).Contains("after") &&
            NotebookSectionInsert.Summary(insertTarget, extractSections[3], insertAnchors[1], false, true).Contains("preserved") &&
            NotebookSectionInsert.Summary(null, null, null, true, true).Contains("Select"),
            "heading section insert places exact source before or after a target heading while preserving target text and section source");
        bool staleInsertSourceRejected = false, staleInsertAnchorRejected = false, invalidInsertTargetRejected = false;
        try { NotebookSectionInsert.Insert(extractSource with { Text = extractSourceText.Replace("C\r\n", "C changed\r\n") }, extractSections[3], insertTarget, insertAnchors[1], false, true); }
        catch (ArgumentException) { staleInsertSourceRejected = true; }
        try { NotebookSectionInsert.Insert(extractSource, extractSections[3], insertTarget with { Text = insertTarget.Text.Replace("Mid\r\n", "Mid changed\r\n") }, insertAnchors[1], false, true); }
        catch (ArgumentException) { staleInsertAnchorRejected = true; }
        try { NotebookSectionInsert.Insert(extractSource, extractSections[3], new NotebookPage(Guid.Empty, "", "x"), insertAnchors[0], true, true); }
        catch (ArgumentException) { invalidInsertTargetRejected = true; }
        check(staleInsertSourceRejected && staleInsertAnchorRejected && invalidInsertTargetRejected, "heading section insert rejects stale source text, stale target headings and invalid targets");
        var moveTarget = new NotebookPage(Guid.NewGuid(), "Target", "Lead\r\n");
        var movedSection = NotebookSectionMove.Move(extractSource, extractSections[3], moveTarget, true);
        var movedWithoutRule = NotebookSectionMove.Move(extractSource, extractSections[2], moveTarget, false);
        check(movedSection.Source.Id == extractSource.Id && movedSection.Source.Title == "Source" &&
            movedSection.Target.Id == moveTarget.Id && movedSection.Target.Title == "Target" && movedSection.Section == extractSections[3] &&
            moveTarget.Text == "Lead\r\n" && extractSource.Text == extractSourceText &&
            movedSection.Source.Text == "# Overview\r\nIntro\r\n## Details\r\nA\r\n```md\r\n# not a heading\r\n```\r\n### Nested\r\nB\r\n" &&
            movedSection.Target.Text == "Lead\r\n\n\n---\n\n## Tail\r\nC\r\n" &&
            movedWithoutRule.Source.Text == "# Overview\r\nIntro\r\n## Details\r\nA\r\n```md\r\n# not a heading\r\n```\r\n## Tail\r\nC\r\n" &&
            NotebookSectionMove.TargetText(new NotebookPage(Guid.NewGuid(), "Empty", ""), extractSections[3], true) == "## Tail\r\nC\r\n" &&
            NotebookSectionMove.Summary(extractSource, extractSections[3], moveTarget, true).Contains("Source") &&
            NotebookSectionMove.Summary(extractSource, extractSections[3], moveTarget, true).Contains("Target") &&
            NotebookSectionMove.Summary(extractSource, extractSections[3], moveTarget, true).Contains("preserved") &&
            NotebookSectionMove.Summary(null, null, null, true).Contains("Select"),
            "heading section move removes only the exact source section and appends it to a different target page");
        bool staleMoveSourceRejected = false, sameMovePageRejected = false, invalidMoveTargetRejected = false;
        try { NotebookSectionMove.Move(extractSource with { Text = extractSourceText.Replace("C\r\n", "C changed\r\n") }, extractSections[3], moveTarget, true); }
        catch (ArgumentException) { staleMoveSourceRejected = true; }
        try { NotebookSectionMove.Move(extractSource, extractSections[3], extractSource, true); }
        catch (ArgumentException) { sameMovePageRejected = true; }
        try { NotebookSectionMove.Move(extractSource, extractSections[3], new NotebookPage(Guid.Empty, "", "x"), true); }
        catch (ArgumentException) { invalidMoveTargetRejected = true; }
        check(staleMoveSourceRejected && sameMovePageRejected && invalidMoveTargetRejected, "heading section move rejects stale source text, the same page and invalid targets");
        const string swapTargetText = "# Lead\r\nOpen\r\n## Middle\r\nMid\r\n### Deep\r\nD\r\n## End\r\nLast\r\n";
        var swapTarget = new NotebookPage(Guid.NewGuid(), "Swap target", swapTargetText);
        var swapTargetSections = NotebookSectionExtract.Sections(swapTarget);
        var swappedSections = NotebookSectionSwap.Swap(extractSource, extractSections[3], swapTarget, swapTargetSections[1]);
        check(swappedSections.Source.Id == extractSource.Id && swappedSections.Source.Title == "Source" &&
            swappedSections.Target.Id == swapTarget.Id && swappedSections.Target.Title == "Swap target" &&
            swappedSections.SourceSection == extractSections[3] && swappedSections.TargetSection == swapTargetSections[1] &&
            swapTarget.Text == swapTargetText && extractSource.Text == extractSourceText &&
            swappedSections.Source.Text == "# Overview\r\nIntro\r\n## Details\r\nA\r\n```md\r\n# not a heading\r\n```\r\n### Nested\r\nB\r\n## Middle\r\nMid\r\n### Deep\r\nD\r\n" &&
            swappedSections.Target.Text == "# Lead\r\nOpen\r\n## Tail\r\nC\r\n## End\r\nLast\r\n" &&
            NotebookSectionSwap.Summary(extractSource, extractSections[3], swapTarget, swapTargetSections[1]).Contains("Swap") &&
            NotebookSectionSwap.Summary(extractSource, extractSections[3], swapTarget, swapTargetSections[1]).Contains("Source") &&
            NotebookSectionSwap.Summary(extractSource, extractSections[3], swapTarget, swapTargetSections[1]).Contains("Swap target") &&
            NotebookSectionSwap.Summary(extractSource, extractSections[3], swapTarget, swapTargetSections[1]).Contains("revision") &&
            NotebookSectionSwap.Summary(null, null, null, null).Contains("Select"),
            "heading section swap exchanges exact source and target sections while preserving all other characters");
        bool staleSwapSourceRejected = false, staleSwapTargetRejected = false, sameSwapPageRejected = false, invalidSwapTargetRejected = false;
        try { NotebookSectionSwap.Swap(extractSource with { Text = extractSourceText.Replace("C\r\n", "C changed\r\n") }, extractSections[3], swapTarget, swapTargetSections[1]); }
        catch (ArgumentException) { staleSwapSourceRejected = true; }
        try { NotebookSectionSwap.Swap(extractSource, extractSections[3], swapTarget with { Text = swapTargetText.Replace("Mid\r\n", "Mid changed\r\n") }, swapTargetSections[1]); }
        catch (ArgumentException) { staleSwapTargetRejected = true; }
        try { NotebookSectionSwap.Swap(extractSource, extractSections[3], extractSource, extractSections[0]); }
        catch (ArgumentException) { sameSwapPageRejected = true; }
        try { NotebookSectionSwap.Swap(extractSource, extractSections[3], swapTarget, null); }
        catch (ArgumentException) { invalidSwapTargetRejected = true; }
        check(staleSwapSourceRejected && staleSwapTargetRejected && sameSwapPageRejected && invalidSwapTargetRejected, "heading section swap rejects stale source text, stale target section, the same page and invalid targets");
    }

    /// <summary>Checks moving a subtree within its source page.</summary>
    /// <param name="check">Shared assertion reporter.</param>
    private static void Reorder(Action<bool, string> check)
    {
        const string reorderText = "# Alpha\r\nA\r\n## Sub\r\nS\r\n# Beta\r\nB\r\n# Gamma\r\nC\r\n";
        var reorderPage = new NotebookPage(Guid.NewGuid(), "Reorder page", reorderText);
        var reorderSections = NotebookSectionExtract.Sections(reorderPage);
        var gammaBeforeAlpha = NotebookSectionReorder.Reorder(reorderPage, reorderSections[3], reorderSections[0], false);
        var alphaAfterGamma = NotebookSectionReorder.Reorder(reorderPage, reorderSections[0], reorderSections[3], true);
        var betaBeforeSub = NotebookSectionReorder.Reorder(reorderPage, reorderSections[2], reorderSections[1], false);
        check(gammaBeforeAlpha.Page.Id == reorderPage.Id && gammaBeforeAlpha.Page.Title == "Reorder page" &&
            reorderPage.Text == reorderText && gammaBeforeAlpha.Section == reorderSections[3] &&
            gammaBeforeAlpha.Anchor == reorderSections[0] && !gammaBeforeAlpha.After &&
            gammaBeforeAlpha.Page.Text == "# Gamma\r\nC\r\n# Alpha\r\nA\r\n## Sub\r\nS\r\n# Beta\r\nB\r\n" &&
            alphaAfterGamma.Page.Text == "# Beta\r\nB\r\n# Gamma\r\nC\r\n# Alpha\r\nA\r\n## Sub\r\nS\r\n" &&
            betaBeforeSub.Page.Text == "# Alpha\r\nA\r\n# Beta\r\nB\r\n## Sub\r\nS\r\n# Gamma\r\nC\r\n" &&
            NotebookSectionReorder.Summary(reorderPage, reorderSections[3], reorderSections[0], false).Contains("Gamma") &&
            NotebookSectionReorder.Summary(reorderPage, reorderSections[3], reorderSections[0], false).Contains("Alpha") &&
            NotebookSectionReorder.Summary(reorderPage, reorderSections[3], reorderSections[0], false).Contains("revision") &&
            NotebookSectionReorder.Summary(null, null, null, true).Contains("Select"),
            "heading section reorder moves only the selected section before or after a disjoint anchor while preserving other text");
        bool noOpReorderRejected = false, nestedReorderRejected = false, sameReorderAnchorRejected = false, staleReorderRejected = false, staleReorderAnchorRejected = false;
        try { NotebookSectionReorder.Reorder(reorderPage, reorderSections[2], reorderSections[3], false); }
        catch (ArgumentException) { noOpReorderRejected = true; }
        try { NotebookSectionReorder.Reorder(reorderPage, reorderSections[0], reorderSections[1], true); }
        catch (ArgumentException) { nestedReorderRejected = true; }
        try { NotebookSectionReorder.Reorder(reorderPage, reorderSections[0], reorderSections[0], true); }
        catch (ArgumentException) { sameReorderAnchorRejected = true; }
        try { NotebookSectionReorder.Reorder(reorderPage with { Text = reorderText.Replace("C\r\n", "C changed\r\n") }, reorderSections[3], reorderSections[0], false); }
        catch (ArgumentException) { staleReorderRejected = true; }
        try { NotebookSectionReorder.Reorder(reorderPage, reorderSections[3], reorderSections[0] with { EndLine = 99 }, false); }
        catch (ArgumentException) { staleReorderAnchorRejected = true; }
        check(noOpReorderRejected && nestedReorderRejected && sameReorderAnchorRejected && staleReorderRejected && staleReorderAnchorRejected,
            "heading section reorder rejects no-op, nested, same-section, stale-text and stale-anchor requests");
    }

    /// <summary>Checks level changes, renames, duplication, shifts and deletion.</summary>
    /// <param name="check">Shared assertion reporter.</param>
    private static void Headings(Action<bool, string> check)
    {
        const string levelText = "# Alpha\r\nA\r\n## Sub\r\nS\r\n# Beta\r\nB\r\n";
        var levelPage = new NotebookPage(Guid.NewGuid(), "Level page", levelText);
        var levelSections = NotebookSectionExtract.Sections(levelPage);
        var subDemoted = NotebookSectionLevel.Change(levelPage, levelSections[1], 3);
        var betaDemoted = NotebookSectionLevel.Change(levelPage, levelSections[2], 2);
        check(subDemoted.Page.Id == levelPage.Id && subDemoted.Page.Title == "Level page" && levelPage.Text == levelText &&
            subDemoted.Section == levelSections[1] && subDemoted.Level == 3 &&
            subDemoted.Page.Text == "# Alpha\r\nA\r\n### Sub\r\nS\r\n# Beta\r\nB\r\n" &&
            betaDemoted.Page.Text == "# Alpha\r\nA\r\n## Sub\r\nS\r\n## Beta\r\nB\r\n" &&
            NotebookSectionLevel.ResultText(levelPage, levelSections[1], 2) == levelText &&
            NotebookSectionLevel.Summary(levelPage, levelSections[1], 3).Contains("level 2") &&
            NotebookSectionLevel.Summary(levelPage, levelSections[1], 3).Contains("level 3") &&
            NotebookSectionLevel.Summary(levelPage, levelSections[1], 3).Contains("revision") &&
            NotebookSectionLevel.Summary(null, null, 2).Contains("Select"),
            "heading level change edits only the selected heading marker while preserving other text");
        bool sameLevelRejected = false, invalidLevelRejected = false, highInvalidLevelRejected = false, staleLevelRejected = false, invalidLevelSectionRejected = false;
        try { NotebookSectionLevel.Change(levelPage, levelSections[1], 2); }
        catch (ArgumentException) { sameLevelRejected = true; }
        try { NotebookSectionLevel.Change(levelPage, levelSections[1], 0); }
        catch (ArgumentException) { invalidLevelRejected = true; }
        try { NotebookSectionLevel.Change(levelPage, levelSections[1], 7); }
        catch (ArgumentException) { highInvalidLevelRejected = true; }
        try { NotebookSectionLevel.Change(levelPage with { Text = levelText.Replace("S\r\n", "S changed\r\n") }, levelSections[1], 3); }
        catch (ArgumentException) { staleLevelRejected = true; }
        try { NotebookSectionLevel.Change(levelPage, null, 3); }
        catch (ArgumentException) { invalidLevelSectionRejected = true; }
        check(sameLevelRejected && invalidLevelRejected && highInvalidLevelRejected && staleLevelRejected && invalidLevelSectionRejected,
            "heading level change rejects no-op levels, out-of-range levels, stale text and missing sections");
        const string renameText = "# Alpha\r\nA\r\n## Sub\r\nS\r\n# Beta\r\nB\r\n";
        var renamePage = new NotebookPage(Guid.NewGuid(), "Rename page", renameText);
        var renameSections = NotebookSectionExtract.Sections(renamePage);
        var renamedSub = NotebookSectionRename.Rename(renamePage, renameSections[1], "  Renamed Sub  ");
        var renamedBeta = NotebookSectionRename.Rename(renamePage, renameSections[2], "Final");
        var styledRenamePage = new NotebookPage(Guid.NewGuid(), "Styled", "  ## Indented ##  \r\nbody\r\n");
        var styledRename = NotebookSectionRename.Rename(styledRenamePage, NotebookSectionExtract.Sections(styledRenamePage)[0], "Fresh");
        check(renamedSub.Page.Id == renamePage.Id && renamedSub.Page.Title == "Rename page" && renamePage.Text == renameText &&
            renamedSub.Section == renameSections[1] && renamedSub.Heading == "Renamed Sub" &&
            renamedSub.Page.Text == "# Alpha\r\nA\r\n## Renamed Sub\r\nS\r\n# Beta\r\nB\r\n" &&
            renamedBeta.Page.Text == "# Alpha\r\nA\r\n## Sub\r\nS\r\n# Final\r\nB\r\n" &&
            styledRename.Page.Text == "  ## Fresh ##  \r\nbody\r\n" &&
            NotebookSectionRename.ResultText(renamePage, renameSections[1], "Sub") == renameText &&
            NotebookSectionRename.Summary(renamePage, renameSections[1], "Renamed Sub").Contains("Sub") &&
            NotebookSectionRename.Summary(renamePage, renameSections[1], "Renamed Sub").Contains("Renamed Sub") &&
            NotebookSectionRename.Summary(renamePage, renameSections[1], "Renamed Sub").Contains("revision") &&
            NotebookSectionRename.Summary(null, null, "New").Contains("Select"),
            "heading rename edits only visible heading text while preserving level, indentation, closing hashes and other text");
        bool sameRenameRejected = false, emptyRenameRejected = false, newlineRenameRejected = false, closingHashRenameRejected = false, staleRenameRejected = false, nullRenameSectionRejected = false;
        try { NotebookSectionRename.Rename(renamePage, renameSections[1], "Sub"); }
        catch (ArgumentException) { sameRenameRejected = true; }
        try { NotebookSectionRename.Rename(renamePage, renameSections[1], "   "); }
        catch (ArgumentException) { emptyRenameRejected = true; }
        try { NotebookSectionRename.Rename(renamePage, renameSections[1], "A\nB"); }
        catch (ArgumentException) { newlineRenameRejected = true; }
        try { NotebookSectionRename.Rename(renamePage, renameSections[1], "Bad ##"); }
        catch (ArgumentException) { closingHashRenameRejected = true; }
        try { NotebookSectionRename.Rename(renamePage with { Text = renameText.Replace("S\r\n", "S changed\r\n") }, renameSections[1], "New"); }
        catch (ArgumentException) { staleRenameRejected = true; }
        try { NotebookSectionRename.Rename(renamePage, null, "New"); }
        catch (ArgumentException) { nullRenameSectionRejected = true; }
        check(sameRenameRejected && emptyRenameRejected && newlineRenameRejected && closingHashRenameRejected && staleRenameRejected && nullRenameSectionRejected,
            "heading rename rejects unchanged, blank, multiline, closing-hash, stale-text and missing-section requests");
        const string duplicateText = "# Alpha\r\nA\r\n## Sub\r\nS\r\n# Beta\r\nB\r\n";
        var duplicatePage = new NotebookPage(Guid.NewGuid(), "Duplicate page", duplicateText);
        var duplicateSections = NotebookSectionExtract.Sections(duplicatePage);
        var duplicatedSub = NotebookSectionDuplicate.Duplicate(duplicatePage, duplicateSections[1]);
        var duplicatedParent = NotebookSectionDuplicate.Duplicate(duplicatePage, duplicateSections[0]);
        var noNewlineDuplicatePage = new NotebookPage(Guid.NewGuid(), "Last section", "# Last\nBody");
        var eofDuplicate = NotebookSectionDuplicate.Duplicate(noNewlineDuplicatePage, NotebookSectionExtract.Sections(noNewlineDuplicatePage)[0]);
        check(duplicatedSub.Page.Id == duplicatePage.Id && duplicatedSub.Page.Title == "Duplicate page" && duplicatePage.Text == duplicateText &&
            duplicatedSub.Section == duplicateSections[1] && !duplicatedSub.AddedLineBreak &&
            duplicatedSub.Page.Text == "# Alpha\r\nA\r\n## Sub\r\nS\r\n## Sub\r\nS\r\n# Beta\r\nB\r\n" &&
            duplicatedParent.Page.Text == "# Alpha\r\nA\r\n## Sub\r\nS\r\n# Alpha\r\nA\r\n## Sub\r\nS\r\n# Beta\r\nB\r\n" &&
            eofDuplicate.AddedLineBreak && eofDuplicate.Page.Text == "# Last\nBody\n# Last\nBody" &&
            NotebookSectionDuplicate.ResultText(duplicatePage, duplicateSections[1]) == duplicatedSub.Page.Text &&
            NotebookSectionDuplicate.Summary(duplicatePage, duplicateSections[1]).Contains("Sub") &&
            NotebookSectionDuplicate.Summary(duplicatePage, duplicateSections[1]).Contains("revision") &&
            NotebookSectionDuplicate.Summary(null, null).Contains("Select"),
            "heading duplicate inserts one exact section copy directly after itself while preserving original and other text");
        bool staleDuplicateRejected = false, nullDuplicateRejected = false;
        try { NotebookSectionDuplicate.Duplicate(duplicatePage with { Text = duplicateText.Replace("S\r\n", "S changed\r\n") }, duplicateSections[1]); }
        catch (ArgumentException) { staleDuplicateRejected = true; }
        try { NotebookSectionDuplicate.Duplicate(duplicatePage, null); }
        catch (ArgumentException) { nullDuplicateRejected = true; }
        check(staleDuplicateRejected && nullDuplicateRejected,
            "heading duplicate rejects stale-text and missing-section requests");
        const string sectionShiftText = "# Alpha\r\nA\r\n## Sub\r\nS\r\n### Deep ##\r\nD\r\n# Beta\r\nB\r\n";
        var sectionShiftPage = new NotebookPage(Guid.NewGuid(), "Shift page", sectionShiftText);
        var sectionShiftSections = NotebookSectionExtract.Sections(sectionShiftPage);
        var shiftedSub = NotebookSectionShift.Shift(sectionShiftPage, sectionShiftSections[1], -1);
        var shiftedParent = NotebookSectionShift.Shift(sectionShiftPage, sectionShiftSections[0], 1);
        var styledShiftPage = new NotebookPage(Guid.NewGuid(), "Styled shift", "  ## Tail ##\r\nBody\r\n### Child\t###\r\nchild\r\n");
        var styledShift = NotebookSectionShift.Shift(styledShiftPage, NotebookSectionExtract.Sections(styledShiftPage)[0], 1);
        var fencedShiftPage = new NotebookPage(Guid.NewGuid(), "Fenced shift", "# Top\n```\n# Not heading\n```\n## Real\nBody\n");
        var fencedShift = NotebookSectionShift.Shift(fencedShiftPage, NotebookSectionExtract.Sections(fencedShiftPage)[0], 1);
        check(shiftedSub.Page.Id == sectionShiftPage.Id && shiftedSub.Page.Title == "Shift page" && sectionShiftPage.Text == sectionShiftText &&
            shiftedSub.Section == sectionShiftSections[1] && shiftedSub.Delta == -1 && shiftedSub.HeadingCount == 2 &&
            shiftedSub.Page.Text == "# Alpha\r\nA\r\n# Sub\r\nS\r\n## Deep ##\r\nD\r\n# Beta\r\nB\r\n" &&
            shiftedParent.Delta == 1 && shiftedParent.HeadingCount == 3 &&
            shiftedParent.Page.Text == "## Alpha\r\nA\r\n### Sub\r\nS\r\n#### Deep ##\r\nD\r\n# Beta\r\nB\r\n" &&
            styledShift.Page.Text == "  ### Tail ##\r\nBody\r\n#### Child\t###\r\nchild\r\n" &&
            fencedShift.Page.Text == "## Top\n```\n# Not heading\n```\n### Real\nBody\n" &&
            NotebookSectionShift.ResultText(sectionShiftPage, sectionShiftSections[1], -1) == shiftedSub.Page.Text &&
            NotebookSectionShift.Summary(sectionShiftPage, sectionShiftSections[1], -1).Contains("Promote") &&
            NotebookSectionShift.Summary(sectionShiftPage, sectionShiftSections[1], -1).Contains("nested") &&
            NotebookSectionShift.Summary(sectionShiftPage, sectionShiftSections[1], -1).Contains("revision") &&
            NotebookSectionShift.Summary(null, null, -1).Contains("Select"),
            "heading shift promotes or demotes a subtree together while preserving body, indentation, spacing, closing hashes and other text");
        bool shiftZeroRejected = false, shiftRangeRejected = false, shiftNegativeRangeRejected = false, shiftPromoteRootRejected = false, shiftDemoteSixRejected = false, shiftStaleRejected = false, shiftNullRejected = false;
        try { NotebookSectionShift.Shift(sectionShiftPage, sectionShiftSections[1], 0); }
        catch (ArgumentException) { shiftZeroRejected = true; }
        try { NotebookSectionShift.Shift(sectionShiftPage, sectionShiftSections[1], 2); }
        catch (ArgumentException) { shiftRangeRejected = true; }
        try { NotebookSectionShift.Shift(sectionShiftPage, sectionShiftSections[1], -2); }
        catch (ArgumentException) { shiftNegativeRangeRejected = true; }
        try { NotebookSectionShift.Shift(sectionShiftPage, sectionShiftSections[0], -1); }
        catch (ArgumentException) { shiftPromoteRootRejected = true; }
        var sixShiftPage = new NotebookPage(Guid.NewGuid(), "Six shift", "# Root\n###### Deep\n");
        try { NotebookSectionShift.Shift(sixShiftPage, NotebookSectionExtract.Sections(sixShiftPage)[0], 1); }
        catch (ArgumentException) { shiftDemoteSixRejected = true; }
        try { NotebookSectionShift.Shift(sectionShiftPage with { Text = sectionShiftText.Replace("S\r\n", "S changed\r\n") }, sectionShiftSections[1], 1); }
        catch (ArgumentException) { shiftStaleRejected = true; }
        try { NotebookSectionShift.Shift(sectionShiftPage, null, 1); }
        catch (ArgumentException) { shiftNullRejected = true; }
        check(shiftZeroRejected && shiftRangeRejected && shiftNegativeRangeRejected && shiftPromoteRootRejected && shiftDemoteSixRejected && shiftStaleRejected && shiftNullRejected,
            "heading shift rejects zero or multi-level shifts, level underflow/overflow, stale text and missing sections");
        const string sectionDeleteText = "# Alpha\r\nA\r\n## Sub\r\nS\r\n### Deep ##\r\nD\r\n# Beta\r\nB\r\n";
        var sectionDeletePage = new NotebookPage(Guid.NewGuid(), "Delete page", sectionDeleteText);
        var sectionDeleteSections = NotebookSectionExtract.Sections(sectionDeletePage);
        var deletedSub = NotebookSectionDelete.Delete(sectionDeletePage, sectionDeleteSections[1]);
        var deletedDeep = NotebookSectionDelete.Delete(sectionDeletePage, sectionDeleteSections[2]);
        var deletedAlpha = NotebookSectionDelete.Delete(sectionDeletePage, sectionDeleteSections[0]);
        var deletedBeta = NotebookSectionDelete.Delete(sectionDeletePage, sectionDeleteSections[3]);
        var onlyDeletePage = new NotebookPage(Guid.NewGuid(), "Only delete", "  ## Tail ##\r\nBody\r\n");
        var deletedOnly = NotebookSectionDelete.Delete(onlyDeletePage, NotebookSectionExtract.Sections(onlyDeletePage)[0]);
        var fencedDeletePage = new NotebookPage(Guid.NewGuid(), "Fenced delete", "# Top\n```\n# Not heading\n```\n## Real\nBody\n");
        var fencedDeleteSections = NotebookSectionExtract.Sections(fencedDeletePage);
        check(deletedSub.Page.Id == sectionDeletePage.Id && deletedSub.Page.Title == "Delete page" && sectionDeletePage.Text == sectionDeleteText &&
            deletedSub.Section == sectionDeleteSections[1] && deletedSub.RemovedHeadings == 2 &&
            deletedSub.Page.Text == "# Alpha\r\nA\r\n# Beta\r\nB\r\n" &&
            deletedDeep.RemovedHeadings == 1 && deletedDeep.Page.Text == "# Alpha\r\nA\r\n## Sub\r\nS\r\n# Beta\r\nB\r\n" &&
            deletedAlpha.RemovedHeadings == 3 && deletedAlpha.Page.Text == "# Beta\r\nB\r\n" &&
            deletedBeta.RemovedHeadings == 1 && deletedBeta.Page.Text == "# Alpha\r\nA\r\n## Sub\r\nS\r\n### Deep ##\r\nD\r\n" &&
            deletedOnly.RemovedHeadings == 1 && deletedOnly.Page.Text == "" &&
            fencedDeleteSections.Length == 2 && NotebookSectionDelete.Delete(fencedDeletePage, fencedDeleteSections[0]).Page.Text == "" &&
            NotebookSectionDelete.ResultText(sectionDeletePage, sectionDeleteSections[1]) == deletedSub.Page.Text &&
            NotebookSectionDelete.Summary(sectionDeletePage, sectionDeleteSections[1]).Contains("Delete") &&
            NotebookSectionDelete.Summary(sectionDeletePage, sectionDeleteSections[1]).Contains("nested") &&
            NotebookSectionDelete.Summary(sectionDeletePage, sectionDeleteSections[1]).Contains("revision") &&
            NotebookSectionDelete.Summary(null, null).Contains("Select"),
            "heading delete removes one exact subtree while preserving every other character, supports empty pages and ignores fenced headings");
        bool deleteNullRejected = false, deleteStaleRejected = false, deleteStaleSectionRejected = false, deleteInvalidPageRejected = false;
        try { NotebookSectionDelete.Delete(sectionDeletePage, null); }
        catch (ArgumentException) { deleteNullRejected = true; }
        try { NotebookSectionDelete.Delete(sectionDeletePage with { Text = sectionDeleteText.Replace("S\r\n", "S changed\r\n") }, sectionDeleteSections[1]); }
        catch (ArgumentException) { deleteStaleRejected = true; }
        try { NotebookSectionDelete.Delete(sectionDeletePage, sectionDeleteSections[1] with { EndLine = 99 }); }
        catch (ArgumentException) { deleteStaleSectionRejected = true; }
        try { NotebookSectionDelete.Delete(sectionDeletePage with { Title = "" }, sectionDeleteSections[1]); }
        catch (ArgumentException) { deleteInvalidPageRejected = true; }
        check(deleteNullRejected && deleteStaleRejected && deleteStaleSectionRejected && deleteInvalidPageRejected,
            "heading delete rejects missing sections, stale text, stale ranges and invalid pages");
    }
}
