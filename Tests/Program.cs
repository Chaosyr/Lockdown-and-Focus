using Lockdown_and_Focus;
using System.IO.Compression;
using System.Text;

static void Check(bool condition, string name)
{
    if (!condition)
        throw new InvalidOperationException("Failed: " + name);
    Console.WriteLine("PASS: " + name);
}

var pageChanges = NotebookDifference.Compare("A\r\nkeep\nold", "A\nkeep\nnew\r");
Check(pageChanges.Length == 2 && pageChanges[0].Removed.Single() == "A\r\n" &&
    pageChanges[0].Added.Single() == "A\n" && pageChanges[1].BeforeLine == 3 &&
    pageChanges[1].Added.Single() == "new\r", "comparison preserves mixed endings and separate edits");
Check(NotebookDifference.Compare("x", "x").Length == 0 &&
    NotebookDifference.Compare("", "🐦‍⬛").Single().Added.Single() == "🐦‍⬛" &&
    NotebookDifference.Compare("x\nx\n", "x\n").Single().BeforeLine == 2, "empty, repeated and joined source");
Check(UnicodeCharacterCatalog.MatchesSequence("🐦‍⬛", 2) && UnicodeCharacterCatalog.MatchesSequence("👍🏽", 3) &&
    UnicodeCharacterCatalog.MatchesSequence("🇨🇦", 5) && !UnicodeCharacterCatalog.MatchesSequence("❤️", 1) &&
    UnicodeCharacterCatalog.MatchesSequence("❤️", 4) && UnicodeCharacterCatalog.MatchesSequence("<3", 6),
    "sequence filters preserve whole values");
Check(UnicodeCharacterCatalog.Representations("😀").Select(row => row.Text)
    .SequenceEqual(new[] { "U+1F600", "&#x1F600;", "\\uD83D\\uDE00", "F09F9880" }), "explicit Unicode copy formats");

const string reviewDraft = "# Heading\r\nTODO: [ref]\r\n## heading\r\nTODOS\r\n[?]\r\n~~~\r\n# Heading\r\n~~~";
var reviewRows = NotebookReview.Scan(reviewDraft, true, true, true);
Check(reviewRows.Length == 4 && reviewRows.Select(row => reviewDraft.Substring(row.Offset, row.Length))
    .SequenceEqual(new[] { "TODO", "[ref]", "## heading", "[?]" }), "review ordered source spans and fenced headings");
Check(NotebookReview.Scan(reviewDraft, false, false, false).Length == 0 &&
    NotebookReview.Scan(reviewDraft, true, false, false).Length == 1 &&
    NotebookReview.Scan(reviewDraft, false, true, false).Length == 2 &&
    NotebookReview.Scan(reviewDraft, false, false, true).Single().Label.StartsWith("Line 3", StringComparison.Ordinal),
    "independent review checks and line numbering");
Check(NotebookReview.Scan("🐦‍⬛\r[citation needed]\n{{cite}}", false, true, true).Last().Label.StartsWith("Line 3", StringComparison.Ordinal),
    "mixed newlines and multi-scalar source");

var unicodeRows = UnicodeCharacterCatalog.Entries;
var unicodeValues = unicodeRows.Select(row => row.Value).ToHashSet(StringComparer.Ordinal);
Check(unicodeValues.Count == 12498 && unicodeRows.Count == unicodeValues.Count &&
    unicodeRows.Count(row => row.Group == "Emoji") == 3972 &&
    unicodeRows.Count(row => row.Group == "Symbols") == 8418 &&
    unicodeRows.Count(row => row.Group == "Kaomoji") == 108, "embedded catalogue coverage and ordinal identities");
Check(new[] { "🏳️‍🌈", "🐦‍⬛", "🇨🇦", "1️⃣", "👍🏾", "🫱🏽‍🫲🏻", "∑" }.All(unicodeValues.Contains) &&
    unicodeRows.Any(row => row.Value == "😀" && row.SearchText.Contains("U+1F600")), "exact sequences and code point search");
foreach (string badRow in new[] { "D800", "110000", "XYZ" })
{
    try
    {
        UnicodeCharacterCatalog.Parse(new System.IO.StringReader($"# Unicode character catalogue 18.0\n{badRow}\tSymbols\tMath\tBad\tassigned"));
        Check(false, "invalid scalar rejected");
    }
    catch (System.IO.InvalidDataException error)
    {
        Check(error.Message.Contains("scalar"), "invalid scalar rejected before count check");
    }
}

var unrestrictedPlan = new string('x', 20000);
var unrestrictedSteps = FocusCompanion.ParseSteps(string.Join("\n", Enumerable.Range(0, 501).Select(index => $"Step {index}")));
Check(FocusCompanion.ValidSessionPlan(unrestrictedPlan, unrestrictedPlan) &&
    !FocusCompanion.ValidSessionPlan("", unrestrictedPlan) &&
    unrestrictedSteps.Length == 501 && unrestrictedSteps[^1].Text == "Step 500", "long session plans and complete checklist parsing");
Check(new FocusTaskCheckpoint(FocusProgress.Empty, unrestrictedSteps, "") { DefinitionOfDone = unrestrictedPlan }.IsValid &&
    new FocusPreset(unrestrictedPlan, 0, 0, 0, 5).IsValid, "long checkpoint and preset validation");
Check(new RetainedWorkspaceTab("web", unrestrictedPlan, "https://example.com/", true) { DisplayName = unrestrictedPlan }.IsValid, "long retained tab names");
Check(FocusDashboardTools.Matches(2, 2, 1, true, true, false, true, false, "Web popup") &&
    !FocusDashboardTools.Matches(2, 1, 1, true, true, false, true, false, "Web popup") &&
    !FocusDashboardTools.Matches(2, 2, 2, true, true, false, true, false, "Web popup"), "dashboard independent resource filters");
Check(FocusDashboardTools.Matches(6, 0, 2, true, false, false, false, true, "Document window") &&
    !FocusDashboardTools.Matches(6, 0, 2, true, false, false, false, false, "Application") &&
    FocusDashboardTools.Matches(3, 1, 2, false, false, false, false, false, "Application"), "dashboard current and unopened resource filters");
Check(FocusDashboardTools.TryBlock("  Read  ", "25", out var plannedBlock) && plannedBlock == new FocusBlock("Read", 25) &&
    !FocusDashboardTools.TryBlock("", "25", out _) && !FocusDashboardTools.TryBlock("Read", "0", out _) &&
    !FocusDashboardTools.TryBlock("Read", "1441", out _), "focus block validation and trimming");
Check(FocusDashboardTools.UnitsPerHour(10, 30) == 20m && FocusDashboardTools.MinutesPerUnit(10, 30) == 3m &&
    FocusDashboardTools.UnitsPerHour(0, 30) is null && FocusDashboardTools.MinutesPerUnit(10, 0) is null &&
    FocusDashboardTools.UnitsPerHour(10, 1441) is null, "pace estimates and invalid input");
Check(FocusDashboardTools.AppendCheckpoint("old", "new") == "old" + Environment.NewLine + Environment.NewLine + "new" &&
    FocusDashboardTools.AppendCheckpoint("old", " ") == "old" && FocusDashboardTools.AppendCheckpoint("", " new ") == "new",
    "checkpoint preserves existing notes");
Check(NotebookLayoutMath.VerticalBoundaryTarget(0, 4, 50, false) == 0 &&
    NotebookLayoutMath.VerticalBoundaryTarget(3, 4, 50, true) == 50 &&
    NotebookLayoutMath.VerticalBoundaryTarget(0, 4, 50, true) is null &&
    NotebookLayoutMath.VerticalBoundaryTarget(3, 4, 50, false) is null &&
    NotebookLayoutMath.VerticalBoundaryTarget(2, 4, 50, true) is null, "notebook visual-line boundary navigation");
Check(NotebookLayoutMath.VerticalBoundaryTarget(0, 1, 9, false) == 0 &&
    NotebookLayoutMath.VerticalBoundaryTarget(0, 1, 9, true) == 9 &&
    NotebookLayoutMath.VerticalBoundaryTarget(0, 1, 0, true) == 0 &&
    NotebookLayoutMath.VerticalBoundaryTarget(-1, 4, 50, false) is null &&
    NotebookLayoutMath.VerticalBoundaryTarget(0, 0, 0, true) is null &&
    NotebookLayoutMath.VerticalBoundaryTarget(4, 4, 50, true) is null, "notebook single-line empty and unavailable layout navigation");
Check(NotebookLayoutMath.ScrollFraction(120, 400) == .3 &&
    NotebookLayoutMath.ScrollOffset(.3, 1000) == 300 &&
    NotebookLayoutMath.ScrollFraction(5, 0) == 0 &&
    NotebookLayoutMath.RevealOffset(200, 900, 30, 45, 0, 100) == 200 &&
    NotebookLayoutMath.RevealOffset(200, 900, -10, 5, 0, 100) == 190 &&
    NotebookLayoutMath.RevealOffset(200, 900, 95, 110, 0, 100) == 210 &&
    NotebookLayoutMath.RevealOffset(5, 900, -10, 5, 0, 100) == 0, "notebook viewport mapping and minimal caret reveal");
Check(NotebookLayoutMath.ContainsLiteralRange(10, 8, 10, 8) &&
    NotebookLayoutMath.ContainsLiteralRange(10, 8, 12, 3) &&
    !NotebookLayoutMath.ContainsLiteralRange(10, 8, 9, 2) &&
    !NotebookLayoutMath.ContainsLiteralRange(10, 8, 17, 2) &&
    !NotebookLayoutMath.ContainsLiteralRange(10, 8, 18, 0) &&
    !NotebookLayoutMath.ContainsLiteralRange(10, 8, int.MaxValue, int.MaxValue),
    "rendered spelling only corrects verified literal ranges");
Check(NotebookLayoutMath.NeedsMarkerCaretCue("* ", 2) &&
    NotebookLayoutMath.NeedsMarkerCaretCue("\\* ", 3) &&
    NotebookLayoutMath.NeedsMarkerCaretCue("first\r\n  * \r\nnext", 11) &&
    NotebookLayoutMath.NeedsMarkerCaretCue("- ", 2) && NotebookLayoutMath.NeedsMarkerCaretCue("+ ", 2) &&
    !NotebookLayoutMath.NeedsMarkerCaretCue("*", 1) &&
    !NotebookLayoutMath.NeedsMarkerCaretCue("*  ", 3) &&
    !NotebookLayoutMath.NeedsMarkerCaretCue("*  ", 2) &&
    !NotebookLayoutMath.NeedsMarkerCaretCue("* text", 2) &&
    !NotebookLayoutMath.NeedsMarkerCaretCue("word * ", 7) &&
    !NotebookLayoutMath.NeedsMarkerCaretCue("", 1),
    "marker-only single-space caret fallback boundaries");
Check(NotebookLayoutMath.DragWidth(340, 900, 800, 1600) == 440, "notebook drag left widens");
Check(NotebookLayoutMath.DragWidth(340, 900, 960, 1600) == 280, "notebook drag right narrows");
Check(NotebookLayoutMath.DragWidth(340, 900, 0, 1000) == 520 &&
    NotebookLayoutMath.DragWidth(340, 900, 1500, 1000) == 220, "notebook drag clamps at both bounds");
Check(NotebookLayoutMath.DragWidth(340, 900, 900, 1600) == 340 &&
    NotebookLayoutMath.Clamp(500, 640) == 640 * 0.52 &&
    NotebookLayoutMath.Clamp(500, 1600) == 500, "notebook no movement and responsive width bounds");
string minimapSource = "# First\r\n\r\n- item\r\n> quote\r\n\x60\x60\x60\r\n# code\r\n\x60\x60\x60\r\n---\r\n## Second";
var minimapRows = NotebookMinimap.Rows(minimapSource);
Check(NotebookMinimap.LineCount(minimapSource) == 9 && minimapRows.Length == 9 &&
    minimapRows[0] is { Line: 0, Kind: NotebookMinimapLineKind.Heading, HeadingLevel: 1 } &&
    minimapRows[1].Kind == NotebookMinimapLineKind.Blank &&
    minimapRows[2].Kind == NotebookMinimapLineKind.List &&
    minimapRows[3].Kind == NotebookMinimapLineKind.Quote &&
    minimapRows[4].Kind == NotebookMinimapLineKind.Code &&
    minimapRows[5].Kind == NotebookMinimapLineKind.Code &&
    minimapRows[6].Kind == NotebookMinimapLineKind.Code &&
    minimapRows[7].Kind == NotebookMinimapLineKind.Rule &&
    minimapRows[8] is { Kind: NotebookMinimapLineKind.Heading, HeadingLevel: 2 },
    "minimap classifies headings, blanks, lists, quotes, fences and rules with CRLF");
Check(NotebookMinimap.Rows("").Length == 0 && NotebookMinimap.LineCount("") == 0 &&
    NotebookMinimap.LineCount("a\r\nb\rc\n") == 4, "minimap handles empty and mixed line endings");
var longMinimapSource = string.Join("\n", Enumerable.Range(0, 20).Select(index => index % 5 == 0 ? $"# H{index}" : $"line {index}"));
var sampledMinimap = NotebookMinimap.Rows(longMinimapSource, 8);
Check(sampledMinimap.Length == 8 && sampledMinimap.Count(row => row.Kind == NotebookMinimapLineKind.Heading) == 4 &&
    sampledMinimap.Zip(sampledMinimap.Skip(1), (first, second) => first.Line < second.Line).All(ordered => ordered),
    "minimap sampling keeps headings and preserves order");
var mapStart = NotebookMinimap.Viewport(0, 900, 100, 200);
var mapEnd = NotebookMinimap.Viewport(900, 900, 100, 200);
Check(Math.Abs(mapStart.Top) < 0.000001 && Math.Abs(mapStart.Height - 20) < 0.000001 &&
    Math.Abs(mapEnd.Top - 180) < 0.000001 && Math.Abs(mapEnd.Height - 20) < 0.000001 &&
    NotebookMinimap.Viewport(0, 0, 100, 200) == new NotebookMinimapViewport(0, 200) &&
    NotebookMinimap.Viewport(0, 900, 100, 0) == new NotebookMinimapViewport(0, 0),
    "minimap viewport marker tracks start, end and non-scrollable geometry");
Check(NotebookMinimap.OffsetForPosition(0, 200, 900, 100) == 0 &&
    NotebookMinimap.OffsetForPosition(100, 200, 900, 100) == 450 &&
    NotebookMinimap.OffsetForPosition(200, 200, 900, 100) == 900 &&
    NotebookMinimap.OffsetForPosition(50, 0, 900, 100) == 0,
    "minimap pointer mapping centers and clamps the viewport");
Check(NotebookMinimap.StepOffset(100, 900, 100, 1, false) == 124 &&
    NotebookMinimap.StepOffset(100, 900, 100, 1, true) == 180 &&
    NotebookMinimap.StepOffset(10, 900, 100, -1, true) == 0 &&
    NotebookMinimap.StepOffset(100, 0, 100, 1, false) == 0,
    "minimap keyboard steps stay bounded");
Check(NotebookMinimap.NextHeading(outline, 0)?.Line == 6 && NotebookMinimap.NextHeading(outline, 6)?.Line == 0 &&
    NotebookMinimap.NextHeading(Array.Empty<NotebookMarkdownParser.OutlineHeading>(), 0) is null,
    "minimap heading navigation wraps and handles no headings");
Check(NotebookMinimap.LineForOffset(minimapSource, 0) == 0 &&
    NotebookMinimap.LineForOffset(minimapSource, minimapSource.IndexOf("- item", StringComparison.Ordinal)) == 2 &&
    NotebookMinimap.LineForOffset(minimapSource, minimapSource.IndexOf("## Second", StringComparison.Ordinal)) == 8 &&
    NotebookMinimap.SearchLines(minimapSource, "code").SequenceEqual(new[] { 5 }) &&
    NotebookMinimap.SearchLines(minimapSource, "\x60\x60\x60").SequenceEqual(new[] { 4, 6 }) &&
    NotebookMinimap.SearchLines(minimapSource, "").Length == 0,
    "minimap maps search hits to ordered logical lines");
var minimapBookmarkLines = NotebookMinimap.BookmarkLines(minimapSource, new[]
{
    new NotebookBookmark(Guid.Empty, "First", "# First", 0),
    new NotebookBookmark(Guid.Empty, "Missing", "not present", 0),
    new NotebookBookmark(Guid.NewGuid(), "Other page", "## Second", 0)
}, Guid.Empty);
Check(minimapBookmarkLines.SequenceEqual(new[] { 0 }) &&
    NotebookMinimap.IndexForLine(minimapRows, 8) == 8 &&
    NotebookMinimap.IndexForLine(sampledMinimap, 18) is >= 0 and < 8 &&
    NotebookMinimap.IndexForLine(Array.Empty<NotebookMinimapRow>(), 0) == -1,
    "minimap bookmark markers use exact page anchors and nearest sampled rows");

Check(FocusMilestones.HighestNewQuarter(2, 5, 10) == 50 &&
    FocusMilestones.HighestNewQuarter(5, 4, 10) == 0 &&
    FocusMilestones.HighestNewQuarter(8, 12, 10) == 100, "milestone crossing and correction");
var milestoneProgress = new FocusProgress("pages", 10, 4, "", 0);
var milestoneState = new FocusMilestones();
milestoneState.Reset(milestoneProgress, FocusCompanion.Empty);
Check(milestoneState.Summary(milestoneProgress, FocusCompanion.Empty) == "" &&
    milestoneState.Summary(milestoneProgress with { Completed = 5 }, FocusCompanion.Empty).Contains("50%"),
    "milestones exclude inherited progress");
milestoneState.Reconcile(milestoneProgress with { Target = 5 }, FocusCompanion.Empty);
Check(milestoneState.Summary(milestoneProgress with { Target = 5 }, FocusCompanion.Empty) == "", "changed goal does not award inherited milestone");
Check(NotebookMarkup.Distraction("  Check news\r\n later ") == "- [ ] Later: Check news later", "distraction parking format");
Check(NotebookMarkup.AppendDraft("first  ", "  second  ") == "first  " + Environment.NewLine + Environment.NewLine + "  second  " &&
    NotebookMarkup.AppendDraft("existing", "  ") == "existing" &&
    NotebookMarkup.DistractionMarkdown("**Check news**") == "- [ ] Later: **Check news**" &&
    NotebookMarkup.DistractionMarkdown("first\n\n- second  ") == "- [ ] Later:" + Environment.NewLine + Environment.NewLine +
        "  first" + Environment.NewLine + "  " + Environment.NewLine + "  - second  ", "Markdown capture retains meaningful whitespace and multiline structure");
var outline = NotebookMarkdownParser.Outline("# First\r\n\r\n\x60\x60\x60\r\n# Not heading\r\n\x60\x60\x60\r\n\r\nSecond\r\n------");
Check(outline.Length == 2 && outline[0].Line == 0 && outline[1].Line == 6 && outline[1].Level == 2 &&
    outline[0].Text == "First" && outline[1].Text == "Second", "outline includes setext, readable labels and excludes fenced code");
var richOutline = NotebookMarkdownParser.Outline("# **Chapter** [Five](https://example.org) \x60Code\x60 &amp; text\r\n## Second\r\n> # Quoted");
Check(richOutline.Length == 2 && richOutline[0].Text == "Chapter Five Code & text" &&
    NotebookMarkdownParser.FilterOutline(richOutline, "chapter five").Length == 1 &&
    NotebookMarkdownParser.FilterOutline(richOutline, "h2 second").Length == 1 &&
    NotebookMarkdownParser.FilterOutline(richOutline, "missing").Length == 0 &&
    NotebookMarkdownParser.OutlineLineOffset("a\r\nb\rc\n", 2) == 5 &&
    NotebookMarkdownParser.OutlineLineOffset("a\r\nb\rc\n", 3) == 7, "outline readable inline labels, filtering and original line offsets");
string structureSource = "# Chapter\r\n\r\n- one\r\n- two\r\n\r\n| A | B |\r\n| --- | --- |\r\n| 1 | 2 |\r\n\r\nText[^1].\r\n\r\n[^1]: Note\r\n\r\n\x60\x60\x60csharp\r\nvar x = 1;\r\n\x60\x60\x60\r\n";
var structureRoots = NotebookStructure.Parse(structureSource);
var structureFlat = NotebookStructure.Flatten(structureRoots);
Check(structureRoots.Length == 1 && structureRoots[0].Kind == NotebookStructureKind.Heading && structureRoots[0].Level == 1 &&
    structureRoots[0].Children.Any(node => node.Kind == NotebookStructureKind.List) &&
    structureRoots[0].Children.Any(node => node.Kind == NotebookStructureKind.Table) &&
    structureRoots[0].Children.Any(node => node.Kind == NotebookStructureKind.Footnote) &&
    structureRoots[0].Children.Any(node => node.Kind == NotebookStructureKind.FencedBlock) &&
    structureFlat.All(node => node.Start >= 0 && node.Length > 0 && node.Start + node.Length <= structureSource.Length) &&
    structureSource.Substring(structureFlat.Single(node => node.Kind == NotebookStructureKind.Table).Start,
        structureFlat.Single(node => node.Kind == NotebookStructureKind.Table).Length).Contains("| --- | --- |", StringComparison.Ordinal) &&
    structureSource.Substring(structureFlat.Single(node => node.Kind == NotebookStructureKind.FencedBlock).Start,
        structureFlat.Single(node => node.Kind == NotebookStructureKind.FencedBlock).Length).EndsWith("\x60\x60\x60\r\n", StringComparison.Ordinal),
    "structure inspector reports parser-derived heading, list, table, footnote and fenced block spans");
string foldSource = "# One\r\nbody line\r\nsecond line\r\n## Two\r\nkept\r\n\x60\x60\x60js\r\nlet a = 1;\r\n\x60\x60\x60\r\n";
var foldRegions = NotebookStructure.FoldRegions(foldSource);
var headingFold = foldRegions.Single(region => region.Kind == NotebookStructureKind.Heading && region.Label.Contains("One", StringComparison.Ordinal));
var fenceFold = foldRegions.Single(region => region.Kind == NotebookStructureKind.FencedBlock);
string folded = NotebookStructure.FoldPreview(foldSource, new[] { headingFold.Key, fenceFold.Key }, "");
Check(headingFold.HiddenLines == 2 && fenceFold.HiddenLines == 3 && folded.Contains("H1 One · 2 lines hidden", StringComparison.Ordinal) &&
    folded.Contains("Fenced code · js · 3 lines hidden", StringComparison.Ordinal) && !folded.Contains("body line", StringComparison.Ordinal) &&
    !folded.Contains("let a = 1", StringComparison.Ordinal) && folded.Contains("## Two", StringComparison.Ordinal) &&
    NotebookStructure.FoldPreview(foldSource, Array.Empty<string>(), "") == foldSource &&
    NotebookStructure.FoldPreview(foldSource, new[] { headingFold.Key, fenceFold.Key }, "BODY").Contains("body line", StringComparison.Ordinal) &&
    NotebookStructure.FoldPreview(foldSource, new[] { headingFold.Key, fenceFold.Key }, "let a").Contains("let a = 1;", StringComparison.Ordinal) &&
    foldSource.Contains("body line", StringComparison.Ordinal), "fold view hides heading bodies and fences with counts and reveals search hits without rewriting source");
string moveSource = "# Top\r\n\r\nIntro [beta](#beta)\r\n\r\n## Alpha\r\nAlpha body [link](https://example.org/a)\r\n### Alpha child\r\nchild\r\n\r\n## Beta\r\nBeta body [top](#top)\r\n\r\n## Gamma\r\nGamma body\r\n";
var outlineSections = NotebookOutlineMove.Sections(moveSource);
var alphaSection = outlineSections.Single(section => section.Text == "Alpha");
var betaSection = outlineSections.Single(section => section.Text == "Beta");
var gammaSection = outlineSections.Single(section => section.Text == "Gamma");
var topSection = outlineSections.Single(section => section.Text == "Top");
string alphaSpan = moveSource[alphaSection.Start..betaSection.Start];
string betaSpan = moveSource[betaSection.Start..gammaSection.Start];
var movedUp = NotebookOutlineMove.Plan(moveSource, betaSection.Key, "Up");
var movedDown = NotebookOutlineMove.Plan(moveSource, alphaSection.Key, "Down");
Check(outlineSections.Select(section => section.Text).SequenceEqual(new[] { "Top", "Alpha", "Alpha child", "Beta", "Gamma" }) &&
    alphaSection.End == betaSection.Start && movedUp.Success &&
    movedUp.Updated == moveSource[..alphaSection.Start] + betaSpan + alphaSpan + moveSource[gammaSection.Start..] &&
    movedUp.MovedStart == alphaSection.Start && movedUp.MovedLength == betaSpan.Length &&
    movedDown.Success && movedDown.MovedStart == alphaSection.Start + betaSpan.Length &&
    movedUp.Links.Any(link => link.Target == "https://example.org/a" && link.Reason == "inside moved section") &&
    movedUp.Links.Any(link => link.Target == "#beta" && link.Reason == "heading anchor target moved") &&
    !movedUp.Links.Any(link => link.Target == "#top" && link.Reason == "heading anchor target moved") &&
    !NotebookOutlineMove.Plan(moveSource, topSection.Key, "Down").Success &&
    !NotebookOutlineMove.Plan(moveSource, alphaSection.Key, "Up").Success &&
    !NotebookOutlineMove.Plan(moveSource, "stale", "Up").Success,
    "outline editor swaps exact heading spans with preview, affected links, stale and nesting declines");
Guid referencePageId = Guid.Parse("11111111-1111-1111-1111-111111111111");
Guid secondPageId = Guid.Parse("22222222-2222-2222-2222-222222222222");
Guid missingPageId = Guid.Parse("33333333-3333-3333-3333-333333333333");
string secondTarget = NotebookInternalLinks.FormatTarget(secondPageId);
string headingTarget = NotebookInternalLinks.FormatTarget(referencePageId, "Second Heading");
string referenceSource = "# First page\r\n\r\nRead [Second](" + secondTarget + ") and [Heading](" + headingTarget +
    ") and [Broken](notebook://page/" + missingPageId.ToString("N") + "#gone) and [Web](https://example.org).\r\n\r\n## Second Heading\r\nBody\r\n";
var referencePages = new[]
{
    new NotebookPage(referencePageId, "First page", referenceSource),
    new NotebookPage(secondPageId, "Second page", "Back [first](" + NotebookInternalLinks.FormatTarget(referencePageId) + ")\r\n")
};
var referenceLinks = NotebookInternalLinks.FindLinks(referenceSource);
var secondResolution = NotebookInternalLinks.Resolve(referenceLinks[0], referencePages);
var headingResolution = NotebookInternalLinks.Resolve(referenceLinks[1], referencePages);
var missingResolution = NotebookInternalLinks.Resolve(referenceLinks[2], referencePages);
var externalResolution = NotebookInternalLinks.Resolve(referenceLinks[3], referencePages);
var renamedReferencePages = new[]
{
    new NotebookPage(referencePageId, "Renamed page", referenceSource),
    referencePages[1]
};
var renamedHeadingResolution = NotebookInternalLinks.Resolve(referenceLinks[1], renamedReferencePages);
var referenceOptions = NotebookInternalLinks.LinkOptions(referencePages);
var filteredOptions = NotebookInternalLinks.FilterOptions(referenceOptions, "second heading");
string linkMarkdown = NotebookInternalLinks.BuildMarkdown("Second", secondPageId);
Check(NotebookInternalLinks.TryParseTarget(secondTarget, out Guid parsedPage, out string? parsedAnchor) &&
    parsedPage == secondPageId && parsedAnchor is null &&
    NotebookInternalLinks.TryParseTarget(headingTarget, out parsedPage, out parsedAnchor) &&
    parsedPage == referencePageId && parsedAnchor == "second-heading" &&
    !NotebookInternalLinks.TryParseTarget("https://example.org", out _, out _) &&
    !NotebookInternalLinks.TryParseTarget("notebook://page/not-a-guid", out _, out _) &&
    NotebookInternalLinks.EscapeLabel("A]B") == "A\\]B" && NotebookInternalLinks.FormatTarget(Guid.Empty) == "notebook://page/00000000000000000000000000000000",
    "stable internal-link target syntax, slug parsing, escaping and external preservation");
Check(referenceLinks.Length == 4 && secondResolution is { IsInternal: true, Broken: false, PageTitle: "Second page" } &&
    headingResolution is { IsInternal: true, Broken: false, HeadingText: "H2 Second Heading" } &&
    missingResolution is { IsInternal: true, Broken: true } && !externalResolution.IsInternal && !externalResolution.Broken &&
    renamedHeadingResolution is { Broken: false, PageTitle: "Renamed page" } &&
    NotebookInternalLinks.BrokenCount(referenceSource, referencePages) == 1 &&
    NotebookInternalLinks.Backlinks(referencePages, referencePageId).Length == 2 &&
    NotebookInternalLinks.Backlinks(referencePages, secondPageId).Length == 1 &&
    filteredOptions.Length == 1 && filteredOptions[0].Anchor == "second-heading" && filteredOptions[0].Markdown == NotebookInternalLinks.BuildMarkdown(filteredOptions[0].Display, referencePageId, "second-heading") &&
    NotebookInternalLinks.Insert("abc def", 4, 3, linkMarkdown) == "abc " + linkMarkdown && NotebookInternalLinks.Insert("abc", 4, 0, linkMarkdown) is null,
    "internal links resolve page and heading targets, survive page renames, list backlinks, flag broken targets and insert at exact selection");
string footnoteSource = "Text[^a] and [^missing] and [^a] and \\[^escaped] and \x60[^a]\x60.\r\n\r\n\x60\x60\x60\r\n[^ignored]: Fenced\r\n[^a]: Fenced duplicate\r\n\x60\x60\x60\r\n\r\n[^a]: First definition\r\n[^a]: Second definition\r\n[^unused]: No uses\r\n";
var footnoteReport = NotebookFootnotes.Scan(footnoteSource);
var duplicateItem = footnoteReport.Items.Single(item => item.Label == "a");
var missingItem = footnoteReport.Items.Single(item => item.Label == "missing");
var unusedItem = footnoteReport.Items.Single(item => item.Label == "unused");
var footnoteInsert = NotebookFootnotes.PlanInsert(footnoteSource, 0, 4, "Line one\r\nLine two", "Ref");
var footnoteRename = NotebookFootnotes.PlanRename(footnoteSource, "a", "renamed");
Check(footnoteReport.Definitions.Length == 3 && footnoteReport.Uses.Length == 3 && footnoteReport.Items.Length == 3 &&
    footnoteReport.MissingCount == 1 && footnoteReport.DuplicateCount == 1 && footnoteReport.UnusedCount == 1 &&
    duplicateItem is { Definitions: 2, Uses: 2, Duplicate: true, Missing: false, Badge: "DUPLICATE" } &&
    missingItem is { Definitions: 0, Uses: 1, Missing: true, Badge: "MISSING" } &&
    unusedItem is { Definitions: 1, Uses: 0, Unused: true, Badge: "UNUSED" } &&
    NotebookFootnotes.UniqueLabel(footnoteSource, "a") == "a-2" && NotebookFootnotes.UniqueLabel(footnoteSource, "") == "note" &&
    NotebookFootnotes.UniqueLabel(footnoteSource, "unused") == "unused-2",
    "footnote scan lists parsed definitions and uses, ignores inline and fenced code, and flags missing duplicate and unused labels");
Check(footnoteInsert.Success && footnoteInsert.Label == "Ref" && footnoteInsert.ReferenceOffset == 0 && footnoteInsert.ReferenceLength == 5 &&
    footnoteInsert.Updated.StartsWith("[^Ref][^a] and", StringComparison.Ordinal) &&
    footnoteInsert.Updated.Contains("[^Ref]: Line one Line two\r\n", StringComparison.Ordinal) &&
    footnoteInsert.DefinitionOffset == footnoteInsert.Updated.IndexOf("[^Ref]:", StringComparison.Ordinal) &&
    !NotebookFootnotes.PlanInsert(footnoteSource, 999, 0, "body", "x").Success &&
    !NotebookFootnotes.PlanInsert(footnoteSource, 0, 0, "  ", "x").Success,
    "footnote insertion previews exact source with generated unique label, appended definition and invalid-input declines");
Check(footnoteRename.Success && footnoteRename.Replacements.Length == 4 &&
    footnoteRename.Updated.Contains("Text[^renamed] and [^missing] and [^renamed]", StringComparison.Ordinal) &&
    footnoteRename.Updated.Contains("[^renamed]: First definition", StringComparison.Ordinal) &&
    footnoteRename.Updated.Contains("[^renamed]: Second definition", StringComparison.Ordinal) &&
    footnoteRename.Updated.Contains("\x60[^a]\x60", StringComparison.Ordinal) &&
    footnoteRename.Updated.Contains("[^a]: Fenced duplicate", StringComparison.Ordinal) &&
    !NotebookFootnotes.PlanRename(footnoteSource, "a", "unused").Success &&
    !NotebookFootnotes.PlanRename(footnoteSource, "a", "a").Success &&
    !NotebookFootnotes.PlanRename(footnoteSource, "a", "bad label").Success &&
    !NotebookFootnotes.PlanRename(footnoteSource, "absent", "renamed").Success,
    "footnote rename previews exact parsed token replacements, preserves code and declines conflicts and invalid labels");
string tableSource = "Intro\r\n\r\n| Name | Note |\r\n| :--- | ---: |\r\n| A \\| B | \x60code\x60 |\r\n| C | D |\r\n\r\nAfter\r\n";
var foundTables = NotebookTableAssistant.FindTables(tableSource);
var trackedTable = foundTables[0];
var tableModel = trackedTable.Model.Clone();
bool tableEdits = tableModel.SetCell(0, 0, "Title") && tableModel.SetCell(1, 0, "X \\| Y") &&
    tableModel.SetAlignment(1, NotebookTableAlignment.Center) && tableModel.InsertRow(2) &&
    tableModel.Rows.Count == 3 && tableModel.MoveRow(2, -1) && tableModel.Rows[1].All(string.IsNullOrEmpty) &&
    tableModel.RemoveRow(1) && tableModel.Rows.Count == 2 && !tableModel.SetCell(0, 9, "bad");
var columnModel = trackedTable.Model.Clone();
bool columnEdits = columnModel.InsertColumn(1) && columnModel.Header.Count == 3 && columnModel.Alignments.Count == 3 &&
    columnModel.MoveColumn(1, 1) && columnModel.MoveColumn(0, 1) && columnModel.RemoveColumn(1) && columnModel.Header.Count == 2 &&
    columnModel.RemoveColumn(1) && columnModel.Header.Count == 1 && !columnModel.RemoveColumn(0);
string formattedTable = tableModel.Format();
string? tableUpdated = NotebookTableAssistant.ApplyModel(tableSource, trackedTable, tableModel);
Check(foundTables.Length == 1 && trackedTable.Raw == "| Name | Note |\r\n| :--- | ---: |\r\n| A \\| B | \x60code\x60 |\r\n| C | D |" &&
    trackedTable.Start == tableSource.IndexOf("| Name", StringComparison.Ordinal) && trackedTable.Length == trackedTable.Raw.Length &&
    trackedTable.Model.Header.SequenceEqual(new[] { "Name", "Note" }) &&
    trackedTable.Model.Rows.Count == 2 && trackedTable.Model.Rows[0][0] == "A \\| B" &&
    trackedTable.Model.Alignments.SequenceEqual(new[] { NotebookTableAlignment.Left, NotebookTableAlignment.Right }) &&
    NotebookTableAssistant.TableAt(foundTables, trackedTable.Start + 3)?.Index == 0 &&
    NotebookTableAssistant.TableAt(foundTables, 0) is null && tableEdits && columnEdits,
    "table detector finds exact simple pipe-table spans, preserves escaped pipes and aligns columns and rows in editable model");
Check(formattedTable == "| Title | Note |\r\n| --- | :---: |\r\n| X \\| Y | \x60code\x60 |\r\n| C | D |" &&
    tableUpdated == tableSource[..trackedTable.Start] + formattedTable + tableSource[(trackedTable.Start + trackedTable.Length)..] &&
    trackedTable.Model.Header[0] == "Name" &&
    NotebookTableAssistant.ApplyModel(tableSource.Replace("| C | D |", "| C | E |"), trackedTable, tableModel) is null &&
    NotebookTableAssistant.FindTables("| A | B |\n| --- | --- |\n| 1 |\n").Length == 0 &&
    NotebookTableAssistant.FindTables("| A | B |\n| --- | --- |\n| \x60x | y\x60 | z |\n").Length == 0 &&
    NotebookTableAssistant.UnsupportedReason("| A | B |\n| --- | --- |\n| \x60x | y\x60 | z |\n", 0).Contains("inline code", StringComparison.Ordinal),
    "table edits format with alignment and escaped pipes, apply as exact preview replacement and decline unsupported syntax");
string advancedSearchSource = "# Alpha\nbody cat catalog cat.\n## Beta\ncat scatter\n";
var advancedScopes = NotebookAdvancedSearch.Scopes(advancedSearchSource);
var advancedLiteral = NotebookAdvancedSearch.Plan(advancedSearchSource, "cat", "dog", false, false, true, 0, advancedSearchSource.Length);
var betaScope = advancedScopes.Single(scope => scope.Label == "H2 Beta");
var advancedScoped = NotebookAdvancedSearch.Plan(advancedSearchSource, "cat", "dog", false, false, true, betaScope.Start, betaScope.End);
var advancedRegex = NotebookAdvancedSearch.Plan(advancedSearchSource, "c(a)t", "$1$1", true, true, true, 0, advancedSearchSource.Length);
Check(advancedScopes.Length == 3 && betaScope.Label == "H2 Beta" &&
    advancedLiteral.Success && advancedLiteral.Matches.Length == 3 &&
    advancedLiteral.Updated == "# Alpha\nbody dog catalog dog.\n## Beta\ndog scatter\n" &&
    advancedLiteral.Matches[1].ReplacementText == "dog" && advancedLiteral.Matches[1].Snippet.Contains("catalog", StringComparison.Ordinal) &&
    advancedScoped.Success && advancedScoped.Matches.Length == 1 &&
    advancedScoped.Updated.StartsWith("# Alpha\nbody cat catalog cat.\n", StringComparison.Ordinal) &&
    advancedRegex.Success && advancedRegex.Matches.Length == 3 && advancedRegex.Updated.Contains("body aa catalog aa.", StringComparison.Ordinal) &&
    !NotebookAdvancedSearch.Plan(advancedSearchSource, "[", "x", true, false, false, 0, advancedSearchSource.Length).Success &&
    !NotebookAdvancedSearch.Plan(advancedSearchSource, "^", "x", true, false, false, 0, advancedSearchSource.Length).Success &&
    !NotebookAdvancedSearch.Plan(advancedSearchSource, "cat", "dog", false, false, false, 0, 999).Success,
    "advanced replace plans literal, heading-scoped and regex snippets with exact source and bounded declines");
Guid reviewPageId = Guid.Parse("44444444-4444-4444-4444-444444444444");
Guid reviewMissingId = Guid.Parse("55555555-5555-5555-5555-555555555555");
string reviewSource = "# Page\n[Missing](notebook://page/" + reviewMissingId.ToString("N") + ") [Web](https://example.com/page) [Ok](https://example.org/ok)\n\n" +
    "[ref]: https://example.com/ref\n[dup]: https://a.example\n[dup]: https://b.example\n[empty]:\n\n" +
    "Use [missing][absent] and [good][ref].\n[Broken text](https://missing-paren\n";
var reviewPages = new[] { new NotebookPage(reviewPageId, "Page", reviewSource) };
var localReferenceReview = NotebookReferenceReview.Review(reviewSource, reviewPages);
Check(localReferenceReview.Findings.Length == 5 && localReferenceReview.ErrorCount == 4 && localReferenceReview.WarningCount == 1 &&
    localReferenceReview.ExternalLinks.Length == 4 &&
    localReferenceReview.Findings.Any(item => item.Label == "Broken internal target") &&
    localReferenceReview.Findings.Any(item => item.Label == "Duplicate reference definition") &&
    localReferenceReview.Findings.Any(item => item.Label == "Empty reference target") &&
    localReferenceReview.Findings.Any(item => item.Label == "Missing reference definition") &&
    localReferenceReview.Findings.Any(item => item.Label == "Unclosed inline link") &&
    NotebookReferenceReview.Review("[Ok](https://example.org)", Array.Empty<NotebookPage>()).Findings.Length == 0,
    "reference review finds local target, definition and syntax issues and lists unique external URLs only");
string aidsSource = "# Heading\r\n\r\nFirst sentence. Second sentence!\r\nStill first paragraph.\r\n\r\n\x60\x60\x60\r\ncode line\r\n\x60\x60\x60\r\n" + new string('x', 120) + "\r\n";
var aids = NotebookWritingAids.Analyze(aidsSource);
Check(aids.Paragraphs.Length == 1 && aids.Paragraphs[0].Sentences.Length == 3 && aids.SentenceCount == 3 &&
    aids.Paragraphs[0].StartLine == 2 && aids.Paragraphs[0].EndLine == 3 &&
    aids.LongLineCount == 1 && aids.Lines.Single(line => line.Line == 8).IsLong &&
    !aids.Lines.Single(line => line.Line == 6).IsLong && aids.Lines.Single(line => line.Line == 6).InCode &&
    NotebookWritingAids.ColumnWidthPixels(72) >= 240 && NotebookWritingAids.ColumnWidthPixels(72) <= 900 &&
    Math.Abs(NotebookWritingAids.LineHeightPixels(1.6, 14) - 22.4) < 0.001,
    "writing aids analyze prose paragraphs, sentences and long non-code lines without changing source");
var draftCounts = FocusDashboardTools.DraftCounts("one two\nthree");
var yesterdayRange = FocusDashboardTools.QuickRange("Yesterday", new DateTime(2026, 12, 17));
var lastWeekRange = FocusDashboardTools.QuickRange("Last 7 days", new DateTime(2026, 12, 17));
string checkpointMarkdown = FocusDashboardTools.CheckpointMarkdown("Task", "Elapsed: 2 min\nProgress: 1/2", "Next step");
Check(draftCounts.Words == 3 && draftCounts.Characters == 13 && draftCounts.Lines == 2 && yesterdayRange.From == new DateTime(2026, 12, 16) && yesterdayRange.To == new DateTime(2026, 12, 16) &&
    lastWeekRange.From == new DateTime(2026, 12, 11) && lastWeekRange.To == new DateTime(2026, 12, 17) &&
    FocusDashboardTools.QuickRange("Unknown", DateTime.Today) is { From: null, To: null } &&
    checkpointMarkdown.Contains("## Task", StringComparison.Ordinal) &&
    checkpointMarkdown.Contains("- Elapsed: 2 min", StringComparison.Ordinal) &&
    checkpointMarkdown.Contains("- Next action: Next step", StringComparison.Ordinal),
    "writing-aids UX helpers summarize draft counts, quick date ranges and Markdown checkpoint export");
var intent = FocusCompanion.Empty with { Intention = "Read", DefinitionOfDone = "Finish chapter" };
Check(FocusCompanion.NeedsSeriesPlan(null) && !FocusCompanion.NeedsSeriesPlan("Finish") &&
    FocusCompanion.ValidSessionPlan("Read", "Finish") && !FocusCompanion.ValidSessionPlan(" ", "Finish") &&
    !FocusCompanion.ValidSessionPlan("Read", ""), "required session plan");
var acceptedPlan = intent.WithSessionPlan(" Review ", " Finish ");
Check(acceptedPlan.Intention == "Review" && acceptedPlan.DefinitionOfDone == "Finish" &&
    acceptedPlan.Steps == intent.Steps && acceptedPlan.Parked == intent.Parked, "new series preserves content");
var planCheckpoint = new FocusTaskCheckpoint(FocusProgress.Empty, intent.Steps, intent.Parked) { DefinitionOfDone = intent.DefinitionOfDone };
var planJson = System.Text.Json.JsonSerializer.Serialize(planCheckpoint);
Check(planCheckpoint.IsValid && !planJson.Contains("Intention") &&
    System.Text.Json.JsonSerializer.Deserialize<FocusTaskCheckpoint>(planJson)?.DefinitionOfDone == "Finish chapter", "definition persists but intention stays session-local");
Check(!(planCheckpoint with { DefinitionOfDone = new string('x', 4001) }).IsValid, "definition length bound");
var pinned = new RetainedWorkspaceTab("configured", "Read", "https://example.com", false) { Pinned = true };
var hiddenTab = pinned with { Hidden = true, Open = true, Width = 240, Group = "Research" };
var alias = pinned with { DisplayName = "My reading" };
Check(alias.IsValid && alias.VisibleName == "My reading" && alias.Name == pinned.Name && alias.Target == pinned.Target &&
    System.Text.Json.JsonSerializer.Deserialize<RetainedWorkspaceTab>(System.Text.Json.JsonSerializer.Serialize(alias))?.VisibleName == "My reading" &&
    (alias with { DisplayName = "" }).VisibleName == pinned.Name, "display name preserves resource identity");
var hiddenRoundTrip = System.Text.Json.JsonSerializer.Deserialize<RetainedWorkspaceTab>(System.Text.Json.JsonSerializer.Serialize(hiddenTab));
Check(hiddenRoundTrip == hiddenTab && hiddenRoundTrip!.IsValid && (hiddenRoundTrip with { Hidden = false }) == (hiddenTab with { Hidden = false }),
    "hidden tab preserves pin, group, width, identity and open state");
Check(new RetainedWorkspace(new[] { hiddenTab }, 0).IsValid, "hidden open tab remains a valid resume target");
Check(System.Text.Json.JsonSerializer.Deserialize<RetainedWorkspaceTab>("""{"Kind":"configured","Name":"Old","Target":"https://example.com","Open":false}""") is { Hidden: false },
    "legacy tab descriptor defaults to visible");
Check(System.Text.Json.JsonSerializer.Deserialize<RetainedWorkspaceTab>(System.Text.Json.JsonSerializer.Serialize(pinned))?.Pinned == true &&
    !(new RetainedWorkspace(Enumerable.Repeat(pinned, 4).ToArray(), -1)).IsValid, "pin round trip and limit");
var emptyNotebookCounts = NotebookMarkup.CountText("");
Check(emptyNotebookCounts == new NotebookMarkup.TextCounts(0, 0, 0, 0), "empty notebook statistics");
var plainNotebookCounts = NotebookMarkup.CountText("Hello world");
Check(plainNotebookCounts == new NotebookMarkup.TextCounts(2, 11, 10, 1), "plain notebook statistics");
var unicodeNotebookCounts = NotebookMarkup.CountText("e\u0301 😀");
Check(unicodeNotebookCounts.Characters == 3 && unicodeNotebookCounts.NonWhitespaceCharacters == 2 && unicodeNotebookCounts.Words == 1,
    "Unicode notebook character clusters and whitespace");
Check(NotebookMarkup.CountText("**Well-being** isn't ---").Words == 2, "notebook words exclude standalone Markdown markers");
Check(NotebookMarkdownParser.ParagraphCount("# Heading\r\n\r\nFirst line\r\nwrapped line\r\n\r\nSecond paragraph\r\n\r\n> Quoted paragraph\r\n\r\n- List item\r\n\r\n| A | B |\r\n| --- | --- |\r\n| x | y |\r\n\r\n~~~\r\ncode\r\n~~~") == 4,
    "Markdown paragraph statistics exclude headings, tables and code");
Check(NotebookMarkup.CountText(" \r\n\t").Characters == 3 && NotebookMarkup.CountText(" \r\n\t").NonWhitespaceCharacters == 0,
    "notebook whitespace and CRLF character clusters");
var separateNotes = FocusCompanion.Empty.AppendNotebook("# Research").Park("- [ ] Later: News");
Check(separateNotes.Notebook == "# Research" && separateNotes.Parked == "- [ ] Later: News" &&
    (separateNotes with { Parked = "" }).Notebook == "# Research" &&
    (separateNotes with { Notebook = "" }).Parked == "- [ ] Later: News", "notebook and parking lot independent");
var legacyNotes = new FocusTaskCheckpoint(FocusProgress.Empty, Array.Empty<FocusStep>(), "# Old notes\r\n- [ ] Later: Old idea");
var migratedNotes = legacyNotes.RestoreContent(FocusCompanion.Empty);
Check(migratedNotes.Notebook == legacyNotes.Parked && migratedNotes.Parked == "", "legacy combined notes preserved verbatim");
var splitNotes = new FocusTaskCheckpoint(FocusProgress.Empty, Array.Empty<FocusStep>(), separateNotes.Parked) { Notebook = separateNotes.Notebook };
var splitRestored = System.Text.Json.JsonSerializer.Deserialize<FocusTaskCheckpoint>(System.Text.Json.JsonSerializer.Serialize(splitNotes))?.RestoreContent(FocusCompanion.Empty);
Check(splitRestored?.Notebook == separateNotes.Notebook && splitRestored.Parked == separateNotes.Parked &&
    (splitNotes with { Notebook = "" }).RestoreContent(FocusCompanion.Empty).Notebook == "", "split checkpoint round trip and explicit empty notebook");
var longManuscript = string.Concat(Enumerable.Repeat("Long manuscript paragraph.\r\n\r\n", 40000));
Check((splitNotes with { Notebook = longManuscript }).IsValid &&
    FocusCompanion.Empty.AppendNotebook(longManuscript).Notebook.StartsWith("Long manuscript paragraph."),
    "long notebook accepted without a character ceiling");
NotebookTemplate authoredTemplate = new(Guid.NewGuid(), "Exact source", "Study", "# Chapter\r\n\r\n  text  \n");
Guid freshTemplatePageId = Guid.NewGuid();
NotebookPage templatedPage = authoredTemplate.CreatePage(freshTemplatePageId, "Custom chapter");
Check(templatedPage.Id == freshTemplatePageId && templatedPage.Id != authoredTemplate.Id &&
    templatedPage.Title == "Custom chapter" && templatedPage.Text == authoredTemplate.Markdown,
    "template instantiation retains exact source and creates an independent page identity");
Check(authoredTemplate.Matches("study exact") && !authoredTemplate.Matches("missing") &&
    !NotebookTemplate.ValidCatalogue(new[] { authoredTemplate, authoredTemplate with { Id = Guid.NewGuid(), Name = "EXACT SOURCE" } }) &&
    NotebookTemplate.ValidCatalogue(NotebookTemplates.BuiltIn.ToArray()), "template search and catalogue validation");
NotebookTemplate savedTemplate = authoredTemplate with { Id = Guid.NewGuid(), Name = "Saved lab notes", Category = "Lab", Markdown = "# Lab\r\n\r\nAlpha beta.\r\n" };
var templateCatalogue = NotebookTemplates.BuiltIn.Append(savedTemplate).ToArray();
Guid[] savedTemplateIds = { savedTemplate.Id };
var templateStats = NotebookTemplates.Stats(authoredTemplate);
Check(templateStats.Lines == 4 && templateStats.Words == NotebookMarkup.CountText(authoredTemplate.Markdown).Words &&
    templateStats.Headings == 1 && templateStats.Characters == authoredTemplate.Markdown.Length &&
    NotebookTemplates.Categories(templateCatalogue).SequenceEqual(new[] { "Lab", "Planning", "Reflection", "Research", "Study", "Writing" }),
    "template statistics and category filter ordering");
Check(savedTemplate.Matches("alpha", NotebookTemplateSearchField.Markdown, false, false) &&
    savedTemplate.Matches("Alpha", NotebookTemplateSearchField.Markdown, true, false) &&
    !savedTemplate.Matches("alpha", NotebookTemplateSearchField.Markdown, true, false) &&
    savedTemplate.Matches("lab", NotebookTemplateSearchField.Markdown, false, true) &&
    !savedTemplate.Matches("alph", NotebookTemplateSearchField.Markdown, false, true) &&
    !savedTemplate.Matches("writing", NotebookTemplateSearchField.Name, false, false),
    "template field search, case matching and whole-word matching");
Check(NotebookTemplates.ActiveFilterCount(new NotebookTemplateQuery()) == 0 &&
    NotebookTemplates.ActiveFilterCount(new NotebookTemplateQuery("lab", NotebookTemplateSearchField.Name, true, true,
        NotebookTemplateSourceFilter.Saved, "Lab", NotebookTemplateSort.NameDescending)) == 7 &&
    NotebookTemplates.Filter(templateCatalogue, new NotebookTemplateQuery(Source: NotebookTemplateSourceFilter.Saved), savedTemplateIds)
        .Single() == savedTemplate &&
    NotebookTemplates.Filter(templateCatalogue, new NotebookTemplateQuery(Category: "lab"), savedTemplateIds).Single() == savedTemplate &&
    NotebookTemplates.Filter(templateCatalogue, new NotebookTemplateQuery(Sort: NotebookTemplateSort.ShortestFirst), savedTemplateIds)[0] == savedTemplate &&
    NotebookTemplates.Filter(templateCatalogue, new NotebookTemplateQuery(Source: NotebookTemplateSourceFilter.BuiltIn), savedTemplateIds)
        .All(template => template.Id != savedTemplate.Id) &&
    NotebookTemplates.Summary(savedTemplate, true).Contains("Saved for this task") &&
    NotebookTemplates.FilterStatus(new NotebookTemplateQuery("none"), templateCatalogue.Length, 0).Contains("No templates match") &&
    NotebookTemplates.FilterStatus(new NotebookTemplateQuery(), templateCatalogue.Length, templateCatalogue.Length).Contains("Showing all"),
    "template source, category, sort, filter status and summary helpers");
Check(NotebookTemplates.BuiltIn.Single(item => item.Name == "Reading comprehension journal").Markdown.Contains("Page range:"),
    "reading journal includes explicit chapter and locator fields without completion state");
NotebookWritingTarget rootWritingTarget = new(Guid.Empty, NotebookWritingUnit.Words, 100);
Guid goalPageId = Guid.NewGuid();
NotebookWritingTarget sectionWritingTarget = new(goalPageId, NotebookWritingUnit.Sections, 3);
Check(rootWritingTarget.IsValid && sectionWritingTarget.IsValid &&
    !new NotebookWritingTarget(Guid.Empty, NotebookWritingUnit.Words, 0).IsValid &&
    !NotebookWritingTarget.ValidCatalogue(new[] { rootWritingTarget, rootWritingTarget with { Target = 20 } }),
    "independent positive writing targets and unique page identities");
string writingTestSource = "# One\n\nA paragraph.\n\n## Two\n\nAnother paragraph.\n";
Check(NotebookWritingTarget.Measure(writingTestSource, NotebookWritingUnit.Words) == NotebookMarkup.CountText(writingTestSource).Words &&
    NotebookWritingTarget.Measure(writingTestSource, NotebookWritingUnit.Paragraphs) == NotebookMarkup.CountText(writingTestSource).Paragraphs &&
    NotebookWritingTarget.Measure(writingTestSource, NotebookWritingUnit.Sections) == 2 &&
    NotebookWritingTarget.Set(new[] { rootWritingTarget, sectionWritingTarget }, Guid.Empty, null).Single() == sectionWritingTarget,
    "writing targets reuse statistics and parsed headings; removal preserves other pages");
FocusStep[] originalChecklist = { new("Read", true), new("Read", false), new("Review", true) };
FocusStep[] templateChecklist = { new(" read ", true), new("Write", true), new("WRITE", false) };
FocusStep[] mergedChecklist = FocusCompanion.ApplyChecklistTemplate(originalChecklist, templateChecklist, ChecklistTemplateMode.Merge);
Check(mergedChecklist.Take(3).SequenceEqual(originalChecklist) && mergedChecklist.Length == 4 &&
    mergedChecklist[3] == new FocusStep("Write", false) &&
    FocusCompanion.ApplyChecklistTemplate(originalChecklist, templateChecklist, ChecklistTemplateMode.Append).Length == 6 &&
    FocusCompanion.ApplyChecklistTemplate(originalChecklist, templateChecklist, ChecklistTemplateMode.Replace).All(step => !step.Completed),
    "checklist merge preserves original duplicate marks, append retains incoming duplicates, replace resets ticks");
var extraPage = new NotebookPage(Guid.NewGuid(), "Research", "Original");
var pagedNotes = FocusCompanion.Empty with { Notebook = "Main", NotebookPages = new[] { extraPage } };
var changedPage = NotebookWorkspace.SetText(pagedNotes, extraPage.Id, "Changed");
Check(changedPage.Notebook == "Main" && changedPage.NotebookPages[0].Text == "Changed" &&
    pagedNotes.NotebookPages[0].Text == "Original", "independent immutable notebook pages");
var versions = NotebookWorkspace.Capture(NotebookWorkspace.Pages(pagedNotes), NotebookWorkspace.Pages(changedPage), Array.Empty<NotebookRevision>(), DateTimeOffset.Now);
Check(versions.Length == 1 && versions[0].Page == extraPage, "previous page version retained");
Check(NotebookWorkspace.Capture(NotebookWorkspace.Pages(changedPage), NotebookWorkspace.Pages(changedPage), versions, DateTimeOffset.Now).Length == 1,
    "unchanged checkpoint does not add a revision");
var pagedCheckpoint = new FocusTaskCheckpoint(FocusProgress.Empty, Array.Empty<FocusStep>(), "") { Notebook = "Main", NotebookPages = changedPage.NotebookPages, NotebookRevisions = versions, ActiveNotebookPage = extraPage.Id };
Check(pagedCheckpoint.IsValid && System.Text.Json.JsonSerializer.Deserialize<FocusTaskCheckpoint>(System.Text.Json.JsonSerializer.Serialize(pagedCheckpoint))?.NotebookRevisions[0].Page.Text == "Original",
    "notebook pages and revisions survive serialization");
Check(!(pagedCheckpoint with { NotebookPages = new[] { extraPage, extraPage } }).IsValid, "duplicate page identity rejected");
Check(NotebookLayoutPreferences.MapScroll(50, 100, 200) == 100 && NotebookLayoutPreferences.MapScroll(50, 0, 200) == 0 &&
    !new NotebookLayoutPreferences(340, 2, false).IsValid, "notebook scroll and layout bounds");
var portablePalette = WorkspacePalette.From(WorkspacePreferences.Palettes[1].Colors);
Check(portablePalette.IsValid && portablePalette.Apply(WorkspacePreferences.Default with { NotebookFontSize = 11 }).NotebookFontSize == 11,
    "portable palette preserves unrelated preferences");
Check(NotebookWorkspace.ValidPages(Enumerable.Range(0, 50).Select(i => new NotebookPage(Guid.NewGuid(), "Chapter " + i, longManuscript)).ToArray()),
    "notebook does not impose an arbitrary page count");
Check(NotebookReplace.ReplaceAll("Cat cat scatter CAT", "cat", "dog", false, true) == "dog dog scatter dog" &&
    NotebookReplace.ReplaceAll("Cat cat", "cat", "$1", true, false) == "Cat $1", "literal case and whole-word replacement");
var mark = new NotebookBookmark(Guid.Empty, "Passage", "test", 12);
Check(mark.Locate("test and then test") == 14 && mark.Locate("nothing") == -1, "bookmark nearest exact passage");
var portableNotes = new NotebookBackup(1, NotebookWorkspace.Pages(pagedNotes));
Check(portableNotes.IsValid && portableNotes.Copies().All(page => page.Id != Guid.Empty && portableNotes.Pages.All(old => old.Id != page.Id)),
    "backup imports independent copies");
Check((pinned with { Group = "Research" }).IsValid && System.Text.Json.JsonSerializer.Deserialize<RetainedWorkspaceTab>(
    System.Text.Json.JsonSerializer.Serialize(pinned with { Group = "Research" }))?.Group == "Research", "resource group persistence");
var allRevisions = Array.Empty<NotebookRevision>();
for (int i = 0; i < 75; i++)
    allRevisions = NotebookWorkspace.Capture(new[] { new NotebookPage(Guid.Empty, "Notes", "Version " + i) },
        new[] { new NotebookPage(Guid.Empty, "Notes", "Version " + (i + 1)) }, allRevisions, DateTimeOffset.Now);
Check(allRevisions.Length == 75 && allRevisions[^1].Page.Text == "Version 0" &&
    (pagedCheckpoint with { NotebookRevisions = allRevisions }).IsValid, "revision history never evicts older versions");
var originalMapText = "# Heading\r\n\r\n>>> Quote\r\nnext";
var mappedPresentation = NotebookMarkdownParser.ExpandDiscordQuote(originalMapText);
var sourceMapping = new NotebookSourceMap(originalMapText, mappedPresentation);
int shownQuote = mappedPresentation.IndexOf("Quote", StringComparison.Ordinal);
Check(sourceMapping.TryLiteral(new NotebookRenderedSpan(shownQuote, shownQuote + 5), "Quote", out int mappedQuote) &&
    mappedQuote == originalMapText.IndexOf("Quote", StringComparison.Ordinal), "formatted source map preserves CRLF and Discord quote prefixes");
Check(NotebookSourceMap.Escape("*x* | y") == "\\*x\\* \\| y", "formatted input escapes syntax");
string spellingSource = "**Writting** \x60badCode\x60 [misspeled](https://example.com) myIdentifier\n\n~~~\nnooCode\n~~~";
string spellingMask = NotebookMarkdownParser.SpellingText(spellingSource);
Check(spellingMask.Length == spellingSource.Length && spellingMask.Contains("Writting") && spellingMask.Contains("misspeled") &&
    !spellingMask.Contains("badCode") && !spellingMask.Contains("example") && !spellingMask.Contains("myIdentifier") &&
    !spellingMask.Contains("nooCode"), "Markdown-aware spelling keeps prose offsets and excludes technical text");
var writerTypography = new WorkspaceTypography("Segoe UI", "Georgia", "Consolas", "Cambria", "Consolas");
var writerPreferences = WorkspacePreferences.Default with { Typography = writerTypography, NotebookFontSize = 18 };
var writerPalette = WorkspacePalette.From(writerPreferences);
Check(writerPalette.IsValid && writerPalette.Apply(WorkspacePreferences.Default).Typography == writerTypography &&
    writerPalette.Apply(WorkspacePreferences.Default).NotebookFontSize == WorkspacePreferences.Default.NotebookFontSize, "theme typography independent of font sizes");
var oldColorPalette = writerPalette with { Typography = null };
Check(oldColorPalette.Apply(writerPreferences).Typography == writerTypography, "old color-only palette inherits recipient fonts");
var personalTypography = new WorkspaceFontOverrides(Source: "Victor Mono", Prose: "Literata");
var personalized = writerPreferences with { FontOverrides = personalTypography };
var alternateTheme = WorkspacePreferences.Palettes.Single(theme => theme.Name == "Moonlit observatory").Colors;
var personalizedTheme = WorkspacePalette.From(alternateTheme).Apply(personalized);
Check(personalizedTheme.EffectiveTypography.Source == "Victor Mono" &&
    personalizedTheme.EffectiveTypography.Prose == "Literata" &&
    personalizedTheme.EffectiveTypography.Heading == alternateTheme.Typography.Heading,
    "personal font overrides survive changing themes");
var disabledThemeFonts = personalizedTheme with { UseThemeTypography = false };
Check(disabledThemeFonts.EffectiveTypography == personalTypography.Apply(WorkspaceTypography.Default),
    "theme typography is optional, personal roles still apply");
var partialTaskTheme = writerPalette with { Typography = new WorkspaceFontOverrides(Heading: "Cardo") };
Check(partialTaskTheme.Apply(personalized).Typography.Heading == "Cardo" &&
    partialTaskTheme.Apply(personalized).Typography.Source == writerTypography.Source &&
    partialTaskTheme.Apply(personalized).EffectiveTypography.Source == "Victor Mono", "task font roles inherit individually");
Check(!(partialTaskTheme with { Typography = new WorkspaceFontOverrides(Code: "https://example.com/font") }).IsValid,
    "sparse portable font roles reject paths");
Check(System.Text.Json.JsonSerializer.Deserialize<WorkspacePreferences>(System.Text.Json.JsonSerializer.Serialize(disabledThemeFonts)) == disabledThemeFonts &&
    System.Text.Json.JsonSerializer.Deserialize<WorkspacePalette>(System.Text.Json.JsonSerializer.Serialize(partialTaskTheme)) == partialTaskTheme,
    "font preference and partial task theme persistence");
Check(System.Text.Json.JsonSerializer.Deserialize<WorkspacePreferences>("{\"HeadingSize\":32,\"ContentMargin\":16,\"ShowNextAction\":true,\"ShowHelper\":true,\"ShowClock\":true}") is
    { UseThemeTypography: true, FontOverrides: { } oldOverrides } && oldOverrides == WorkspaceFontOverrides.Empty, "legacy font settings preserve defaults");
Check(WorkspacePreferences.Palettes.SelectMany(theme => new[] { theme.Colors.Typography.Interface, theme.Colors.Typography.Heading,
    theme.Colors.Typography.Source, theme.Colors.Typography.Prose, theme.Colors.Typography.Code }).Distinct().Count() > 70,
    "catalogue covers diverse font families");
Check(System.Text.Json.JsonSerializer.Deserialize<WorkspacePalette>(System.Text.Json.JsonSerializer.Serialize(writerPalette)) == writerPalette,
    "portable theme typography round trip");
Check(!(writerTypography with { Code = "https://example.com/font#Code" }).IsValid &&
    !(writerTypography with { Prose = "" }).IsValid, "font roles reject paths and empty names");
Check(WorkspacePreferences.Palettes.All(theme => theme.Colors.Typography.IsValid) &&
    WorkspacePreferences.Palettes.Single(theme => theme.Name == "OLED terminal").Colors.Typography.Source == "Consolas",
    "theme font role presets");
var adImport = BrowserAdRules.Parse(new[] { "! comment", "0.0.0.0 ad.example", "||ads.example^", "@@||allowed.ads.example^", "||bad.example^$image", "example.org##.banner" });
Check(adImport.Blocked.SequenceEqual(new[] { "ad.example", "ads.example" }) &&
    adImport.Allowed.SequenceEqual(new[] { "allowed.ads.example" }) && adImport.Rejected == 2, "supported ad rules and explicit unsupported counts");
var adPreferences = BrowserAdPreferences.Default with { CustomDomains = adImport.Blocked, AllowedDomains = adImport.Allowed, Exceptions = new[] { "paused.example" } };
var adRules = new BrowserAdRules(adPreferences);
Check(new BrowserAppearance().Filter() == "", "neutral website appearance has no CSS filter");
var scheduledAppearance = new BrowserAppearance(UseSchedule: true, DarkFrom: 20, LightFrom: 7);
Check(scheduledAppearance.IsDarkAt(23) && scheduledAppearance.IsDarkAt(6) && !scheduledAppearance.IsDarkAt(7) && !scheduledAppearance.IsDarkAt(19), "overnight website appearance schedule");
Check(new BrowserAppearance(UseSchedule: true, DarkFrom: 8, LightFrom: 18).IsDarkAt(12) &&
    !new BrowserAppearance(Enabled: false, UseSchedule: true, DarkFrom: 8, LightFrom: 8).IsDarkAt(12), "daytime and equal-hour schedules");
Check(new BrowserReadingSettings().Css() == "", "neutral reading settings leave authored CSS alone");
var readingCss = new BrowserReadingSettings(DocumentFont: "Georgia", TextSize: 150, HighlightLinks: true, ReduceMotion: true).Css();
Check(readingCss.Contains("Georgia") && readingCss.Contains("150%") && readingCss.Contains("a[href]") && readingCss.Contains("animation-duration"), "independent reading CSS");
Check(BrowserReadingSettings.SafeFont("x; color:red") == "" && new BrowserReadingSettings(TextSize: 999).Normalize().TextSize == 200, "reading settings validation");
Check(new BrowserSiteProfile("https://example.org", new(), new()).IsValid &&
    !new BrowserSiteProfile("https://example.org/private?q=1", new(), new()).IsValid, "site profile stores exact origin only");
Check(new BrowserAppearance(Brightness: 20, Contrast: 999, Sepia: 25, Grayscale: -1).Filter() ==
    "brightness(50%) contrast(150%) sepia(25%) grayscale(0%)", "website appearance clamps CSS filter values");
Check(BrowserAppearance.SiteKey("https://example.org/a?b=1") == "https://example.org" &&
    BrowserAppearance.SiteKey("https://sub.example.org:8443/") == "https://sub.example.org:8443" &&
    BrowserAppearance.SiteKey("file:///test") is null, "site appearance exact origin scope");
Check(adPreferences.IsValid && adRules.ShouldBlock("news.example", "https://cdn.doubleclick.net/ad", false) &&
    adRules.ShouldBlock("news.example", "https://sub.ads.example/ad", false), "advertising suffix matching");
Check(!adRules.ShouldBlock("news.example", "https://notdoubleclick.net/ad", false) &&
    !adRules.ShouldBlock("news.example", "https://doubleclick.net.evil.example/ad", false) &&
    !adRules.ShouldBlock("news.example", "https://allowed.ads.example/ad", false) &&
    !adRules.ShouldBlock("sub.paused.example", "https://doubleclick.net/ad", false) &&
    !adRules.ShouldBlock("news.example", "https://doubleclick.net/ad", true) &&
    !adRules.ShouldBlock("doubleclick.net", "https://doubleclick.net/ad", false) &&
    !new BrowserAdRules(adPreferences with { Enabled = false }).ShouldBlock("news.example", "https://doubleclick.net/ad", false),
    "ad exceptions, navigation and same-host safeguards");
Check(BrowserAdRules.NormalizeDomain("HTTPS://example.org/") is null &&
    BrowserAdRules.NormalizeDomain("*.example.org") is null && BrowserAdRules.NormalizeDomain("127.0.0.1") is null &&
    BrowserAdRules.NormalizeDomain("Ads.Example.") == "ads.example", "ad domain validation");
Check(FocusReminderState.Evaluate(true, true, false, true, true, false) ==
    (FocusReminderKind.CheckIn | FocusReminderKind.BreakSuggested | FocusReminderKind.SprintElapsed), "simultaneous reminders");
Check(FocusReminderState.Evaluate(true, true, true, true, false, false) == FocusReminderKind.BreakElapsed &&
    FocusReminderState.Evaluate(true, true, false, true, false, true) == FocusReminderKind.CheckIn &&
    FocusReminderState.Evaluate(false, true, false, true, true, false) == FocusReminderKind.None, "break, deferral and inactive reminder behavior");
Check(FocusReminderState.Evaluate(true, false, false, false, false, false, true) == FocusReminderKind.Intention &&
    FocusReminderState.Evaluate(true, false, true, false, false, false, true) == FocusReminderKind.None &&
    FocusReminderState.Evaluate(false, false, false, false, false, false, true) == FocusReminderKind.None,
    "intention reminders are voluntary, inactive during breaks and session-scoped");
Check(!WorkspacePreferences.Default.SpokenRemindersByDefault && WorkspacePreferences.Default.IntentionReminderMinutes == 20 &&
    (WorkspacePreferences.Default with { IntentionReminderMinutes = 0 }).IsValid &&
    !(WorkspacePreferences.Default with { IntentionReminderMinutes = -1 }).IsValid,
    "backward-compatible speech and intention reminder defaults");
var speechPreferences = WorkspacePreferences.Default with { SpokenRemindersByDefault = true, IntentionReminderMinutes = 35 };
Check(System.Text.Json.JsonSerializer.Deserialize<WorkspacePreferences>(System.Text.Json.JsonSerializer.Serialize(speechPreferences)) == speechPreferences,
    "speech and intention reminder settings round trip");
Check(AmbientPresets.Recordings.Count == 11 && AmbientPresets.Recordings.Select(recording => recording.Id).Distinct().Count() == 11,
    "unique real recording presets");
Check(AmbientPresets.Recordings.All(recording => recording.License is ("Public domain" or "CC0 1.0" or "CC BY 3.0" or "CC BY 4.0") &&
    recording.MediaUrl.StartsWith("https://raw.githubusercontent.com/rafaelmardojai/blanket/" + AmbientPresets.Revision + "/") &&
    (recording.SourceUrl.StartsWith("https://freesound.org/") || recording.SourceUrl.StartsWith("https://soundbible.com/")) &&
    recording.BlobSha.Length == 40 && recording.BlobSha.All(Uri.IsHexDigit) && recording.ByteCount > 0 &&
    !string.IsNullOrWhiteSpace(recording.Author) && recording.FullCredit.Contains(recording.LicenseUrl) &&
    recording.FullCredit.Contains(recording.SourceUrl) && recording.FullCredit.Contains(AmbientPresets.CreditsUrl)),
    "commercially permitted pinned catalogue with complete credits");
Check(AmbientMix.BuiltIns.Count == 7 && AmbientMix.BuiltIns.All(mix => mix.IsValid), "seven valid factory soundscapes");
Check(AmbientMix.BuiltIns.Any(mix => mix.Ids.Contains(AmbientMix.VinylId)) && AmbientMix.VinylSource.StartsWith("https://bigsoundbank.com/"), "account-free vinyl source and factory mix");
Check(Math.Abs(AmbientMix.Gain(.7, .4, false, false, false, false) - .28) < .00001 &&
    AmbientMix.Gain(.7, .4, true, false, false, false) == 0 && AmbientMix.Gain(.7, .4, false, true, false, false) == 0 &&
    AmbientMix.Gain(.7, .4, false, false, true, false) == 0 && AmbientMix.Gain(.7, .4, false, false, true, true) > 0, "independent master mute, channel mute and solo");
var mixExample = AmbientMix.BuiltIns[0];
var mixRoundTrip = System.Text.Json.JsonSerializer.Deserialize<AmbientMix>(System.Text.Json.JsonSerializer.Serialize(mixExample));
Check(mixRoundTrip is { IsValid: true } && mixRoundTrip.Ids.SequenceEqual(mixExample.Ids) && mixRoundTrip.Levels.SequenceEqual(mixExample.Levels) &&
    !(mixExample with { Ids = new[] { "file:///private", "", "" } }).IsValid, "mix serialization and rejection of arbitrary paths");
var sample = FocusTasks.Parse(FocusTasks.Example);
Check(sample.Tasks.Count == 2 && sample.Problems.Count == 0, "sample tasks");
var quoted = FocusTasks.Parse("Study,[Dictionary:https://example.com],\"Read, then write\",");
Check(quoted.Tasks.Single().Instructions == "Read, then write", "quoted CSV instructions");
var mixed = FocusTasks.Parse("bad\nValid,[],Read,\nValid,[],Duplicate,\nInvalid,[File:file:///tmp/test],Read,");
Check(mixed.Tasks.Count == 1 && mixed.Problems.Count == 3, "invalid rows and duplicates isolated");
var legacy = FocusTasks.Parse("Study,[Website:https://example.com;Other:https://example.org],Read,");
Check(legacy.Tasks.Single().Tools.Count == 2, "legacy nested tools");
Check(FocusTasks.Parse("Broken,[],\"unclosed,").Problems.Count == 1, "unclosed quotation");
string executable = Path.Combine(Path.GetTempPath(), "folder, with spaces", "app.exe");
var executableTask = FocusTasks.Parse($"Desktop,[Tool:\"{executable}\"],Read,");
Check(executableTask.Tasks.Single().Tools.Single().Target == executable, "legacy quoted executable path with comma");
Check(!FocusTasks.TryWebUri("javascript:alert(1)", out _), "reject non-web schemes");
Check(FocusTasks.TryWorkspaceWebUri("  https://example.com/page?q=1#source  ", out var workspaceUrl) &&
    workspaceUrl?.AbsoluteUri == "https://example.com/page?q=1#source", "workspace URL trim and normalization");
Check(!FocusTasks.TryWorkspaceWebUri("https://user:password@example.com/", out _) &&
    !FocusTasks.TryWorkspaceWebUri("file:///secret.txt", out _) &&
    !FocusTasks.TryWorkspaceWebUri("about:blank", out _) &&
    !FocusTasks.TryWorkspaceWebUri("example.com", out _) &&
    !FocusTasks.TryWorkspaceWebUri("https://exam\nple.com/", out _), "workspace URL rejects credentials and unsupported input");
Check(!FocusTasks.TryWorkspaceWebUri("https://example.com/" + new string('a', 65536), out _), "workspace URL rejects excessive input");
Check(FocusTasks.TryEnteredWorkspaceWebUri("  google.com  ", out var bareDomain) && bareDomain?.AbsoluteUri == "https://google.com/" &&
    FocusTasks.TryEnteredWorkspaceWebUri("example.com/path?q=1#source", out var barePath) && barePath?.AbsoluteUri == "https://example.com/path?q=1#source" &&
    FocusTasks.TryEnteredWorkspaceWebUri("http://example.com/", out var explicitHttp) && explicitHttp?.Scheme == "http" &&
    FocusTasks.TryEnteredWorkspaceWebUri("localhost:8080", out var localHost) && localHost?.Port == 8080 &&
    FocusTasks.TryEnteredWorkspaceWebUri("127.0.0.1:8443/path", out var ipHost) && ipHost?.Port == 8443 &&
    FocusTasks.TryEnteredWorkspaceWebUri("[::1]:8443/path", out var ipv6Host) && ipv6Host?.HostNameType == UriHostNameType.IPv6,
    "entered workspace URLs infer HTTPS only for recognizable hosts");
Check(new[] { "", "search phrase", "google", "/relative", "//example.com", "C:\\file.txt", "file:///secret.txt",
    "javascript:alert(1)", "mailto:user@example.com", "ftp://example.com", "https:example.com", "https://user:password@example.com/",
    "user@example.com", "example.com:bad", "example.com:99999", "example.com:", "example.com/line\nbreak",
    "example.com/" + new string('a', 65536) }.All(value => !FocusTasks.TryEnteredWorkspaceWebUri(value, out _)),
    "entered workspace URL rejects ambiguous inputs, unsupported protocols, credentials, and excessive lengths");
Check(NotebookMarkup.Cells("| A | B\\|C | D |").SequenceEqual(new[] { "A", "B|C", "D" }), "Markdown escaped table pipe");
Check(new[] { "---", ":---", ":---:", "---:" }.All(NotebookMarkup.IsAlignment) &&
    !NotebookMarkup.IsAlignment("::---") && !NotebookMarkup.IsAlignment("--"), "Markdown table alignment markers");
Check(NotebookMarkup.ResolveAlignment("---", true) == NotebookMarkup.ColumnAlignment.Center &&
    NotebookMarkup.ResolveAlignment("---", false) == NotebookMarkup.ColumnAlignment.Left &&
    NotebookMarkup.ResolveAlignment("-----", true) == NotebookMarkup.ColumnAlignment.Center &&
    NotebookMarkup.ResolveAlignment("-----", false) == NotebookMarkup.ColumnAlignment.Left, "Markdown default centers headers and left-aligns body");
foreach (bool header in new[] { true, false })
{
    Check(NotebookMarkup.ResolveAlignment(":---", header) == NotebookMarkup.ColumnAlignment.Left &&
        NotebookMarkup.ResolveAlignment(":---:", header) == NotebookMarkup.ColumnAlignment.Center &&
        NotebookMarkup.ResolveAlignment("---:", header) == NotebookMarkup.ColumnAlignment.Right, "Markdown explicit alignment overrides " + (header ? "header" : "body"));
}
var githubMarkdown = NotebookMarkdownParser.Parse("# Heading\n\n**bold** and *italic*\n\n1. first\n   - nested\n\n| A | B |\n| --- | :---: |\n| **x** | y |\n\n- [x] done").Document;
Check(githubMarkdown.OfType<Markdig.Syntax.HeadingBlock>().Any() &&
    githubMarkdown.OfType<Markdig.Syntax.ListBlock>().Count() == 2 &&
    githubMarkdown.OfType<Markdig.Extensions.Tables.Table>().Single().ColumnDefinitions[0].Alignment is null &&
    githubMarkdown.OfType<Markdig.Extensions.Tables.Table>().Single().ColumnDefinitions[1].Alignment == Markdig.Extensions.Tables.TableColumnAlign.Center,
    "GFM structure and explicit/default table alignment");
var namedLink = NotebookMarkdownParser.Parse("They enforce [GDPR](https://en.wikipedia.org/wiki/General_Data_Protection_Regulation) which applies.").Document
    .OfType<Markdig.Syntax.ParagraphBlock>().Single().Inline!.OfType<Markdig.Syntax.Inlines.LinkInline>().Single();
Check(namedLink.Url == "https://en.wikipedia.org/wiki/General_Data_Protection_Regulation" &&
    namedLink.OfType<Markdig.Syntax.Inlines.LiteralInline>().Single().Content.ToString() == "GDPR",
    "Markdown named link separates display label from destination");
var referenceLink = NotebookMarkdownParser.Parse("[Policy][ref]\n\n[ref]: https://example.org/policy").Document
    .OfType<Markdig.Syntax.ParagraphBlock>().Single().Inline!.OfType<Markdig.Syntax.Inlines.LinkInline>().Single();
Check(referenceLink.Url == "https://example.org/policy" &&
    referenceLink.OfType<Markdig.Syntax.Inlines.LiteralInline>().Single().Content.ToString() == "Policy",
    "Markdown reference link separates display label from destination");
var discordMarkdown = NotebookMarkdownParser.Parse("__underlined__ and ||hidden|| and **bold**").Document;
var discordInline = discordMarkdown.OfType<Markdig.Syntax.ParagraphBlock>().Single().Inline;
Check(discordInline is not null && discordInline.OfType<Markdig.Syntax.Inlines.EmphasisInline>().Any(item => item.DelimiterChar == '_' && item.DelimiterCount == 2) &&
    discordInline.OfType<Markdig.Syntax.Inlines.EmphasisInline>().Any(item => item.DelimiterChar == '|' && item.DelimiterCount == 2), "Discord underline and spoiler delimiters");
Check(NotebookMarkdownParser.Emphasis('_', 2) == "underline" && NotebookMarkdownParser.Emphasis('*', 2) == "bold" &&
    NotebookMarkdownParser.Emphasis('_', 1) == "italic" && NotebookMarkdownParser.Emphasis('~', 2) == "strike", "Notebook emphasis policy");
Check(NotebookMarkdownParser.ExpandDiscordQuote(">>> start\nnext") == "> start\n> next" &&
    NotebookMarkdownParser.ExpandDiscordQuote("\x60\x60\x60\n>>> literal\n\x60\x60\x60") == "\x60\x60\x60\n>>> literal\n\x60\x60\x60", "Discord quote preserves fenced code");
var numberedEdit = NotebookMarkup.Edit("alpha\r\nbeta\r\ngamma", 0, 11, "numbered");
Check(numberedEdit.Start == 0 && numberedEdit.Length == 11 && numberedEdit.Text == "1. alpha\r\n2. beta", "numbered formatting applies to complete logical lines");
var headingEdit = NotebookMarkup.Edit("before\n## Heading\nafter", 12, 0, "h4");
Check(headingEdit.Start == 7 && headingEdit.Text == "#### Heading", "heading helper replaces existing heading level");
var checkedEdit = NotebookMarkup.Edit("one\ntwo\nthree", 0, 8, "checked");
Check(checkedEdit.Length == 7 && checkedEdit.Text == "- [x] one\n- [x] two", "selection ending at next line excludes that line");
Check(NotebookMarkup.Edit("    one\n\t two", 0, 13, "outdent").Text == "one\n two", "outdent keeps remaining indentation");
Check(NotebookMarkup.Edit("a", 0, 1, "alert-warning").Text.Contains("> [!WARNING]"), "callout template");
Check(NotebookMarkup.Edit("a", 0, 1, "image").Text == "![a](https://example.com/image.png)", "inert image template");
string formattingTicks = new string((char)96, 3);
Check(NotebookMarkup.Edit(formattingTicks, 0, 3, "codeblock").Text.StartsWith(formattingTicks + (char)96 + "\n"), "fence longer than embedded backticks");
Check(NotebookMarkup.Edit("a[b]", 0, 4, "link").Text == "[a\\[b\\]](https://example.com)", "literal link label delimiters");
Check(NotebookMarkup.Format("underline", "text") == "__text__" &&
    NotebookMarkup.Format("spoiler", "text") == "||text||", "Discord formatting toolbar syntax");
Check(NotebookMarkup.Format("table", "").Contains("| --- | --- | --- |") &&
    NotebookMarkup.Format("align", ":---") == ":---:" && NotebookMarkup.Format("align", "---:") == "---", "Markdown formatter table defaults and alignment cycle");
Check(FocusTasks.Parse("Study,\"[Site:https://example.com]\",Read,").Tasks.Count == 1, "quoted tool field");
var standardNested = FocusTasks.Parse($"Desktop,\"[Tool:\"\"{executable}\"\"]\",Read,");
Check(standardNested.Tasks.Single().Tools.Single().Target == executable, "standard quoted nested executable");
Check(FocusTasks.Parse("\uFEFF\"Task Type\",Tools,Task To Do,Browser Icon Path\nStudy,[],Read,").Tasks.Count == 1, "BOM and quoted header");

Check(FocusShortcutRules.Suppress(0x09, true, false, false, false), "Alt+Tab distraction shortcut");
Check(FocusShortcutRules.Suppress(0x43, false, false, false, true), "Win+C shortcut");
Check(FocusShortcutRules.Suppress(0x86, false, false, true, true), "dedicated Copilot shortcut");
Check(!FocusShortcutRules.Suppress(0x1B, false, true, true, false), "Task Manager preserved");
Check(!FocusShortcutRules.Suppress(0x4C, false, false, false, true), "lock screen preserved");
Check(!FocusShortcutRules.Suppress(0x55, false, false, false, true), "accessibility preserved");
Check(!FocusShortcutRules.Suppress(0x5B, false, false, false, false), "Start preserved");
Check(!FocusShortcutRules.Suppress(0x43, false, true, false, false), "copy preserved");

Check(!FocusProgress.Empty.IsComplete, "no optional progress target");
Check(FocusProgress.TryCreate("lessons", "3", "1", "Finish the next exercise", 25, out var checkpoint) && !checkpoint.IsComplete, "valid progress checkpoint");
Check(FocusProgress.TryCreate("pages", "5", "6", "", 0, out var complete) && complete.IsComplete, "goal reached or exceeded");
Check(!FocusProgress.TryCreate("pages", "-1", "0", "", 15, out _), "negative target rejected");
Check(!FocusProgress.TryCreate("pages", "3", "oops", "", 15, out _), "invalid completed count rejected");
Check(!FocusProgress.TryCreate("pages", "3", "0", "", 999, out _), "unsupported reminder rejected");
Check(FocusProgress.TryCreate("pages", "10", "4", "", 25, 6, out var withMinimum) && withMinimum.MinimumTarget == 6 &&
    !withMinimum.IsMinimumReached && withMinimum.MinimumRemaining == 2 && withMinimum.MinimumSummary.Contains("2 pages"),
    "valid minimum viable progress tracks a smaller optional stopping point");
Check(FocusProgress.TryCreate("pages", "10", "6", "", 25, 6, out var minimumReached) && minimumReached.IsMinimumReached &&
    minimumReached.MinimumRemaining == 0 && !minimumReached.IsComplete, "minimum stopping point does not replace full target completion");
Check(!FocusProgress.TryCreate("pages", "10", "4", "", 25, 10, out _) &&
    !FocusProgress.TryCreate("pages", "0", "4", "", 25, 4, out _) &&
    !FocusProgress.TryCreate("pages", "10", "4", "", 25, -1, out _), "minimum viable progress must be positive and smaller than target");
Check(FocusProgress.TryCreate("pages", "10", "4", "", 25, 0, out var clearedMinimum) && clearedMinimum.MinimumTarget is null,
    "zero clears the optional minimum viable progress");
Check(new FocusTaskCheckpoint(withMinimum, Array.Empty<FocusStep>(), "").IsValid &&
    !new FocusTaskCheckpoint(withMinimum with { MinimumTarget = 10 }, Array.Empty<FocusStep>(), "").IsValid,
    "checkpoint validation accepts only a smaller optional minimum");
Check(SessionPlanning.TryReadMinimumTarget("", 10, out var unsetMinimum, out _) && unsetMinimum is null &&
    SessionPlanning.TryReadMinimumTarget("0", 10, out var zeroMinimum, out _) && zeroMinimum is null &&
    SessionPlanning.TryReadMinimumTarget("4", 10, out var readMinimum, out _) && readMinimum == 4 &&
    !SessionPlanning.TryReadMinimumTarget("10", 10, out _, out string minimumError) && minimumError.Contains("smaller") &&
    !SessionPlanning.TryReadMinimumTarget("4", 0, out _, out _), "minimum text parsing is optional and nonjudgmental");
Check(SessionPlanning.TryAdjustWorkload(withMinimum, 8, out var revisedWorkload, out var workloadChange, out _) &&
    revisedWorkload.Target == 8 && revisedWorkload.Completed == 4 && revisedWorkload.MinimumTarget == 6 &&
    workloadChange.Summary("pages") == "Target revised from 10 to 8 pages. Recorded 4 pages unchanged." &&
    workloadChange.TimelineText("pages").StartsWith("Workload adjusted"), "smaller workload target keeps recorded work unchanged");
Check(SessionPlanning.TryAdjustWorkload(new FocusProgress("pages", 10, 9, "", 0) { MinimumTarget = 5 }, 6, out var beyond,
    out var beyondChange, out _) && beyond.Completed == 9 && beyondChange.Summary("pages").Contains("3 pages beyond the revised target"),
    "workload preview names recorded work beyond the revised target without judgment");
Check(!SessionPlanning.TryAdjustWorkload(withMinimum, 10, out _, out _, out _) &&
    !SessionPlanning.TryAdjustWorkload(withMinimum, 11, out _, out _, out _) &&
    !SessionPlanning.TryAdjustWorkload(withMinimum, -1, out _, out _, out _) &&
    !SessionPlanning.TryAdjustWorkload(withMinimum, 6, out _, out _, out _) &&
    !SessionPlanning.TryAdjustWorkload(withMinimum, 0, out _, out _, out _) &&
    !SessionPlanning.TryAdjustWorkload(FocusProgress.Empty, 0, out _, out _, out _), "workload adjustment rejects larger targets and minimum conflicts");
Check(SessionPlanning.TryAdjustWorkload(new FocusProgress("pages", 5, 2, "", 0), 0, out var removedTarget,
    out var removalChange, out _) && removedTarget.Target == 0 && removedTarget.Completed == 2 &&
    removalChange.Summary("pages").StartsWith("Full target removed") && removalChange.Summary("pages").Contains("unchanged"),
    "removing a full target is a correction that preserves recorded work");
Check(SessionPlanning.WorkloadTimeline(new FocusProgress("pages", 10, 4, "", 0), new FocusProgress("pages", 6, 4, "", 0)) ==
    "Workload adjusted · Target revised from 10 to 6 pages. Recorded 4 pages unchanged.", "workload timeline labels target revision as correction");
var planOptions = new[] { new SessionPlanObjective("primary", "Primary goal: 2/5 pages"),
    new SessionPlanObjective("objective:1", "Additional objective: 1/2 lessons") };
Check(SessionPlanning.TryCreatePlan(planOptions.Take(1), new[] { "Library", " library ", "", "Notebook" }, "45",
    out var selectedPlan, out _) && selectedPlan.Objectives.Length == 1 && selectedPlan.Resources.Length == 2 &&
    selectedPlan.EstimateMinutes == 45 && selectedPlan.HasContent && selectedPlan.Summary.Contains("1 objective") &&
    selectedPlan.Summary.Contains("2 resources") && selectedPlan.Summary.Contains("estimate 45 min") &&
    selectedPlan.Details.Contains("Primary goal: 2/5 pages"), "optional session plan validates objectives, resources and estimate");
Check(SessionPlanning.TryCreatePlan(Array.Empty<SessionPlanObjective>(), Array.Empty<string>(), "", out var emptyPlan, out _) &&
    !emptyPlan.HasContent && emptyPlan.Summary.Contains("No optional") &&
    SessionPlanning.TryCreatePlan(null, null, null, out var nullPlan, out _) && !nullPlan.HasContent,
    "empty or cancelled optional session plan is valid and has no content");
Check(!SessionPlanning.TryCreatePlan(planOptions, new[] { "Library" }, "nan", out _, out string planError) &&
    planError.Contains("whole minutes") && !SessionPlanning.TryCreatePlan(planOptions, new[] { "Library" }, "-1", out _, out _) &&
    SessionPlanning.TryCreatePlan(planOptions, new[] { "Library" }, "0", out var zeroEstimate, out _) && zeroEstimate.EstimateMinutes == 0,
    "session estimate accepts optional nonnegative whole minutes only");
Check(!SessionPlanning.TryCreatePlan(new[] { new SessionPlanObjective("primary", "") }, null, "", out _, out string labelError) &&
    labelError.Contains("no label") &&
    SessionPlanning.TryCreatePlan(planOptions.Concat(new[] { planOptions[0] }), null, "", out var duplicatePlan, out _) &&
    duplicatePlan.Objectives.Length == 2, "session plan rejects unlabeled objectives and removes duplicate selections");

var generatedPuzzles = Enumerable.Range(0, 300).Select(seed => FocusExitPuzzleSpec.Generate(new Random(seed))).ToArray();
Check(generatedPuzzles.Select(puzzle => puzzle.Question).Distinct().Count() > 60 &&
    generatedPuzzles.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        puzzle.Hint.Length > 0), "generated session puzzles and answer verification");
Check(FocusExitPuzzleSpec.Families.Count >= 313 && FocusExitPuzzleSpec.Families.Distinct().Count() == FocusExitPuzzleSpec.Families.Count &&
    FocusExitPuzzleSpec.TaxIsBalanced() && FocusExitPuzzleSpec.BalanceTaxPaid(), "distinct puzzle families and least-populated category tax batches");
for (int family = 0; family < FocusExitPuzzleSpec.Families.Count; family++)
{
    var variants = Enumerable.Range(0, 64).Select(seed => FocusExitPuzzleSpec.Generate(new Random(seed), family)).ToArray();
    Check(variants.All(puzzle => puzzle.Category == FocusExitPuzzleSpec.Families[family] && puzzle.Group == FocusExitPuzzleSpec.FamilyGroups[family] &&
        puzzle.IsNumeric == (family < 15 || family == 90) && puzzle.Matches(puzzle.Answer) && !puzzle.Matches("") &&
        !puzzle.Matches("not an accepted answer") && puzzle.Hint.Length > 0 && puzzle.Explanation.Length > 0 &&
        (!puzzle.IsChoice || (puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1))) &&
        variants.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() > 1,
        "parameterized puzzle family " + FocusExitPuzzleSpec.Families[family]);
}
Check(FocusProgress.TryCreate("units", "2147483647", "1000001", "", 0, out var largeGoal) &&
    largeGoal.Target == int.MaxValue && largeGoal.Completed == 1000001 &&
    !FocusProgress.TryCreate("units", "2147483648", "1", "", 0, out _), "progress uses actual integer range");
Check(FocusExitPuzzleSpec.Groups.Sum(group => group.Count()) == FocusExitPuzzleSpec.SelectableFamilyCount &&
    FocusExitPuzzleSpec.Groups.Count >= 6 && FocusExitPuzzleSpec.HistoricalFamilyGroups.Take(90).GroupBy(group => group).Count() == 6 && FocusExitPuzzleSpec.HistoricalFamilyGroups.Take(90).GroupBy(group => group).All(group => group.Count() == 15), "exact six-category balance at equalization checkpoint");
var variationRandom = new Random(1729);
foreach (int family in Enumerable.Range(15, 3).Concat(new[] { 35, 36, 37, 38, 39, 40, 41, 42, 43, 45, 46, 48, 49, 50, 51, 52, 54, 55, 56 }))
{
    var variants = Enumerable.Range(0, 512).Select(_ => FocusExitPuzzleSpec.Generate(variationRandom, family)).ToArray();
    Check(variants.Select(puzzle => puzzle.Question).Distinct().Count() >= 25, "expanded seeded variation: " + FocusExitPuzzleSpec.Families[family]);
}
int[] curatedPoolFamilies = Enumerable.Range(18, 17).Append(47).Append(94).ToArray();
int[] curatedPoolCounts = { 172, 172, 172, 170, 175, 169, 170, 168, 169, 178, 167, 172, 172, 172, 169, 174, 168, 169, 172 };
for (int index = 0; index < curatedPoolFamilies.Length; index++)
{
    int family = curatedPoolFamilies[index];
    var poolRandom = new Random(7919 + family);
    var observed = Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(poolRandom, family))
        .Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count();
    Check(observed == curatedPoolCounts[index], "curated pool tax (not choice order): " + FocusExitPuzzleSpec.Families[family]);
}
var suffixRandom = new Random(3571);
Check(Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(suffixRandom, 53)).Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() == 168, "equalized suffix curated pool");
foreach (int family in Enumerable.Range(57, 33))
{
    var diversity = new Random(9901 + family);
    Check(Enumerable.Range(0, 512).Select(_ => FocusExitPuzzleSpec.Generate(diversity, family)).Select(p => (p.Question, p.Answer)).Distinct().Count() >= 4, "equalization family diversity: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in new[] { 63, 68, 73, 78, 83, 88 })
{
    var poolRandom = new Random(7171 + family);
    int expectedPool = family switch { 63 => 171, 68 => 172, 73 => 168, 78 => 169, 83 => 164, 88 => 163, _ => 80 };
    Check(Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(poolRandom, family)).Select(p => (p.Question, p.Answer)).Distinct().Count() == expectedPool,
        "equalized vocabulary bank: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(439, 9))
{
    var feedbackBatchRandom = new Random(41901 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(feedbackBatchRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer")) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "feedback and communication puzzle batch diversity and answer contracts: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(448, 9))
{
    var sessionPlanningBatchRandom = new Random(52101 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(sessionPlanningBatchRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "session-planning-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(457, 9))
{
    var wrapUpTaxRandom = new Random(61201 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(wrapUpTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "wrap-up-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(466, 9))
{
    var studyCardsTaxRandom = new Random(73101 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(studyCardsTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "study-cards-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(475, 9))
{
    var studyToolsTaxRandom = new Random(84201 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(studyToolsTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "study-tools-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(484, 9))
{
    var researchSynthesisTaxRandom = new Random(95301 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(researchSynthesisTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "research-synthesis-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
Check(FocusExitPuzzleSpec.HistoricalFamilyGroups.Take(96).GroupBy(group => group).Count() == 6 &&
    FocusExitPuzzleSpec.HistoricalFamilyGroups.Take(96).GroupBy(group => group).All(group => group.Count() == 16), "balanced six-family batch after equalization");
foreach (int family in Enumerable.Range(90, 6))
{
    var random = new Random(9917 + family);
    Check(Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(random, family)).Select(p => (p.Question, p.Answer)).Distinct().Count() >= (family == 94 ? 28 : 25),
        "new balanced batch diversity: " + FocusExitPuzzleSpec.Families[family]);
}
var expandedWordsRandom = new Random(11263);
Check(Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(expandedWordsRandom, 45)).Select(p => (p.Question, p.Answer)).Distinct().Count() == 282,
    "expanded word-definition pool");
Check(FocusExitPuzzleSpec.HistoricalFamilyGroups.Take(128).GroupBy(group => group).Count() == 8 &&
    FocusExitPuzzleSpec.HistoricalFamilyGroups.Take(128).GroupBy(group => group).All(group => group.Count() == 16), "eight categories exactly equal after card and minigame migration");
Check(FocusExitPuzzleSpec.ScoreWordGuess("APPLE", "ALLEY") == "GYXYX" &&
    FocusExitPuzzleSpec.ScoreWordGuess("LEVEL", "EERIE") == "YGXXX" &&
    FocusExitPuzzleSpec.ScoreWordGuess("BERRY", "BRRRY") == "GXGGG", "Wordle scoring consumes duplicates after exact matches");
foreach (int family in Enumerable.Range(96, 32))
{
    var gameRandom = new Random(21117 + family);
    var samples = Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(gameRandom, family)).ToArray();
    Check(samples.Select(p => (p.Question, p.Answer)).Distinct().Count() >= 8 &&
        samples.All(p => p.Matches(p.Answer) && (!p.IsChoice || p.Choices.Count(p.Matches) == 1)),
        "card and minigame generator coverage: " + FocusExitPuzzleSpec.Families[family]);
}
Check(FocusExitPuzzleSpec.HistoricalFamilyGroups.Take(144).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.HistoricalFamilyGroups.Take(144).GroupBy(group => group).All(group => group.Count() == 16), "nine puzzle categories exactly equal after Inscryption migration");
var sliderFixtures = new[]
{
    "Coyote|||\n||Stoat_Talking|\n|Stoat_Talking||\n|||Stoat_Talking",
    "Coyote||Skink|\nBullfrog|!Skink||Skink\nRaven|Coyote||Stoat_Talking\n||Wolf|",
    "|Ant|Bullfrog|\n!Skink|Skink|Raven|\n|Ant|Ant|\nAnt|||Ant",
    "||Bullfrog|Porcupine\n|Porcupine|!Skink|Wolf\n|!Mantis||Mantis\nPorcupine||Mantis|",
    "|||Automaton\n!Porcupine|Bullfrog|Bombbot|ForceMage\nBombbot|||Wolf\n|Raven|Automaton|",
    "!LeapBot|!LeapBot||!LeapBot\nAttackConduit||Mantis|NullConduit\nCoyote|RingWorm|Coyote|Sparrow\n|RingWorm||",
    "Raven|||\nAnt|Adder||\n|Ant|Otter|\n|||Porcupine",
    "Adder|||\n!Mole|Adder||\n|RingWorm|Wolf|Ant\nAnt|||",
    "||Alpha|\n!Alpha|!Wolf||SkeletonMage\n|||Adder\nMoxTriple|RingWorm||"
};
foreach (string fixture in sliderFixtures)
{
    var board = InscryptionSliderBoard.Parse(fixture.Replace("\n", "\r\n"));
    string before = board.Export();
    var solution = board.FindSolution();
    Check(solution is not null && solution.Evaluate().Damage >= 5 && board.Export() == before &&
        InscryptionSliderBoard.Parse(before).Export() == before, "slider source format, nonmutating solution and round trip");
}
var lockedBoard = InscryptionSliderBoard.Parse("|||\n!Wolf|||\n|Coyote||\n|||");
Check(!lockedBoard.Move(1, 0, 1) && !lockedBoard.Move(2, 1, 2) && lockedBoard.Move(2, 1, 1) &&
    lockedBoard.At(3, 1)?.Id == "Coyote", "locked sliders, invalid movement and legal lane movement");
bool RejectSlider(string source)
{
    try { InscryptionSliderBoard.Parse(source); return false; }
    catch (FormatException) { return true; }
}
Check(RejectSlider("CustomMod_Card|||\n|||\n|||\n|||") &&
    RejectSlider("Wolf|||\n|||\n|||") &&
    RejectSlider("Wolf|||\n|||\n|||\n!|||") &&
    RejectSlider("Wolf|||\n|||\n|||\nOuroboros|||"), "reject unknown, malformed and unsupported vanilla IDs");
Check(!InscryptionSliderBoard.IsLoadablePath("intro_example.pdef") &&
    !InscryptionSliderBoard.IsLoadablePath("plugin.dll") &&
    InscryptionSliderBoard.IsLoadablePath("intro.pdef"), "strict puzzle file filter");
Check(InscryptionSliderBoard.Parse("|||\nWolf|Bullfrog||\nRaven|Raven|Wolf|\n|||").Evaluate().Damage == 5,
    "airborne bypass, leap interception and direct damage");
Check(InscryptionSliderBoard.Cards["Ant"].PowerLabel == "Ants" && InscryptionSliderBoard.Parse("|||\n|||\nAnt|Ant|Ant|\n|||").Evaluate().Damage == 9,
    "active ants scale together");
Check(InscryptionSliderBoard.Parse("|||\n|||\n|Mantis||\n|||").Evaluate().Damage == 2,
    "bifurcated attacks use adjacent lanes");
Check(InscryptionSliderBoard.Parse("|||\n|||\nAttackConduit|Coyote|Wolf|NullConduit\n|||").Evaluate().Damage == 7, "attack conduit buffs enclosed creatures");
Check(InscryptionSliderBoard.Parse("|||\nForceMage|||\nWolf|||\n|||").Evaluate().Damage == 0, "repulsive prevents strikes");
Check(InscryptionSliderBoard.Parse("|||\n|||\nCoyote|Alpha|Wolf|\n|||").Evaluate().Damage == 8, "leader buffs adjacent creatures");
Check(InscryptionSliderBoard.Parse("|||\n|||\nSkeletonMage|||\n|||").Evaluate().Damage == 0 &&
    InscryptionSliderBoard.Parse("|||\n|||\nSkeletonMage|MoxTriple||\n|||").Evaluate().Damage == 4, "gem dependency and Mox");
Check(InscryptionSliderBoard.Parse("|||\nBombbot|Wolf||\nCoyote|Wolf||\n|||").Evaluate().Damage == 3, "detonator removes neighboring defender and attacker");
Check(InscryptionSliderBoard.PracticeCards.Count == 58 &&
    InscryptionSliderBoard.PracticeCards.Distinct(StringComparer.Ordinal).Count() == 58 &&
    InscryptionSliderBoard.PracticeCards.All(id => InscryptionSliderBoard.Cards.ContainsKey(id)), "practice card pool identity and coverage");
Check(Enumerable.Range(0, 256).All(seed =>
{
    var practice = InscryptionSliderBoard.Practice(new Random(seed));
    var solved = practice.FindSolution(out int moves);
    return practice.Evaluate().Damage < InscryptionSliderBoard.Goal && solved is not null && moves >= InscryptionSliderBoard.PlanningMinimumMoves &&
        moves >= 10 && solved.Evaluate().Damage >= InscryptionSliderBoard.Goal;
}), "seeded practice sliders require ten-move planning and remain solvable");
Check(Enumerable.Range(0, 256).Any(seed => Enumerable.Range(0, 4).Any(col => InscryptionSliderBoard.Practice(new Random(seed)).At(1, col) is not null)) &&
    Enumerable.Range(0, 128).Any(seed => Enumerable.Range(0, 4).Any(col => Enumerable.Range(0, 4).Any(row => InscryptionSliderBoard.Practice(new Random(seed)).At(row, col)?.Locked == true))),
    "planning sliders include enemy defenders and some locked blockers");
Check(Enumerable.Range(0, 128).Any(seed =>
{
    var board = InscryptionSliderBoard.Practice(new Random(seed));
    return Enumerable.Range(0, 4).Any(col => board.At(0, col)?.Locked == true && board.At(1, col) is null && board.At(2, col) is not null &&
        board.At(3, col) is { } tile && InscryptionSliderBoard.Cards[tile.Id].Ability.Contains("Airborne", StringComparison.Ordinal));
}) && Enumerable.Range(0, 128).Any(seed =>
{
    var board = InscryptionSliderBoard.Practice(new Random(seed));
    return Enumerable.Range(0, 4).Any(col => board.At(1, col)?.Locked == true && board.At(2, col) is null &&
        board.At(3, col) is { } tile && InscryptionSliderBoard.Cards[tile.Id].Ability.Contains("Airborne", StringComparison.Ordinal));
}) && Enumerable.Range(0, 128).Any(seed =>
{
    var board = InscryptionSliderBoard.Practice(new Random(seed));
    return Enumerable.Range(0, 4).Any(col => board.At(1, col) is { Locked: false } && board.At(3, col) is { } tile &&
        InscryptionSliderBoard.Cards[tile.Id].Ability.Contains("Airborne", StringComparison.Ordinal));
}), "planning sliders include Airborne-only lanes, locked bypass lanes and unlocked Airborne guarded lanes");
Check(Enumerable.Range(0, 64).Select(seed => InscryptionSliderBoard.Practice(new Random(seed)).Export()).Distinct().Count() >= 48,
    "practice planning boards vary across seeds");
Check(InscryptionSliderBoard.Parse("|||\n|||\nRingWorm|RingWorm|RingWorm|RingWorm\nCoyote|Stoat_Talking|Automaton|Adder").FindSolution(out int fallbackMoves) is not null &&
    fallbackMoves >= InscryptionSliderBoard.PlanningMinimumMoves && fallbackMoves >= 12, "fallback planning board requires four swaps and twelve moves to reach the goal");
Check(Enumerable.Range(0, 256).All(seed =>
{
    var expert = InscryptionSliderBoard.ExpertPractice(new Random(seed));
    var solved = expert.FindSolution(out int moves);
    int[] attacks = Enumerable.Range(0, 4).SelectMany(row => Enumerable.Range(0, 4).Select(col => expert.At(row, col)))
        .OfType<SliderTile>().Select(tile => InscryptionSliderBoard.Cards[tile.Id].Attack).Where(attack => attack > 0)
        .OrderByDescending(attack => attack).ToArray();
    return expert.Evaluate().Damage < InscryptionSliderBoard.Goal && solved is not null &&
        moves >= InscryptionSliderBoard.ExpertPlanningMinimumMoves && moves >= 14 &&
        solved.Evaluate().Damage >= InscryptionSliderBoard.Goal &&
        attacks.Sum() >= InscryptionSliderBoard.Goal && attacks.Take(3).Sum() < InscryptionSliderBoard.Goal;
}), "seeded expert sliders require fourteen-move planning across all four lanes and remain solvable");
Check(Enumerable.Range(0, 64).Select(seed => InscryptionSliderBoard.ExpertPractice(new Random(seed)).Export()).Distinct().Count() == 64 &&
    Enumerable.Range(0, 128).Any(seed => Enumerable.Range(0, 4).Any(col =>
    {
        var board = InscryptionSliderBoard.ExpertPractice(new Random(seed));
        return board.At(0, col) is { } tile && InscryptionSliderBoard.Cards[tile.Id].Attack > 0 && board.At(1, col) is not null && board.At(2, col) is null;
    })) && Enumerable.Range(0, 128).Any(seed => Enumerable.Range(0, 4).Any(col =>
    {
        var board = InscryptionSliderBoard.ExpertPractice(new Random(seed));
        return board.At(1, col) is not null && board.At(2, col) is not null && board.At(3, col) is { } tile &&
            InscryptionSliderBoard.Cards[tile.Id].Ability.Contains("Airborne", StringComparison.Ordinal);
    })), "expert sliders vary across seeds and include buried reserves and guarded Airborne lanes");
Check(InscryptionSliderBoard.Parse("Coyote|Stoat_Talking|Automaton|Adder\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||").FindSolution(out int expertFallbackMoves) is not null &&
    expertFallbackMoves >= InscryptionSliderBoard.ExpertPlanningMinimumMoves && expertFallbackMoves >= 16,
    "expert fallback board requires four buried reserves and sixteen moves to reach the goal");
Check(Enumerable.Range(0, 64).All(seed =>
{
    var master = InscryptionSliderBoard.MasterPractice(new Random(seed));
    var solved = master.FindSolution(out int moves);
    int[] attacks = Enumerable.Range(0, 4).SelectMany(row => Enumerable.Range(0, 4).Select(col => master.At(row, col)))
        .OfType<SliderTile>().Select(tile => InscryptionSliderBoard.Cards[tile.Id].Attack).Where(attack => attack > 0)
        .OrderByDescending(attack => attack).ToArray();
    int buried = Enumerable.Range(0, 4).Count(col => master.At(0, col) is { } tile && InscryptionSliderBoard.Cards[tile.Id].Attack > 0 &&
        master.At(1, col) is { } decoy && InscryptionSliderBoard.Cards[decoy.Id].Attack == 0 && master.At(2, col) is null && master.At(3, col) is null);
    return master.Evaluate().Damage < InscryptionSliderBoard.Goal && solved is not null &&
        moves >= InscryptionSliderBoard.MasterPlanningMinimumMoves && moves >= 16 && buried == 4 &&
        solved.Evaluate().Damage >= InscryptionSliderBoard.Goal &&
        attacks.Sum() >= InscryptionSliderBoard.Goal && attacks.Take(3).Sum() < InscryptionSliderBoard.Goal;
}), "seeded master sliders require sixteen-move planning across four buried lanes and remain solvable");
Check(Enumerable.Range(0, 64).Select(seed => InscryptionSliderBoard.MasterPractice(new Random(seed)).Export()).Distinct().Count() == 64,
    "master sliders vary across seeds");
Check(InscryptionSliderBoard.Parse("RatKing|Bullfrog|Skink|Shieldbot\nGoat|Cat|Rabbit|Squirrel\n|||\n|||").FindSolution(out int masterFallbackMoves) is not null &&
    masterFallbackMoves >= InscryptionSliderBoard.MasterPlanningMinimumMoves && masterFallbackMoves >= 16,
    "master fallback board requires four buried reserves and sixteen moves to reach the goal");
Check(Enumerable.Range(0, 64).All(seed =>
{
    var tactician = InscryptionSliderBoard.TacticianPractice(new Random(seed));
    var solved = tactician.FindSolution(out int moves);
    int[] attacks = Enumerable.Range(0, 4).SelectMany(row => Enumerable.Range(0, 4).Select(col => tactician.At(row, col)))
        .OfType<SliderTile>().Select(tile => InscryptionSliderBoard.Cards[tile.Id].Attack).Where(attack => attack > 0)
        .OrderByDescending(attack => attack).ToArray();
    int buried = Enumerable.Range(0, 4).Count(col => tactician.At(0, col) is { } tile && InscryptionSliderBoard.Cards[tile.Id].Attack > 0 &&
        tactician.At(1, col) is { } decoy && InscryptionSliderBoard.Cards[decoy.Id].Attack == 0 && tactician.At(2, col) is null && tactician.At(3, col) is null);
    int guardedAirborne = Enumerable.Range(0, 4).Count(col => tactician.At(0, col) is null &&
        tactician.At(1, col) is { } first && InscryptionSliderBoard.Cards[first.Id].Attack == 0 &&
        tactician.At(2, col) is { } second && InscryptionSliderBoard.Cards[second.Id].Attack == 0 &&
        tactician.At(3, col) is { } attacker && InscryptionSliderBoard.Cards[attacker.Id].Attack > 0 &&
        InscryptionSliderBoard.Cards[attacker.Id].Ability.Contains("Airborne", StringComparison.Ordinal));
    return tactician.Evaluate().Damage < InscryptionSliderBoard.Goal && solved is not null &&
        moves >= InscryptionSliderBoard.TacticianPlanningMinimumMoves && moves == 15 && buried == 3 && guardedAirborne == 1 &&
        solved.Evaluate().Damage >= InscryptionSliderBoard.Goal &&
        attacks.Sum() >= InscryptionSliderBoard.Goal && attacks.Take(3).Sum() < InscryptionSliderBoard.Goal;
}), "seeded tactician sliders require fifteen-move planning across three buried lanes and one guarded Airborne lane");
Check(Enumerable.Range(0, 64).Select(seed => InscryptionSliderBoard.TacticianPractice(new Random(seed)).Export()).Distinct().Count() == 64,
    "tactician sliders vary across seeds");
Check(InscryptionSliderBoard.Parse("Coyote|Stoat_Talking|Automaton|\nRingWorm|Squirrel|Rabbit|Goat\n|||Cat\n|||Sparrow").FindSolution(out int tacticianFallbackMoves) is not null &&
    tacticianFallbackMoves >= InscryptionSliderBoard.TacticianPlanningMinimumMoves && tacticianFallbackMoves == 15,
    "tactician fallback board mixes three buried lanes with one guarded Airborne lane and needs fifteen moves");
Check(Enumerable.Range(0, 64).All(seed =>
{
    var conductor = InscryptionSliderBoard.ConductorPractice(new Random(seed));
    var solved = conductor.FindSolution(out int moves);
    int buried = Enumerable.Range(0, 4).Count(col => conductor.At(0, col) is { } tile && InscryptionSliderBoard.Cards[tile.Id].Attack > 0 &&
        conductor.At(1, col) is { } decoy && InscryptionSliderBoard.Cards[decoy.Id].Attack == 0 && conductor.At(2, col) is null && conductor.At(3, col) is null);
    int leaders = Enumerable.Range(0, 4).Count(col => conductor.At(0, col) is { } leader &&
        InscryptionSliderBoard.Cards[leader.Id].Ability.Contains("Leader", StringComparison.Ordinal));
    bool edgeLeader = conductor.At(0, 0) is { } left && InscryptionSliderBoard.Cards[left.Id].Ability.Contains("Leader", StringComparison.Ordinal) ||
        conductor.At(0, 3) is { } right && InscryptionSliderBoard.Cards[right.Id].Ability.Contains("Leader", StringComparison.Ordinal);
    int attackSum = Enumerable.Range(0, 4).Select(col => conductor.At(0, col)).OfType<SliderTile>()
        .Sum(tile => InscryptionSliderBoard.Cards[tile.Id].Attack);
    return conductor.Evaluate().Damage < InscryptionSliderBoard.Goal && solved is not null &&
        moves >= InscryptionSliderBoard.ConductorPlanningMinimumMoves && moves == 16 && buried == 4 && leaders == 1 &&
        edgeLeader && attackSum == 4 && solved.Evaluate().Damage >= InscryptionSliderBoard.Goal;
}), "seeded conductor sliders require sixteen-move planning with an edge Leader and three buried one-power allies");
Check(Enumerable.Range(0, 64).Select(seed => InscryptionSliderBoard.ConductorPractice(new Random(seed)).Export()).Distinct().Count() == 64,
    "conductor sliders vary across seeds");
Check(InscryptionSliderBoard.Parse("Alpha|Stoat_Talking|Automaton|Adder\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||").FindSolution(out int conductorFallbackMoves) is not null &&
    conductorFallbackMoves >= InscryptionSliderBoard.ConductorPlanningMinimumMoves && conductorFallbackMoves == 16,
    "conductor fallback board uses an edge Leader and three buried allies in sixteen moves");
Check(Enumerable.Range(0, 64).All(seed =>
{
    var echo = InscryptionSliderBoard.EchoPractice(new Random(seed));
    var solved = echo.FindSolution(out int moves);
    int buried = Enumerable.Range(0, 4).Count(col => echo.At(0, col) is { } tile && InscryptionSliderBoard.Cards[tile.Id].Attack > 0 &&
        echo.At(1, col) is { } decoy && InscryptionSliderBoard.Cards[decoy.Id].Attack == 0 && echo.At(2, col) is null && echo.At(3, col) is null);
    int echoes = Enumerable.Range(0, 4).Count(col => echo.At(0, col) is { } attacker &&
        InscryptionSliderBoard.Cards[attacker.Id].Ability.Contains("Bifurcated Strike", StringComparison.Ordinal));
    bool internalEcho = echo.At(0, 1) is { } middleLeft && InscryptionSliderBoard.Cards[middleLeft.Id].Ability.Contains("Bifurcated Strike", StringComparison.Ordinal) ||
        echo.At(0, 2) is { } middleRight && InscryptionSliderBoard.Cards[middleRight.Id].Ability.Contains("Bifurcated Strike", StringComparison.Ordinal);
    int attackSum = Enumerable.Range(0, 4).Select(col => echo.At(0, col)).OfType<SliderTile>()
        .Sum(tile => InscryptionSliderBoard.Cards[tile.Id].Attack);
    return echo.Evaluate().Damage < InscryptionSliderBoard.Goal && solved is not null &&
        moves >= InscryptionSliderBoard.EchoPlanningMinimumMoves && moves == 16 && buried == 4 && echoes == 1 &&
        internalEcho && attackSum == 4 && solved.Evaluate().Damage >= InscryptionSliderBoard.Goal;
}), "seeded echo sliders require sixteen-move planning with an internal bifurcated-strike Mantis and four buried lanes");
Check(Enumerable.Range(0, 64).Select(seed => InscryptionSliderBoard.EchoPractice(new Random(seed)).Export()).Distinct().Count() == 64,
    "echo sliders vary across seeds");
Check(InscryptionSliderBoard.Parse("Stoat_Talking|Mantis|Automaton|Adder\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||").FindSolution(out int echoFallbackMoves) is not null &&
    echoFallbackMoves >= InscryptionSliderBoard.EchoPlanningMinimumMoves && echoFallbackMoves == 16,
    "echo fallback board hits two adjacent lanes with an internal Mantis in sixteen moves");
Check(Enumerable.Range(0, 64).All(seed =>
{
    var relay = InscryptionSliderBoard.RelayPractice(new Random(seed));
    var solved = relay.FindSolution(out int moves);
    int buried = Enumerable.Range(0, 4).Count(col => relay.At(0, col) is not null &&
        relay.At(1, col) is { } decoy && InscryptionSliderBoard.Cards[decoy.Id].Attack == 0 && relay.At(2, col) is null && relay.At(3, col) is null);
    int mantis = Enumerable.Range(0, 4).Count(col => relay.At(0, col) is { } tile && tile.Id == "Mantis");
    bool internalMantis = relay.At(0, 1)?.Id == "Mantis" || relay.At(0, 2)?.Id == "Mantis";
    bool edgeBell = relay.At(0, 3)?.Id == "SquidBell";
    int allies = Enumerable.Range(0, 4).Count(col => relay.At(0, col) is { } tile &&
        tile.Id != "Mantis" && tile.Id != "SquidBell" && InscryptionSliderBoard.Cards[tile.Id].Attack == 1);
    var probe = relay.Copy();
    for (int col = 0; col < 4; col++)
    {
        probe.Move(1, col, 1);
        probe.Move(0, col, 1);
        probe.Move(2, col, 1);
        probe.Move(1, col, 1);
    }
    return relay.Evaluate().Damage < InscryptionSliderBoard.Goal && solved is not null &&
        moves >= InscryptionSliderBoard.RelayPlanningMinimumMoves && moves == 16 &&
        buried == 4 && mantis == 1 && internalMantis && edgeBell && allies == 2 &&
        probe.Evaluate().Damage == InscryptionSliderBoard.Goal && solved.Evaluate().Damage >= InscryptionSliderBoard.Goal;
}), "seeded relay sliders require sixteen-move planning with an internal bifurcated Mantis, three-power allies and an edge Bell");
Check(Enumerable.Range(0, 64).Select(seed => InscryptionSliderBoard.RelayPractice(new Random(seed)).Export()).Distinct().Count() == 64,
    "relay sliders vary across seeds");
Check(InscryptionSliderBoard.Parse("Stoat_Talking|Mantis|Automaton|SquidBell\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||").FindSolution(out int relayFallbackMoves) is not null &&
    relayFallbackMoves >= InscryptionSliderBoard.RelayPlanningMinimumMoves && relayFallbackMoves == 16,
    "relay fallback board combines an internal Mantis, two allies and an edge Bell in sixteen moves");
Check(Enumerable.Range(0, 64).All(seed =>
{
    var trident = InscryptionSliderBoard.TridentPractice(new Random(seed));
    var solved = trident.FindSolution(out int moves);
    int buried = Enumerable.Range(0, 4).Count(col => trident.At(0, col) is not null &&
        trident.At(1, col) is { } decoy && InscryptionSliderBoard.Cards[decoy.Id].Attack == 0 && trident.At(2, col) is null && trident.At(3, col) is null);
    int gods = Enumerable.Range(0, 4).Count(col => trident.At(0, col) is { } tile && tile.Id == "MantisGod");
    bool edgeGod = trident.At(0, 0)?.Id == "MantisGod" || trident.At(0, 3)?.Id == "MantisGod";
    int allies = Enumerable.Range(0, 4).Count(col => trident.At(0, col) is { } tile &&
        tile.Id != "MantisGod" && InscryptionSliderBoard.Cards[tile.Id].Attack == 1);
    var probe = trident.Copy();
    for (int col = 0; col < 4; col++)
    {
        probe.Move(1, col, 1);
        probe.Move(0, col, 1);
        probe.Move(2, col, 1);
        probe.Move(1, col, 1);
    }
    return trident.Evaluate().Damage < InscryptionSliderBoard.Goal && solved is not null &&
        moves >= InscryptionSliderBoard.TridentPlanningMinimumMoves && moves == 16 &&
        buried == 4 && gods == 1 && edgeGod && allies == 3 &&
        probe.Evaluate().Damage == InscryptionSliderBoard.Goal && solved.Evaluate().Damage >= InscryptionSliderBoard.Goal;
}), "seeded trident sliders require sixteen-move planning with an edge Trifurcated Strike MantisGod and three buried allies");
Check(Enumerable.Range(0, 64).Select(seed => InscryptionSliderBoard.TridentPractice(new Random(seed)).Export()).Distinct().Count() == 64,
    "trident sliders vary across seeds");
Check(InscryptionSliderBoard.Parse("Stoat_Talking|Automaton|Adder|MantisGod\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||").FindSolution(out int tridentFallbackMoves) is not null &&
    tridentFallbackMoves >= InscryptionSliderBoard.TridentPlanningMinimumMoves && tridentFallbackMoves == 16,
    "trident fallback board combines an edge Trifurcated Strike MantisGod and three buried allies in sixteen moves");
Check(Enumerable.Range(0, 64).All(seed =>
{
    var circuit = InscryptionSliderBoard.CircuitPractice(new Random(seed));
    var solved = circuit.FindSolution(out int moves);
    int buried = Enumerable.Range(0, 4).Count(col => circuit.At(0, col) is not null &&
        circuit.At(1, col) is { } decoy && InscryptionSliderBoard.Cards[decoy.Id].Attack == 0 && circuit.At(2, col) is null && circuit.At(3, col) is null);
    int conduits = Enumerable.Range(0, 4).Count(col => circuit.At(0, col)?.Id is "AttackConduit" or "NullConduit");
    int bells = Enumerable.Range(0, 4).Count(col => circuit.At(0, col)?.Id == "SquidBell");
    int attackConduits = Enumerable.Range(0, 4).Count(col => circuit.At(0, col)?.Id == "AttackConduit");
    var probe = circuit.Copy();
    for (int col = 0; col < 4; col++)
    {
        probe.Move(1, col, 1);
        probe.Move(0, col, 1);
        probe.Move(2, col, 1);
        probe.Move(1, col, 1);
    }
    bool everyLaneRequired = Enumerable.Range(0, 4).All(skip =>
    {
        var partial = circuit.Copy();
        for (int col = 0; col < 4; col++)
        {
            if (col == skip) continue;
            partial.Move(1, col, 1);
            partial.Move(0, col, 1);
            partial.Move(2, col, 1);
            partial.Move(1, col, 1);
        }
        return partial.Evaluate().Damage < InscryptionSliderBoard.Goal;
    });
    return circuit.Evaluate().Damage < InscryptionSliderBoard.Goal && solved is not null &&
        moves >= InscryptionSliderBoard.CircuitPlanningMinimumMoves && moves == 16 &&
        buried == 4 && conduits >= 2 && bells == 1 && attackConduits >= 1 && everyLaneRequired &&
        probe.Evaluate().Damage == InscryptionSliderBoard.Goal && solved.Evaluate().Damage >= InscryptionSliderBoard.Goal;
}), "seeded circuit sliders require sixteen-move planning with buried conduits powering an internal Bell and every lane required");
Check(Enumerable.Range(0, 64).Select(seed => InscryptionSliderBoard.CircuitPractice(new Random(seed)).Export()).Distinct().Count() == 64,
    "circuit sliders vary across seeds");
Check(InscryptionSliderBoard.Parse("NullConduit|SquidBell|AttackConduit|Stoat_Talking\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||").FindSolution(out int circuitFallbackMoves) is not null &&
    circuitFallbackMoves >= InscryptionSliderBoard.CircuitPlanningMinimumMoves && circuitFallbackMoves == 16,
    "circuit fallback board combines two conduits, an internal Bell and an ally in sixteen moves");
Check(Enumerable.Range(0, 64).All(seed =>
{
    var chime = InscryptionSliderBoard.ChimePractice(new Random(seed));
    var solved = chime.FindSolution(out int moves);
    int buried = Enumerable.Range(0, 4).Count(col => chime.At(0, col) is not null &&
        chime.At(1, col) is { } decoy && InscryptionSliderBoard.Cards[decoy.Id].Attack == 0 && chime.At(2, col) is null && chime.At(3, col) is null);
    int bells = Enumerable.Range(0, 4).Count(col => chime.At(0, col)?.Id == "SquidBell");
    bool laneTwoBell = chime.At(0, 2)?.Id == "SquidBell";
    bool laneThreeBell = chime.At(0, 3)?.Id == "SquidBell";
    int allies = Enumerable.Range(0, 2).Count(col => chime.At(0, col) is { } tile &&
        InscryptionSliderBoard.Cards[tile.Id].Attack == 1 && tile.Id != "SquidBell");
    var probe = chime.Copy();
    for (int col = 0; col < 4; col++)
    {
        probe.Move(1, col, 1);
        probe.Move(0, col, 1);
        probe.Move(2, col, 1);
        probe.Move(1, col, 1);
    }
    bool everyLaneRequired = Enumerable.Range(0, 4).All(skip =>
    {
        var partial = chime.Copy();
        for (int col = 0; col < 4; col++)
        {
            if (col == skip) continue;
            partial.Move(1, col, 1);
            partial.Move(0, col, 1);
            partial.Move(2, col, 1);
            partial.Move(1, col, 1);
        }
        return partial.Evaluate().Damage < InscryptionSliderBoard.Goal;
    });
    return chime.Evaluate().Damage < InscryptionSliderBoard.Goal && solved is not null &&
        moves >= InscryptionSliderBoard.ChimePlanningMinimumMoves && moves == 16 &&
        buried == 4 && bells == 2 && laneTwoBell && laneThreeBell && allies == 2 && everyLaneRequired &&
        probe.Evaluate().Damage == InscryptionSliderBoard.Goal && solved.Evaluate().Damage >= InscryptionSliderBoard.Goal;
}), "seeded chime sliders require sixteen-move planning with two Bells and two allies across four buried lanes");
Check(Enumerable.Range(0, 64).Select(seed => InscryptionSliderBoard.ChimePractice(new Random(seed)).Export()).Distinct().Count() == 64,
    "chime sliders vary across seeds");
Check(InscryptionSliderBoard.Parse("Stoat_Talking|Automaton|SquidBell|SquidBell\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||").FindSolution(out int chimeFallbackMoves) is not null &&
    chimeFallbackMoves >= InscryptionSliderBoard.ChimePlanningMinimumMoves && chimeFallbackMoves == 16,
    "chime fallback board combines two one-power allies and two Bells in sixteen moves");
Check(Enumerable.Range(0, 64).All(seed =>
{
    var wing = InscryptionSliderBoard.WingPractice(new Random(seed));
    var solved = wing.FindSolution(out int moves);
    int buried = Enumerable.Range(0, 4).Count(col => wing.At(0, col) is not null &&
        wing.At(1, col) is { } decoy && InscryptionSliderBoard.Cards[decoy.Id].Attack == 0 && wing.At(2, col) is null && wing.At(3, col) is null);
    bool edgeStrikers = (wing.At(0, 0)?.Id == "Mantis" && wing.At(0, 3)?.Id == "MantisGod") ||
        (wing.At(0, 0)?.Id == "MantisGod" && wing.At(0, 3)?.Id == "Mantis");
    int allies = Enumerable.Range(1, 2).Count(col => wing.At(0, col) is { } tile &&
        InscryptionSliderBoard.Cards[tile.Id].Attack == 1 && tile.Id is not ("Mantis" or "MantisGod"));
    var probe = wing.Copy();
    for (int col = 0; col < 4; col++)
    {
        probe.Move(1, col, 1);
        probe.Move(0, col, 1);
        probe.Move(2, col, 1);
        probe.Move(1, col, 1);
    }
    bool everyLaneRequired = Enumerable.Range(0, 4).All(skip =>
    {
        var partial = wing.Copy();
        for (int col = 0; col < 4; col++)
        {
            if (col == skip) continue;
            partial.Move(1, col, 1);
            partial.Move(0, col, 1);
            partial.Move(2, col, 1);
            partial.Move(1, col, 1);
        }
        return partial.Evaluate().Damage < InscryptionSliderBoard.Goal;
    });
    return wing.Evaluate().Damage < InscryptionSliderBoard.Goal && solved is not null &&
        moves >= InscryptionSliderBoard.WingPlanningMinimumMoves && moves == 16 &&
        buried == 4 && edgeStrikers && allies == 2 && everyLaneRequired &&
        probe.Evaluate().Damage == InscryptionSliderBoard.Goal && solved.Evaluate().Damage >= InscryptionSliderBoard.Goal;
}), "seeded wing sliders require sixteen-move planning with opposite edge strikers and two middle allies");
Check(Enumerable.Range(0, 64).Select(seed => InscryptionSliderBoard.WingPractice(new Random(seed)).Export()).Distinct().Count() == 64,
    "wing sliders vary across seeds");
Check(InscryptionSliderBoard.Parse("Mantis|Stoat_Talking|Automaton|MantisGod\nRingWorm|Squirrel|Rabbit|Goat\n|||\n|||").FindSolution(out int wingFallbackMoves) is not null &&
    wingFallbackMoves >= InscryptionSliderBoard.WingPlanningMinimumMoves && wingFallbackMoves == 16,
    "wing fallback board combines opposite edge strikers and two middle allies in sixteen moves");
var migrationBaseline = Enumerable.Range(0, 153).Where(id => FocusExitPuzzleSpec.FamilyIdentity(id) == id)
    .GroupBy(id => FocusExitPuzzleSpec.FamilyGroups[id], StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
Check(FocusExitPuzzleSpec.HistoricalFamilyGroups.Take(144).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.HistoricalFamilyGroups.Take(144).GroupBy(group => group).All(group => group.Count() == 16) &&
    FocusExitPuzzleSpec.HistoricalFamilyGroups.Skip(144).Take(9).SequenceEqual(new[] { "Numerical", "Wordplay", "Ciphers", "Deduction & comprehension", "Patterns & spatial", "Vocabulary", "Card puzzles", "Word deduction", "Inscryption" }) &&
    migrationBaseline.Count == 9 && migrationBaseline["Word deduction"] == 5 && migrationBaseline["Minigames"] == 13 &&
    migrationBaseline.Where(pair => pair.Key != "Word deduction" && pair.Key != "Minigames").All(pair => pair.Value == 17),
    "documented 144-to-153 category migration preserves historical names and current baseline representation");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(511).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(511).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "first corrective balanced family group cycle");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(520).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(520).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "second corrective balanced family group cycle");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(529).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(529).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "third corrective balanced family group cycle");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(538).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(538).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "fourth balanced roadmap family group cycle");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(547).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(547).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "fifth balanced planning-review family group cycle");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(556).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(556).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "sixth balanced progress-details family group cycle");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(565).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(565).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "seventh balanced workspace-settings family group cycle");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(574).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(574).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "eighth balanced diagnostics family group cycle");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(583).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(583).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "ninth balanced reading-desk family group cycle");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(592).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(592).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "tenth balanced task-library family group cycle");
string[] taskLibraryPuzzles = { "Integer triangle side count", "Odd-position letter reversal", "Adjacent-pair reversal cipher", "Mislabeled-box deduction", "Vertical mirror letter count", "Occupation term from description", "Same-suit card pair count", "Wordle matched letter value sum", "Coin adjacent-change sequence count" };
Check(FocusExitPuzzleSpec.Families.Skip(592).Take(9).SequenceEqual(taskLibraryPuzzles), "task-library tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(601).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(601).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "eleventh balanced local-data-safety family group cycle");
string[] localDataSafetyPuzzles = { "Square frame interior count", "Middle letter position value", "Reversed Caesar decode", "Two-clue seating first", "Two diagonal cell union", "Reference term definition", "Minimum red cards in oversized hand", "Wordle feedback pattern string", "2048 left-merge result" };
Check(FocusExitPuzzleSpec.Families.Skip(601).Take(9).SequenceEqual(localDataSafetyPuzzles), "local-data-safety tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(610).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(610).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "twelfth balanced workspace-presentation family group cycle");
string[] workspacePresentationPuzzles = { "Alternating sign series sum", "Repeated-letter word match", "Vowel-consonant shift cipher", "Two-negative matching deduction", "Checkerboard shaded cell count", "Culinary technique definition", "Distinct ranked hand count", "Common-letter tally between guesses", "Connect-four landing row" };
Check(FocusExitPuzzleSpec.Families.Skip(610).Take(9).SequenceEqual(workspacePresentationPuzzles), "workspace-presentation tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(619).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(619).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "thirteenth balanced writing-export family group cycle");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(628).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(628).Take(9).GroupBy(group => group).All(group => group.Count() == 1),
    "fourteenth balanced research-notes family group cycle");
Check(FocusExitPuzzleSpec.Families.Skip(628).Take(9).SequenceEqual(new[] { "Fifth-score integer mean", "Last letter moved to front", "Consonant Atbash decode", "Four-book clue order", "Two-leg grid endpoint", "Editing term definitions", "First heart in five cards", "Five-letter anagram choice", "Three-pile Nim winning moves" }), "fourteenth tax nine new balanced puzzle families");
string[] writingExportPuzzles = { "Weighted three-score total", "Cyclic vowel encoder", "Paired swap Caesar cipher", "Two-rule membership chain", "Polygon diagonal fan triangles", "Research verb definitions", "Three-card aces-low total", "Positional word mismatch count", "Five-tile inversion count" };
Check(FocusExitPuzzleSpec.Families.Skip(619).Take(9).SequenceEqual(writingExportPuzzles), "writing-export tax nine newly balanced ordinary puzzle families");
Check(InscryptionSliderBoard.Parse("|||\n|||\n|MantisGod||\n|||").Evaluate().Damage == 3, "trifurcated strike");
Check(InscryptionSliderBoard.Parse("|||\n|||\nDireWolf|||\n|||").Evaluate().Damage == 4, "double strike");
Check(InscryptionSliderBoard.Parse("|||\nSkunk|||\nWolf|||\n|||").Evaluate().Damage == 0, "stinky and blocking");
Check(InscryptionSliderBoard.Parse("|||\nMudTurtle|||\nDireWolf|||\n|||").Evaluate().Damage == 0, "first strike armor, second strike blocked");
Check(InscryptionSliderBoard.Parse("|||\n|MoleMan||\nRaven|||\n|||").Evaluate().Damage == 0, "burrowing mighty leap");
Check(InscryptionSliderBoard.CombatSigils.Concat(InscryptionSliderBoard.OutsidePhaseSigils).Concat(InscryptionSliderBoard.UnresolvedSigils).Distinct().Count() == 94, "playable sigil reference coverage");
var guideLayout = InscryptionSliderBoard.Parse("|||\n!Skink|||\nRaven|Sparrow||\n|||");
var guideBefore = guideLayout.Export();
string cabinetGuide = SliderPresentation.BoardGuide(guideLayout);
Check(cabinetGuide.Contains("Loose Tail") && cabinetGuide.Split("Airborne —").Length == 2 &&
    !cabinetGuide.Contains("Trifurcated Strike") && guideLayout.Export() == guideBefore,
    "board help explains only present abilities once without moving a card");
Check(SliderPresentation.BoardGuide(InscryptionSliderBoard.Parse("|||\n|||\nWolf|||\n|||")) == "",
    "boards without abilities need no extra rules");
Check(SliderPresentation.TileHeight(SliderTileScale.Compact) < SliderPresentation.TileHeight(SliderTileScale.Standard) &&
    SliderPresentation.TileHeight(SliderTileScale.Standard) < SliderPresentation.TileHeight(SliderTileScale.Large) &&
    SliderPresentation.StatFontSize(SliderTileScale.Large) > SliderPresentation.StatFontSize(SliderTileScale.Compact) &&
    SliderPresentation.IconSize(SliderTileScale.Large) > SliderPresentation.IconSize(SliderTileScale.Compact) &&
    new[] { SliderPresentation.ScaleLabel(SliderTileScale.Compact), SliderPresentation.ScaleLabel(SliderTileScale.Standard), SliderPresentation.ScaleLabel(SliderTileScale.Large) }.Distinct().Count() == 3,
    "independent cabinet tile scale helpers");
Check(SliderPresentation.MoveAnimationMilliseconds(SliderMotionSpeed.Slow, false) > SliderPresentation.MoveAnimationMilliseconds(SliderMotionSpeed.Normal, false) &&
    SliderPresentation.MoveAnimationMilliseconds(SliderMotionSpeed.Normal, false) > SliderPresentation.MoveAnimationMilliseconds(SliderMotionSpeed.Fast, false) &&
    SliderPresentation.MoveAnimationMilliseconds(SliderMotionSpeed.Fast, false) > 0 &&
    SliderPresentation.MoveAnimationMilliseconds(SliderMotionSpeed.Normal, true) == 0 &&
    SliderPresentation.MoveAnimationMilliseconds(SliderMotionSpeed.Off, false) == 0,
    "cabinet animation speed and reduced-motion helpers");
Check(SliderPresentation.ClickDirection(4, 100) == -1 && SliderPresentation.ClickDirection(25, 100) == -1 &&
    SliderPresentation.ClickDirection(50, 100) == 0 && SliderPresentation.ClickDirection(75, 100) == 1 &&
    SliderPresentation.ClickDirection(96, 100) == 1 && SliderPresentation.ClickDirection(-1, 100) == 0 &&
    SliderPresentation.ClickDirection(50, 0) == 0, "cabinet upper and lower edge click intent");
Check(SliderPresentation.CardName("Stoat_Talking") == "Stoat Talking" &&
    SliderPresentation.RowSide(0) == "Enemy" && SliderPresentation.RowSide(2) == "Your attack" &&
    SliderPresentation.StatCaption(true, SliderTileScale.Compact) == "A" &&
    SliderPresentation.StatCaption(false, SliderTileScale.Standard) == "HP" &&
    SliderPresentation.SigilLabel(SliderSigilDisplay.Text) != SliderPresentation.SigilLabel(SliderSigilDisplay.Symbols),
    "cabinet visible label and sigil mode helpers");
var replayBoard = InscryptionSliderBoard.Parse("|||\nWolf|Bullfrog||\nRaven|Raven|Wolf|\n|||");
var replaySteps = SliderReplay.Build(replayBoard);
Check(replaySteps.Count >= 7 && replaySteps.Count(step => step.Title.StartsWith("Lane ", StringComparison.Ordinal)) == 4 &&
    replaySteps[^1].IsDamageSummary && replaySteps[^1].Detail.Contains("direct damage", StringComparison.Ordinal) &&
    SliderReplay.Build(replayBoard).SequenceEqual(replaySteps) &&
    SliderReplay.Format(replaySteps).Contains("Model:", StringComparison.Ordinal),
    "deterministic cabinet replay explanation");
var outsideReplay = SliderReplay.Build(InscryptionSliderBoard.Parse("|||\n|||\nElk|||\n|||"));
Check(outsideReplay[0].Detail.Contains("Sprinter", StringComparison.Ordinal) &&
    outsideReplay[0].Detail.Contains("not simulated", StringComparison.Ordinal),
    "cabinet replay discloses outside-phase sigils");
var workshopBoard = InscryptionSliderBoard.Parse("Coyote|||\n|||\n|||\n|||");
var workshopEdited = SliderWorkshop.SetCell(workshopBoard, 0, 0, "Wolf", true);
Check(workshopEdited.At(0, 0) == new SliderTile("Wolf", true) &&
    workshopBoard.At(0, 0) == new SliderTile("Coyote", false),
    "workshop edits are independent and preserve locks");
var workshopCleared = SliderWorkshop.SetCell(workshopEdited, 0, 0, null, false);
Check(workshopCleared.At(0, 0) is null && workshopCleared.Export() == SliderWorkshop.Empty().Export() &&
    SliderWorkshop.AllowedCards.Count >= 40 &&
    SliderWorkshop.AllowedCards.Distinct(StringComparer.Ordinal).Count() == SliderWorkshop.AllowedCards.Count &&
    SliderWorkshop.AllowedCards.Contains("Wolf"), "workshop empty board, cell clearing and allowed card list");
bool InvalidWorkshopCard()
{
    try { SliderWorkshop.SetCell(workshopBoard, 0, 1, "CustomMod_Card", false); return false; }
    catch (FormatException) { return true; }
}
bool InvalidWorkshopCell()
{
    try { SliderWorkshop.SetCell(workshopBoard, 4, 0, "Wolf", false); return false; }
    catch (ArgumentOutOfRangeException) { return true; }
}
Check(InvalidWorkshopCard() && InvalidWorkshopCell(), "workshop rejects unsupported cards and coordinates");
Check(FocusExitPuzzleSpec.Groups.Count == 9 && FocusExitPuzzleSpec.Groups.All(group => group.Count() == 90) &&
    FocusExitPuzzleSpec.SelectableFamilyCount == 810 && FocusExitPuzzleSpec.Families.Count == 826 &&
    FocusExitPuzzleSpec.BalanceTaxBatchEnds.Last() == 826 &&
    FocusExitPuzzleSpec.Groups.Single(group => group.Key == "Minigames").Count(id => id == 128) == 1 &&
    Enumerable.Range(128, 16).Append(152).All(id => FocusExitPuzzleSpec.FamilyIdentity(id) == 128 && FocusExitPuzzleSpec.FamilyGroups[id] == "Minigames") &&
    Enumerable.Range(0, FocusExitPuzzleSpec.Families.Count).Count(FocusExitPuzzleSpec.IsSliderVariant) == 17,
    "nine equally represented categories; Inscryption is exactly one selectable family with seventeen stable variants");
foreach (int family in Enumerable.Range(358, 18))
{
    var doubleTaxRandom = new Random(24001 + family);
    var samples = Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(doubleTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 28,
        "double-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(376, 9))
{
    var workloadTaxRandom = new Random(29301 + family);
    var samples = Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(workloadTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 28,
        "workload-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(385, 9))
{
    var minimapTaxRandom = new Random(31701 + family);
    var samples = Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(minimapTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 28,
        "minimap-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(394, 9))
{
    var cabinetTaxRandom = new Random(33401 + family);
    var samples = Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(cabinetTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 28,
        "cabinet-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(403, 9))
{
    var structureTaxRandom = new Random(35101 + family);
    var samples = Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(structureTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 28,
        "structure-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(412, 9))
{
    var referencesTaxRandom = new Random(36901 + family);
    var samples = Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(referencesTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 28,
        "references-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(421, 9))
{
    var writingAidsTaxRandom = new Random(38701 + family);
    var samples = Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(writingAidsTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 28,
        "writing-aids-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(430, 9))
{
    var settingsGuidanceTaxRandom = new Random(40301 + family);
    var samples = Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(settingsGuidanceTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 28,
        "settings-guidance-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(493, 18))
{
    var warningTaxRandom = new Random(41701 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(warningTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "warnings-double-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(511, 9))
{
    var correctionTaxRandom = new Random(51801 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(correctionTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "correction-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(520, 9))
{
    var secondCorrectionTaxRandom = new Random(52901 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(secondCorrectionTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "second correction-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(529, 9))
{
    var thirdCorrectionTaxRandom = new Random(53801 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(thirdCorrectionTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "third correction-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(538, 9))
{
    var roadmapTaxRandom = new Random(54701 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(roadmapTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "roadmap-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(547, 9))
{
    var planningReviewTaxRandom = new Random(55601 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(planningReviewTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "planning-review-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(556, 9))
{
    var progressDetailsTaxRandom = new Random(56501 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(progressDetailsTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "progress-details-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(565, 9))
{
    var workspaceSettingsTaxRandom = new Random(57401 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(workspaceSettingsTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "workspace-settings-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(574, 9))
{
    var diagnosticsTaxRandom = new Random(58301 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(diagnosticsTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "diagnostics-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(583, 9))
{
    var readingDeskTaxRandom = new Random(59201 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(readingDeskTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "reading-desk-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(592, 9))
{
    var taskLibraryTaxRandom = new Random(60101 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(taskLibraryTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "task-library-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(601, 9))
{
    var localDataSafetyTaxRandom = new Random(70101 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(localDataSafetyTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "local-data-safety-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(610, 9))
{
    var workspacePresentationTaxRandom = new Random(81101 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(workspacePresentationTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "workspace-presentation-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(619, 9))
{
    var writingExportTaxRandom = new Random(82301 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(writingExportTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "writing-export-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(628, 9))
{
    var researchNotesTaxRandom = new Random(83401 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(researchNotesTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "research-notes-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(637, 18))
{
    var unpaidTaxRandom = new Random(84501 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(unpaidTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "unpaid-tax double balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
foreach (int family in Enumerable.Range(655, 9))
{
    var compileFixTaxRandom = new Random(86101 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(compileFixTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "compile-fix-tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
string[] compileFixPuzzles = { "Average of three consecutive integers", "Replace first and last letters", "Atbash with offset shift", "Contrapositive validity check", "Rotate grid ninety degrees", "Culinary herb definitions", "Queen count in four cards", "Vowel count in five-letter word", "Hex pile take-away check" };
Check(FocusExitPuzzleSpec.Families.Skip(655).Take(9).SequenceEqual(compileFixPuzzles), "compile-fix tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(655).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(655).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "sixteenth balanced family group cycle");
foreach (int family in Enumerable.Range(664, 9))
{
    var puzzleBatchRandom = new Random(67101 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(puzzleBatchRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "puzzle-studio tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
string[] workspaceReviewTaxPuzzles = { "Alternating-position sequence total", "Next-vowel word encoding", "Double-position Caesar decode", "Disjunctive elimination inference", "Grid cells crossed by diagonal", "Textile term definitions", "Red even-rank count in hand", "Adjacent letter pair word choice", "Adjacent coin face change count" };
Check(FocusExitPuzzleSpec.Families.Skip(682).Take(9).SequenceEqual(workspaceReviewTaxPuzzles), "workspace-review tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(682).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(682).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "nineteenth balanced family group cycle");
string[] studyComposeTaxPuzzles = { "Sum of multiples in a range", "Middle-three letter reversal", "Telephone keypad code", "Three-way assignment deduction", "Cells at exact grid distance", "Music term definitions", "Card pairs summing to thirteen", "Single repeated-letter word choice", "Longest identical coin run" };
Check(FocusExitPuzzleSpec.Families.Skip(691).Take(9).SequenceEqual(studyComposeTaxPuzzles), "study-compose tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(691).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(691).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "twentieth balanced family group cycle");
foreach (int family in Enumerable.Range(700, 9))
{
    var notebookExtractTaxRandom = new Random(87101 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(notebookExtractTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "notebook-extract tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
string[] notebookExtractTaxPuzzles = { "Median of five distinct numbers", "Reverse consonants of five-letter word", "Alternating-key Caesar decode", "Three-person elimination deduction", "Direction changes in route", "Literary device definitions", "Card pairs sharing a suit", "Alphabetical-order word choice", "Head-grouping adjacent swaps" };
Check(FocusExitPuzzleSpec.Families.Skip(700).Take(9).SequenceEqual(notebookExtractTaxPuzzles), "notebook-extract tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(700).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(700).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "twenty-first balanced family group cycle");
foreach (int family in Enumerable.Range(709, 9))
{
    var sectionExportTaxRandom = new Random(88101 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(sectionExportTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "section-export tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
string[] sectionExportTaxPuzzles = { "Greatest common divisor of two numbers", "Second and fifth letter swap", "Keyboard-row shift decode", "Relative seating left-right deduction", "Vertical reflection overlap count", "Nautical term definitions", "Same-parity card pair count", "Double-letter target choice", "Alternating coin row minimum flips" };
Check(FocusExitPuzzleSpec.Families.Skip(709).Take(9).SequenceEqual(sectionExportTaxPuzzles), "section-export tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(709).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(709).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "twenty-second balanced family group cycle");
foreach (int family in Enumerable.Range(718, 9))
{
    var sectionCopyTaxRandom = new Random(89101 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(sectionCopyTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "section-copy tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
string[] sectionCopyTaxPuzzles = { "Sum of two positive cubes", "Swap first and third letters", "Consonant-shift Caesar decode", "Three-event time-slot deduction", "Grid mirror missing cell", "Bookbinding term definitions", "Adjacent-rank card pair count", "First-letter-after-second word choice", "Tic-tac-toe winning move count" };
Check(FocusExitPuzzleSpec.Families.Skip(718).Take(9).SequenceEqual(sectionCopyTaxPuzzles), "section-copy tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(718).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(718).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "twenty-third balanced family group cycle");
foreach (int family in Enumerable.Range(727, 9))
{
    var plannerTaxRandom = new Random(90101 + family);
    var samples = Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(plannerTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "planner tax balanced family diversity and answer contract: " + FocusExitPuzzleSpec.Families[family]);
}
string[] plannerTaxPuzzles = { "Sum of squares of two consecutive integers", "Swap second and fourth letters", "Odd-position Caesar decode", "Three-ticket exclusion deduction", "Grid half-turn change count", "Mineralogy term definitions", "Ranks summing to fourteen pair count", "Exact-vowel-count word choice", "2048 right-merge result" };
Check(FocusExitPuzzleSpec.Families.Skip(727).Take(9).SequenceEqual(plannerTaxPuzzles), "planner tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(727).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(727).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "twenty-fourth balanced family group cycle");
string[] appendSectionTaxPuzzles = { "Sum of proper divisors", "Move last letter to front", "Reversed A1Z26 decode", "Speaker-order immediate-successor deduction", "Grid diagonal reflection change count", "Horology term definitions", "Red high-rank count in five cards", "Three-letter containment word choice", "Tic-tac-toe immediate winning cell" };
Check(FocusExitPuzzleSpec.Families.Skip(736).Take(9).SequenceEqual(appendSectionTaxPuzzles), "append-section tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(736).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(736).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "twenty-fifth balanced family group cycle");
foreach (int family in Enumerable.Range(736, 9))
{
    var appendTaxRandom = new Random(45101 + family);
    var samples = Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(appendTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "append-section family diversity and answer contracts: " + FocusExitPuzzleSpec.Families[family]);
}
string[] insertSectionTaxPuzzles = { "Prime count in a range", "Delete second and fourth letters", "Running-position Caesar decode",
    "Shelf-order immediate-successor deduction", "Grid clockwise rotation change count", "Papermaking term definitions",
    "Face-card count in five cards", "Exactly-one containment word choice", "Three-pile Nim winning heap count" };
Check(FocusExitPuzzleSpec.Families.Skip(745).Take(9).SequenceEqual(insertSectionTaxPuzzles), "insert-section tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(745).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(745).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "twenty-sixth balanced family group cycle");
foreach (int family in Enumerable.Range(745, 9))
{
    var insertTaxRandom = new Random(61901 + family);
    var samples = Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(insertTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") && puzzle.Hint.Length > 0 && puzzle.Explanation.Length > 0 &&
        (!puzzle.IsChoice || (puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1))) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "insert-section family diversity and answer contracts: " + FocusExitPuzzleSpec.Families[family]);
}
string[] sectionMoveTaxPuzzles = { "Sum of even digits", "Reverse last three letters", "Square-position Caesar decode",
    "Box-weight lightest deduction", "Grid orthogonal filled-pair count", "Mycology term definitions",
    "Five-card rank spread", "Repeated-vowel word choice", "Attribute triple completion" };
Check(FocusExitPuzzleSpec.Families.Skip(754).Take(9).SequenceEqual(sectionMoveTaxPuzzles), "section-move tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(754).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(754).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "twenty-seventh balanced family group cycle");
foreach (int family in Enumerable.Range(754, 9))
{
    var sectionMoveTaxRandom = new Random(81901 + family);
    var samples = Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(sectionMoveTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") && puzzle.Hint.Length > 0 && puzzle.Explanation.Length > 0 &&
        (!puzzle.IsChoice || (puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1))) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "section-move family diversity and answer contracts: " + FocusExitPuzzleSpec.Families[family]);
}
string[] sectionSwapTaxPuzzles = { "Product of nonzero digits", "Rotate first three letters", "Reverse-shift decoding",
    "Height chain shortest deduction", "Grid diagonal filled-pair count", "Glaciology term definitions",
    "Five-card same-suit pair count", "Repeated-consonant word choice", "Dice matching-pair count" };
Check(FocusExitPuzzleSpec.Families.Skip(763).Take(9).SequenceEqual(sectionSwapTaxPuzzles), "section-swap tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(763).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(763).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "twenty-eighth balanced family group cycle");
foreach (int family in Enumerable.Range(763, 9))
{
    var sectionSwapTaxRandom = new Random(91901 + family);
    var samples = Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(sectionSwapTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") && puzzle.Hint.Length > 0 && puzzle.Explanation.Length > 0 &&
        (!puzzle.IsChoice || (puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1))) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "section-swap family diversity and answer contracts: " + FocusExitPuzzleSpec.Families[family]);
}
string[] sectionReorderTaxPuzzles = { "Largest digit of a cube", "Move first letter to end", "Shift-by-position decoding",
    "Age chain second-oldest deduction", "Grid filled 2×2 square count", "Seismology term definitions",
    "Five-card odd-rank count", "Same first and last letter word choice", "Dice high-face count" };
Check(FocusExitPuzzleSpec.Families.Skip(772).Take(9).SequenceEqual(sectionReorderTaxPuzzles), "section-reorder tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(772).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(772).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "twenty-ninth balanced family group cycle");
foreach (int family in Enumerable.Range(772, 9))
{
    var sectionReorderTaxRandom = new Random(101901 + family);
    var samples = Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(sectionReorderTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") && puzzle.Hint.Length > 0 && puzzle.Explanation.Length > 0 &&
        (!puzzle.IsChoice || (puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1))) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "section-reorder family diversity and answer contracts: " + FocusExitPuzzleSpec.Families[family]);
}
string[] sectionLevelTaxPuzzles = { "Digit sum of a square", "Swap first and last letters", "Vowel-preserving Caesar decode",
    "Age chain oldest deduction", "Grid connected filled-region count", "Typography term definitions",
    "Five-card consecutive-rank pair count", "Same second and fourth letter word choice", "Dice matching-pair count" };
Check(FocusExitPuzzleSpec.Families.Skip(781).Take(9).SequenceEqual(sectionLevelTaxPuzzles), "section-level tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(781).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(781).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "thirtieth balanced family group cycle");
foreach (int family in Enumerable.Range(781, 9))
{
    var sectionLevelTaxRandom = new Random(111901 + family);
    var samples = Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(sectionLevelTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") && puzzle.Hint.Length > 0 && puzzle.Explanation.Length > 0 &&
        (!puzzle.IsChoice || (puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1))) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "section-level family diversity and answer contracts: " + FocusExitPuzzleSpec.Families[family]);
}
string[] sectionRenameTaxPuzzles = { "Digit product of a square", "Shift last letter to front", "Reverse alphabet substitution",
    "Age chain second-in-order deduction", "Grid isolated filled-cell count", "Cartography term definitions",
    "Five-card shared-suit pair count", "Adjacent duplicate-letter word choice", "Dice prime-face count" };
Check(FocusExitPuzzleSpec.Families.Skip(790).Take(9).SequenceEqual(sectionRenameTaxPuzzles), "section-rename tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(790).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(790).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "thirty-first balanced family group cycle");
foreach (int family in Enumerable.Range(790, 9))
{
    var sectionRenameTaxRandom = new Random(121901 + family);
    var samples = Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(sectionRenameTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") && puzzle.Hint.Length > 0 && puzzle.Explanation.Length > 0 &&
        (!puzzle.IsChoice || (puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1))) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "section-rename family diversity and answer contracts: " + FocusExitPuzzleSpec.Families[family]);
}
string[] sectionDuplicateTaxPuzzles = { "Sum of odd-position digits of a cube", "Swap second and last letters", "Consonant reverse alphabet decode",
    "Five-person age chain middle deduction", "Grid corner filled-cell count", "Glassmaking term definitions",
    "Four-card matching-rank pair count", "Two-vowel five-letter word choice", "Dice distinct-face count" };
Check(FocusExitPuzzleSpec.Families.Skip(799).Take(9).SequenceEqual(sectionDuplicateTaxPuzzles), "section-duplicate tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(799).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(799).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "thirty-second balanced family group cycle");
foreach (int family in Enumerable.Range(799, 9))
{
    var sectionDuplicateTaxRandom = new Random(131901 + family);
    var samples = Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(sectionDuplicateTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") && puzzle.Hint.Length > 0 && puzzle.Explanation.Length > 0 &&
        (!puzzle.IsChoice || (puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1))) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "section-duplicate family diversity and answer contracts: " + FocusExitPuzzleSpec.Families[family]);
}
string[] sectionShiftTaxPuzzles = { "Weighted total of three scores", "Rotate final two letters forward", "Alternating plus-one minus-one Caesar decode",
    "Four-height chain second-tallest deduction", "Grid perimeter filled-cell count", "Metalworking term definitions",
    "Five-card same-color pair count", "Exactly-three-vowel word choice", "Coin sequence exact-heads count" };
Check(FocusExitPuzzleSpec.Families.Skip(808).Take(9).SequenceEqual(sectionShiftTaxPuzzles), "section-shift tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(808).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(808).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "thirty-third balanced family group cycle");
foreach (int family in Enumerable.Range(808, 9))
{
    var sectionShiftTaxRandom = new Random(141901 + family);
    var samples = Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(sectionShiftTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") && puzzle.Hint.Length > 0 && puzzle.Explanation.Length > 0 &&
        (!puzzle.IsChoice || (puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1))) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "section-shift family diversity and answer contracts: " + FocusExitPuzzleSpec.Families[family]);
}
string[] sectionDeleteTaxPuzzles = { "Number times its digit sum", "Reverse middle three letters", "Reverse-and-shift Caesar decode",
    "Five-height chain third-tallest deduction", "Grid diagonal filled-cell count", "Printmaking term definitions",
    "Four-card opposite-color pair count", "Four-distinct-letter word choice", "Dice even-face total" };
Check(FocusExitPuzzleSpec.Families.Skip(817).Take(9).SequenceEqual(sectionDeleteTaxPuzzles), "section-delete tax nine newly balanced ordinary puzzle families");
Check(FocusExitPuzzleSpec.FamilyGroups.Skip(817).Take(9).GroupBy(group => group).Count() == 9 &&
    FocusExitPuzzleSpec.FamilyGroups.Skip(817).Take(9).GroupBy(group => group).All(group => group.Count() == 1), "thirty-fourth balanced family group cycle");
foreach (int family in Enumerable.Range(817, 9))
{
    var sectionDeleteTaxRandom = new Random(151901 + family);
    var samples = Enumerable.Range(0, 1024).Select(_ => FocusExitPuzzleSpec.Generate(sectionDeleteTaxRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") && puzzle.Hint.Length > 0 && puzzle.Explanation.Length > 0 &&
        (!puzzle.IsChoice || (puzzle.Choices.Distinct().Count() == puzzle.Choices.Count && puzzle.Choices.Count(puzzle.Matches) == 1))) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "section-delete family diversity and answer contracts: " + FocusExitPuzzleSpec.Families[family]);
}
Check(FocusExitPuzzleSpec.FiveLetterPoolCount == 199 && FocusExitPuzzleSpec.VisualSymbolPoolCount == 182,
    "equalized shared five-letter and visual symbol pools");
Check(FocusExitPuzzleSpec.ClassificationInventoryValid &&
    FocusExitPuzzleSpec.ClassificationCategorySizes.Length == 62 &&
    FocusExitPuzzleSpec.ClassificationCategorySizes.Sum() == 10528 &&
    FocusExitPuzzleSpec.ClassificationCategorySizes.Count(size => size == 178) == 58 &&
    FocusExitPuzzleSpec.ClassificationCategorySizes.Count(size => size == 50) == 2 &&
    FocusExitPuzzleSpec.ClassificationCategorySizes.Count(size => size == 52) == 2,
    "classification expanded without fabricating members of complete finite domains");
var classificationRandom = new Random(8104);
Check(Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(classificationRandom, 44))
    .All(puzzle => puzzle.Matches(puzzle.Answer) && puzzle.IsChoice && puzzle.Choices.Count(puzzle.Matches) == 1),
    "classification generator produces a single literal matching answer");
foreach (int family in Enumerable.Range(178, 9))
{
    var equalizationRandom = new Random(12891 + family);
    var samples = Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(equalizationRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 24,
        "new balanced category batch: " + FocusExitPuzzleSpec.Families[family]);
}
var grammarPoolRandom = new Random(6423);
Check(Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(grammarPoolRandom, 183))
    .Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() == 178,
    "part-of-speech bank keeps 178 distinct pairs across 179 entries and one historical duplicate");
var instrumentPoolRandom = new Random(6424);
Check(Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(instrumentPoolRandom, 158))
    .Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() == 188,
    "instrument terminology expanded with contextual definition recall");
var contextPoolRandom = new Random(6425);
Check(Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(contextPoolRandom, 149))
    .Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() == 188,
    "contextual definition recall reaches every expanded entry");
foreach (int family in Enumerable.Range(187, 9))
{
    var studyBatchRandom = new Random(9812 + family);
    var samples = Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(studyBatchRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer")) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 26,
        "study batch puzzle diversity and answer contracts: " + FocusExitPuzzleSpec.Families[family]);
}
var adjectivePoolRandom = new Random(5513);
Check(Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(adjectivePoolRandom, 192))
    .Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() == 173,
    "adjective degree pool reaches the doubled target and keeps recorded duplicate entries separate");
foreach (int family in Enumerable.Range(196, 162))
{
    Random writingBatchRandom = new(7951 + family);
    FocusExitPuzzleSpec[] samples = Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(writingBatchRandom, family)).ToArray();
    Check(samples.All(puzzle => puzzle.Matches(puzzle.Answer) && !puzzle.Matches("not an accepted answer") &&
        (!puzzle.IsChoice || puzzle.Choices.Count(puzzle.Matches) == 1)) &&
        samples.Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() >= 28,
        "writing batch optional puzzle diversity: " + FocusExitPuzzleSpec.Families[family]);
}
Random prefixPoolRandom = new(5515);
Check(Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(prefixPoolRandom, 273))
    .Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() == 178,
    "negative-prefix bank reaches the doubled target");
Random tensePoolRandom = new(5514);
Check(Enumerable.Range(0, 4096).Select(_ => FocusExitPuzzleSpec.Generate(tensePoolRandom, 201))
    .Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() == 174,
    "tense bank covers every example");
var sliderSelectionRandom = new Random(8191);
var sliderSelection = Enumerable.Range(0, 180 * FocusExitPuzzleSpec.SelectableFamilyCount).Select(_ => FocusExitPuzzleSpec.Generate(sliderSelectionRandom)).ToArray();
int selectedSliderFamily = sliderSelection.Count(puzzle => puzzle.Category == "Inscryption cabinet sliders");
Check(sliderSelection.Where(puzzle => puzzle.Category == "Inscryption cabinet sliders").All(puzzle => puzzle.SliderLayout is not null) &&
    selectedSliderFamily >= 100 && selectedSliderFamily <= 300,
    "Inscryption receives one family share, not one share per internal variant");
var categoryRandom = new Random(8021);
var categorySamples = Enumerable.Range(0, 6000).Select(_ => FocusExitPuzzleSpec.Generate(categoryRandom).Group).GroupBy(group => group).ToArray();
Check(categorySamples.Length == FocusExitPuzzleSpec.Groups.Count && categorySamples.All(group => Math.Abs(group.Count() - 6000.0 / categorySamples.Length) < 250), "category-first random distribution");
var textPuzzle = new FocusExitPuzzleSpec("Riddle", "keyboard", "Hint", "Explanation") { Alternatives = new[] { "a keyboard", "computer keyboard" } };
Check(textPuzzle.Matches("  COMPUTER   Keyboard ") && textPuzzle.Matches("a keyboard") && !textPuzzle.Matches("key") &&
    !textPuzzle.IsValidSubmission(" ") && textPuzzle.IsValidSubmission("keyboard"), "written answers allow case, whitespace and explicit aliases only");
var integerPuzzle = new FocusExitPuzzleSpec("Math", 12, "Hint", "Explanation");
Check(integerPuzzle.Matches("  +012 ") && !integerPuzzle.Matches("13") && !integerPuzzle.IsValidSubmission("twelve"), "original numeric parsing and wrong-answer rejection");
var exitPrompts = new FocusExitPrompts();
var nextActionMarkdown = NotebookMarkdownParser.Parse("***Read chapter eight***");
Check(nextActionMarkdown.Document[0] is Markdig.Syntax.ParagraphBlock nextParagraph &&
    nextParagraph.Inline?.FirstChild is Markdig.Syntax.Inlines.EmphasisInline outerEmphasis &&
    outerEmphasis.FirstChild is Markdig.Syntax.Inlines.EmphasisInline innerEmphasis &&
    outerEmphasis.DelimiterCount + innerEmphasis.DelimiterCount == 3 &&
    nextActionMarkdown.Source == "***Read chapter eight***", "next action preserves combined bold and italic delimiters");
Check(FocusExitPrompts.Count == 220, "reflective exit template count");
var cyclePrompts = new FocusExitPrompts();
var firstCycle = Enumerable.Range(0, FocusExitPrompts.Count).Select(_ => cyclePrompts.Next("Raven", "Reading", "exit")).ToArray();
Check(firstCycle.All(statement => statement.Contains("\"Reading\"") && !statement.Contains("\"\"Reading\"\"")),
    "every declaration quotes the task exactly once");
Check(firstCycle.Distinct().Count() == FocusExitPrompts.Count &&
    cyclePrompts.Next("Raven", "Reading", "exit") != firstCycle[^1], "exit template shuffle avoids repeats within and across cycles");
Check(FocusExitPrompts.Reflection(FocusProgress.Empty with { Target = 2, Completed = 2 }, FocusCompanion.Empty, false).Contains("goal is reached"),
    "exit reflection recognizes completed goal");
Check(FocusExitPrompts.Reflection(FocusProgress.Empty, FocusCompanion.Empty, true).Contains("already taking a break"),
    "exit reflection respects voluntary breaks");
foreach (bool onBreak in new[] { false, true })
foreach (bool final in new[] { false, true })
{
    var certaintyRandom = new Random(8716);
    string[] invitations = Enumerable.Range(0, 1024).Select(_ => FocusExitPrompts.Certainty(
        FocusProgress.Empty, FocusCompanion.Empty, onBreak, final, certaintyRandom)).ToArray();
    Check(        invitations.Distinct().Count() == (onBreak, final) switch { (true, false) => 134, (true, true) => 133, (false, false) => 136, _ => 136 } &&
        invitations.All(text => !string.IsNullOrWhiteSpace(text)),
        "certainty reflection varies by stage and break state");
}
string lastPrompt = "";
for (int index = 0; index < 100; index++)
{
    string nextPrompt = exitPrompts.Next("Raven", "Reading {chapter}", "exit");
    Check(nextPrompt != lastPrompt && nextPrompt.Contains("\"Reading {chapter}\"") && nextPrompt.Contains("exit"), "fresh personalized exit statement");
    lastPrompt = nextPrompt;
}
Check(exitPrompts.Next("Raven", "Reading", "end this session").Contains("end this session"), "session termination wording");
Check(exitPrompts.Next("Raven", "Read Frankenstein by Mary Shelley", "exit").Contains("\"Read Frankenstein by Mary Shelley\""), "quoted imperative task title");

var companion = FocusCompanion.Empty;
Check(!companion.RecordHistory && companion.WorkMinutes == 0, "focus tools opt-in defaults");
var parsedSteps = FocusCompanion.ParseSteps("  Read\r\n\nReview\n");
Check(parsedSteps.Length == 2 && parsedSteps.All(step => !step.Completed), "checklist parsing");
var breakClock = new FocusBreakClock();
breakClock.Schedule(TimeSpan.Zero, 25);
Check(breakClock.Due == TimeSpan.FromMinutes(25), "break suggestion");
breakClock.Start(TimeSpan.FromMinutes(25), 5);
breakClock.Resume(TimeSpan.FromMinutes(26), 25);
Check(breakClock.Total == TimeSpan.FromMinutes(1) && breakClock.Due == TimeSpan.FromMinutes(51), "early voluntary resume");
string historyDir = Path.Combine(Path.GetTempPath(), "laf-test-" + Guid.NewGuid().ToString("N"));
try
{
    var store = new FocusLocalStore(historyDir);
    Check(!Directory.Exists(historyDir), "store constructor is read only");
    Check(store.LoadBrowserAdPreferences().Enabled && !Directory.Exists(historyDir), "default ad preferences do not write on read");
    store.SaveBrowserAdPreferences(adPreferences);
    var savedAdPreferences = store.LoadBrowserAdPreferences();
    Check(savedAdPreferences.Enabled && savedAdPreferences.CustomDomains.SequenceEqual(adPreferences.CustomDomains) &&
        savedAdPreferences.AllowedDomains.SequenceEqual(adPreferences.AllowedDomains) &&
        savedAdPreferences.Exceptions.SequenceEqual(adPreferences.Exceptions), "ad preference persistence");
    Check(store.LoadNotebookDictionary().Count == 0, "missing dictionary defaults empty");
    var words = NotebookDictionary.ReadWords(new[] { "Neologism", "neologism", "e’er", "e'er", "þæt", "# comment", "two words" }, out int rejected);
    Check(words.Count == 3 && rejected == 1 && NotebookDictionary.Accepts("NEOLOGISM", words) &&
        NotebookDictionary.Accepts("mandation", words) && NotebookDictionary.Accepts("colour", words) &&
        NotebookDictionary.Accepts("forsooth", words) && !NotebookDictionary.Accepts("qzxvfjkqzxv", words), "mixed and historical English word acceptance");
    store.SaveNotebookDictionary(words);
    Check(new FocusLocalStore(historyDir).LoadNotebookDictionary().SetEquals(words), "personal dictionary restart round trip");
    Check(NotebookDictionary.WordAt("a forsooth b", 3, 3) == "forsooth", "whole word from native error span");
    string[] draftLines = { "# note", "Alpha", "alpha", "two words", "alphabet", "e’er", "e'er", "" };
    Check(NotebookDictionary.InspectDraft(draftLines).SequenceEqual(new[] { new NotebookDictionary.DraftIssue(2, true), new NotebookDictionary.DraftIssue(3, false), new NotebookDictionary.DraftIssue(6, true) }), "dictionary draft issue line identities and normalized duplicates");
    Check(NotebookDictionary.FindDraftLines(draftLines, "alpha", false, false).SequenceEqual(new[] { 1, 2, 4 }) &&
        NotebookDictionary.FindDraftLines(draftLines, "alpha", true, true).SequenceEqual(new[] { 2 }) &&
        NotebookDictionary.FindDraftLines(draftLines, "", false, false).Length == 0, "dictionary draft literal search respects exact and case choices");
    var orientedLayout = new NotebookLayoutPreferences { SideBySide = true, DockLeft = true, HorizontalRatio = .65 };
    store.SaveNotebookLayout(orientedLayout);
    Check(store.LoadNotebookLayout() == orientedLayout && NotebookLayoutMath.DragWidth(340, 400, 500, 1600, true) == 440,
        "left dock and side-by-side layout persistence");
    store.SaveTemplate("Long input regression", unrestrictedSteps);
    Check(store.LoadTemplate("Long input regression").SequenceEqual(unrestrictedSteps), "long checklist template round trip");
    store.SaveHandoff("Long input regression", unrestrictedPlan);
    Check(store.LoadHandoff("Long input regression")?.Text == unrestrictedPlan, "long resume note round trip");
    store.SaveNotebookWritingTargets("Read", new[] { rootWritingTarget, sectionWritingTarget });
    Check(new FocusLocalStore(historyDir).LoadNotebookWritingTargets("read").SequenceEqual(new[] { rootWritingTarget, sectionWritingTarget }) &&
        store.LoadNotebookWritingTargets("Other task").Length == 0, "writing goal persistence and task isolation");
    store.SaveNotebookTemplates("Read", new[] { authoredTemplate });
    Check(new FocusLocalStore(historyDir).LoadNotebookTemplates("read").Single() == authoredTemplate &&
        store.LoadNotebookTemplates("Other task").Length == 0, "task-local template round trip and isolation");
    store.SaveNotebookTemplates("Read", Array.Empty<NotebookTemplate>());
    Check(store.LoadNotebookTemplates("Read").Length == 0, "explicit template removal persists independently");
    store.SaveTemplate("Read", new[] { new FocusStep("Chapter 1", true) });
    Check(store.LoadTemplate("read").Single() == new FocusStep("Chapter 1", false), "reusable template resets checks");
    var record = new FocusSessionRecord(Guid.NewGuid(), "Read", DateTimeOffset.Now, DateTimeOffset.Now, 60, 5, 1, "pages", 3, 1, 2, 1, "Ended session");
    Check(FocusDashboardTools.MatchesProgress(record, 2, 2) &&
        !FocusDashboardTools.MatchesProgress(record, 1, 1) &&
        FocusDashboardTools.MatchesProgress(record with { Completed = 4, CompletedSteps = 2 }, 1, 1) &&
        FocusDashboardTools.MatchesProgress(record with { Target = 0, Steps = 0, CompletedSteps = 0 }, 3, 3),
        "history distinguishes unfinished, exceeded and unset goals");
    var dueDay = new DateOnly(2026, 12, 16);
    var sourceTab = new RetainedWorkspaceTab("web", "One", "https://example.org/A", true);
    string sourceKey = ResearchNote.Key(sourceTab)!;
    Check(sourceKey is { Length: 64 } && ResearchNote.Key(sourceTab with { Group = "B", Name = "Two", Address = "https://example.org/C" }) == sourceKey &&
        ResearchNote.Key(sourceTab with { Target = "https://example.org/a" }) != sourceKey &&
        ResearchNote.Key(sourceTab with { Target = "about:blank" }) is null &&
        ResearchNote.Key(sourceTab with { Kind = "document" }) is null, "stable original resource identity and transient exclusions");
    var sourceNote = new ResearchNote("Essay", "Reading", "Private", "Reviewed entry", true, Guid.NewGuid());
    store.SaveResearch("Research", sourceKey, ResearchNote.Empty, sourceNote);
    Check(store.LoadResearch("RESEARCH")[sourceKey] == sourceNote && store.LoadResearch("Other").Count == 0,
        "research round trip and task isolation");
    bool staleNote = false;
    try { store.SaveResearch("Research", sourceKey, ResearchNote.Empty, ResearchNote.Empty); }
    catch (IOException) { staleNote = true; }
    Check(staleNote && !(sourceNote with { Citation = " " }).Valid && !(sourceNote with { Status = "Unknown" }).Valid,
        "research stale snapshot and invalid fields");
    Check(ResearchNote.Bibliography(new[] { KeyValuePair.Create("a", sourceNote), KeyValuePair.Create("a", sourceNote),
        KeyValuePair.Create("b", sourceNote with { Reviewed = false }), KeyValuePair.Create("c", ResearchNote.Empty) }) == "Reviewed entry",
        "reviewed bibliography deduplicates resources and excludes private notes and drafts");
    store.SaveResearch("Research", sourceKey, sourceNote, ResearchNote.Empty);
    Check(store.LoadResearch("Research").Count == 0, "explicit removal of research fields");
    var locatedNote = sourceNote with { Locator = "Chapter 4" };
    store.SaveResearch("Research", sourceKey, ResearchNote.Empty, locatedNote);
    Check(sourceNote.Locator == "" && store.LoadResearch("Research")[sourceKey] == locatedNote &&
        ResearchNote.Bibliography(new[] { KeyValuePair.Create(sourceKey, locatedNote) }) == "Reviewed entry · Entered locator · Chapter 4",
        "optional entered locator persists with reviewed citation");
    store.SaveResearch("Research", sourceKey, locatedNote, ResearchNote.Empty);
    string quoteDraft = ResearchNote.Quotation("First\r\n![image](target)", "", "https://example.org/", new DateTime(2026, 1, 2), " §3 ");
    Check(quoteDraft.Contains("> First" + Environment.NewLine + @"> \!\[image\]\(target\)") &&
        quoteDraft.EndsWith("Untitled page · <https://example.org/> · Captured 2026-01-02 · Entered locator · §3") &&
        !ResearchNote.Quotation("Body", "Title", "https://example.org/", DateTime.Today, " ").Contains("locator"),
        "quoted lines, literal Markdown, source, local date and optional locator");
    string queueKey = new string(sourceKey[0] == 'B' ? 'C' : 'B', 64);
    var waiting = locatedNote with { Status = "To read", Reviewed = false };
    Check(waiting.QueueStage == "Next" && sourceNote.QueueStage == "Reading" &&
        (waiting with { Status = "Read" }).QueueStage == "Reviewed" && (waiting with { Status = "Revisit" }).QueueStage == "" &&
        !(waiting with { ReadingOrder = -1 }).Valid, "manual queue mappings and rank validation");
    store.SaveResearch("Queue", sourceKey, ResearchNote.Empty, waiting);
    store.SaveResearch("Queue", queueKey, ResearchNote.Empty, waiting);
    var sequence = new[] { KeyValuePair.Create(queueKey, waiting), KeyValuePair.Create(sourceKey, waiting) };
    store.OrderReading("Queue", sequence);
    var orderedNotes = store.LoadResearch("Queue");
    Check(orderedNotes[queueKey] == (waiting with { ReadingOrder = 1 }) &&
        orderedNotes[sourceKey] == (waiting with { ReadingOrder = 2 }) && store.LoadResearch("Research").Count == 0,
        "reading order preserves annotation, locator, citation approval and task identity");
    bool rejectedOrder = false;
    try { store.OrderReading("Queue", sequence); }
    catch (IOException) { rejectedOrder = true; }
    Check(rejectedOrder && store.LoadResearch("Queue")[sourceKey].ReadingOrder == 2, "stale reorder cannot overwrite a new snapshot");
    var weekdaysOnly = new[] { false, true, true, true, true, true, false };
    var leapDay = new DateTime(2024, 2, 29);
    Check(ReadingCalendarMath.Count(leapDay, leapDay.AddDays(7), weekdaysOnly,
        new[] { leapDay, leapDay, leapDay.AddDays(2), leapDay.AddDays(-1) }) == (8, 5, 1) &&
        ReadingCalendarMath.Count(DateTime.MaxValue, DateTime.MaxValue, new bool[7], Array.Empty<DateTime>()) == (1, 0, 0),
        "inclusive leap day span, duplicate exclusions, weekend and upper boundary");
    var facts = new SourceFields(Title: "A {url} title", Edition: "Second", Revision: "r4", Digest: new string('A', 64));
    var savedFacts = locatedNote with { Source = facts };
    store.SaveResearch("Sources", sourceKey, ResearchNote.Empty, savedFacts);
    Check(store.LoadResearch("Sources")[sourceKey] == savedFacts && sourceNote.Source == new SourceFields() &&
        !(savedFacts with { Source = facts with { Digest = "bad" } }).Valid, "version labels round trip, defaults and invalid hash");
    const string exactTarget = "https://example.org/v?q=2#s";
    Check((facts with { Style = "APA" }).Draft(exactTarget).Contains("(n.d.)") &&
        (facts with { Style = "Chicago" }).Draft(exactTarget).Contains("Second r4") &&
        (facts with { Style = "IEEE" }).Draft(exactTarget) == "" &&
        (facts with { Style = "Custom", Template = "{title} {url}" }).Draft(exactTarget) == "A {url} title " + exactTarget &&
        (facts with { Style = "Custom", Template = "{title} {url} {unknown}" }).Draft(exactTarget) == "" &&
        SourceFields.Styles.All(style => (facts with { Style = style }).Draft("file:///local") == ""),
        "style drafts omit invented dates, preserve literals and reject invalid inputs");
    ResearchNote Numbered(string number)
    {
        var metadata = facts with { Style = "IEEE", Number = number };
        return savedFacts with { Source = metadata, Citation = metadata.Draft(exactTarget) };
    }
    Check(ResearchNote.Bibliography(new[] { KeyValuePair.Create("a", Numbered("10")), KeyValuePair.Create("b", Numbered("2")) })
        .StartsWith("[2]"), "IEEE number order in preview");
    Check(SourceFields.Similarity(exactTarget, exactTarget, "", "") == "Exact URL" &&
        SourceFields.Similarity(exactTarget, exactTarget + "2", "Atlas!", "ATLAS") == "Similar title" &&
        SourceFields.Similarity("file:a", "file:a", "", "") == "" &&
        facts.Fill(new SourceFields("Other", "Kim", Revision: "r6")) == (facts with { Author = "Kim" }),
        "similarity is a suggestion and metadata fill preserves version and title");
    var reportFilter = new ReportExcerpt(1, 5, "hit", "omit", 1, "private", false, true, true, true, true, false, 0);
    var reportRows = new[] { "Private", "hit", "OMIT", "HIT here", "Private " };
    Check(reportFilter.Render(reportRows) == (string.Join(Environment.NewLine, "1 | […]", "2 | hit", "4 | HIT here"), 3) &&
        reportRows[0] == "Private" && (reportFilter with { Format = 1, Reverse = true }).Render(reportRows).Text.StartsWith("> 4 | HIT"),
        "context union, exclusions before output, masking, first occurrence, positions and reverse quotation");
    var counter = new StudyObjective(Guid.NewGuid(), "Pages", 5, 4);
    var planDraft = new StudyPlan(dueDay, null, new[] { counter, new StudyObjective(Guid.NewGuid(), "Notes", 2, 0) })
    {
        EstimatedRemainingMinutes = 90
    };
    Check(planDraft.Valid && planDraft.HasEstimate && planDraft.EstimateSummary == "1 h 30 min" &&
        !(planDraft with { EstimatedRemainingMinutes = -1 }).Valid &&
        (planDraft with { EstimatedRemainingMinutes = 45 }).EstimateSummary == "45 min" &&
        (planDraft with { EstimatedRemainingMinutes = 120 }).EstimateSummary == "2 h" &&
        (planDraft with { EstimatedRemainingMinutes = null }).EstimateSummary == "No estimate" &&
        !(planDraft with { EstimatedRemainingMinutes = null }).HasEstimate,
        "entered remaining-time estimate validation, labels and unset state");
    Check(!planDraft.Overdue(dueDay.ToDateTime(TimeOnly.MaxValue)) &&
        planDraft.Overdue(dueDay.AddDays(1).ToDateTime(TimeOnly.MinValue)) &&
        (planDraft with { Time = new TimeOnly(14, 0) }).Overdue(dueDay.ToDateTime(new TimeOnly(14, 1))), "local deadline boundaries");
    Check(counter.Adjust(-8).Completed == 0 && counter.Adjust(1).Completed == 6 &&
        counter.Adjust(int.MaxValue).Completed == int.MaxValue && planDraft.Valid &&
        !(planDraft with { Due = null, Time = TimeOnly.MinValue }).Valid, "open and exceeded counters, no time without a day");
    store.SaveStudyPlan("Study test", StudyPlan.Empty, planDraft);
    Check(store.LoadStudyPlan("STUDY TEST").Objectives.SequenceEqual(planDraft.Objectives) &&
        store.LoadStudyPlan("STUDY TEST").EstimatedRemainingMinutes == 90 &&
        store.LoadStudyPlan("Other test").Objectives.Length == 0 &&
        store.LoadStudyPlan("Other test").EstimatedRemainingMinutes is null, "study plan round trip, estimate and task isolation");
    bool stalePlanRejected = false;
    try { store.SaveStudyPlan("Study test", StudyPlan.Empty, StudyPlan.Empty); }
    catch (IOException) { stalePlanRejected = true; }
    Check(stalePlanRejected, "stale plan cannot overwrite a newer draft");
    bool staleEstimateRejected = false;
    try { store.SaveStudyPlan("Study test", planDraft with { EstimatedRemainingMinutes = 0 }, planDraft with { EstimatedRemainingMinutes = 30 }); }
    catch (IOException) { staleEstimateRejected = true; }
    Check(staleEstimateRejected && store.LoadStudyPlan("Study test").EstimatedRemainingMinutes == 90,
        "estimate-only concurrent plan edit is rejected");
    Guid journalId = Guid.NewGuid();
    var linkedJournal = planDraft.WithReadingGoal(journalId, counter.Id).WithReadingGoal(Guid.Empty, Guid.Empty);
    Check(planDraft.ReadingLinks.Count == 0 && linkedJournal.Objectives.SequenceEqual(planDraft.Objectives) &&
        linkedJournal.Due == planDraft.Due && linkedJournal.ReadingLinks.Count == 2 &&
        linkedJournal.WithReadingGoal(journalId, null).ReadingLinks.Single().Key == Guid.Empty, "independent reading links leave counters unchanged");
    var replacedCounter = linkedJournal with { Objectives = new[] { counter with { Id = Guid.NewGuid() } } };
    Check(replacedCounter.DescribeReadingGoal(counter.Id, FocusProgress.Empty).Contains("removed") &&
        linkedJournal.DescribeReadingGoal(Guid.Empty, FocusProgress.Empty with { Completed = 7, Unit = "pages" }).Contains("7 pages"),
        "same-label replacement does not redirect a link and primary progress stays live");
    store.SaveStudyPlan("Study test", planDraft, linkedJournal);
    Check(store.LoadStudyPlan("Study test").ReadingLinks[journalId] == counter.Id &&
        store.LoadStudyPlan("Other test").ReadingLinks.Count == 0, "task-local journal references survive reload");
    bool staleLinkRejected = false;
    try { store.SaveStudyPlan("Study test", planDraft, planDraft); }
    catch (IOException) { staleLinkRejected = true; }
    Check(staleLinkRejected, "old plan editor cannot overwrite a link-only edit");
    var breakDraft = FocusCompanion.Empty with { Steps = new[] { new FocusStep("Done", true), new FocusStep("Resume", false) } };
    Check(!WorkspacePreferences.Default.ShowBreakReturn && breakDraft.ResolveNextAction("Edit") == "Edit" &&
        breakDraft.ResolveNextAction("  ") == "Resume" && FocusCompanion.Empty.ResolveNextAction("") == "",
        "break reminders are opt-in and share the header fallback");
    store.Save(record);
    store.Save(record);
    Check(store.Read().Records.Length == 1, "one summary per session");
    var checkpoint = record with { Outcome = FocusSessionRecord.InProgress, Completed = 2 };
    store.Save(checkpoint);
    Check(store.Read().Records.Single().Completed == 2, "checkpoint replaces previous record");
    Check(checkpoint.DisplayOutcome(true) == "Ongoing" && checkpoint.DisplayOutcome(false).StartsWith("Interrupted") &&
        checkpoint.DisplayOutcome(null).StartsWith("Unfinalized"), "checkpoint lifecycle labels");
    store.Save(record);
    Check(store.Read().Records.Single().DisplayOutcome(false) == "Ended session", "final outcome preserved");
    store.DeleteSession(record.Id);
    Check(store.Read().Records.Length == 0, "individual checkpoint deletion");
    store.Save(record);
    Check(!WorkspacePreferences.Default.RecordHistoryByDefault, "persistent recording opt-in");
    File.WriteAllText(Path.Combine(historyDir, "session-invalid.json"), "{");
    Check(store.Read().Skipped == 1, "invalid history isolated");
    var appearance = new WorkspacePreferences(28, 0, false, true, false);
    store.SaveWorkspacePreferences(appearance);
    Check(store.LoadWorkspacePreferences() == appearance, "workspace settings round trip");
    var notebookLayout = new NotebookLayoutPreferences(480, 0.6, true);
    store.SaveNotebookLayout(notebookLayout);
    Check(store.LoadNotebookLayout() == notebookLayout, "notebook layout persistence");
    store.SaveTaskPalette("Read", portablePalette);
    Check(store.LoadTaskPalette("read") == portablePalette && store.LoadTaskPalette("Other") is null &&
        store.LoadWorkspacePreferences() == appearance, "task palette isolation");
    store.SaveTaskPalette("Read", null);
    Check(store.LoadTaskPalette("Read") is null, "task palette reset");
    var smallerNotebook = appearance with { NotebookFontSize = 10 };
    store.SaveWorkspacePreferences(smallerNotebook);
    Check(store.LoadWorkspacePreferences() == smallerNotebook, "notebook font size round trip without changing workspace appearance");
    var noNotebookSpelling = smallerNotebook with { NotebookSpellCheck = false };
    store.SaveWorkspacePreferences(noNotebookSpelling);
    Check(store.LoadWorkspacePreferences() == noNotebookSpelling && WorkspacePreferences.Default.NotebookSpellCheck,
        "notebook spelling preference persists independently, enabled by default");
    Check(System.Text.Json.JsonSerializer.Deserialize<WorkspacePreferences>("{\"HeadingSize\":28,\"ContentMargin\":0,\"ShowNextAction\":false,\"ShowHelper\":true,\"ShowClock\":false}")?.NotebookSpellCheck == true,
        "older settings default to notebook spelling assistance");
    Check(System.Text.Json.JsonSerializer.Deserialize<WorkspacePreferences>("{\"HeadingSize\":28,\"ContentMargin\":0,\"ShowNextAction\":false,\"ShowHelper\":true,\"ShowClock\":false}")?.NotebookFontSize == 14,
        "older workspace settings retain default notebook font size");
    Check(!new WorkspacePreferences(100, -1, true, true, true).IsValid, "invalid appearance rejected");
    var preset = new FocusPreset("pages", 10, 25, 45, 5);
    store.SavePreset("Read", preset);
    Check(store.LoadPreset("read") == preset && preset.CreateProgress().Completed == 0, "task defaults round trip without completion");
    store.SaveHandoff("Read", "Start chapter two");
    Check(store.LoadHandoff("read")?.Text == "Start chapter two", "explicit resume note round trip");
    store.ClearHistory();
    Check(store.LoadPreset("Read") == preset && store.LoadHandoff("Read") is not null, "history removal leaves explicit task preferences");
    store.DeletePreset("Read");
    store.DeleteHandoff("Read");
    Check(store.LoadPreset("Read") is null && store.LoadHandoff("Read") is null, "independent preference deletion");
    Check(store.Read().Records.Length == 0 && store.LoadTemplate("Read").Length == 1, "history deletion preserves templates");
}
finally
{
    if (Directory.Exists(historyDir))
        Directory.Delete(historyDir, true);
}

var structured = new FocusTask("Study, today", new[] { new FocusTool("Web", "https://example.com/a;b", true) }, "Read, then write", "");
var roundTrip = FocusTasks.Parse(FocusTasks.Serialize(new[] { structured }));
Check(roundTrip.Problems.Count == 0 && roundTrip.Tasks.Single().TaskName == structured.TaskName && roundTrip.Tasks.Single().Tools.Single().Target == structured.Tools[0].Target, "structured editor CSV round trip");

try
{
    FocusTasks.Serialize(new[] { new FocusTask("Task Type", Array.Empty<FocusTool>(), "Read", "") });
    throw new InvalidOperationException("Reserved task name was accepted.");
}
catch (FormatException)
{
    Console.WriteLine("PASS: reserved task name rejected");
}

Check(ExecutableFileSearch.IsName("rider64.exe") && !ExecutableFileSearch.IsName("*.exe") &&
    !ExecutableFileSearch.IsName("../rider64.exe"), "exact executable name validation");
string searchRoot = Path.Combine(Path.GetTempPath(), "laf-search-" + Guid.NewGuid().ToString("N"));
try
{
    string nested = Path.Combine(searchRoot, "arbitrary", "nested");
    Directory.CreateDirectory(nested);
    File.WriteAllText(Path.Combine(nested, "RIDER64.EXE"), "");
    File.WriteAllText(Path.Combine(nested, "rider64.exe.txt"), "");
    var found = ExecutableFileSearch.Find("rider64.exe", new[] { searchRoot, searchRoot }, 100, CancellationToken.None);
    Check(found.Paths.Length == 1 && !found.Limited, "arbitrary nested search and duplicate roots");
    Check(ExecutableFileSearch.Find("rider64.exe", new[] { searchRoot }, 1, CancellationToken.None).Limited, "search limit reported");
    using var cancelled = new CancellationTokenSource();
    cancelled.Cancel();
    try
    {
        ExecutableFileSearch.Find("rider64.exe", new[] { searchRoot }, 100, cancelled.Token);
        throw new InvalidOperationException("Cancellation was ignored.");
    }
    catch (OperationCanceledException) { Console.WriteLine("PASS: executable search cancellation"); }
}
finally
{
    if (Directory.Exists(searchRoot))
        Directory.Delete(searchRoot, true);
}

Check(ApplicationCatalog.All.All(item => ExecutableFileSearch.IsName(item.Executable)), "catalogue exact executable names");
Check(ApplicationCatalog.SearchByMode("  Microsoft Word  ", null, 1).Single().Executable == "WINWORD.EXE" &&
    !ApplicationCatalog.SearchByMode("Word", null, 1).Any(), "exact friendly-name matching");
Check(ApplicationCatalog.SearchByMode("WINWORD.EXE", "Writing & Office", 2).Single().Name == "Microsoft Word" &&
    !ApplicationCatalog.SearchByMode("WINWORD", null, 2).Any(), "exact filename matching");
Check(ApplicationCatalog.SearchByMode("pycharm", "Coding", 3).Single().Executable == "pycharm64.exe" &&
    !ApplicationCatalog.SearchByMode("pycharm", "Audio", 3).Any(), "filename prefix and category filter combine");
Check(ApplicationCatalog.CopyTable(ApplicationCatalog.SearchByMode("WINWORD.EXE", null, 2)) ==
    "Application\tCategory\tExecutable" + Environment.NewLine + "Microsoft Word\tWriting & Office\tWINWORD.EXE", "catalogue table copy contains static fields only");
Check(ApplicationCatalog.Search("aseprite").Single() == new ApplicationPreset("Creative", "Aseprite", "aseprite.exe"), "Aseprite catalogue discovery");
Check(ApplicationCatalog.Search("writing").Any(item => item.Executable == "WINWORD.EXE") && ApplicationCatalog.Search("RIDER64").Count() == 1, "catalogue category and filename search");
Check(ApplicationCatalog.Search("word", "Writing & Office").Any(item => item.Executable == "WINWORD.EXE") &&
    !ApplicationCatalog.Search("word", "Coding").Any() && ApplicationCatalog.Search("", "Audio").All(item => item.Category == "Audio"),
    "catalogue category intersects text query");

var quick = FocusCompanion.Empty with { Steps = FocusCompanion.ParseSteps("First\nSecond") };
var advanced = quick.SetStep(quick.NextStepIndex, true);
Check(quick.CompletedSteps == 0 && advanced.NextStepIndex == 1, "quick step preserves old checkpoint");
Check(advanced.SetStep(0, false).NextStepIndex == 0, "undo checklist step");
Check(quick.Park("one").Park("two").Parked == "one" + Environment.NewLine + "two" && quick.Parked == "", "quick parking appends");

Check(WorkspacePreferences.Default.IsValid && !WorkspacePreferences.IsColor("#123") && WorkspacePreferences.IsColor("#aAbBcc"), "theme color validation");
Check(! (WorkspacePreferences.Default with { TextColor = "#202020" }).IsValid, "unreadable theme rejected");
Check(! (WorkspacePreferences.Default with { IconSize = 100 }).IsValid, "icon size bounds");
Check((WorkspacePreferences.Default with { NotebookFontSize = 10 }).IsValid &&
    (WorkspacePreferences.Default with { NotebookFontSize = 24 }).IsValid &&
    !(WorkspacePreferences.Default with { NotebookFontSize = 9 }).IsValid &&
    !(WorkspacePreferences.Default with { NotebookFontSize = 25 }).IsValid, "notebook font size bounds");
var tinyNotebook = WorkspacePreferences.Default with { NotebookFontSize = 10, PlainNotebookPreview = true };
Check(tinyNotebook.NotebookChromeSize == 13 && tinyNotebook.NotebookRenderSize == 14 &&
    (tinyNotebook with { NotebookFontSize = 24 }).NotebookChromeSize == 16 &&
    (tinyNotebook with { NotebookFontSize = 24 }).NotebookRenderSize == 14 &&
    (tinyNotebook with { NotebookPreviewZoom = 150 }).NotebookRenderSize == 21, "independent notebook chrome, source and rendered size");
Check(WorkspacePreferences.Default.WorkspaceZoom == 100 && WorkspacePreferences.Default.NotebookPreviewZoom == 100 &&
    (WorkspacePreferences.Default with { WorkspaceZoom = 75, NotebookPreviewZoom = 200 }).IsValid &&
    !(WorkspacePreferences.Default with { WorkspaceZoom = 126 }).IsValid &&
    !(WorkspacePreferences.Default with { NotebookPreviewZoom = 74 }).IsValid &&
    WorkspacePreferences.ZoomStep(125, "in", 75, 125, 5) == 125 &&
    WorkspacePreferences.ZoomStep(75, "out", 75, 125, 5) == 75 &&
    WorkspacePreferences.ZoomStep(120, "reset", 75, 125, 5) == 100, "workspace and rendered zoom limits and reset");
var zoomedPreferences = WorkspacePreferences.Default with { WorkspaceZoom = 85, NotebookPreviewZoom = 160, NotebookFontSize = 12 };
Check(System.Text.Json.JsonSerializer.Deserialize<WorkspacePreferences>(System.Text.Json.JsonSerializer.Serialize(zoomedPreferences)) == zoomedPreferences &&
    portablePalette.Apply(zoomedPreferences).WorkspaceZoom == 85 && portablePalette.Apply(zoomedPreferences).NotebookPreviewZoom == 160 &&
    zoomedPreferences.WorkspaceZoomFactor == .85, "independent zoom round trip and palette isolation");
var plainFonts = tinyNotebook.NotebookRenderTypography(writerTypography);
Check(plainFonts.Heading == "Segoe UI" && plainFonts.Prose == "Segoe UI" && plainFonts.Code == "Consolas" &&
    plainFonts.Source == writerTypography.Source && plainFonts.Interface == writerTypography.Interface &&
    WorkspacePreferences.Default.NotebookRenderTypography(writerTypography) == writerTypography, "plain notebook preview preserves unrelated typography");
Check(System.Text.Json.JsonSerializer.Deserialize<WorkspacePreferences>(System.Text.Json.JsonSerializer.Serialize(tinyNotebook)) == tinyNotebook &&
    !WorkspacePreferences.Default.PlainNotebookPreview, "plain preview persists and remains opt-in");
Check(WorkspacePreferences.ThemePageFor(-1) == 0 && WorkspacePreferences.ThemePageFor(0) == 0 &&
    WorkspacePreferences.ThemePageFor(23) == 0 && WorkspacePreferences.ThemePageFor(24) == 1 &&
    WorkspacePreferences.ThemePageFor(227) == 9 && WorkspacePreferences.ThemePageFor(263) == 10 && WorkspacePreferences.ThemePageFor(275) == 11 && WorkspacePreferences.ThemePageFor(287) == 11 && WorkspacePreferences.ThemePageFor(299) == 12, "bounded theme gallery page boundaries");
Check(FocusCompanion.ResourceSearchMatches("Research notes · Website · Hidden · history", "notes hidden") &&
    FocusCompanion.ResourceSearchMatches("Editor", "  EDITOR   ") &&
    FocusCompanion.ResourceSearchMatches("Editor", "") &&
    !FocusCompanion.ResourceSearchMatches("Editor · Loaded", "editor retained"), "resource search matches every word case-insensitively");
Check((WorkspacePreferences.Default with { Background = "#151D2B", Toolbar = "#202C40", Selection = "#344760", Accent = "#A8D5FF" }).IsValid, "midnight palette contrast");

Check(!FocusShortcutRules.Suppress(0x53, false, false, false, true), "extended search filtering off by default");
Check(FocusShortcutRules.Suppress(0x53, false, false, false, true, true) && FocusShortcutRules.Suppress(0x57, false, false, false, true, true), "optional search and widgets filtering");
Check(!FocusShortcutRules.Suppress(0x5B, false, false, false, false, true) && !FocusShortcutRules.Suppress(0x55, false, false, false, true, true) && !FocusShortcutRules.Suppress(0x4C, false, false, false, true, true) && !FocusShortcutRules.Suppress(0x1B, false, true, true, false, true), "extended filter preserves recovery and accessibility");
Check(WorkspacePreferences.Default.ShowProgressStrip && !WorkspacePreferences.Default.StartCompact && !WorkspacePreferences.Default.ExtendedShortcuts, "new preferences preserve legacy defaults");

Check(!WorkspacePreferences.Default.MaskWindowsKey, "standalone Windows masking opt-in");
Check(FocusShortcutRules.CanMaskStart(0x5B, false, false, false) && FocusShortcutRules.CanMaskStart(0x5C, false, false, false), "both Windows keys eligible");
Check(!FocusShortcutRules.CanMaskStart(0x5B, true, false, false) && !FocusShortcutRules.CanMaskStart(0x5B, false, true, false) && !FocusShortcutRules.CanMaskStart(0x5C, false, false, true), "injected, repeated and modified presses excluded");
Check(!FocusShortcutRules.Suppress(0x5B, false, false, false, false, true), "physical Windows modifier remains unsuppressed");
Check(FocusShortcutRules.CanCompleteStartMask(0x5B, true, false) && FocusShortcutRules.CanCompleteStartMask(0x5C, true, false), "deferred Start masking requires either held Windows key");
Check(!FocusShortcutRules.CanCompleteStartMask(0x5B, false, false) && !FocusShortcutRules.CanCompleteStartMask(0x5C, true, true) &&
    !FocusShortcutRules.CanCompleteStartMask(0x41, true, false), "released, modified and unrelated keys do not trigger deferred masking");

string configTestRoot = Path.Combine(Path.GetTempPath(), "laf-config-" + Guid.NewGuid().ToString("N"));
try
{
    string configTestPath = Path.Combine(configTestRoot, "Contexts.csv");
    Check(FocusTasks.SaveConfiguration(configTestPath, null, FocusTasks.Example) is null, "create configuration");
    string originalConfig = File.ReadAllText(configTestPath);
    string updatedConfig = FocusTasks.Example.Replace("Choose one lesson", "Complete one lesson");
    Check(FocusTasks.SaveConfiguration(configTestPath, originalConfig, updatedConfig) is null, "save configuration");
    Check(File.ReadAllText(configTestPath + ".bak") == originalConfig, "configuration backup");
    Check(FocusTasks.SaveConfiguration(configTestPath, originalConfig, FocusTasks.Example) is not null && File.ReadAllText(configTestPath) == updatedConfig, "reject stale configuration save");
    Check(FocusTasks.SaveConfiguration(configTestPath, updatedConfig, "broken") is not null && File.ReadAllText(configTestPath) == updatedConfig, "reject invalid configuration save");
}
finally
{
    if (Directory.Exists(configTestRoot)) Directory.Delete(configTestRoot, true);
}

Check(FocusProgress.AdjustCount(0, -1) == 0 && FocusProgress.AdjustCount(8, -1) == 7 && FocusProgress.AdjustCount(1000000, 1) == 1000001 && FocusProgress.AdjustCount(int.MaxValue, 5) == int.MaxValue, "quick progress bounds and decrement");
Check(FocusCompanion.TryStepDestination(1, -1, 3, out int earlier) && earlier == 0 && FocusCompanion.TryStepDestination(1, 1, 3, out int later) && later == 2, "checklist move destinations");
Check(!FocusCompanion.TryStepDestination(0, -1, 3, out _) && !FocusCompanion.TryStepDestination(2, 1, 3, out _) && !FocusCompanion.TryStepDestination(0, 1, 0, out _), "checklist move boundaries");

var fitPreferences = WorkspacePreferences.Default;
Check(fitPreferences.FitInstructionSize(false, size => true) == 32, "short instructions retain configured size");
Check(fitPreferences.FitInstructionSize(false, size => size <= 23) == 23, "long instructions choose largest fitting size");
Check(fitPreferences.FitInstructionSize(false, size => false) == 16, "long instructions wrap at minimum");
Check((fitPreferences with { AutoFitInstructions = false }).FitInstructionSize(false, size => false) == 32, "fixed instruction sizing");
Check((fitPreferences with { MinimumInstructionSize = 24 }).FitInstructionSize(true, size => false) == 18, "compact size caps fitted minimum");
Check((fitPreferences with { InstructionSize = 20, MinimumInstructionSize = 28 }).FitInstructionSize(false, size => false) == 20, "minimum capped by configured maximum");

string presentationRoot = Path.Combine(Path.GetTempPath(), "laf-presentation-" + Guid.NewGuid().ToString("N"));
try
{
    var presentationStore = new FocusLocalStore(presentationRoot);
    string appA = Path.Combine(presentationRoot, "one", "app.exe");
    string appB = Path.Combine(presentationRoot, "two", "app.exe");
    Check(presentationStore.LoadApplicationPresentation(appA) == ApplicationPresentationMode.NativeEmbedding, "legacy application default");
    presentationStore.SaveApplicationPresentation(appA, ApplicationPresentationMode.GraphicsCapture);
    Check(presentationStore.LoadApplicationPresentation(appA) == ApplicationPresentationMode.GraphicsCapture && presentationStore.LoadApplicationPresentation(appB) == ApplicationPresentationMode.NativeEmbedding, "exact executable presentation preference isolation");
    presentationStore.SaveApplicationPresentation(appA, ApplicationPresentationMode.DesktopCompatibility);
    Check(presentationStore.LoadApplicationPresentation(appA) == ApplicationPresentationMode.DesktopCompatibility, "desktop preference round trip");
}
finally { if (Directory.Exists(presentationRoot)) Directory.Delete(presentationRoot, true); }

string virtualPreferenceRoot = Path.Combine(Path.GetTempPath(), "laf-virtual-" + Guid.NewGuid().ToString("N"));
try
{
    var store = new FocusLocalStore(virtualPreferenceRoot);
    string executable = Path.Combine(virtualPreferenceRoot, "application.exe");
    store.SaveApplicationPresentation(executable, ApplicationPresentationMode.VirtualEmbedding);
    Check(store.LoadApplicationPresentation(executable) == ApplicationPresentationMode.VirtualEmbedding, "virtual presentation preference round trip");
    Check((int)ApplicationPresentationMode.NativeEmbedding == 0 && (int)ApplicationPresentationMode.GraphicsCapture == 1 && (int)ApplicationPresentationMode.DesktopCompatibility == 2, "legacy presentation preference values");
}
finally { if (Directory.Exists(virtualPreferenceRoot)) Directory.Delete(virtualPreferenceRoot, true); }

Check(FocusTasks.ResolveDisplayName(null) == "Someone" && FocusTasks.ResolveDisplayName("  ") == "Someone", "default display name");
Check(FocusTasks.ResolveDisplayName(" Raven ") == "Raven", "trim explicit display name");
Check(FocusTasks.Personalize("Hey there %PreficedToBeCalled%", "") == "Hey there Someone", "default personalized instructions");
Check(FocusTasks.Personalize("%PreficedToBeCalled% / %PreficedToBeCalled%", "Raven") == "Raven / Raven", "explicit personalized instructions");

string lastTaskRoot = Path.Combine(Path.GetTempPath(), "laf-last-task-" + Guid.NewGuid().ToString("N"));
try
{
    var lastTaskStore = new FocusLocalStore(lastTaskRoot);
    var selectionTasks = FocusTasks.Parse(FocusTasks.Example).Tasks;
    Check(lastTaskStore.LoadLastTask() is null && FocusTasks.PreferredTask(selectionTasks, null) == selectionTasks.First(), "initial task selector default");
    DateTimeOffset now = DateTimeOffset.UtcNow;
    lastTaskStore.Save(new FocusSessionRecord(Guid.NewGuid(), "Study", now.AddHours(-2), now.AddHours(-1), 3600, 0, 0, "", 0, 0, 0, 0, "Ended session"));
    lastTaskStore.Save(new FocusSessionRecord(Guid.NewGuid(), "Reading", now.AddMinutes(-30), now, 1800, 0, 0, "", 0, 0, 0, 0, "Ended session"));
    Check(lastTaskStore.LoadLastTask() == "Reading", "existing session history selector fallback");
    Check(FocusTasks.PreferredTask(selectionTasks, "reading")?.TaskName == "Reading", "case insensitive last task match");
    lastTaskStore.SaveLastTask("Study");
    Check(lastTaskStore.LoadLastTask() == "Study", "confirmed task preference takes priority over older history");
    lastTaskStore.ClearHistory();
    Check(lastTaskStore.LoadLastTask() == "Study" && lastTaskStore.Read().Records.Length == 0, "selector preference independent of history");
    Check(FocusTasks.PreferredTask(selectionTasks, "Deleted task") == selectionTasks.First(), "removed task fallback");
    Check(FocusTasks.PreferredTask(Array.Empty<FocusTask>(), "Reading") is null, "empty selector fallback");
}
finally { if (Directory.Exists(lastTaskRoot)) Directory.Delete(lastTaskRoot, true); }

var elapsedExamples = new long[] { 6043, 963, 902, 332, 388, 225 };
var sampleSummaries = elapsedExamples.Select((seconds, index) =>
    new FocusSessionRecord(Guid.NewGuid(), "Reading", DateTimeOffset.UnixEpoch.AddHours(index * 3),
        DateTimeOffset.UnixEpoch.AddHours(index * 3).AddSeconds(seconds), seconds, index == 2 ? 2 : 0,
        index == 2 ? 1 : 0, "Pages", 25, 0, 10, 0, "Exited")).ToArray();
var liveSummary = sampleSummaries.Last() with { Outcome = FocusSessionRecord.InProgress };
var staleSummary = liveSummary with { ElapsedSeconds = 200, Ended = liveSummary.Ended.AddSeconds(-25) };
var combinedSummaries = FocusHistoryTotals.Merge(sampleSummaries.Take(5).Append(staleSummary), liveSummary);
var combinedTotals = FocusHistoryTotals.Calculate(combinedSummaries);
Check(combinedSummaries.Length == 6 && combinedSummaries[0] == liveSummary, "live history replaces saved checkpoint");
Check(combinedTotals.ElapsedSeconds == 8853 && combinedTotals.NonBreakSeconds == 8851 && combinedTotals.BreakSeconds == 2, "reported history cumulative durations");
Check(FocusHistoryTotals.FormatDuration(combinedTotals.ElapsedSeconds) == "2:27:33" && FocusHistoryTotals.FormatDuration(90061) == "25:01:01", "cumulative duration formatting");
Check(FocusHistoryTotals.Merge(sampleSummaries.Append(sampleSummaries[0]), null).Length == 6, "duplicate session identifier deduplication");
string totalHistoryRoot = Path.Combine(Path.GetTempPath(), "laf-total-history-" + Guid.NewGuid().ToString("N"));
try
{
    var totalHistoryStore = new FocusLocalStore(totalHistoryRoot);
    for (int index = 0; index < 201; index++)
        totalHistoryStore.Save(sampleSummaries[0] with { Id = Guid.NewGuid(), ElapsedSeconds = 60 });
    Check(totalHistoryStore.Read().Records.Length == 200 && totalHistoryStore.ReadAll().Records.Length == 201, "history display cap independent of total");
    Check(FocusHistoryTotals.Calculate(FocusHistoryTotals.Merge(totalHistoryStore.ReadAll().Records, null)).ElapsedSeconds == 12060, "totals include older records");
}
finally { if (Directory.Exists(totalHistoryRoot)) Directory.Delete(totalHistoryRoot, true); }


// The working interval is independent of total session and break durations.
var intervalClock = new FocusBreakClock();
Check(intervalClock.IntervalAt(TimeSpan.FromMinutes(25)) == TimeSpan.FromMinutes(25), "initial working interval");
intervalClock.Start(TimeSpan.FromMinutes(25), 5);
Check(intervalClock.IntervalAt(TimeSpan.FromMinutes(30)) == TimeSpan.FromMinutes(25), "working interval freezes during break");
intervalClock.Resume(TimeSpan.FromMinutes(30), 25);
Check(intervalClock.IntervalAt(TimeSpan.FromMinutes(30)) == TimeSpan.Zero, "working interval resets on resume");
Check(intervalClock.IntervalAt(TimeSpan.FromMinutes(40)) == TimeSpan.FromMinutes(10) && intervalClock.TotalAt(TimeSpan.FromMinutes(40)) == TimeSpan.FromMinutes(5), "working interval and cumulative breaks remain separate");


// Searching the task selector does not replace or reorder the accepted task.
var searchableTasks = FocusTasks.Parse(FocusTasks.Example).Tasks;
Check(FocusTasks.FilterTasks(searchableTasks, "  STUD ").SequenceEqual(searchableTasks.Where(task => task.TaskName == "Study")), "case insensitive trimmed task search");
Check(FocusTasks.FilterTasks(searchableTasks, "no matching task").Length == 0, "task search has no automatic fallback");
Check(FocusTasks.FilterTasks(searchableTasks, " ").SequenceEqual(searchableTasks), "empty search preserves task order");
var selectionExamples = new[]
{
    new FocusTask("Zulu research", new[] { new FocusTool("Editor", "editor.exe", false), new FocusTool("Reference", "https://example.org", true) }, "Read chapter", ""),
    new FocusTask("Alpha reading", Array.Empty<FocusTool>(), "Read quietly", ""),
    new FocusTask("Beta web", new[] { new FocusTool("Reference", "https://example.org", true) }, "Review", "")
};
Check(FocusTasks.FilterTaskSelection(selectionExamples, "reference chapter", true, TaskToolFilter.All, false).SequenceEqual(selectionExamples.Take(1)) &&
    FocusTasks.FilterTaskSelection(selectionExamples, "reference chapter", false, TaskToolFilter.All, false).Length == 0,
    "optional detail search matches all words");
Check(FocusTasks.FilterTaskSelection(selectionExamples, "", false, TaskToolFilter.Websites, false).SequenceEqual(new[] { selectionExamples[0], selectionExamples[2] }) &&
    FocusTasks.FilterTaskSelection(selectionExamples, "", false, TaskToolFilter.Desktop, false).SequenceEqual(selectionExamples.Take(1)) &&
    FocusTasks.FilterTaskSelection(selectionExamples, "", false, TaskToolFilter.NoTools, false).SequenceEqual(selectionExamples.Skip(1).Take(1)),
    "task selector handles mixed and tool-free tasks");
Check(FocusTasks.FilterTaskSelection(selectionExamples, "", false, TaskToolFilter.All, true).SequenceEqual(new[] { selectionExamples[1], selectionExamples[2], selectionExamples[0] }) &&
    FocusTasks.FilterTaskSelection(selectionExamples, "", false, TaskToolFilter.All, false).SequenceEqual(selectionExamples),
    "task sorting preserves configured identities and order");
var reviewTask = new FocusTask("Editor pair", new[] { new FocusTool("A", "A.exe", false), new FocusTool("B", "A.exe", false) }, " ", "");
var reviewCases = selectionExamples.Append(reviewTask).ToArray();
foreach (var (filter, expected) in new[] { (TaskToolFilter.WebOnly, 2), (TaskToolFilter.DesktopOnly, 3), (TaskToolFilter.Mixed, 0),
    (TaskToolFilter.SharedTarget, 3), (TaskToolFilter.MissingInstructions, 3) })
    Check(FocusTasks.FilterTaskSelection(reviewCases, "", false, filter, false).SequenceEqual(new[] { reviewCases[expected] }),
        "selector filter keeps exact record " + filter);
foreach (var (query, expected) in new[] { ("\"Zulu research\"", 0), ("-site:example.org", 1), ("name:Beta", 2),
    ("notes:\"Read chapter\"", 0), ("tool:Editor", 0), ("app:editor.exe", 0), ("url:https -app:editor", 2),
    ("tools:0", 1), ("site:example.org tools:2", 0), ("name:\"Alpha read", 1) })
    Check(FocusTasks.FilterTaskSelection(selectionExamples, query, false, TaskToolFilter.All, false)
        .SequenceEqual(new[] { selectionExamples[expected] }), "scoped task search " + query);
Check(FocusTasks.WebsiteHost(new FocusTool("Site", "https://school.example/path?key=private", true)) == "school.example",
    "host export omits paths and queries");
var auditTask = new FocusTask("Audit", new[] {
    new FocusTool("Reader", "http://books.example/story?q=hidden", true),
    new FocusTool("reader", "https://notes.example/essay", true),
    new FocusTool("Notes", @"C:\Study\editor.exe", false) }, "Hello %PreficedToBeCalled%", "");
var auditSet = selectionExamples.Append(auditTask).ToArray();
foreach (var category in new[] { TaskToolFilter.MultipleHosts, TaskToolFilter.AmbiguousLabels,
    TaskToolFilter.Personalized, TaskToolFilter.HttpLinks })
    Check(FocusTasks.FilterTaskSelection(auditSet, "", false, category, false).SequenceEqual(new[] { auditTask }),
        "task audit " + category);
Check(FocusTasks.FilterTaskSelection(auditSet, "", false, TaskToolFilter.SingleTool, false)
    .SequenceEqual(new[] { selectionExamples[2] }), "single tool selection");
foreach (var term in new[] { "host:BOOKS.EXAMPLE", "path:story", "exe:editor.exe host:notes.example", "path:essay -path:hidden" })
    Check(FocusTasks.FilterTaskSelection(auditSet, term, false, TaskToolFilter.All, false)
        .SequenceEqual(new[] { auditTask }), "exact and path scopes " + term);
foreach (var term in new[] { "host:example", "path:hidden", "exe:editor" })
    Check(FocusTasks.FilterTaskSelection(auditSet, term, true, TaskToolFilter.All, false).Length == 0,
        "exclude partial names and query strings " + term);
var duplicateDraft = FocusTasks.DuplicateDraft(selectionExamples[0], selectionExamples);
var secondDuplicateDraft = FocusTasks.DuplicateDraft(selectionExamples[0], selectionExamples.Append(duplicateDraft));
Check(duplicateDraft.TaskName == "Zulu research copy" && secondDuplicateDraft.TaskName == "Zulu research copy 2" &&
    duplicateDraft.Tools.SequenceEqual(selectionExamples[0].Tools) && !ReferenceEquals(duplicateDraft.Tools, selectionExamples[0].Tools) &&
    duplicateDraft.Instructions == selectionExamples[0].Instructions && duplicateDraft.BrowserIcon == selectionExamples[0].BrowserIcon,
    "task copy preserves authored fields with independent collection and unique name");
Check(ApplicationCatalog.Search("word winword").Single().Executable == "WINWORD.EXE" &&
    !ApplicationCatalog.Search("word coding").Any(), "catalogue search matches independent words");


// Check-in edits preserve the original deadline unless deliberately rescheduled.
var reminderProgress = new FocusProgress("Pages", 25, 3, "Read", 25);
var reminderDeadline = TimeSpan.FromMinutes(25);
Check(reminderProgress.Remaining == 22 && (reminderProgress with { Completed = 30 }).Remaining == 0, "remaining units are nonnegative");
Check((reminderProgress with { NextAction = "Read chapter 4" }).CheckInAfterEdit(reminderProgress, reminderDeadline, TimeSpan.FromMinutes(10)) == reminderDeadline, "unrelated edit preserves check-in");
Check(reminderProgress.CheckInAfterEdit(reminderProgress, reminderDeadline, TimeSpan.FromMinutes(26), true) == TimeSpan.FromMinutes(51), "acknowledged check-in reschedules");
Check((reminderProgress with { CheckInMinutes = 45 }).CheckInAfterEdit(reminderProgress, reminderDeadline, TimeSpan.FromMinutes(10)) == TimeSpan.FromMinutes(55), "interval change uses frozen break start");
Check((reminderProgress with { Completed = 25 }).CheckInAfterEdit(reminderProgress, reminderDeadline, TimeSpan.FromMinutes(10)) is null, "goal completion clears check-in");
Check(reminderProgress.CheckInAfterEdit(reminderProgress with { Completed = 25 }, null, TimeSpan.FromMinutes(10)) == TimeSpan.FromMinutes(35), "reopened goal schedules reminder");
Check((reminderProgress with { CheckInMinutes = 0 }).CheckInAfterEdit(reminderProgress, reminderDeadline, TimeSpan.FromMinutes(10)) is null, "disabled reminder clears deadline");


// Drop insertion semantics retain order and reject no-op or cross-list indices.
Check(FocusCompanion.TryDropDestination(0, 2, true, 4, out int dropLast) && dropLast == 2, "drag downward after target");
Check(FocusCompanion.TryDropDestination(3, 0, false, 4, out int dropFirst) && dropFirst == 0, "drag upward before target");
Check(FocusCompanion.TryDropDestination(3, 0, true, 4, out int dropAfterFirst) && dropAfterFirst == 1, "drag upward after target");
Check(!FocusCompanion.TryDropDestination(0, 1, false, 4, out _), "adjacent drop before target is no-op");
Check(!FocusCompanion.TryDropDestination(1, 1, true, 4, out _), "self drop rejected");
Check(!FocusCompanion.TryDropDestination(-1, 2, true, 4, out _), "foreign row rejected");


// Optional sprints use non-break elapsed time and never replace a running sprint.
var microSprint = new FocusSprint();
Check(microSprint.TryStart(TimeSpan.Zero, 2) && microSprint.Remaining(TimeSpan.FromMinutes(1)) == TimeSpan.FromMinutes(1),
    "voluntary two-minute sprint");
Check(NotebookMarkup.Find("Alpha beta alpha", "ALPHA", 0, 5, false) == 11 &&
    NotebookMarkup.Find("Alpha beta alpha", "alpha", 11, 5, false) == 0 &&
    NotebookMarkup.Find("Alpha beta alpha", "alpha", 0, 5, true) == 11 &&
    NotebookMarkup.Find("Alpha beta alpha", "missing", 0, 0, false) == -1,
    "notebook literal search next previous wrap and no match");
var sprintClock = new FocusSprint();
Check(!sprintClock.TryStart(TimeSpan.Zero, 0) && !sprintClock.TryStart(TimeSpan.Zero, 1441), "custom sprint duration bounds");
var customSprint = new FocusSprint();
Check(customSprint.TryStart(TimeSpan.Zero, 37) && customSprint.Remaining(TimeSpan.FromMinutes(1)) == TimeSpan.FromMinutes(36), "custom focus interval");
Check(sprintClock.TryStart(TimeSpan.FromMinutes(2), 5), "start optional sprint");
Check(!sprintClock.TryStart(TimeSpan.FromMinutes(3), 10), "running sprint cannot be replaced");
var sprintBreak = new FocusBreakClock();
sprintBreak.Start(TimeSpan.FromMinutes(4), 5);
TimeSpan duringBreak = TimeSpan.FromMinutes(8) - sprintBreak.TotalAt(TimeSpan.FromMinutes(8));
Check(sprintClock.Remaining(duringBreak) == TimeSpan.FromMinutes(3), "sprint freezes during recorded break");
sprintBreak.Resume(TimeSpan.FromMinutes(9), 0);
TimeSpan afterBreak = TimeSpan.FromMinutes(12) - sprintBreak.TotalAt(TimeSpan.FromMinutes(12));
Check(sprintClock.IsElapsed(afterBreak) && sprintClock.Remaining(afterBreak) == TimeSpan.Zero, "sprint elapses after resume");
Check(sprintClock.TryStart(afterBreak, 15), "elapsed sprint can be replaced");
sprintClock.Clear();
Check(sprintClock.Deadline is null && !sprintClock.IsElapsed(afterBreak), "clear sprint independently");


// Task content is independent of history, reusable defaults, and session duration.
string checkpointRoot = Path.Combine(Path.GetTempPath(), "laf-checkpoint-" + Guid.NewGuid().ToString("N"));
try
{
    var checkpointStore = new FocusLocalStore(checkpointRoot);
    Check(checkpointStore.LoadTaskCheckpoint("Read") is null && !Directory.Exists(checkpointRoot), "absent checkpoint is read only");
    checkpointStore.SaveTemplate("Read", new[] { new FocusStep("Chapter 1", true) });
    var checkpoint = new FocusTaskCheckpoint(new FocusProgress("pages", 25, 12, "Read", 25),
        new[] { new FocusStep("Chapter 2", true), new FocusStep("Chapter 1", false), new FocusStep("Chapter 2", false) }, "Remember a quote");
    checkpointStore.SaveTaskCheckpoint("Read", checkpoint);
    var restored = new FocusLocalStore(checkpointRoot).LoadTaskCheckpoint("read");
    Check(restored is not null && restored.Progress == checkpoint.Progress && restored.Steps.SequenceEqual(checkpoint.Steps) && restored.Parked == checkpoint.Parked, "checkpoint round trip preserves counts, order, duplicate marks and notes");
    Check(checkpointStore.LoadTaskCheckpoint("Study") is null, "checkpoints isolated by task");
    var taskOverview = checkpointStore.LoadTaskOverview("Read");
    Check(taskOverview.Progress == checkpoint.Progress && taskOverview.Steps.SequenceEqual(checkpoint.Steps) &&
        checkpointStore.LoadTaskOverview("Study").Progress == FocusProgress.Empty && checkpointStore.LoadTaskOverview("Study").Steps.Length == 0,
        "cross-task summary reads only recorded counters and preserves task isolation");
    Check(checkpointStore.LoadTaskCheckpoint("Read")?.Parked == checkpoint.Parked,
        "task summary does not modify checkpoint contents");
    Check(checkpointStore.ReadAll().Records.Length == 0, "checkpoint save does not enable history");
    checkpointStore.ClearHistory();
    Check(checkpointStore.LoadTaskCheckpoint("Read") is not null && !checkpointStore.LoadTemplate("Read")[0].Completed, "history deletion and templates independent");
    checkpointStore.SaveTaskCheckpoint("Read", new FocusTaskCheckpoint(FocusProgress.Empty, Array.Empty<FocusStep>(), ""));
    var cleared = checkpointStore.LoadTaskCheckpoint("Read");
    Check(cleared is not null && cleared.Progress == FocusProgress.Empty && cleared.Steps.Length == 0 && cleared.Parked == "", "explicit empty checkpoint overrides defaults");
    Check(!(checkpoint with { Steps = new[] { new FocusStep("", false) } }).IsValid &&
        (checkpoint with { Parked = longManuscript }).IsValid, "invalid checklist rejected but long parking text accepted");
    var manuscriptCheckpoint = checkpoint with { Notebook = longManuscript, NotebookPages = new[] { new NotebookPage(Guid.NewGuid(), "Long chapter", longManuscript) } };
    checkpointStore.SaveTaskCheckpoint("Manuscript", manuscriptCheckpoint);
    var manuscriptRoundTrip = checkpointStore.LoadTaskCheckpoint("Manuscript");
    Check(manuscriptRoundTrip?.Notebook == longManuscript && manuscriptRoundTrip.NotebookPages[0].Text == longManuscript,
        "long manuscript persists exactly in original and additional page");

    string legacyTask = "Legacy revisions";
    string legacyKey = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(legacyTask.ToUpperInvariant())));
    string legacyPath = Path.Combine(checkpointRoot, "task-checkpoint-" + legacyKey + ".json");
    string journalPath = Path.Combine(checkpointRoot, "task-notebook-revisions-" + legacyKey);
    var firstRevision = new NotebookRevision(new NotebookPage(Guid.Empty, "Notes", longManuscript), DateTimeOffset.Now);
    var oldHistory = Enumerable.Range(0, 75).Select(index => firstRevision with { SavedAt = firstRevision.SavedAt.AddSeconds(-index) }).ToArray();
    var legacyCheckpoint = checkpoint with { Notebook = "Current", NotebookRevisions = oldHistory };
    using (var legacyStream = File.Create(legacyPath))
        System.Text.Json.JsonSerializer.Serialize(legacyStream, legacyCheckpoint);
    var legacyLoaded = checkpointStore.LoadTaskCheckpoint(legacyTask)!;
    Check(legacyLoaded.NotebookRevisions.SequenceEqual(oldHistory) && !Directory.Exists(journalPath), "legacy history loads without migration writes");
    checkpointStore.SaveTaskCheckpoint(legacyTask, legacyLoaded);
    Check(new FileInfo(legacyPath).Length < 10000 && Directory.GetFiles(journalPath).Length == 1,
        "migration moves full history out of the current checkpoint");
    string firstBatch = Directory.GetFiles(journalPath).Single();
    long firstSize = new FileInfo(firstBatch).Length;
    DateTime firstModified = File.GetLastWriteTimeUtc(firstBatch);
    var subsequentRevision = new NotebookRevision(new NotebookPage(Guid.Empty, "Notes", "Current"), DateTimeOffset.Now);
    var extended = legacyLoaded with { Notebook = "Next", NotebookRevisions = new[] { subsequentRevision }.Concat(oldHistory).ToArray() };
    checkpointStore.SaveTaskCheckpoint(legacyTask, extended);
    Check(Directory.GetFiles(journalPath).Length == 2 && new FileInfo(firstBatch).Length == firstSize &&
        File.GetLastWriteTimeUtc(firstBatch) == firstModified &&
        Directory.GetFiles(journalPath).Where(file => file != firstBatch).All(file => new FileInfo(file).Length < 10000),
        "incremental save writes only the new revision batch, not old manuscripts");
    var journalReload = new FocusLocalStore(checkpointRoot).LoadTaskCheckpoint(legacyTask)!;
    Check(journalReload.Notebook == "Next" && journalReload.NotebookRevisions.SequenceEqual(extended.NotebookRevisions),
        "journal restart preserves every revision and ordering");
    DateTime checkpointModified = File.GetLastWriteTimeUtc(legacyPath);
    string diskReport = checkpointStore.InspectCheckpoint(legacyTask);
    Check(diskReport.Contains("linked batches") && diskReport.Contains("76") &&
        File.GetLastWriteTimeUtc(legacyPath) == checkpointModified &&
        checkpointStore.InspectCheckpoint("absent checkpoint").Contains("unverified"), "read-only disk report and missing file");
    checkpointStore.SaveTaskCheckpoint(legacyTask, extended);
    Check(Directory.GetFiles(journalPath).Length == 2 && File.GetLastWriteTimeUtc(legacyPath) == checkpointModified,
        "unchanged save performs no disk write");
    bool rejectedHistoryLoss = false;
    try { checkpointStore.SaveTaskCheckpoint(legacyTask, extended with { NotebookRevisions = new[] { subsequentRevision } }); }
    catch (InvalidOperationException) { rejectedHistoryLoss = true; }
    Check(rejectedHistoryLoss && new FocusLocalStore(checkpointRoot).LoadTaskCheckpoint(legacyTask)!.NotebookRevisions.Length == 76,
        "stale shortened history cannot overwrite retained versions");
    File.WriteAllText(Path.Combine(journalPath, Guid.NewGuid().ToString("N") + ".json"), "{}");
    Check(new FocusLocalStore(checkpointRoot).LoadTaskCheckpoint(legacyTask)!.NotebookRevisions.Length == 76, "unreferenced batch ignored");
    bool rejectedEmptyHistory = false;
    try { checkpointStore.SaveTaskCheckpoint(legacyTask, extended with { NotebookRevisions = Array.Empty<NotebookRevision>() }); }
    catch (InvalidOperationException) { rejectedEmptyHistory = true; }
    Check(rejectedEmptyHistory, "empty stale history requires explicit deletion");
    checkpointStore.SaveTaskCheckpoint(legacyTask, extended with { NotebookRevisions = Array.Empty<NotebookRevision>() }, clearNotebookRevisions: true);
    Check(!Directory.Exists(journalPath) && new FocusLocalStore(checkpointRoot).LoadTaskCheckpoint(legacyTask)!.NotebookRevisions.Length == 0,
        "explicit clear removes journal and keeps current content");
}
finally { if (Directory.Exists(checkpointRoot)) Directory.Delete(checkpointRoot, true); }
string migrationRoot = Path.Combine(Path.GetTempPath(), "laf-rename-" + Guid.NewGuid().ToString("N"));
try
{
    string HashTask(string name) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes(name.Trim().ToUpperInvariant())));
    string[] migrationKinds = { "task-checkpoint", "task-workspace", "task-palette", "notebook-templates-v1",
        "notebook-writing-targets-v1", "preset", "handoff", "checklist", "group-research-v1", "study-plan-v1" };
    string sourceName = "Old task", targetName = "New task";
    Directory.CreateDirectory(migrationRoot);
    foreach (string kind in migrationKinds)
    {
        string stem = $"{kind}-{HashTask(sourceName)}.json";
        File.WriteAllText(Path.Combine(migrationRoot, stem), "record");
        File.WriteAllText(Path.Combine(migrationRoot, stem + ".bak"), "backup");
    }
    string sourceRevisions = Path.Combine(migrationRoot, "task-notebook-revisions-" + HashTask(sourceName));
    Directory.CreateDirectory(sourceRevisions);
    File.WriteAllText(Path.Combine(sourceRevisions, "page.txt"), "revision");
    File.WriteAllText(Path.Combine(migrationRoot, "last-task.json"), "\"" + sourceName + "\"");
    var migrationStore = new FocusLocalStore(migrationRoot);
    migrationStore.ValidateTaskDataRename(sourceName, targetName);
    migrationStore.MigrateTaskData(sourceName, targetName);
    Check(migrationKinds.All(kind =>
            !File.Exists(Path.Combine(migrationRoot, $"{kind}-{HashTask(sourceName)}.json")) &&
            !File.Exists(Path.Combine(migrationRoot, $"{kind}-{HashTask(sourceName)}.json.bak")) &&
            File.ReadAllText(Path.Combine(migrationRoot, $"{kind}-{HashTask(targetName)}.json")) == "record" &&
            File.ReadAllText(Path.Combine(migrationRoot, $"{kind}-{HashTask(targetName)}.json.bak")) == "backup") &&
        !Directory.Exists(sourceRevisions) &&
        File.ReadAllText(Path.Combine(migrationRoot, "task-notebook-revisions-" + HashTask(targetName), "page.txt")) == "revision" &&
        File.ReadAllText(Path.Combine(migrationRoot, "last-task.json")) == "\"" + targetName + "\"",
        "task rename migrates every task-local record, backup and revision journal");
    migrationStore.MigrateTaskData(targetName, "NEW TASK");
    Check(File.ReadAllText(Path.Combine(migrationRoot, "task-checkpoint-" + HashTask(targetName) + ".json")) == "record" &&
        File.ReadAllText(Path.Combine(migrationRoot, "last-task.json")) == "\"NEW TASK\"",
        "case-only rename keeps hashed paths and updates remembered task");
    string conflictSource = "Second old", conflictTarget = "NEW TASK";
    string conflictSourcePath = Path.Combine(migrationRoot, "task-checkpoint-" + HashTask(conflictSource) + ".json");
    File.WriteAllText(conflictSourcePath, "keep-source");
    bool conflictPreflight = false, conflictMigration = false;
    try { migrationStore.ValidateTaskDataRename(conflictSource, conflictTarget); }
    catch (IOException) { conflictPreflight = true; }
    try { migrationStore.MigrateTaskData(conflictSource, conflictTarget); }
    catch (IOException) { conflictMigration = true; }
    Check(conflictPreflight && conflictMigration && File.ReadAllText(conflictSourcePath) == "keep-source" &&
        File.ReadAllText(Path.Combine(migrationRoot, "task-checkpoint-" + HashTask(targetName) + ".json")) == "record",
        "rename conflict preflight rejects before moving or overwriting data");
    bool invalidRenameRejected = false;
    try { migrationStore.ValidateTaskDataRename(" ", targetName); }
    catch (ArgumentException) { invalidRenameRejected = true; }
    Check(invalidRenameRejected, "rename validation rejects empty task names");
}
finally { if (Directory.Exists(migrationRoot)) Directory.Delete(migrationRoot, true); }
var citation = new WebsiteCitation("Smith, Jane", "Example page", "Example site", "Example Press", "4 Sept. 2025", "https://example.org/article?q=1#section", "15 Dec. 2026");
Check(citation.WorksCited() == "Smith, Jane. “Example page.” Example site, Example Press, 4 Sept. 2025, https://example.org/article?q=1#section. Accessed 15 Dec. 2026.", "MLA website entry");
Check(citation.WorksCited(true).Contains("*Example site*") && citation.DirectLink() == "[Example page](<https://example.org/article?q=1#section>)", "citation Markdown output");
Check((citation with { Author = "", Publisher = "Example site", Published = "", Accessed = "" }).WorksCited() == "“Example page.” Example site, https://example.org/article?q=1#section.", "missing metadata and duplicate publisher");
Check((citation with { Title = "Question?" }).WorksCited().Contains("“Question?”") && WebsiteCitation.Date(new DateTime(2025, 9, 4)) == "4 Sept. 2025", "citation punctuation and date");
Check(!(citation with { Address = "file:///secret" }).IsValid && !(citation with { Address = "https://user:pass@example.org/" }).IsValid && !(citation with { Title = "" }).IsValid, "reject invalid citation");
Check(!WorkspacePreferences.Default.LegacyLocalKeys, "original-inspired local keys opt-in");
var inbox = new WorkspaceNotificationInbox();
var sampleNotice = new WorkspaceNotification("Workspace", "Check-in", "Review progress", DateTimeOffset.UnixEpoch);
inbox.Add(sampleNotice);
Check(inbox.Unread == 1 && inbox.Snapshot().Length == 1, "inbox retains local reminder");
inbox.SetWindows(new[] { sampleNotice with { IsWindows = true, Source = "Windows" } });
Check(inbox.Snapshot().Length == 2 && inbox.Unread == 1, "Windows snapshot independent of local unread");
Check(inbox.Filter("CHECK review", false).Length == 1 && inbox.Filter("windows", true).Length == 1 &&
    inbox.Filter("nonexistent").Length == 0 && inbox.Filter(null).Length == 2 &&
    inbox.Unread == 1 && inbox.Snapshot().Length == 2, "notification search and source filters preserve inbox state");
var olderNotice = sampleNotice with { Source = "Alpha", Time = DateTimeOffset.UnixEpoch.AddMinutes(-1) };
var newerNotice = sampleNotice with { Source = "Zulu", Time = DateTimeOffset.UnixEpoch.AddMinutes(1) };
Check(WorkspaceNotificationInbox.Sort(new[] { newerNotice, olderNotice }, 1).First() == olderNotice &&
    WorkspaceNotificationInbox.Sort(new[] { olderNotice, newerNotice }, 0).First() == newerNotice &&
    WorkspaceNotificationInbox.Sort(new[] { newerNotice, olderNotice }, 2).First() == olderNotice, "notification sort projections");
Check(WorkspaceNotificationInbox.Filter(inbox.Snapshot(), "Workspace", null, NotificationSearchField.Title).Length == 0 &&
    WorkspaceNotificationInbox.Filter(inbox.Snapshot(), "Review", null, NotificationSearchField.Body).Length == 2 &&
    WorkspaceNotificationInbox.Filter(inbox.Snapshot(), "review", null, NotificationSearchField.Body, true).Length == 0 &&
    WorkspaceNotificationInbox.Filter(inbox.Snapshot(), "Review progress", null, NotificationSearchField.Body, false, true).Length == 2 &&
    WorkspaceNotificationInbox.Filter(inbox.Snapshot(), "progress Review", null, NotificationSearchField.Body, false, true).Length == 0,
    "notification field, capitalization and exact phrase projections");
Check(WorkspaceNotificationInbox.Sort(new[] { newerNotice with { Title = "Z" }, olderNotice with { Title = "A" } }, 3).First().Title == "A" &&
    WorkspaceNotificationInbox.Sort(new[] { newerNotice with { Body = "x" }, olderNotice with { Body = "longer" } }, 4).First().Body == "longer" &&
    WorkspaceNotificationInbox.Sort(new[] { newerNotice, olderNotice with { IsWindows = true } }, 5).First().IsWindows,
    "additional notification sort projections");
inbox.ClearLocal();
Check(inbox.Unread == 0 && inbox.Snapshot().Length == 1 && inbox.Snapshot()[0].IsWindows, "clear local retains Windows snapshot");
inbox.Add(sampleNotice);
inbox.MarkRead();
Check(inbox.Unread == 0 && inbox.Snapshot().Length == 2, "mark read retains entries");
inbox.SetWindows(Array.Empty<WorkspaceNotification>());
Check(inbox.Snapshot().Length == 1, "clearing Windows snapshot retains local reminder");
inbox.Clear();
Check(inbox.Snapshot().Length == 0, "clear local inbox");
for (int index = 0; index < 301; index++) inbox.Add(sampleNotice with { Title = $"Reminder {index}", Time = DateTimeOffset.UnixEpoch.AddSeconds(index) });
Check(inbox.Unread == 301 && inbox.Snapshot().Length == 301 && inbox.Snapshot().Any(item => item.Title == "Reminder 0") && inbox.Filter("Reminder").Length == 301, "inbox retains more than the old arbitrary hundred-entry ceiling");
inbox.SetWindows(Enumerable.Range(0, 151).Select(index => sampleNotice with { IsWindows = true, Title = $"Windows {index}" }));
Check(inbox.Snapshot().Length == 452 && inbox.Filter(null, true).Length == 151, "complete Windows snapshot without truncation");
inbox.Clear();
var overnightAppearance = new BrowserAppearance(UseSchedule: true, DarkFrom: 20, LightFrom: 7);
Check(overnightAppearance.NextSwitchHour(22) == 7 && overnightAppearance.NextSwitchHour(8) == 20 &&
    (overnightAppearance with { DarkFrom = 7 }).NextSwitchHour(8) is null && new BrowserAppearance().NextSwitchHour(12) is null, "appearance next switch respects overnight and manual modes");
var wallTime = new DateTimeOffset(2026, 12, 15, 21, 7, 42, TimeSpan.FromHours(-5));
Check(WorkspacePreferences.Default.ShowLocalClock && !WorkspacePreferences.Default.LocalClock24Hour && !WorkspacePreferences.Default.LocalClockSeconds, "local clock independent defaults");
Check((WorkspacePreferences.Default with { FollowWindowsClock = false, LocalClock24Hour = true }).LocalClockText(wallTime) == "21:07" &&
    (WorkspacePreferences.Default with { FollowWindowsClock = false, LocalClock24Hour = true, LocalClockSeconds = true }).LocalClockText(wallTime) == "21:07:42", "local clock format");
var customClockCulture = (System.Globalization.CultureInfo)new System.Globalization.CultureInfo("en-US").Clone();
customClockCulture.DateTimeFormat.ShortTimePattern = "hh:mm tt";
customClockCulture.DateTimeFormat.AMDesignator = "Morning (AM)";
Check(WorkspacePreferences.Default.FollowWindowsClock && WorkspacePreferences.Default.ShowLocalDate && WorkspacePreferences.Default.ShowSystemStatus &&
    WorkspacePreferences.Default.LocalClockText(wallTime.AddHours(-12), customClockCulture) == "09:07 Morning (AM)", "custom regional clock format");
Check(WorkspacePreferences.Default.ShowEmojiPicker && !WorkspacePreferences.Default.CompactSystemStatus, "independent system area presentation defaults");
var baselinePalettes = WorkspacePreferences.Palettes.Take(300).ToArray();
var addedPalettes = WorkspacePreferences.Palettes.Skip(300).Take(8).ToArray();
var newPalettes = WorkspacePreferences.Palettes.Skip(308).Take(16).ToArray();
Check(newPalettes.Select(palette => palette.Name).SequenceEqual(new[] { "Winter archive", "Citrus paper", "Sea salt studio", "Orchard paper", "Amethyst stationery", "Cotton drafting board", "Black tea terminal", "Boreal ink", "Ultraviolet laboratory", "Cobalt console", "Cinnamon embers", "Soft lead dusk", "Aegean haze", "Fern ceramic", "Copper vellum", "Wisteria slate" }) &&
    newPalettes.All(palette => palette.Colors.IsValid), "sixteen additional contrast-qualified palettes");
Check(FocusDashboardTools.CommandRank("Focus desk", "Navigate", "focus desk") == 0 &&
    FocusDashboardTools.CommandRank("Focus desk", "Navigate", "focus") == 1 &&
    FocusDashboardTools.CommandRank("Desk focus", "Navigate", "focus desk") == 2 &&
    FocusDashboardTools.CommandRank("Desk", "Focus", "focus") == 3 &&
    FocusDashboardTools.CommandRank("Desk", "Navigate", "unknown") == int.MaxValue, "command relevance ordering");
Check(FocusDashboardTools.PageMatchCount("Focus focus FOCUS", "focus", false) == 3 &&
    FocusDashboardTools.PageMatchCount("aaaa", "aa", true) == 2 &&
    FocusDashboardTools.PageMatchCount("Focus", "focus", true) == 0 &&
    FocusDashboardTools.PageMatchCount("abc", "", false) == 0, "nonoverlapping literal page match counts");
Check(FocusDashboardTools.PageMatch("First FOCUS", "focus", false) == 6 &&
    FocusDashboardTools.PageMatch("First FOCUS", "focus", true) == -1 &&
    FocusDashboardTools.PageMatch("text", "", false) == -1 &&
    FocusDashboardTools.MatchExcerpt("a\r\nb", 3, 1) == "a  b", "literal notebook search and display excerpt");
var groupedResources = FocusDashboardTools.ResourceGroups(new[] { "Sources", "", "sources", "Sources", "All groups" });
Check(groupedResources.Length == 3 && groupedResources.Single(item => item.Name == "Sources").Count == 2 &&
    groupedResources.Single(item => item.Name == "sources").Count == 1 &&
    FocusDashboardTools.SimilarGroup(new[] { "Sources" }, " sources ") == "Sources" &&
    FocusDashboardTools.SimilarGroup(new[] { "Sources" }, "Other") is null, "exact resource group identities and near-duplicate hints");
var stableSections = FocusDashboardTools.GroupResources(new[] { (Name: "A", Group: "Sources"), (Name: "B", Group: ""),
    (Name: "C", Group: "Sources"), (Name: "D", Group: "sources"), (Name: "E", Group: " ") }, item => item.Group).ToArray();
Check(stableSections.Select(section => section.Key).SequenceEqual(new[] { "Sources", "", "sources" }) &&
    stableSections[0].Select(item => item.Name).SequenceEqual(new[] { "A", "C" }) &&
    stableSections[1].Select(item => item.Name).SequenceEqual(new[] { "B", "E" }) &&
    FocusDashboardTools.GroupMatches("", " "), "stable dashboard sections and exact group identity");
Check(FocusDashboardTools.GroupMatches(null, "Work") && FocusDashboardTools.GroupMatches("", "") &&
    !FocusDashboardTools.GroupMatches("", "Work") && !FocusDashboardTools.GroupMatches("Work", "work"),
    "dashboard exact group matching");
Check(FocusDashboardTools.ClampPage(99, 101, 50) == 2 && FocusDashboardTools.ClampPage(3, 0, 50) == 0 &&
    FocusDashboardTools.ClampPage(-1, 25, 50) == 0, "history pagination boundaries");
Check(new FocusBlock("Read", 25) is { Completed: false } && (new FocusBlock("Read", 25) with { Completed = true }).Label.Contains("Done"),
    "focus blocks require explicit completion");
var initialTax = WorkspacePreferences.Palettes.Skip(324).Take(12).ToArray();
var balancingTax = WorkspacePreferences.Palettes.Skip(336).Take(14).ToArray();
var fourWayEqualization = WorkspacePreferences.Palettes.Skip(602).Take(166).ToArray();
var taxedPalettes = WorkspacePreferences.Palettes.Skip(350).Take(252).Concat(WorkspacePreferences.Palettes.Skip(768).Take(480)).ToArray();
var subdivisionTax = WorkspacePreferences.Palettes.Take(WorkspacePreferences.AuthoredPaletteCount).Skip(1248).ToArray();
var historicalSubdivisionTax = subdivisionTax.Take(512).ToArray();
var bountyThemeTax = WorkspacePreferences.Palettes.Take(WorkspacePreferences.AuthoredPaletteCount).Skip(1784).Take(256).ToArray();
Check(subdivisionTax.Length >= 160 && subdivisionTax.Skip(16).Take(16).GroupBy(palette => palette.Category).Count() == 2 &&
    subdivisionTax.Skip(16).Take(16).GroupBy(palette => palette.Category).All(group => group.Count() == 8 && group.Select(palette => palette.Colors.PaletteSubphase).Distinct().Count() == 8), "second complete eight-subdivision theme batch");
Check(subdivisionTax.Length >= 16 && subdivisionTax.Take(16).GroupBy(palette => palette.Category).Count() == 2 && subdivisionTax.Take(16).GroupBy(palette => palette.Category).All(group => group.Count() == 8 && group.Select(palette => palette.Colors.PaletteSubphase).Distinct().Count() == 8), "two complete eight-subdivision theme collections");
Check(historicalSubdivisionTax.Length % 16 == 0 && historicalSubdivisionTax.Chunk(16).All(batch => batch.GroupBy(item => item.Colors.PaletteSubphase).Count() == 8 &&
    batch.GroupBy(item => item.Colors.PaletteSubphase).All(group => group.Count() == 2) && batch.All(item => item.Colors.IsValid)), "historical sixteen-theme tax batches");
Check(bountyThemeTax.Length == 256 && bountyThemeTax.Chunk(16).All(batch => batch.GroupBy(item => item.Colors.PaletteSubphase).Count() == 8 &&
    batch.GroupBy(item => item.Colors.PaletteSubphase).All(group => group.Count() == 2) && batch.All(item => item.Colors.IsValid)), "thirty-two bounty families preserve doubled eight-subphase batches");
Check(fourWayEqualization.Length == 166 && fourWayEqualization.Count(item => item.Colors.PalettePhase == "Twilight dawn") == 83 &&
    fourWayEqualization.Count(item => item.Colors.PalettePhase == "Twilight dusk") == 83 && fourWayEqualization.All(item => item.Colors.IsValid), "owner-authorized four-way equalization");
Check(initialTax.Length == 12 && balancingTax.Length == 14 && taxedPalettes.Length % 12 == 0, "theme tax includes one authorized balancing batch");
Check(balancingTax.Count(item => item.Colors.PalettePhase == "Light") == 3 &&
    balancingTax.Count(item => item.Colors.PalettePhase == "Dark") == 5 &&
    balancingTax.Count(item => item.Colors.PalettePhase == "Twilight dawn") == 3 &&
    balancingTax.Count(item => item.Colors.PalettePhase == "Twilight dusk") == 3 &&
    balancingTax.All(item => item.Colors.IsValid), "one-time balancing theme tax");
Check(WorkspacePreferences.Palettes.Count >= 1104 && WorkspacePreferences.Palettes.Count % 4 == 0 &&
    new[] { "Light", "Dark", "Twilight dawn", "Twilight dusk" }.All(phase => WorkspacePreferences.Palettes.Count(item => item.Colors.PalettePhase == phase) == WorkspacePreferences.Palettes.Count / 4), "equal counts across all four theme phases");
foreach (var batch in new[] { initialTax }.Concat(taxedPalettes.Chunk(12)))
    Check(batch.Count(item => item.Colors.PaletteAppearance == "Light") == 3 &&
        batch.Count(item => item.Colors.PaletteAppearance == "Dark") == 3 &&
        batch.Count(item => item.Colors.PaletteAppearance == "Twilight" && item.Colors.UsesLightControls) == 3 &&
        batch.Count(item => item.Colors.PaletteAppearance == "Twilight" && !item.Colors.UsesLightControls) == 3 &&
        batch.All(item => item.Colors.IsValid), "balanced contrast-qualified theme tax batch");
Check(WorkspacePreferences.Palettes.All(item => item.Colors.MatchesAppearance(null) &&
    item.Colors.MatchesAppearance(item.Colors.PalettePhase) && item.Colors.MatchesAppearance(item.Colors.PaletteAppearance) &&
    item.Colors.MinimumTextContrast >= 4.5), "gallery appearance filters and contrast values");
Check(!(WorkspacePreferences.Default with { Accent = "invalid" }).MatchesAppearance("Twilight dawn") &&
    (WorkspacePreferences.Default with { Accent = "invalid" }).MinimumTextContrast == 0, "invalid contrast draft diagnostic");
Check(WorkspacePreferences.Palettes.Count >= 1104 && addedPalettes.Select(palette => palette.Name).SequenceEqual(new[] { "Vanilla parchment", "Indigo workstation", "Milk tea vellum", "Juniper trail", "Orbit midnight", "Maple morning", "Pebble mist", "Rose stationery" }) &&
    WorkspacePreferences.Palettes.All(palette => palette.Colors.IsValid), "all named palettes satisfy contrast and preference bounds");
Check(WorkspacePreferences.Palettes.Select(palette => palette.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == WorkspacePreferences.Palettes.Count, "unique palette names");
var subdivisions = WorkspacePreferences.Palettes.GroupBy(item => item.Colors.PaletteSubphase).ToArray();
Check(subdivisions.Length == 8 && subdivisions.All(group => group.Count() == WorkspacePreferences.Palettes.Count / 8) &&
    WorkspacePreferences.Palettes.All(item => item.Colors.MatchesAppearance(item.Colors.PaletteSubphase)), "eight exactly balanced luminance subdivisions and filters");
foreach (string collection in new[] { "Citrus enamel", "Glacier glass", "Botanical ink", "Lapis vellum", "Rosewood porcelain", "Pearl citrine" })
{
    var members = WorkspacePreferences.Palettes.Where(palette => palette.Category == collection).ToArray();
    Check(members.Length >= 4 && new[] { "Light", "Dark", "Twilight dawn", "Twilight dusk" }.All(phase => members.Count(item => item.Colors.PalettePhase == phase) == members.Length / 4) && members.Length % 4 == 0, "balanced cross-phase collection: " + collection);
}
Check(WorkspacePreferences.Palettes[0].Colors == WorkspacePreferences.Default, "neutral palette remains original default");

Check(baselinePalettes.Select(palette => palette.Category).Distinct().Count() == 20, "theme families");
var forestPalette = WorkspacePreferences.Palettes.Single(palette => palette.Name == "Forest").Colors;
Check((forestPalette with { HeadingSize = 42, Accent = forestPalette.Accent.ToLowerInvariant() }).PaletteName() == "Forest", "palette detection ignores sizing and hex casing");
Check((forestPalette with { Separator = "#FFFFFF" }).PaletteName() is null, "custom separator recognized as custom palette");
Check(WorkspacePreferences.PaletteVisible("Deep ocean", "Cool", null, " OCEAN "), "search is trimmed and case insensitive");
Check(WorkspacePreferences.PaletteVisible("Deep ocean", "Cool", null, "cool ocean") && !WorkspacePreferences.PaletteVisible("Deep ocean", "Cool", null, "cool unrelated"), "theme search matches words across name and category");
Check(WorkspacePreferences.PaletteVisible("Glacier", "Cool", "Cool", "cool") && !WorkspacePreferences.PaletteVisible("Glacier", "Cool", "Warm", ""), "category and query both filter");
Check(WorkspacePreferences.Palettes.All(palette => palette.Colors.PaletteName() == palette.Name), "unique palette color identities");
var themeFamilies = WorkspacePreferences.Palettes.GroupBy(palette => WorkspacePreferences.ThemeFamilyName(palette.Name, palette.Category), StringComparer.Ordinal).ToArray();
Check(WorkspacePreferences.AuthoredPaletteCount == 2936 && themeFamilies.Length == 1441 &&
    WorkspacePreferences.Palettes.Count == 11528 &&
    WorkspacePreferences.Palettes.Count == themeFamilies.Length * 8 &&
    themeFamilies.All(group => group.Count() == 8 && group.Select(palette => palette.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.Select(palette => palette.Colors.PalettePhase).Distinct().Count() == 4), "all named theme families span exactly eight subphases");
Check(WorkspacePreferences.ThemeFamilyName("Citrus enamel midnight", "Citrus enamel") == "Citrus enamel" &&
    WorkspacePreferences.ThemeFamilyName("Forest · early dusk", "Nature") == "Forest" &&
    WorkspacePreferences.ThemeFamilyName("Teal dusk", "Nature") == "Teal dusk", "explicit historical aliases and independent names");
Check(WorkspacePreferences.ReviewedThemeCompanionCount == 8592 &&
    WorkspacePreferences.LegacyThemeCompanionCount == 8592 - WorkspacePreferences.ReviewedThemeCompanionCount &&
    WorkspacePreferences.LegacyThemeCompanionCount == 0,
    "historical design debt accounted separately from new themes");
Check(themeFamilies.Where(group => group.Key is "Cobalt conservatory" or "Linen archipelago").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Cobalt conservatory" or "Linen archipelago").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit settings-guidance theme families");
string[] settingsGuidanceRemediations = { "Royal ultraviolet", "Lagoon ceramic dawn", "Paprika suede dawn", "Periwinkle drafting dawn",
    "Storm signal dusk", "Olive military canvas dusk", "Mulberry opera dusk", "Aquamarine laboratory", "Peach sherbet ledger",
    "Polar monochrome", "Neon amethyst cave", "Oxide red terminal" };
Check(settingsGuidanceRemediations.Length == 12 && settingsGuidanceRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "twelve settings-guidance historical families individually remediated");
Check(themeFamilies.Where(group => group.Key is "Plumeria tide ledger" or "Wheatfield lantern atlas").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Plumeria tide ledger" or "Wheatfield lantern atlas").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit workspace-chrome theme families");
string[] workspaceChromeRemediations = { "Verdigris workshop", "Cranberry wool dusk", "Stormy slate archive", "Sundial vellum dawn",
    "Rose petal vellum dawn", "Bluebell vellum dawn", "Tea chest porcelain dawn", "Wisteria porcelain dawn", "Marigold linen dawn",
    "Periwinkle linen dawn", "Honeycomb plaster dawn", "Brasswork paper dawn" };
Check(workspaceChromeRemediations.Length == 12 && workspaceChromeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "twelve workspace-chrome historical families individually remediated");
Check(themeFamilies.Where(group => group.Key is "Cedar atrium gazette" or "Mulberry tram almanac").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Cedar atrium gazette" or "Mulberry tram almanac").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit writing-export theme families");
string[] writingExportRemediations = { "Crimson silk slate dusk", "Periwinkle slate dusk", "Eucalyptus slate dusk", "Saffron lacquer dusk",
    "Clay tablet lacquer dusk", "Tracing vellum lacquer dusk", "Sapphire inkwash dusk", "Cedar leaf inkwash dusk", "Mulberry canvas dusk",
    "Pollen canvas dusk", "Pebble canvas dusk", "Blueprint inkwash dusk" };
Check(writingExportRemediations.Length == 12 && writingExportRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "twelve writing-export historical families individually remediated");
Check(themeFamilies.Where(group => group.Key is "Laurel index folio" or "Pomelo margin ledger").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Laurel index folio" or "Pomelo margin ledger").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit research-notes theme families");
string[] researchNotesRemediations = { "Almond lace stationery", "Apricot linen morning", "Arctic glass blueprint", "Abyssal indigo velvet",
    "Black fig jam", "Deep cypress library", "Amber vellum dawn", "Aster frost dawn", "Archive paper dawn", "Amber olive atlas dusk",
    "Chartreuse inkwash dusk", "Amethyst slate dusk" };
Check(researchNotesRemediations.Length == 12 && researchNotesRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "twelve research-notes historical families individually remediated");
string[] unpaidTaxDoubleThemes = { "Thistle harbor almanac", "Sage calico folio", "Plum orchard cipher", "Cocoa sailcloth atlas" };
Check(unpaidTaxDoubleThemes.Length == 4 && unpaidTaxDoubleThemes.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "unpaid-tax double pass adds four wholly explicit complete theme families");
string[] unpaidTaxDoubleRemediations = { "Terracotta vellum dawn", "Orchid glass vellum dawn", "Rainwater vellum dawn", "Aquamarine vellum dawn",
    "Fern frond vellum dawn", "Pistachio vellum dawn atelier", "Lemon rind vellum dawn", "Sandstone vellum dawn", "Index card vellum dawn",
    "Apricot kiln porcelain dawn", "Raspberry cordial porcelain dawn", "Indigo glaze porcelain dawn", "Blue porcelain porcelain dawn",
    "Verdigris porcelain dawn", "Juniper porcelain dawn", "Lichen porcelain dawn", "Goldenrod porcelain dawn", "Travertine porcelain dawn",
    "Bookcloth porcelain dawn", "Peach orchard linen dawn", "Crimson silk linen dawn", "Amethyst linen dawn", "Glacier linen dawn", "Sea glass linen dawn" };
Check(unpaidTaxDoubleRemediations.Length == 24 && unpaidTaxDoubleRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "unpaid-tax double pass remediates twenty-four historical families");
string[] compileFixThemes = { "Ochre lantern atelier", "Juniper ferry chronicle" };
Check(compileFixThemes.Length == 2 && compileFixThemes.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "compile-fix ordinary tax adds two wholly explicit complete theme families");
string[] compileFixRemediations = { "Eucalyptus linen dawn", "Olive grove linen dawn", "Citron linen dawn", "Limestone linen dawn",
    "Graphite linen dawn", "Salmon stone paper dawn", "Rosewood paper dawn", "Iris petal paper dawn", "Ultramarine paper dawn",
    "Kingfisher paper dawn", "Jade glaze paper dawn", "Malachite paper dawn" };
Check(compileFixRemediations.Length == 12 && compileFixRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "compile-fix ordinary tax remediates twelve historical families");
Check(themeFamilies.Where(group => group.Key is "Baltic sailcloth" or "Saffron kiln").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Baltic sailcloth" or "Saffron kiln").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit communication-guidance theme families");
string[] communicationGuidanceRemediations = { "Mauve blueprint dawn", "Slate monsoon dusk", "Moss lantern dusk", "Shell ivory atlas",
    "Spring quince folio", "Porcelain coral letter", "Midnight ferrotype", "Juniper ink cellar", "Cocoa eclipse ledger",
    "Celestial linen dawn", "Rose quartz paper dawn", "Harbor glass dusk" };
Check(communicationGuidanceRemediations.Length == 12 && communicationGuidanceRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "twelve communication-guidance historical families individually remediated");
Check(themeFamilies.Where(group => group.Key is "Aster tram journal" or "Sienna rooftop folio").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Aster tram journal" or "Sienna rooftop folio").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit session-planning theme families");
string[] sessionPlanningRemediations = { "Plum smoke dusk", "Meadow stone dawn", "Tea olive dusk", "Violet ash dusk",
    "Chalk opal archive", "Lemon thyme folio", "Bluebell porcelain letter", "Nightfall compass", "Forest peat ledger",
    "Damson velvet archive", "Silver reed dawn", "Buttercream clay dawn" };
Check(sessionPlanningRemediations.Length == 12 && sessionPlanningRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "twelve session-planning historical families individually remediated");
Check(!WorkspacePreferences.IsLegacyThemeCompanion("Lapis vellum · brilliant daylight") &&
    !WorkspacePreferences.IsLegacyThemeCompanion("Pearl citrine · deep night") &&
    !WorkspacePreferences.IsLegacyThemeCompanion("Maple morning · early dusk") && !WorkspacePreferences.IsLegacyThemeCompanion("Forest · early dusk") &&
    WorkspacePreferences.LegacyThemeCompanionCount == 0, "reviewed companions clear the historical design backlog");
Check(themeFamilies.Where(group => group.Key is "Cabin lantern" or "Pixel moss").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Cabin lantern" or "Pixel moss").All(group => group.Count() == 8 &&
        group.All(item => !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "two wholly explicit new families");
Check(themeFamilies.Where(group => group.Key is "Linden bindery" or "Harbor lantern").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Linden bindery" or "Harbor lantern").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit notebook-structure theme families");
Check(themeFamilies.Where(group => group.Key is "Alder colophon" or "Juniper teahouse").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Alder colophon" or "Juniper teahouse").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit notebook-references theme families");
string[] notebookReferenceRemediations = { "Peach lithograph", "Carbon sextant", "Deep moss codex", "Claret observatory",
    "Celadon mist dawn", "Stormglass dusk", "Pearl circuit paper", "Snowdrop herbarium", "Crimson charcoal press",
    "Nocturne aubergine ledger", "Blue linen dawn", "Rose porcelain studio" };
Check(notebookReferenceRemediations.Length == 12 && notebookReferenceRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "twelve notebook-references historical families individually remediated");
Check(themeFamilies.Where(group => group.Key is "Quill margin" or "Woven index").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Quill margin" or "Woven index").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit writing-aids theme families");
string[] writingAidsRemediations = { "Oatmilk atelier dawn", "Glacier lilac dawn", "Olive press dusk", "Rosewood ink dusk",
    "Pearlescent bookbinder", "Lemon verbena paper", "Icy periwinkle folio", "Inkwell meteorite", "Cedar nocturne",
    "Aubergine chronicle", "Seaglass correspondence dawn", "Honeyed linen dawn" };
Check(writingAidsRemediations.Length == 12 && writingAidsRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "twelve writing-aids historical families individually remediated");
string[] notebookStructureRemediations = { "Verdigris after hours", "Mulberry archive vault", "Saffron midnight ledger", "Abyssal blueprint studio",
    "Pistachio vellum dawn", "Dusty petal dawn", "Blue fog notebook dawn", "Rainy graphite dusk", "Burnished walnut dusk", "Heather evening desk",
    "Opaline sketchbook", "Mint theorem paper" };
Check(notebookStructureRemediations.Length == 12 && notebookStructureRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "twelve notebook-structure historical families individually remediated");
Check(themeFamilies.Where(group => group.Key is "Cinder pear atlas" or "Verdigris linen orrery").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Cinder pear atlas" or "Verdigris linen orrery").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit research-synthesis theme families");
string[] researchSynthesisRemediations = { "Indigo heather dusk", "Porcelain sundial", "Iced apricot folio", "Frosted mint bookplate",
    "Obsidian star chart", "Cranberry furnace", "Cypress moon archive", "Pewter blue vellum dawn", "Golden oat manuscript dawn",
    "Lilac shell dawn", "Atlantic iron dusk", "Cedar moss dusk" };
Check(researchSynthesisRemediations.Length == 12 && researchSynthesisRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "twelve research-synthesis historical families individually remediated");
Check(themeFamilies.Where(group => group.Key is "Verbena lantern observatory" or "Cortado linen foundry").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Verbena lantern observatory" or "Cortado linen foundry").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit section-move theme families");
string[] sectionMoveRemediations = { "Dark olive brasswork", "Golden flax cloth dawn", "Wisteria fog dawn", "Rainwashed eucalyptus dawn",
    "Burnt rose leather dusk", "Stormwater steel dusk", "Mossy bronze tiles dusk", "Citron silk stationery", "Glacial mint ceramics",
    "Pink quartz letterpress", "Cobalt ink eclipse", "Black mulberry enamel", "Smoked walnut kiln", "Sandy marigold weave dawn",
    "Lavender pewter mist dawn", "Blue sage enamel dawn", "Mulled cranberry dusk", "Rainy harbor steel dusk", "Olive canvas lantern dusk",
    "Honeyed cotton proof", "Ice mint tracing paper", "Peach violet porcelain", "Blue ink furnace glass", "Black orchid bookcloth",
    "Roasted pecan kiln", "Golden reed vellum dawn", "Heather silver loom dawn", "Pale jade lagoon dawn", "Cranberry lacquer dusk",
    "Blue rain slate dusk", "Olive brass linen dusk", "Lilac rice paper", "Midnight teal observatory", "Obsidian cherry lacquer",
    "Soot and copper", "Pewter rose sunrise", "Faded denim daylight", "Golden moss paper dawn", "Mulberry ink dusk", "Storm fjord dusk",
    "Cinnamon bronze dusk", "Vanilla copper folio", "Glacier opal paper", "Peony lilac stationery", "Deep jade ink lantern",
    "Black plum scriptorium", "Charcoal amber atlas", "Apricot flax parchment dawn", "Lilac smoke canvas dawn", "Rain jade vellum dawn" };
Check(sectionMoveRemediations.Length == 50 && sectionMoveRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "fifty section-move historical families individually remediated");
Check(themeFamilies.Where(group => group.Key is "Fennel salt atelier" or "Wisteria cloud journal").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Fennel salt atelier" or "Wisteria cloud journal").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit section-swap theme families");
string[] sectionSwapRemediations = { "Dark rosewood cloth dusk", "Harbor storm linen dusk", "Lichen olive tapestry dusk", "Marzipan parchment morning",
    "Porcelain glacier index", "Orchid shell calligraphy", "Deep spruce glass chamber", "Black damson velvet", "Charred bronze bookplate",
    "Saffron clay folio dawn", "Wisteria silver paper dawn", "Mist green jasper dawn", "Rosewood ink tapestry dusk", "Tidal slate ledger dusk",
    "Olive bark textile dusk", "Lemon mica paper", "Cloud mint vellum", "Orchid porcelain proof", "Abyssal pine glass", "Black violet lacquer",
    "Ember walnut bookplate", "Apricot brass vellum dawn", "Silver orchid linen dawn", "Pale cedar mist dawn", "Mulberry leather folio dusk",
    "Rain slate manuscript dusk", "Moss brass tapestry dusk", "Yuzu custard tile", "Alpine ice window", "Pink salt cloud", "Deep ultramarine enamel",
    "Black wine cellar", "Charred olive bronze", "Butterscotch papyrus dawn", "Amethyst concrete dawn", "Glacial fern cloth dawn", "Redwood ink dusk",
    "Prussian rain glass dusk", "Dusty plum silk dusk", "Lemon custard vellum", "Icy turquoise parchment", "Rose petal ceramic", "Night fern lacquer",
    "Charred saffron wood", "Faded saffron parchment dawn", "Iris silver mist dawn", "Green jasper cloth dawn", "Plum cedar leather dusk",
    "Deep rain fjord dusk", "Olive ochre bookcloth dusk" };
Check(sectionSwapRemediations.Length == 50 && sectionSwapRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "fifty section-swap historical families individually remediated");
Check(themeFamilies.Where(group => group.Key is "Quince harbor bindery" or "Lichen copper observatory").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Quince harbor bindery" or "Lichen copper observatory").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit section-reorder theme families");
string[] sectionReorderRemediations = { "Lemon silk bookplate", "Polar teal drafting glass", "Rose porcelain manuscript", "Abyssal sapphire bookcloth",
    "Night cedar enamel", "Charred amber timber", "Amber paper loom dawn", "Iris silver bookcloth dawn", "Jasper fern canvas dawn",
    "Mulberry cedar tapestry dusk", "Deep harbor rain dusk", "Olive ochre canvas dusk", "Honey quartz drafting paper", "Polar opaline stationery",
    "Peony chalk manuscript", "Abyssal sapphire slate", "Night cypress bookcloth", "Charred amber pottery", "Amber willow linen dawn",
    "Iris pearl loom dawn", "Jasper meadow paper dawn", "Mulberry oak vellum dusk", "Deep harbor storm dusk", "Olive ochre vellum dusk",
    "Porcelain lemon atelier", "Glacier mint porcelain", "Lavender ice archive", "Obsidian teal inkwell", "Midnight aubergine press",
    "Blackened copper archive", "Muted terracotta dawn", "Rainwashed periwinkle dawn", "Sage limestone dawn", "Cobalt velvet dusk", "Madder velvet dusk",
    "Forest bronze dusk", "Magnolia ivory engraver", "Aquamarine frost cartography", "Pear blossom sketchbook", "Indigo obsidian engraver",
    "Black plum enamel ledger", "Midnight kelp ink folio", "Dusty apricot engraving dawn", "Silver lilac ceramic ledger dawn", "Rainwashed eucalyptus folio dawn",
    "Smoked garnet engraving dusk", "Ocean basalt cartography dusk", "Warm juniper manuscript dusk", "Moonmilk marigold typesetter", "Porcelain estuary manuscript" };
Check(sectionReorderRemediations.Length == 50 && sectionReorderRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "fifty section-reorder historical families individually remediated");
Check(themeFamilies.Where(group => group.Key is "Juniper brass bestiary" or "Saffron slate lighthouse").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Juniper brass bestiary" or "Saffron slate lighthouse").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit section-level theme families");
string[] sectionLevelRemediations = { "Lilac sugar drafting paper", "Abyssal peacock typecase", "Black cherry typesetter", "Smoked umber observatory",
    "Ochre sandstone manuscript dawn", "Wisteria graphite manuscript dawn", "Eucalyptus opal manuscript dawn", "Blackberry lacquer manuscript dusk",
    "Petrol granite manuscript dusk", "Olive resin typesetter dusk", "Ivory apricot lithograph", "Glacial river lithograph", "Lilac porcelain lithograph",
    "Abyssal spruce lithograph", "Midnight damson lithograph", "Blackened sienna lithograph", "Apricot clay lithograph dawn",
    "Wisteria ash lithograph dawn", "Celadon shale lithograph dawn", "Mulled rose lithograph dusk", "Ocean slate lithograph dusk",
    "Olive tapestry lithograph dusk", "Apricot milkglass botanical", "Polar blue porcelain", "Pale rosewater studio", "Deep forest enamel",
    "Inkstone cobalt atelier", "Black coffee rosewood", "Mist blue quartz dawn", "Rosewood silk dawn", "Stormy indigo silk dusk",
    "Mulberry copper dusk", "Pine patina dusk", "Buttermilk olive parchment", "Pearl blue stationery", "Peach chalk notebook", "Deep plum inkstone",
    "Abyssal steel archive", "Dark bronze cedar", "Moss silk dawn", "Lavender slate dawn", "Honey paper dawn", "Steel sapphire dusk",
    "Forest velvet dusk", "Garnet suede dusk", "Vanilla oat ledger", "Arctic lilac ledger", "Roasted chestnut ledger", "Golden clay ledger dawn",
    "Periwinkle stone ledger dawn" };
Check(sectionLevelRemediations.Length == 50 && sectionLevelRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "fifty section-level historical families individually remediated");
Check(themeFamilies.Where(group => group.Key is "Copper myrtle chronicle" or "Opaline orchard folio").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Copper myrtle chronicle" or "Opaline orchard folio").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit section-rename theme families");
string[] sectionRenameRemediations = { "Sage linen ledger dawn", "Claret silk ledger dusk", "Ocean ink ledger dusk", "Moss bronze ledger dusk",
    "Cream papyrus studio", "Snow quartz studio", "Deep teal graphite", "Plum velvet ink", "Charred amber oak", "Fawn sandstone dawn",
    "Eucalyptus parchment dawn", "Mulberry velvet dusk", "Slate ocean dusk", "Juniper bronze dusk", "Discovery atelier Lemon porcelain",
    "Discovery atelier Seafoam chalk", "Discovery atelier Silver periwinkle", "Discovery atelier Midnight ocean", "Discovery atelier Black mulberry",
    "Discovery atelier Dark olive lacquer", "Discovery atelier Warm parchment dawn", "Discovery atelier Cloud lilac dawn", "Discovery atelier Mint stone dawn",
    "Discovery atelier Inkberry dusk", "Discovery atelier Glacier graphite dusk", "Discovery atelier Basil velvet dusk", "Lilac sugar drafting paper",
    "Abyssal peacock typecase", "Black cherry typesetter", "Smoked umber observatory", "Ochre sandstone manuscript dawn",
    "Wisteria graphite manuscript dawn", "Eucalyptus opal manuscript dawn", "Blackberry lacquer manuscript dusk", "Petrol granite manuscript dusk",
    "Olive resin typesetter dusk", "Ivory apricot lithograph", "Glacial river lithograph", "Lilac porcelain lithograph", "Abyssal spruce lithograph",
    "Midnight damson lithograph", "Blackened sienna lithograph", "Apricot clay lithograph dawn", "Wisteria ash lithograph dawn",
    "Celadon shale lithograph dawn", "Mulled rose lithograph dusk", "Ocean slate lithograph dusk", "Olive tapestry lithograph dusk",
    "Apricot milkglass botanical", "Polar blue porcelain" };
Check(sectionRenameRemediations.Length == 50 && sectionRenameRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "fifty section-rename historical families cleared or individually refined");
var referencePreferences = WorkspacePreferences.Default with { InstructionSize = 20 };
Check(WorkspacePreferencesWindow.ChangedSections(referencePreferences, referencePreferences).Length == 0 &&
    WorkspacePreferencesWindow.ChangedSections(referencePreferences with { Accent = "#345678" }, referencePreferences)
        .SequenceEqual(new[] { "Theme" }) &&
    WorkspaceTabManager.FilterSummary("", "All tools", "All visibility", null, null, "Toolbar order", 4, 4).Contains("no filters applied", StringComparison.Ordinal) &&
    WorkspaceTabManager.FilterSummary("read", "Active", "Visible", "Study", "Toggle", "Toolbar order", 0, 12).Contains("No matching tools. Clear 5 active filter(s)", StringComparison.Ordinal) &&
    WorkspaceTabManager.FilterSummary("", "All tools", "All visibility", "", null, "Toolbar order", 3, 4).Contains("group ungrouped only", StringComparison.Ordinal),
    "workspace preference changed-section summary and tab filter recovery copy");
string[] currentDoubleTaxRemediations = { "Forest", "Heather silk", "Plum ash", "Muted orchid stone", "Evening lilac", "Orchid vellum",
    "Thistle fog", "Rose ash linen", "Midtone manuscript", "Evening index", "Inkwell fog", "Aged atlas", "Blueprint vellum", "Archivist's parchment",
    "Evening typesetter", "Aged ledger", "Scribe's dusk", "Parchment dust", "Ink-stained vellum", "Archive linen", "Vanilla parchment",
    "Indigo workstation", "Milk tea vellum", "Juniper trail" };
Check(currentDoubleTaxRemediations.Length == 24 && currentDoubleTaxRemediations.All(name => themeFamilies.Single(group => group.Key == name).All(item =>
    item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "current double-tax remediates twenty-four historical families");
string[] warningDoubleTaxThemes = { "Walnut folio lamp", "Heather kiln ledger", "Spruce cipher slate", "Tamarind ribbon press" };
Check(warningDoubleTaxThemes.Length == 4 && warningDoubleTaxThemes.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "warnings double-tax adds four wholly explicit complete theme families");
string[] warningDoubleTaxRemediations = { "Damson twilight glass", "Cloud porcelain index", "Honeydew paper garden", "Rose alabaster folio",
    "Midnight cobalt atlas", "Blackened amber library", "Viridian night vault", "Glacial parchment dawn", "Apricot stone dawn",
    "Wisteria clay dawn", "Deep ocean slate dusk", "Olive charcoal dusk", "Heather smoke glass dusk", "Electric blueprint paper",
    "Saffron botanical plate", "Bubblegum carbon copy", "Phosphor submarine", "Ember forge", "Deep sea sonar", "Pistachio milk dawn",
    "Dusty rose suede dawn", "Concrete newsprint dawn", "Vintage navy dusk", "Tobacco library dusk" };
Check(warningDoubleTaxRemediations.Length == 24 && warningDoubleTaxRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "warnings double-tax remediates twenty-four historical families");
string[] frankensteinBountyThemes = { "Raven ledger", "Frankenstein folio", "Moonlit marginalia", "Copper bookmark", "Stormglass desk", "Juniper typeset",
    "Violet binding", "Saffron index", "Cobalt notebook", "Mossy bookcloth", "Rosewood bookmark", "Porcelain ink", "Brass telescope", "Teal blueprint",
    "Mulberry stationery", "Charcoal vellum", "Amber footnote", "Glacier folio", "Plum annotation", "Fern press", "Carmine atlas", "Slate quill",
    "Honeyed archive", "Indigo colophon", "Seafoam ledger", "Orchid cardfile", "Rusted compass", "Pewter chapter", "Lilac proofsheet", "Pine bookplate",
    "Scarlet ribbon", "Blueglass marginalia" };
Check(frankensteinBountyThemes.Length == 32 && frankensteinBountyThemes.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "thirty-two complete explicit theme families pay tax, owner extras and Frankenstein bounty");
string[] checkpointThemes = { "Muted cornflower", "Atlantic dusk", "Clouded topaz", "Fjord shadow", "Frosted denim", "Cedar smoke", "Muted honey", "Mulberry mist", "Lavender dusk haze", "Rosewood fog", "Dusty lavender", "Rose quartz smoke", "Plum marquetry", "Porcelain lagoon", "Abandoned manuscript" };
Check(checkpointThemes.All(name => themeFamilies.Single(group => group.Key == name).All(item =>
    item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "checkpoint theme families fully authored");
var manuscript = themeFamilies.Single(group => group.Key == "Abandoned manuscript");
Check(manuscript.Select(item => item.Colors.Background).SequenceEqual(new[] { "#F1E6D0", "#FFF9EC", "#231912", "#392B21", "#C5A584", "#E4CAA2", "#5C4534", "#76563B" }) &&
    manuscript.All(item => item.Colors.MinimumTextContrast >= 4.5), "Writer palette order, phase adjustments and contrast");
string[] doubledTaxFamilies = { "Raven inkwell", "Porcelain koi", "Crocus glass", "Cedar terrarium",
    "Blue hour granite", "Glacier linen", "Moss at dusk", "Eucalyptus shadow", "Olive twilight", "Sage stone", "Seafoam slate", "Lichen vellum",
    "Juniper fog", "Pale olive stone", "Ivy ash", "Misted willow", "Fernstone dusk", "Soft moss linen", "Copper dusk", "Ember ash",
    "Spiced cocoa", "Caramel stone", "Dusty peach", "Muted goldenrod", "Russet smoke", "Amber sandstone", "Chestnut haze", "Faded ochre" };
Check(doubledTaxFamilies.All(name => themeFamilies.Single(group => group.Key == name).All(item =>
    item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "doubled tax includes 24 historical and four new complete families");
string[] morningRemediations = { "Fern folio", "Olive grove", "Pear orchard", "Eucalyptus", "Meadow dew", "Bamboo leaf", "Jade porcelain", "Mint courtyard", "Moss stone", "Pistachio linen", "Clover paper", "Tea garden", "Blue hour glass", "Apricot inkstone" };
Check(morningRemediations.All(name => themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "morning batch individual eight-appearance families");
string[] exitRemediations = { "Glacial sapphire", "Pacific foam", "Hydrangea sky", "Steel blue print", "Polar lagoon", "Iris morning", "Sea salt", "Electric denim", "Harbor daylight", "Winter estuary", "Glacial stationery", "Sage conservatory", "Cabinet brass", "Lunar malachite" };
Check(exitRemediations.All(name => themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "exit batch has twelve reviewed families and two independently authored families");
string[] navigationRemediations = { "Oat silk", "Rice paper", "Porcelain desk", "Chalk and linen", "Cerulean coast", "Arctic morning", "Rainwashed slate", "Bluebell paper", "Tidal pool", "Aquamarine atlas", "Cornflower cloud", "Icelandic mist", "Saffron frost", "Obsidian orchid" };
Check(navigationRemediations.All(name => themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "navigation batch has twelve reviewed families and two independently authored families");
string[] documentationRemediations = { "Alabaster", "Frosted glass", "Newsprint", "Quartz", "Chalkboard daylight", "Cotton canvas", "Titanium daylight", "Pumice", "Milk glass", "Fogbound", "Pencil sketch", "Moonstone daylight" };
Check(documentationRemediations.All(name => themeFamilies.Single(group => group.Key == name).All(item => !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "twelve documentation-batch historical families individually complete");
Check(themeFamilies.Where(group => group.Key is "Persimmon linen" or "Moraine ink").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Persimmon linen" or "Moraine ink").All(group => group.Count() == 8 && group.All(item => !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "documentation-batch authored families complete");
string[] remediatedFamilies = { "Moss", "Sepia", "Ember", "Burgundy", "Lavender dusk", "Graphite gold", "Ink", "Pewter", "Carbon mint", "Glacier", "Cobalt", "Storm" };
Check(remediatedFamilies.All(name => themeFamilies.Single(group => group.Key == name).All(item => !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))) &&
    new[] { "Porcelain tide", "Copper quill" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "twelve historical families completed and two separately authored eight-phase families");
string[] secondRemediationFamilies = { "Aurora", "Pine", "Fern", "Sage", "Cedar", "Amber", "Terracotta", "Mulberry", "Amethyst", "Rosewood", "Library lamplight", "Chalkboard" };
Check(secondRemediationFamilies.All(name => themeFamilies.Single(group => group.Key == name).All(item =>
        item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))) &&
    new[] { "Juniper brass", "Pearlescent plum" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "next twelve historical families and two new individually specified eight-phase families");
string[] thirdRemediationFamilies = { "Drafting blueprint", "Ink & parchment", "OLED neutral", "OLED cyan", "OLED amber", "OLED orchid", "Candlelit vellum", "Rainy windows", "OLED rose", "OLED moss", "Fountain pen", "Winter library" };
Check(thirdRemediationFamilies.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))) &&
    new[] { "Saffron porcelain", "Sea glass violet" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "third twelve-family remediation and two new authored families");
string[] returnThemes = { "Quiet graphite", "OLED mulberry", "Moonlit observatory", "Arctic laboratory", "Twilight fjord", "Herbarium", "Silver birch", "Tidal marsh", "Copper atelier", "Saffron hearth", "Orchid archive", "Dusty peony", "Moss and marigold", "Ink and lilac" };
Check(returnThemes.All(name => themeFamilies.Single(group => group.Key == name).All(item =>
    item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "return pass authored and remediated themes");
string[] agendaThemes = { "Humanist folio", "Gothic marginalia", "Roman lecture", "Modernist journal", "Typewriter archive", "OLED icefield", "OLED emerald", "OLED persimmon", "OLED lunar violet", "OLED silver", "Sandalwood folio", "OLED arctic plum", "Honey and lapis", "Wild mint and fig" };
Check(agendaThemes.All(name => themeFamilies.Single(group => group.Key == name).All(item =>
    item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "agenda pass authored and remediated themes");
string[] journalThemes = { "Rainwashed study", "OLED dusk tide", "Rain on copper", "OLED forest dusk", "Linen observatory", "OLED violet glass", "Researcher S01", "Researcher S02", "Researcher S03", "Researcher S04", "Researcher S05", "Researcher S06", "Claret and parchment", "Coastal iris" };
Check(journalThemes.All(name => themeFamilies.Single(group => group.Key == name).All(item =>
    item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "journal pass authored and remediated themes");
string[] sourceThemes = { "Honeyed folio", "Lavender letter", "Rosewater", "Lilac porcelain", "Blush linen", "Orchid daylight", "Dusty mauve", "Periwinkle silk", "Cherry blossom", "Wisteria silk", "Raspberry meringue", "Amethyst dust", "Peony petal", "Violet porcelain", "Mulberry cream", "Pink quartzite", "Hyacinth daylight", "Heather glass", "Lilac ink", "Rosewater ink", "Ivory manuscript", "Oxford reading room", "Botanical journal", "Blue ink notebook", "Sepia archive", "Dawn library", "Mathematics paper", "Field notes", "Letterpress", "Architect's tracing paper", "Marginalia", "Surveyor's atlas", "Caspian reed", "Burnished fig" };
Check(sourceThemes.Length == 34 && sourceThemes.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "thirty-two reviewed historical source families plus two authored families");
string[] queueThemes = { "Sandstone", "Marigold morning", "Cinnamon milk", "Lemon chiffon", "Copper enamel", "Toasted almond", "Papaya frost", "Coral clay", "Golden vellum", "Pumpkin latte", "Amber ceramics", "Biscuit parchment", "Glacier ink", "Blackberry silk" };
Check(queueThemes.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "reading queue pass authored and historically reviewed families");
string[] captureThemes = { "Cypress daylight", "Citrus leaf", "Birch morning", "Watercress", "Orchard vellum", "Willow paper", "Honey parchment", "Apricot cream", "Terracotta plaster", "Vanilla custard", "Caramel paper", "Peach sorbet", "Lupine porcelain", "Juniper ember" };
Check(captureThemes.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "quotation pass authored and reviewed families");
string[] researchThemes = { "Researcher S07", "Researcher S08", "Researcher S09", "Researcher S10", "Researcher S11", "Researcher S12", "Researcher S13", "Researcher S14", "Researcher S15", "Researcher S16", "Researcher S17", "Researcher S18", "Damson and flax", "Tidal spruce" };
Check(researchThemes.All(name => themeFamilies.Single(group => group.Key == name).All(item =>
    item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "research pass authored and remediated themes");
string[] fourthRemediationFamilies = { "OLED cobalt", "OLED copper", "Midnight quill", "Sepia manuscript", "OLED jade", "OLED amethyst", "Scriptorium", "Editorial slate", "OLED terminal", "OLED indigo ink", "Quill and vellum", "OLED heather" };
Check(fourthRemediationFamilies.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))) &&
    new[] { "Rosewater graphite", "Glacial copper" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "fourth twelve-family historical remediation and two new authored families");
string[] correctiveThemes = { "Harbor parchment", "Heather coal", "Glacier vellum", "Mulberry brass", "Blue hour ink", "Copper grove", "Researcher S19", "Researcher Mega Project", "Researcher Appendices", "Porcelain", "Silver studio", "Linen graphite", "Paprika ash", "Kingfisher glass" };
Check(correctiveThemes.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "corrective pass: twelve historical families and two new eight-phase families");
string[] workloadRemediations = { "Orbit midnight", "Maple morning", "Pebble mist", "Rose stationery", "Winter archive",
    "Citrus paper", "Sea salt studio", "Orchard paper", "Amethyst stationery", "Cotton drafting board", "Black tea terminal", "Boreal ink" };
Check(workloadRemediations.Length == 12 && workloadRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "workload pass reviews twelve complete historical theme families");
Check(new[] { "Basalt observatory", "Saffron atelier" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "workload pass adds two complete eight-phase theme families");
string[] minimapRemediations = { "Ultraviolet laboratory", "Cobalt console", "Cinnamon embers", "Soft lead dusk",
    "Aegean haze", "Fern ceramic", "Copper vellum", "Wisteria slate", "Alpine manuscript", "Pear blossom", "Porcelain rose", "Obsidian atlas" };
Check(minimapRemediations.Length == 12 && minimapRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "minimap pass reviews twelve complete historical theme families");
Check(new[] { "Juniper observatory", "Mulberry atelier" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "minimap pass adds two complete eight-phase theme families");
string[] cabinetRemediations = { "Pine needle", "Blackberry ink", "Morning tide", "Apricot vellum", "Lavender chalk", "Iron blue dusk",
    "Cypress shadow", "Smoked amber", "Ivory astrolabe", "Frosted fjord porcelain", "Marigold bookplate", "Basalt ledger" };
Check(cabinetRemediations.Length == 12 && cabinetRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "cabinet pass reviews twelve complete historical theme families");
Check(new[] { "Wisteria conservatory", "Terracotta fernery" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "cabinet pass adds two complete eight-phase theme families");
Check(new[] { "Copper fern workshop", "Indigo oat press" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "wrap-up pass adds two complete eight-phase theme families");
string[] wrapUpRemediations = { "Iris paperstone dawn", "Rainfall harbor dusk", "Green tea slate dusk", "Mulled plum dusk",
    "Milkglass compass", "Citrus fern paper", "Petal ivory stationery", "Nocturnal cartography", "Spruce ink archive",
    "Garnet ink library", "Cobalt mist folio dawn", "Vanilla clay dawn" };
Check(wrapUpRemediations.Length == 12 && wrapUpRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "wrap-up pass reviews twelve complete historical theme families");
Check(new[] { "Sage walnut seminar", "Bluebell clay handbook" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "study-cards pass adds two complete eight-phase theme families");
string[] studyCardsRemediations = { "Orchid mineral dawn", "Fjord slate dusk", "Bramble leaf dusk", "Lemon custard manuscript",
    "Abyssal viridian", "Ultramarine eclipse", "Glazed terracotta dawn", "Amethyst frost dawn", "Deep tidal dusk",
    "Arctic lilac paper", "Graphite aurora", "Deep jade observatory" };
Check(studyCardsRemediations.Length == 12 && studyCardsRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "study-cards pass reviews twelve complete historical theme families");
Check(new[] { "Amber recital notebook", "Peacock notation folio" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "study-tools pass adds two complete eight-phase theme families");
string[] studyToolsRemediations = { "Mulberry fog dusk", "Eucalyptus clay dawn", "Copper rain dusk", "Storm lavender dusk",
    "Lemon ice stationery", "Eucalyptus white porcelain", "Burnt cherry velvet", "Wheatfield parchment dawn",
    "Beryl fog dawn", "Rosewater quartz dawn", "Petrol rain dusk", "Chestnut paper dusk" };
Check(studyToolsRemediations.Length == 12 && studyToolsRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "study-tools pass reviews twelve complete historical theme families");
Check(new[] { "Garnet ferry notebook", "Wren cipher ledger" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "correction-tax pass adds two complete eight-phase theme families");
string[] correctionTaxRemediations = { "Highland cream print", "Ice mint terminal", "Lilac candy wrapper", "Black gold instrument",
    "Glacier navy terminal", "Cobalt evening signal", "Celadon enamel desk", "Solar lemon drafting", "French violet stationery",
    "Crimson laser chamber", "Deep emerald phonograph", "Lapis drafting paper" };
Check(correctionTaxRemediations.Length == 12 && correctionTaxRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "correction-tax pass reviews twelve complete historical theme families");
Check(new[] { "Prism harbor almanac", "Copper ferry notebook" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "second correction-tax pass adds two complete eight-phase theme families");
string[] secondCorrectionRemediations = { "Juniper storm dusk", "Midnight raspberry neon", "Wasabi ceramic dawn", "Terracotta mural dawn",
    "Powder blue lithograph dawn", "Burgundy velvet dusk", "Lichen bronze dusk", "Midnight cobalt console",
    "Coral sandstone dawn", "Aquatic jade dawn", "Graphite tracing dawn", "Royal indigo ink dusk" };
Check(secondCorrectionRemediations.Length == 12 && secondCorrectionRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "second correction-tax pass reviews twelve complete historical theme families");
Check(new[] { "Saffron harbor manual", "Indigo ferry atlas" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "third correction-tax pass adds two complete eight-phase theme families");
string[] thirdCorrectionRemediations = { "Burnt sienna pottery dusk", "Marsh green canvas dusk", "Marzipan coral", "Acid pear print",
    "Violet arcade glass", "Copper foundry night", "Emerald radar", "Dusty lemon wash",
    "Adriatic tile dawn", "Orchid ash dawn", "Rust velvet dusk", "Aegean ink dusk" };
Check(thirdCorrectionRemediations.Length == 12 && thirdCorrectionRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "third correction-tax pass reviews twelve complete historical theme families");
Check(new[] { "Cedar observatory folio", "Mulberry greenhouse journal" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "roadmap pass adds two complete eight-phase theme families");
string[] roadmapRemediations = { "Sage olive dusk", "Chilled rose soda", "Citrine glass sheet", "Sprout green paper",
    "Black orchid radio", "Marine trench", "Sangria cinema", "Peach plaster dawn", "Pale denim dawn", "Jade porcelain dawn",
    "Blackberry wine dusk", "Sepia brass dusk" };
Check(roadmapRemediations.Length == 12 && roadmapRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "roadmap pass reviews twelve complete historical theme families");
Check(new[] { "Cinnamon quay almanac", "Saffron ferry dossier" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "puzzle-studio pass adds two complete eight-phase theme families");
string[] puzzleStudioThemeRemediations = { "Copper leaf plaster dawn", "Hibiscus plaster dawn", "Sage leaf paper dawn",
    "Blueprint enamel dawn", "Sundial bookcloth dusk", "Canary paper dawn", "Pumice paper dawn", "Denim enamel dawn",
    "Cedar leaf enamel dawn", "Tidal chart frost dawn", "Spruce frost dawn", "Rose petal bookcloth dusk" };
Check(puzzleStudioThemeRemediations.Length == 12 && puzzleStudioThemeRemediations.All(name =>
        themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "puzzle-studio pass reviews twelve complete historical theme families");
Check(new[] { "Tidal glasshouse ledger", "Apricot dusk scriptorium" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "planning-review pass adds two complete eight-phase theme families");
string[] planningReviewRemediations = { "Spruce tide dusk", "Icy peach glass", "Lime sorbet sheet", "Ultramarine milk",
    "Deep aubergine radio", "Amber CRT", "Dark ocean teal", "Dusty salmon dawn", "Lavender zinc dawn", "Mint stone dawn",
    "Grape velvet dusk", "Rust brick dusk" };
Check(planningReviewRemediations.Length == 12 && planningReviewRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "planning-review pass reviews twelve complete historical theme families");
Check(new[] { "Cobalt greenhouse index", "Rosewood observatory itinerary" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "progress-details pass adds two complete eight-phase theme families");
string[] progressDetailsRemediations = { "Pine lake dusk", "Pink salt paper", "Lemon ice enamel", "Blue chalk copy",
    "Plum noir screen", "Green phosphor shell", "Peach fog dawn", "Tarnished turquoise dawn", "Raisin ink dusk",
    "Cinnamon clay dusk", "Obsidian jade ledger", "Mint ceramic ledger" };
Check(progressDetailsRemediations.Length == 12 && progressDetailsRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "progress-details pass reviews twelve complete historical theme families");
Check(new[] { "Juniper ferry almanac", "Copper plum archive" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "workspace-settings pass adds two complete eight-phase theme families");
string[] workspaceSettingsRemediations = { "Indigo blacklight", "Bluebell ash dawn", "Fern forest dusk", "Chilled lavender milk",
    "Tangerine cream print", "Spring jade paper", "Black cherry laser", "Midnight gold console", "Pacific midnight glass",
    "Mauve clay dawn", "Golden linen dawn", "Frosted aquamarine dawn" };
Check(workspaceSettingsRemediations.Length == 12 && workspaceSettingsRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "workspace-settings pass reviews twelve complete historical theme families");
Check(new[] { "Harbor lantern ledger", "Cedar ink almanac" }.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "diagnostics pass adds two complete eight-phase theme families");
string[] diagnosticsThemeRemediations = { "Blueberry velvet dusk", "Brick copper dusk", "Cypress shadow dusk", "Apricot soda paper",
    "Spearmint enamel", "Ultraviolet milkglass", "Red laser console", "Sapphire instrument night", "Black forest phosphor",
    "Ochre library dusk", "Obsidian circuit", "Alabaster blueprint" };
Check(diagnosticsThemeRemediations.Length == 12 && diagnosticsThemeRemediations.All(name => themeFamilies.Single(group => group.Key == name).Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "diagnostics pass reviews twelve complete historical theme families");
Check(themeFamilies.Where(group => group.Key is "Balsam lantern chronicle" or "Quince harbor atlas").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Balsam lantern chronicle" or "Quince harbor atlas").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "local-data-safety pass adds two complete eight-phase theme families");
string[] localDataSafetyThemeRemediations = { "Olive bronze manuscript dusk", "Vanilla vellum astronomer", "Frozen aquifer stationery",
    "Pistachio porcelain folio", "Nocturnal petrol typecase", "Black currant observatory", "Blackened walnut engraver",
    "Honeyclay typesetter dawn", "Thistle graphite typesetter dawn", "Celadon limestone typesetter dawn",
    "Mulled berry typesetter dusk", "Tidal basalt typesetter dusk" };
Check(localDataSafetyThemeRemediations.Length == 12 && localDataSafetyThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "local-data-safety pass reviews twelve complete historical theme families");
Check(themeFamilies.Where(group => group.Key is "Linden sailcloth atelier" or "Harbor walnut folio").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Linden sailcloth atelier" or "Harbor walnut folio").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "optional-guidance pass adds two complete eight-phase theme families");
string[] guidanceThemeRemediations = { "Bluebell bookcloth dusk", "Carmine enamel dawn", "Clay tablet plaster dawn",
    "Cobalt ceramic plaster dawn", "Heather enamel dawn", "Horizon plaster dawn", "Lagoon plaster dawn", "Mauve ribbon plaster dawn",
    "Mint sprig plaster dawn", "Moss plaster dawn", "Paprika enamel dawn", "Tracing vellum plaster dawn" };
Check(guidanceThemeRemediations.Length == 12 && guidanceThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "optional-guidance pass reviews twelve complete historical theme families");
Check(themeFamilies.Where(group => group.Key is "Sycamore abacus folio" or "Cardamom sea glass").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Sycamore abacus folio" or "Cardamom sea glass").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "study-compose pass adds two complete eight-phase theme families");
string[] studyComposeThemeRemediations = { "Ambergris enamel dawn", "Turquoise enamel dawn", "Ochre enamel dawn",
    "Wheatfield frost dawn", "Sunbaked tile frost dawn", "Lilac smoke frost dawn", "Petrol glass frost dawn", "Meadow frost dawn",
    "Pollen frost dawn", "Pebble frost dawn", "Terracotta bookcloth dusk", "Orchid glass bookcloth dusk" };
Check(studyComposeThemeRemediations.Length == 12 && studyComposeThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "study-compose pass completes twelve historical theme families");
Check(themeFamilies.Where(group => group.Key is "Quince lantern index" or "Cobalt meadow dossier").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Quince lantern index" or "Cobalt meadow dossier").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "workspace-review pass adds two complete eight-phase theme families");
string[] workspaceReviewThemeRemediations = { "Saffron plaster dawn", "Sapphire enamel dawn", "Chartreuse enamel dawn",
    "Flint enamel dawn", "Mulberry frost dawn", "Index card bookcloth dusk", "Tea chest velvet dusk", "Blue porcelain velvet dusk",
    "Juniper velvet dusk", "Travertine velvet dusk", "Wisteria velvet dusk", "Graphite slate dusk" };
Check(workspaceReviewThemeRemediations.Length == 12 && workspaceReviewThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "workspace-review pass completes twelve historical theme families");
Check(themeFamilies.Where(group => group.Key is "Hazelnut quay ledger" or "Juniper mist portfolio").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Hazelnut quay ledger" or "Juniper mist portfolio").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "notebook-extract pass adds two complete eight-phase theme families");
string[] notebookExtractThemeRemediations = { "Rainwater bookcloth dusk", "Apricot kiln velvet dusk", "Raspberry cordial velvet dusk",
    "Fern frond bookcloth dusk", "Sandstone bookcloth dusk", "Bookcloth velvet dusk", "Indigo glaze velvet dusk", "Lichen velvet dusk",
    "Marigold slate dusk", "Glacier slate dusk", "Rosewood wool dusk", "Limestone slate dusk" };
Check(notebookExtractThemeRemediations.Length == 12 && notebookExtractThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "notebook-extract pass completes twelve historical theme families");
Check(themeFamilies.Where(group => group.Key is "Kestrel paper atlas" or "Mirabelle quay folio").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Kestrel paper atlas" or "Mirabelle quay folio").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "section-export pass adds two complete eight-phase theme families");
string[] sectionExportThemeRemediations = { "Aquamarine bookcloth dusk", "Pistachio bookcloth dusk", "Lemon rind bookcloth dusk", "Verdigris velvet dusk",
    "Goldenrod velvet dusk", "Peach orchard slate dusk", "Sea glass slate dusk", "Olive grove slate dusk", "Citron slate dusk",
    "Honeycomb lacquer dusk", "Copper leaf lacquer dusk", "Hibiscus lacquer dusk", "Mauve ribbon lacquer dusk", "Cobalt ceramic lacquer dusk",
    "Horizon lacquer dusk", "Lagoon lacquer dusk", "Mint sprig lacquer dusk", "Moss lacquer dusk", "Brasswork wool dusk",
    "Salmon stone wool dusk", "Iris petal wool dusk", "Ultramarine wool dusk", "Kingfisher wool dusk", "Jade glaze wool dusk",
    "Malachite wool dusk", "Sage leaf wool dusk", "Canary wool dusk", "Pumice wool dusk", "Archive wool dusk", "Ambergris inkwash dusk",
    "Paprika inkwash dusk", "Carmine inkwash dusk", "Heather inkwash dusk", "Denim inkwash dusk", "Turquoise inkwash dusk", "Ochre inkwash dusk",
    "Flint inkwash dusk", "Wheatfield canvas dusk", "Sunbaked tile canvas dusk", "Lilac smoke canvas dusk", "Aster canvas dusk",
    "Tidal chart canvas dusk", "Petrol glass canvas dusk", "Spruce canvas dusk", "Meadow canvas dusk", "Frosted lemon meringue",
    "Ice opal manuscript", "Moonflower stationery", "Black cherry terminal", "Deep fjord observatory" };
Check(sectionExportThemeRemediations.Length == 50 && sectionExportThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "section-export pass integrates fifty historical theme family remediations");
Check(themeFamilies.Where(group => group.Key is "Briar rose ledger" or "Cedar smoke folio").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Briar rose ledger" or "Cedar smoke folio").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "section-copy pass adds two complete eight-phase theme families");
string[] sectionCopyThemeRemediations = { "Espresso marginalia", "Newsprint frost dawn", "Sundial glass dawn", "Terracotta glass dawn",
    "Newsprint canvas dusk", "Sundial satin dusk", "Terracotta satin dusk", "Midnight copperplate", "Deep plum neon", "Carbon seaweed",
    "Vanilla glacier ceramic", "Pearl daffodil stationery", "Powdered rose cameo", "Lagoon glazed tile dawn", "Olive linen swatch dawn",
    "Rose clay fresco dawn", "Darkroom ruby dusk", "Graphite sonar dusk", "Bronze herbarium dusk", "Basalt fountain pen",
    "Evergreen type case", "Frosted peppermint porcelain", "Champagne index card", "Arctic lavender chalk", "Celadon mosaic dawn",
    "Pressed violet paper dawn", "Antique apricot tile dawn", "Juniper railway dusk", "Damson velvet theatre dusk", "Slate observatory dusk",
    "Obsidian library stamp", "Midnight mulled wine", "Forest enamel terminal", "Clouded sapphire porcelain", "Buttercream folio",
    "Peony silk paper", "Blue hydrangea wash dawn", "Pear orchard linen dawn", "Rose quartz plaster dawn", "Rainy harbour dusk",
    "Mulberry velvet atlas dusk", "Olive bronze chronicle dusk", "Nightshade printing press", "Midnight ocean brass", "Smoked cinnamon ink",
    "White jade sketchbook", "Frosted lilac meringue", "Morning mist porcelain dawn", "Marzipan olive dawn", "Raspberry plaster dawn" };
Check(sectionCopyThemeRemediations.Length == 50 && sectionCopyThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "section-copy pass integrates fifty historical theme family remediations");
Check(themeFamilies.Where(group => group.Key is "Foxglove tide ledger" or "Hazelnut lithograph folio").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Foxglove tide ledger" or "Hazelnut lithograph folio").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "planner pass adds two complete eight-phase theme families");
string[] plannerThemeRemediations = { "Deep teal railway dusk", "Plum leather folio dusk", "Burnished ochre wool dusk", "Blackened titanium desk",
    "Mulled blackberry ink", "Glacier pearl desktop", "Warm vanilla typescript", "Orchid icing paper", "Morning fjord enamel dawn",
    "Tea leaf parchment dawn", "Rosewater ceramic dawn", "Harbour basalt dusk", "Damson brocade dusk", "Antique olive vellum dusk",
    "Black walnut inkstone", "Night orchid lacquer", "Deep spruce enamel", "Silver rain stationery", "Eggnog manuscript", "Pink opal ledger",
    "Seafoam lithograph dawn", "Golden sage linen dawn", "Peach cameo plaster dawn", "Atlantic storm cloth dusk", "Blackcurrant tapestry dusk",
    "Old brass parchment dusk", "Coal blue fountain pen", "Dark cherrywood ledger", "Pine tar sketchbook", "Ice mint notepaper",
    "Vanilla sand ceramic", "Violet pearl folio", "Foggy denim paper dawn", "Celery ceramic dawn", "Blush limestone dawn",
    "Petrol bookbinding dusk", "Crushed plum velvet dusk", "Coal blue observatory", "Black rose inkstone", "Cedar shadow vellum",
    "Glacial mint porcelain", "Butter pastry ledger", "Lavender pearl notebook", "Morning denim frost dawn", "Celadon garden paper dawn",
    "Raspberry milk glass dawn", "Ocean slate atlas dusk", "Damson ribbon press dusk", "Bronze olive folio dusk", "Night tram console" };
Check(plannerThemeRemediations.Length == 50 && plannerThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "planner pass integrates fifty historical theme family remediations");
Check(themeFamilies.Where(group => group.Key is "Heron amber cartography" or "Iris quarry ledger").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Heron amber cartography" or "Iris quarry ledger").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "append-section pass adds two complete eight-phase theme families");
string[] appendSectionThemeRemediations = { "Black raspberry typeset", "Green obsidian folio", "Frosted opal journal", "Vanilla amber manuscript",
    "Rose quartz stationery", "Blue iris porcelain dawn", "Green tea manuscript dawn", "Pink clay ledger dawn", "Deep harbour chart dusk",
    "Mulberry silk ribbon dusk", "Old bronze folio dusk", "CRT phosphor atelier", "Nocturnal violet neon", "Ember foundry",
    "Snowdrop laboratory", "Lemon sorbet studio", "Glacial orchid silk", "Tropical lagoon tile dawn", "Marigold plaster dawn",
    "Thistle watercolor dawn", "Storm petrol glass dusk", "Burnt sienna wool dusk", "Mossstone library dusk", "Midnight oscilloscope",
    "Aubergine ink vault", "Burnished iron furnace", "Porcelain mint laboratory", "Sunlit peach stationery", "Snowberry lavender vellum",
    "Sea glass index dawn", "Golden apricot fresco dawn", "Periwinkle fabric dawn", "Steel rain terminal dusk", "Crimson tapestry dusk",
    "Fern bronze archive dusk", "Lemon porcelain index", "Polar cyan paper", "Orchid chalk atlas", "Abyssal teal glass",
    "Black cherry observatory", "Obsidian ochre workshop", "Glacial jade ledger dawn", "Copper linen folio dawn", "Bluebell ceramic dawn",
    "Deep lagoon ceramic dusk", "Mulberry felt dusk", "Golden lichen dusk", "Pearl olive manuscript", "Icy lilac blueprint", "Shell coral notebook" };
Check(appendSectionThemeRemediations.Length == 50 && appendSectionThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "append-section pass integrates fifty historical theme family remediations");
Check(themeFamilies.Where(group => group.Key is "Larkspur ferry atlas" or "Saffron clay apothecary").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Larkspur ferry atlas" or "Saffron clay apothecary").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "insert-section pass adds two complete eight-phase theme families");
string[] insertSectionThemeRemediations = { "Glowing jade crypt", "Indigo eclipse chamber", "Ember cocoa archive", "Misty pear orchard dawn",
    "Rose quartz canvas dawn", "Arctic slate porcelain dawn", "Smoky amethyst dusk", "Juniper rain dusk", "Toasted amber dusk", "Ivory tea garden",
    "Glacier ivory folio", "Blush porcelain atelier", "Night orchid archive", "Deep petrol observatory", "Cedar charcoal study",
    "Pistachio herbarium dawn", "Dusty mauve parchment dawn", "Harbor mist dawn", "Deep spruce tapestry dusk", "Plum storm velvet dusk",
    "Cinnamon brass dusk", "Buttercream field notes", "Snow mint manuscript", "Pale iris proof sheet", "Blackened azure ink",
    "Dark garnet scriptorium", "Black olive ledger", "Apricot clay tiles dawn", "Lilac silver weave dawn", "Rainwashed celadon dawn",
    "Copper plum shadow dusk", "Midnight fjord slate dusk", "Sage hearth dusk", "Vanilla birch proof", "Alpine cloud stationery",
    "Peony cream folio", "Obsidian iris vault", "Midnight kelp lantern", "Roasted chestnut ink", "Meadow silk proof dawn",
    "Heather paper lantern dawn", "Blue limestone folio dawn", "Forest bookcloth dusk", "Damson velvet ledger dusk", "Copper cedar library dusk",
    "Saffron milk paper", "Seafoam drafting sheet", "Frosted rose glass", "Midnight cobalt furnace", "Black aubergine inkpot" };
Check(insertSectionThemeRemediations.Length == 50 && insertSectionThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "insert-section pass integrates fifty historical theme family remediations");
string[] sectionDuplicateThemeFamilies = { "Celadon apothecary atlas", "Damson loom observatory" };
Check(sectionDuplicateThemeFamilies.Length == 2 && sectionDuplicateThemeFamilies.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "section-duplicate pass adds two complete theme families");
string[] sectionDuplicateThemeRemediations = { "Neutral charcoal", "Midnight blue", "Plum", "Warm charcoal", "Obsidian", "Slate",
    "Deep ocean", "Teal dusk", "Library index", "Proofreader's desk", "Graph paper", "Naturalist's folio", "Field journal cream",
    "Typesetter's cream", "Library card cream", "Graphite mist", "Pewter dusk", "Smoky quartz", "Silver linen", "Clay vellum",
    "Faded newsprint", "Slate ash", "Dove plaster", "Ashen marble", "Weathered limestone", "Flint haze", "Worn chalk", "Harbor fog",
    "Stormglass", "Deep periwinkle haze", "Rainwashed blue", "Glacier smoke", "Dark olive brasswork", "Golden flax cloth dawn",
    "Wisteria fog dawn", "Rainwashed eucalyptus dawn", "Burnt rose leather dusk", "Stormwater steel dusk", "Mossy bronze tiles dusk",
    "Citron silk stationery", "Glacial mint ceramics", "Pink quartz letterpress", "Cobalt ink eclipse", "Black mulberry enamel",
    "Smoked walnut kiln", "Sandy marigold weave dawn", "Lavender pewter mist dawn", "Blue sage enamel dawn", "Mulled cranberry dusk",
    "Rainy harbor steel dusk" };
Check(sectionDuplicateThemeRemediations.Length == 50 && sectionDuplicateThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "section-duplicate pass individually refines fifty historical theme families");
string[] sectionShiftThemeFamilies = { "Lichen harbor gazette", "Foxglove loam gazette" };
Check(sectionShiftThemeFamilies.Length == 2 && sectionShiftThemeFamilies.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "section-shift pass adds two complete theme families");
string[] sectionShiftThemeRemediations = { "Aurora", "Bamboo leaf", "Basalt ledger", "Beryl fog dawn", "Birch morning", "Biscuit parchment",
    "Black cherry laser", "Black currant observatory", "Black fig jam", "Black forest phosphor", "Black gold instrument", "Black orchid radio",
    "Black tea terminal", "Blackberry ink", "Blackberry wine dusk", "Blackened amber library", "Blackened walnut engraver", "Blackwater kelp",
    "Blue chalk copy", "Blue fog notebook dawn", "Blue hour granite", "Blue hour ink", "Blue ink notebook", "Blue linen dawn",
    "Blue porcelain porcelain dawn", "Blue porcelain velvet dusk", "Bluebell ash dawn", "Bluebell bookcloth dusk", "Bluebell paper", "Bluebell porcelain letter",
    "Bluebell vellum dawn", "Blueberry velvet dusk", "Blueprint enamel dawn", "Blueprint inkwash dusk", "Blueprint vellum", "Blush linen",
    "Bookcloth porcelain dawn", "Bookcloth velvet dusk", "Boreal ink", "Botanical journal", "Bramble leaf dusk", "Brasswork paper dawn",
    "Brick copper dusk", "Bubblegum carbon copy", "Burgundy", "Burgundy velvet dusk", "Burnished olive brass", "Burnished walnut dusk",
    "Burnt cherry velvet", "Burnt sienna pottery dusk" };
Check(sectionShiftThemeRemediations.Length == 50 && sectionShiftThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "section-shift pass individually refines fifty historical theme families");
Check(new[] { "Tide glass", "Mulberry kiln", "Maple bindery", "Evening iris", "Fern alcove", "Briar stationery", "Honeycomb press", "Cobalt observatory", "Orchid letterpress", "Fjord lantern", "Saffron arcade", "Wisteria tide" }.All(name => themeFamilies.Single(group => group.Key == name)
    .All(item => item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "quiet workspace palettes retain readable authored appearances");
Check(ThemeVariants.Families.Length == themeFamilies.Length && WorkspacePreferences.Palettes.All(item =>
    ThemeVariants.Find(WorkspacePreferences.ThemeFamilyName(item.Name, item.Category), ThemeVariants.Label(item.Colors)) == item.Colors),
    "each preset round trips through the family selector");
Check(ThemeVariants.Families.All(family => ThemeVariants.Appearances.All(appearance =>
    ThemeVariants.Find(family, appearance) is { } preset && ThemeVariants.Label(preset) == appearance)),
    "every quick selector combination resolves");
Check(ThemeVariants.Find("Unknown family", "Soft daylight") is null && ThemeVariants.Find("Fjord lantern", "Unknown phase") is null,
    "custom colors and unknown variants never select a fallback family");
Check(ThemeVariants.Find("Orchid letterpress", "Deep night") != ThemeVariants.Find("Orchid letterpress", "Soft daylight"),
    "quick switching changes appearance within a family");
Check(DraftLines.Prepare("one  \r\ntwo\t", "Trim line endings") == "one\r\ntwo", "trailing whitespace preview");
Check(DraftLines.Prepare("a\n\n \nb", "Collapse blank runs") == "a\n\nb", "fold blank runs");
Check(DraftLines.Prepare("A\na\nA\n", "Remove duplicate lines") == "A\na\n", "deduplicate case sensitively");
Check(DraftLines.Prepare("8. read\n  4) write", "Renumber list") == "1. read\n  2) write", "preserve indentation and punctuation");
Check(DraftLines.Prepare("- [x] one\n* [ ] two\n  code", "Toggle checklist") == "- [ ] one\n* [x] two\n  code", "toggle checkboxes");
Check(DraftLines.Prepare("Z\r\nA\r\n", "Sort lines A–Z") == "A\r\nZ\r\n", "stable sorted lines");
var sampleTime = new DateTimeOffset(2026, 11, 17, 10, 0, 0, TimeSpan.Zero).ToLocalTime();
var sampleRecord = new FocusSessionRecord(Guid.NewGuid(), "Literature", sampleTime, sampleTime.AddHours(1),
    3600, 600, 1, "pages", 242, 60, 4, 1, "Ended");
var sampleRows = new[] { sampleRecord, sampleRecord with { Id = Guid.NewGuid(), Started = sampleTime.AddDays(7),
    Ended = sampleTime.AddDays(7).AddHours(1), Completed = 84, BreakCount = 2 } };
Check(SessionReview.Describe(sampleRows, 0).Contains("0:50:00"), "daily net time");
Check(SessionReview.Describe(sampleRows, 1).Contains("1:40:00"), "weekday grouping");
Check(SessionReview.Describe(sampleRows, 2).Contains("2 dates"), "task span");
Check(SessionReview.Describe(sampleRows, 3).Contains("84/242") && !SessionReview.Describe(sampleRows, 3).Contains("60/242"),
    "latest cumulative checkpoint only");
Check(SessionReview.Describe(sampleRows, 4).Contains("2+ breaks"), "break frequency buckets");
string[] sectionDeleteThemeFamilies = { "Plumeria quill almanac", "Saffron reed portfolio" };
Check(sectionDeleteThemeFamilies.Length == 2 && sectionDeleteThemeFamilies.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "section-delete pass adds two complete theme families");
string[] sectionDeleteThemeRemediations = { "Buttercream clay dawn", "Canary paper dawn", "Candlelit vellum", "Cantaloupe clay dawn", "Caramel paper", "Caramel stone",
    "Carbon mint", "Carbon sextant", "Carmine enamel dawn", "Cedar", "Cedar leaf enamel dawn", "Cedar leaf inkwash dusk",
    "Cedar moss dusk", "Cedar nocturne", "Cedar smoke", "Celadon enamel desk", "Celadon limestone typesetter dawn", "Celadon mist dawn",
    "Celestial linen dawn", "Cerulean coast", "Chalk and linen", "Chalk opal archive", "Chalkboard", "Chalkboard daylight",
    "Chartreuse enamel dawn", "Chartreuse inkwash dusk", "Cherry blossom", "Cherry blossom paper", "Chestnut haze", "Chestnut paper dusk",
    "Chilled lavender milk", "Chilled rose soda", "Cinnamon clay dusk", "Cinnamon embers", "Cinnamon milk", "Citrine glass sheet",
    "Citron linen dawn", "Citrus fern paper", "Citrus leaf", "Citrus paper", "Claret observatory", "Clay tablet lacquer dusk",
    "Clay tablet plaster dawn", "Cloud porcelain index", "Clouded topaz", "Clover paper", "Cobalt", "Cobalt ceramic plaster dawn",
    "Cobalt console", "Cobalt evening signal" };
Check(sectionDeleteThemeRemediations.Length == 50 && sectionDeleteThemeRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "section-delete pass individually refines fifty historical theme families");
var forestFamily = themeFamilies.Single(group => group.Key == "Forest").ToArray();
Check(forestFamily.Length == 8 && forestFamily.All(palette => palette.Colors.Typography == forestPalette.Typography && palette.Category == "Nature" &&
    palette.Colors.IsValid && !WorkspacePreferences.IsLegacyThemeCompanion(palette.Name)) &&
    forestFamily.Select(palette => palette.Colors.PaletteSubphase).Distinct().Count() == 8,
    "Forest historical family is individually remediated without changing its authored seed identity or typography");
Check(WorkspacePreferences.Palettes.Skip(WorkspacePreferences.AuthoredPaletteCount).All(palette => palette.Colors.MinimumTextContrast >= 4.5), "all generated companions meet six contrast checks");


Check(WorkspacePreferences.Palettes.Take(WorkspacePreferences.AuthoredPaletteCount).Count(palette => palette.Category == "Researcher") == 21 &&
    WorkspacePreferences.Palettes.Count(palette => palette.Category == "Researcher") == 168, "complete Researcher collection across eight appearances");
var lightPalettes = baselinePalettes.Where(palette => palette.Colors.PaletteAppearance == "Light").ToArray();
Check(lightPalettes.Length == 114 && lightPalettes.GroupBy(palette => palette.Category).Count() == 6 &&
    lightPalettes.GroupBy(palette => palette.Category).All(group => group.Count() == 19), "six expanded light collections");
Check(!WorkspacePreferences.Default.UsesLightControls && lightPalettes.All(palette => palette.Colors.IsValid), "default stays dark; light palette contrast");
var customLight = WorkspacePreferences.Default with { Background = "#FFFFFF", Toolbar = "#F2F2F2", Selection = "#DDDDDD", TextColor = "#202020", Accent = "#234567" };
Check(customLight.IsValid && customLight.UsesLightControls && customLight.PaletteName() is null &&
    System.Text.Json.JsonSerializer.Deserialize<WorkspacePreferences>(System.Text.Json.JsonSerializer.Serialize(customLight)) is { UsesLightControls: true }, "custom light colors infer native appearance without extra persisted state");
Check(!(customLight with { Background = "invalid" }).UsesLightControls, "invalid draft color is safe");
Check(baselinePalettes.Count(palette => palette.Colors.PaletteAppearance == "Dark") == 114, "existing dark collection preserved");
var twilightPalettes = baselinePalettes.Where(palette => palette.Colors.PaletteAppearance == "Twilight").ToArray();
Check(twilightPalettes.Length == 72 && twilightPalettes.GroupBy(palette => palette.Category).Count() == 6 &&
    twilightPalettes.GroupBy(palette => palette.Category).All(group => group.Count() == 12 && group.Count(palette => palette.Colors.UsesLightControls) == 6),
    "six twilight families with balanced native control polarities");
Check(twilightPalettes.All(palette => palette.Colors.IsValid && palette.Colors.PaletteBrightness is >= .065 and <= .70),
    "twilight palettes meet luminance and contrast bounds");
Check((customLight with { Background = "#B0B0B0" }).PaletteAppearance == "Twilight" &&
    (WorkspacePreferences.Default with { Background = "#565656" }).PaletteAppearance == "Twilight" &&
    (customLight with { Background = "invalid" }).PaletteAppearance == "Custom", "custom and invalid appearance classification");
Check(System.Text.Json.JsonSerializer.Deserialize<WorkspacePreferences>(System.Text.Json.JsonSerializer.Serialize(twilightPalettes[0].Colors))?.PaletteAppearance == "Twilight",
    "twilight classification survives serialization without a stored mode");
Check(customLight.ComfortPalette(out int offStrength) == customLight && offStrength == 0, "visual comfort off is exact identity");
foreach (var preset in WorkspacePreferences.Palettes)
foreach (string mode in new[] { "Reading tint", "Blue light reduction" })
{
    var request = preset.Colors with { ComfortMode = mode, ComfortStrength = 60 };
    var adjusted = request.ComfortPalette(out int strength);
    Check(adjusted.IsValid && adjusted.UsesLightControls == request.UsesLightControls && strength is >= 0 and <= 60 &&
        request.MatchesPalette(preset.Colors), "comfort projection preserves contrast, polarity and source palette: " + preset.Name + " / " + mode);
}
var comfortPreference = customLight with { ComfortMode = "Blue light reduction", ComfortStrength = 25 };
Check(comfortPreference.ComfortPalette(out int warmStrength).Background != customLight.Background && warmStrength > 0 &&
    System.Text.Json.JsonSerializer.Deserialize<WorkspacePreferences>(System.Text.Json.JsonSerializer.Serialize(comfortPreference)) == comfortPreference,
    "warm filter and preference round trip");
Check(!(customLight with { ComfortStrength = 61 }).IsValid && !(customLight with { ComfortMode = "invalid" }).IsValid &&
    !(customLight with { ComfortTint = "invalid" }).IsValid, "invalid comfort settings rejected");
Check(baselinePalettes.Count(palette => palette.Category == "Study") == 23 &&
    baselinePalettes.Count(palette => palette.Category == "Near black") == 23,
    "complete study and near-black collections");
var researcherFirst = WorkspacePreferences.Palettes.Single(palette => palette.Name == "Researcher S01").Colors;
Check(researcherFirst.Background == "#102933" && researcherFirst.Toolbar == "#0A1E27" && researcherFirst.Selection == "#183B44" && researcherFirst.TextColor == "#F5F1DF" && researcherFirst.Accent == "#79D6CD" && researcherFirst.Separator == "#28555E", "Researcher source role mapping");
Check(WorkspacePreferences.PaletteVisible("Researcher S01", "Researcher", "Researcher", "s01"), "Researcher collection filtering");


// Live duration display shares the same whole-second formatting as recorded history.
Check(FocusHistoryTotals.FormatDuration(TimeSpan.FromTicks(7978932648)) == "0:13:17", "exit review fractional seconds omitted");
Check(FocusHistoryTotals.FormatDuration(TimeSpan.Zero) == "0:00:00", "zero elapsed duration");
Check(FocusHistoryTotals.FormatDuration(TimeSpan.FromTicks(-1)) == "0:00:00", "negative elapsed duration clamped");
Check(FocusHistoryTotals.FormatDuration(TimeSpan.FromHours(25) + TimeSpan.FromMinutes(1) + TimeSpan.FromSeconds(1.999)) == "25:01:01", "live duration does not wrap or round up");
Check(FocusHistoryTotals.FormatDuration(59.999m) == "0:00:59", "fractional seconds cannot round into invalid clock seconds");

// Office startup class selection is independent of native enumeration and never matches unrelated executables.
Check(RunningApplications.OfficeFrameClass("WINWORD.EXE") == "OpusApp", "Word startup frame class");
Check(RunningApplications.OfficeFrameClass("powerpnt.exe") == "PPTFrameClass", "PowerPoint startup frame class");
Check(RunningApplications.OfficeFrameClass("notepad.exe") is null && RunningApplications.OfficeFrameClass("word.exe") is null, "unrelated executables retain ordinary discovery");

Check(RunningApplications.OfficeFrameClass("excel.exe") == "XLMAIN", "Excel workbook frame class");
Check(RunningApplications.OfficeFrameClass("ONENOTE.EXE") is null && RunningApplications.OfficeFrameClass("soffice.exe") is null, "unqualified applications do not acquire Office startup policy");

// Toolbar drag uses the same remove-then-insert arithmetic as checklist rows.
Check(FocusCompanion.TryDropDestination(0, 3, true, 4, out int toolbarLast) && toolbarLast == 3, "toolbar first to last");
Check(FocusCompanion.TryDropDestination(3, 0, false, 4, out int toolbarFirst) && toolbarFirst == 0, "toolbar last to first");
Check(!FocusCompanion.TryDropDestination(1, 2, false, 4, out _) && !FocusCompanion.TryDropDestination(1, 0, true, 4, out _), "toolbar adjacent insertion no-op");

// Retained workspace descriptors are local task state, not history or live HWND identities.
var retainedWorkspaceRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
try
{
    var workspaceStore = new FocusLocalStore(retainedWorkspaceRoot);
    var savedTabs = new RetainedWorkspace(new[] { new RetainedWorkspaceTab("web", "Citation", "https://example.com/", true, "https://example.com/source"), new RetainedWorkspaceTab("configured", "FLVS", "https://example.org/", false) { Hidden = true } }, 0);
    workspaceStore.SaveRetainedWorkspace("Study", savedTabs);
    var loadedTabs = workspaceStore.LoadRetainedWorkspace(" study ");
    Check(loadedTabs is not null && loadedTabs.LastIndex == 0 && loadedTabs.Tabs.SequenceEqual(savedTabs.Tabs), "retained tab order and addresses round trip");
    Check(workspaceStore.LoadRetainedWorkspace("Other") is null && workspaceStore.ReadAll().Records.Length == 0, "retained tabs isolated from tasks and history");
    Check(!RetainedWorkspaceTab.RestorableAddress("file:///private.txt") && !RetainedWorkspaceTab.RestorableAddress("https://user:password@example.com/"), "unsafe retained URL excluded");
    Check(!new RetainedWorkspace(savedTabs.Tabs, 1).IsValid, "closed tab cannot be resume target");
}
finally { if (Directory.Exists(retainedWorkspaceRoot)) Directory.Delete(retainedWorkspaceRoot, true); }

// Native wheel messages preserve signed partial detents and virtual-screen coordinates.
Check(ToolbarScrollMath.HighWord(0xffe20000L) == -30 && ToolbarScrollMath.HighWord(0x001e0000L) == 30, "signed horizontal wheel delta");
Check(ToolbarScrollMath.LowWord(0x0032ff9cL) == -100 && ToolbarScrollMath.HighWord(0x0032ff9cL) == 50, "signed screen coordinates");
Check(ToolbarScrollMath.Distance(30) == 12 && ToolbarScrollMath.Distance(-120) == -48, "partial wheel distance and direction");
Check(ToolbarScrollMath.VerticalDistance(30) == -8 && ToolbarScrollMath.VerticalDistance(-120) == 32 && Math.Abs(ToolbarScrollMath.VerticalDistance(1) + 32.0 / 120) < 0.000001, "proportional vertical touchpad deltas");
Check(ToolbarScrollMath.Offset(4, ToolbarScrollMath.VerticalDistance(30), 100) == 0 && ToolbarScrollMath.Offset(90, ToolbarScrollMath.VerticalDistance(-120), 100) == 100, "vertical scroll bounds");
Check(!FocusDashboardTools.SideBySide(919) && FocusDashboardTools.SideBySide(920) && !FocusDashboardTools.SideBySide(double.NaN), "selector responsive breakpoint");
Check(ToolbarScrollMath.Offset(10, -48, 200) == 0 && ToolbarScrollMath.Offset(190, 48, 200) == 200, "horizontal scroll bounded at edges");
Check(ToolbarScrollMath.Offset(50, ToolbarScrollMath.Distance(15), 200) == 56 && ToolbarScrollMath.Offset(0, 48, 0) == 0, "fractional delta and nonoverflow behavior");

var csvRecord = new FocusSessionRecord(Guid.NewGuid(), "Read, \"quote\"", new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
    new DateTimeOffset(2026, 1, 2, 4, 5, 6, TimeSpan.Zero), 3600, 60, 2, "pages", 5, 3, 4, 2, "Ended session");
string csv = FocusHistoryWindow.Csv(new[] { csvRecord }, csvRecord.Id);
Check(csv.StartsWith("Task,Started,Ended,Outcome,ElapsedSeconds,BreakSeconds,Breaks,Unit,Target,Completed,Steps,CompletedSteps", StringComparison.Ordinal) &&
    csv.Contains("\"Read, \"\"quote\"\"\"", StringComparison.Ordinal) && csv.Contains(",3600,60,2,pages,5,3,4,2", StringComparison.Ordinal) &&
    csv.Split(Environment.NewLine).Length == 2, "history CSV copy escapes task text and keeps invariant numeric fields");

var tabSizing = new RetainedWorkspaceTab("web", "Citation", "https://example.com/", true);
Check(tabSizing.IsValid && tabSizing.Width is null, "automatic tab width default");
Check((tabSizing with { Width = 96 }).IsValid && (tabSizing with { Width = 640 }).IsValid, "valid tab width bounds");
Check(!(tabSizing with { Width = 95 }).IsValid && !(tabSizing with { Width = 641 }).IsValid && !(tabSizing with { Width = double.NaN }).IsValid, "invalid widths rejected");
Check(System.Text.Json.JsonSerializer.Deserialize<RetainedWorkspaceTab>(System.Text.Json.JsonSerializer.Serialize(tabSizing with { Width = 312 }))?.Width == 312, "explicit width round trip");

ShortcutAction[] guidanceActions =
{
    new("commands", "Find workspace actions", "Workspace", "Ctrl+Shift+F2"),
    new("home", "Task home", "Workspace", ""),
    new("find", "Find text", "Editor", "Ctrl+F")
};
string? GuideValidate(Dictionary<string, string> bindings) => bindings.Values.Where(value => value.Length > 0)
    .GroupBy(value => value, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1) ? "Conflict example" : null;
Check(WorkspaceShortcutReference.DetectScope(true) == "Editor" && WorkspaceShortcutReference.DetectScope(false) == "Workspace" &&
    WorkspaceShortcutReference.SavedIssue(null, guidanceActions, GuideValidate) is null &&
    WorkspaceShortcutReference.SavedIssue(new Dictionary<string, string> { ["home"] = "Ctrl+Shift+F2" }, guidanceActions, GuideValidate) is not null &&
    WorkspaceShortcutReference.SavedIssue(new Dictionary<string, string> { ["home"] = "Ctrl+Shift+H" }, guidanceActions, GuideValidate) is null,
    "contextual shortcut scope and saved conflict detection");
var shortcutBindings = new Dictionary<string, string> { ["commands"] = "Ctrl+Shift+F2", ["home"] = "Ctrl+Shift+H", ["find"] = "Ctrl+Shift+E" };
var editorShortcutRows = WorkspaceShortcutReference.Rows(shortcutBindings, guidanceActions, "Editor", "find", false);
var workspaceShortcutRows = WorkspaceShortcutReference.Rows(shortcutBindings, guidanceActions, "Workspace", "home", false);
var conflictBindings = new Dictionary<string, string> { ["commands"] = "Ctrl+Shift+F2", ["home"] = "Ctrl+Shift+F2", ["find"] = "Ctrl+F" };
Check(editorShortcutRows.Single().Name == "Find text" && editorShortcutRows.Single().Chord == "Ctrl+Shift+E" &&
    editorShortcutRows.Single().Source == "Custom" && workspaceShortcutRows.Single().Chord == "Ctrl+Shift+H" &&
    WorkspaceShortcutReference.Rows(shortcutBindings, guidanceActions, "Workspace", "", true).Length == guidanceActions.Length &&
    WorkspaceShortcutReference.Rows(conflictBindings, guidanceActions, "Workspace", "", false).Count(row => row.Conflict.Length > 0) == 2 &&
    WorkspaceShortcutReference.CopyText(workspaceShortcutRows).Contains("Ctrl+Shift+H", StringComparison.Ordinal) &&
    WorkspaceShortcutReference.ReservedNote.Contains("recovery", StringComparison.Ordinal),
    "contextual shortcut rows reflect saved custom bindings, conflicts and search");
var defaultAccessibility = WorkspaceAccessibility.Build(WorkspacePreferences.Default, false, guidanceActions, shortcutBindings);
var highContrastAccessibility = WorkspaceAccessibility.Build(WorkspacePreferences.Default with { UseThemeTypography = true }, true, guidanceActions, shortcutBindings, "Conflict example");
Check(defaultAccessibility.Sections.Length == 6 && defaultAccessibility.Summary.Contains("Contrast:", StringComparison.Ordinal) &&
    defaultAccessibility.Summary.Contains("No global reduced-motion switch", StringComparison.Ordinal) &&
    defaultAccessibility.Summary.Contains("not an accessibility certification", StringComparison.Ordinal) &&
    defaultAccessibility.Summary.Contains("Status announcements: Standard", StringComparison.Ordinal) &&
    defaultAccessibility.Sections.Any(section => section.Target == AccessibilityTarget.ThemeSettings) &&
    highContrastAccessibility.Sections[0].State.Contains("Windows high contrast is active", StringComparison.Ordinal) &&
    highContrastAccessibility.Summary.Contains("Conflict example", StringComparison.Ordinal) &&
    highContrastAccessibility.Sections[1].State.Contains("Theme fonts supply base roles", StringComparison.Ordinal),
    "accessibility overview reports contrast, typography, motion, bindings and honest guidance");
var settingsDependencyDraft = WorkspacePreferences.Default with
{
    AutoFitInstructions = true, UseThemeTypography = true, ComfortMode = "Reading tint",
    PlainNotebookPreview = true, ExtendedShortcuts = true, MaskWindowsKey = true
};
var dependencyRows = WorkspaceSettingsGuidance.Dependencies(settingsDependencyDraft, false);
var highContrastDependencyRows = WorkspaceSettingsGuidance.Dependencies(settingsDependencyDraft, true);
Check(dependencyRows.Length == 8 && dependencyRows.Any(row => row.Area == "Instructions" && row.Detail.Contains("Instruction size is the maximum", StringComparison.OrdinalIgnoreCase) && row.Detail.Contains("Minimum fitted instruction size limits shrinking", StringComparison.Ordinal)) &&
    dependencyRows.Any(row => row.Area == "Visual comfort" && row.Detail.Contains("Reading tint uses", StringComparison.Ordinal)) &&
    highContrastDependencyRows.Any(row => row.Area == "Visual comfort" && row.Detail.Contains("suspended", StringComparison.Ordinal)) &&
    dependencyRows.Any(row => row.Area == "Notebook" && row.Detail.Contains("plain preview hides", StringComparison.Ordinal)) &&
    dependencyRows.Any(row => row.Area == "Compact presentation" && row.Detail.Contains("future sessions", StringComparison.Ordinal) == false && row.Detail.Contains("new sessions", StringComparison.Ordinal)) &&
    dependencyRows.Any(row => row.Area == "Shortcuts" && row.Detail.Contains("fails open", StringComparison.Ordinal)) &&
    dependencyRows.Any(row => row.Area == "Task themes" && row.Detail.Contains("do not change this saved draft", StringComparison.Ordinal)) &&
    dependencyRows.Any(row => row.Area == "Session behavior" && row.Detail.Contains("Status announcements: Standard", StringComparison.Ordinal)),
    "settings dependency indicators explain indirect and scoped effects");

// Accessible status announcements, exact-token undo offers and the local keyboard navigation map are pure policy.
Check(WorkspacePreferences.Default.StatusAnnouncementLevel == "Standard" &&
    !(WorkspacePreferences.Default with { StatusAnnouncementLevel = "Loud" }).IsValid &&
    WorkspaceAnnouncements.Allows("Off", StatusAnnouncementKind.Error) == false &&
    WorkspaceAnnouncements.Allows("Important", StatusAnnouncementKind.Reminder) &&
    !WorkspaceAnnouncements.Allows("Important", StatusAnnouncementKind.SavedState) &&
    WorkspaceAnnouncements.Allows("Standard", StatusAnnouncementKind.Undo) &&
    !WorkspaceAnnouncements.Allows("Standard", StatusAnnouncementKind.Navigation) &&
    WorkspaceAnnouncements.Allows("All", StatusAnnouncementKind.Navigation), "announcement verbosity choices and preference validation");
Check(WorkspaceAnnouncements.Concise(" Saved\r\n  locally \t now. ") == "Saved locally now." &&
    WorkspaceAnnouncements.Concise(new string('a', 300)).Length == WorkspaceAnnouncements.MaximumTextLength &&
    WorkspaceAnnouncements.Concise(new string('a', 300)).EndsWith('…') && WorkspaceAnnouncements.Concise("  ") == "", "concise announcement sanitization");
var announcementPolicy = new StatusAnnouncementPolicy();
var firstAnnouncement = announcementPolicy.Evaluate(StatusAnnouncementKind.SavedState, "Saved\r\n locally.", 1000);
Check(firstAnnouncement.Announce && firstAnnouncement.Text == "Saved locally." && firstAnnouncement.Reason == "allowed", "standard announcements include save feedback");
Check(!announcementPolicy.Evaluate(StatusAnnouncementKind.SavedState, "Saved locally.", 2500).Announce, "identical announcement coalesces inside the repeat window");
Check(announcementPolicy.Evaluate(StatusAnnouncementKind.SavedState, "Saved locally.", 3000).Announce, "identical announcement repeats after the window");
Check(!announcementPolicy.Evaluate(StatusAnnouncementKind.Navigation, "Focused footer actions.", 5000).Announce, "standard verbosity omits navigation announcements");
announcementPolicy.Level = "All";
Check(announcementPolicy.Evaluate(StatusAnnouncementKind.Navigation, "Focused footer actions.", 5000).Announce, "all verbosity includes navigation announcements");
announcementPolicy.Level = "Important";
announcementPolicy.ResetCoalescing();
Check(!announcementPolicy.Evaluate(StatusAnnouncementKind.PuzzleFeedback, "Correct.", 6000).Announce &&
    announcementPolicy.Evaluate(StatusAnnouncementKind.Error, "Local save failed.", 6000).Announce &&
    announcementPolicy.Evaluate(StatusAnnouncementKind.Reminder, "Break reminder is ready.", 6001).Announce, "important verbosity limits announcements to errors and reminders");
announcementPolicy.Level = "Off";
Check(!announcementPolicy.Evaluate(StatusAnnouncementKind.Error, "Local save failed.", 9000).Announce, "off verbosity disables announcements");
announcementPolicy.Level = "Invalid";
Check(announcementPolicy.Level == "Standard" && !announcementPolicy.Evaluate(StatusAnnouncementKind.Navigation, "", 9000).Announce, "unknown verbosity falls back and empty text is ignored");
var undoController = new UndoNoticeController();
var firstUndo = undoController.Offer("checklist step completion", "Checklist step completed.", "Undo checklist step");
Check(undoController.IsActive(firstUndo.Token) && undoController.Active == firstUndo && firstUndo.Display == "Checklist step completed.", "undo offer exposes exact token and concise detail");
var secondUndo = undoController.Offer("quick progress change", "Progress changed to 3/5 pages.", "Undo progress change");
Check(secondUndo.Token > firstUndo.Token && undoController.Consume(firstUndo.Token) is null && undoController.IsActive(secondUndo.Token), "replaced undo offer rejects stale token");
Check(undoController.Consume(secondUndo.Token) == secondUndo && undoController.Active is null && !undoController.IsActive(secondUndo.Token), "undo offer consumes exactly once");
undoController.Offer("checklist step completion", "Checklist step completed.", "Undo");
undoController.Clear();
Check(undoController.Active is null, "undo offer can be dismissed");
var navigationBindings = new Dictionary<string, string> { ["focus-toolbar"] = "Ctrl+Shift+F8", ["focus-notebook"] = "" };
var communicationMap = WorkspaceNavigationMap.Build(false, "resource", navigationBindings);
Check(communicationMap.Regions.Length == 4 && communicationMap.Regions[0].Shortcut == "Ctrl+Shift+F8" &&
    communicationMap.Regions[1].Shortcut == "Ctrl+Shift+F4" && communicationMap.Regions[1].Current &&
    communicationMap.Regions[2].Shortcut == "Unbound" && !communicationMap.Regions[2].Available &&
    communicationMap.Regions[3].Shortcut == "Ctrl+Shift+F6" &&
    WorkspaceNavigationMap.DetectFocusedRegion(false, true, false, false) == "resource" &&
    WorkspaceNavigationMap.DetectFocusedRegion(true, true, false, true) == "footer" &&
    WorkspaceNavigationMap.DetectFocusedRegion(false, false, false, false) is null, "keyboard navigation map reports regions, saved shortcuts and focus");
Check(communicationMap.Summary.Contains("Fixed recovery: Ctrl+Shift+F12", StringComparison.Ordinal) &&
    communicationMap.Summary.Contains("Unavailable in the current layout", StringComparison.Ordinal) &&
    communicationMap.PolicyNote.Contains("foreign applications", StringComparison.Ordinal) &&
    communicationMap.PolicyNote.Contains("embedded web content", StringComparison.Ordinal) &&
    communicationMap.PolicyNote.Contains("Windows recovery shortcuts", StringComparison.Ordinal) &&
    communicationMap.PolicyNote.Contains("Emergency exit remains fixed", StringComparison.Ordinal), "keyboard map preserves local input, recovery and availability guidance");
string[] navigationActionIds = { "focus-toolbar", "focus-resource", "focus-notebook", "focus-footer", "navigation-map" };
Check(navigationActionIds.All(id => WorkspaceKeybindings.Actions.Any(action => action.Id == id && action.Scope == "Workspace" && action.Default.Length > 0)) &&
    WorkspaceKeybindings.Actions.Where(action => navigationActionIds.Contains(action.Id)).Select(action => action.Default).Distinct().Count() == 5,
    "five local focus-region and map shortcuts are registered");

// Parking triage keeps original text and task identity while storing only explicit groups and source links.
string triageSource = "- [ ] Later: Check references" + Environment.NewLine +
    "- [ ] Later: Ask about lab" + Environment.NewLine + Environment.NewLine +
    "- [ ] Later: Read chapter";
var triageItems = ParkingTriage.Parse(triageSource);
Check(triageItems.Length == 3 && triageItems[0].Text == "- [ ] Later: Check references" &&
    triageItems.All(item => !item.IsCategorized), "parking triage parses saved items without changing text");
var categorizedItems = triageItems.Select((item, index) => ParkingTriage.SetCategory(item, index == 0 ? "Idea" :
    index == 1 ? "follow-up" : "unknown")).ToArray();
Check(categorizedItems[1].Category == "Follow-up" && !categorizedItems[2].IsCategorized &&
    triageItems[0].Category.Length == 0, "parking category normalization is explicit and immutable");
string triageSaved = ParkingTriage.Serialize(categorizedItems);
var reparsedItems = ParkingTriage.Parse(triageSaved);
Check(reparsedItems.Select(item => item.Text).SequenceEqual(triageItems.Select(item => item.Text)) &&
    reparsedItems.Select(item => item.Category).SequenceEqual(new[] { "Idea", "Follow-up", "" }) &&
    triageSaved.Contains("<!-- triage:Idea -->", StringComparison.Ordinal) &&
    triageSaved.Contains("<!-- triage:Follow-up -->", StringComparison.Ordinal),
    "parking categories round trip through hidden markers and retain original text");
Check(ParkingTriage.Filter(reparsedItems, "references", "All items").Length == 1 &&
    ParkingTriage.Filter(reparsedItems, "lab", "Follow-up").Length == 1 &&
    ParkingTriage.Filter(reparsedItems, "", "Unsorted").Single().Text.Contains("chapter", StringComparison.Ordinal) &&
    ParkingTriage.Filter(reparsedItems, "", "Distraction").Length == 0 &&
    ParkingTriage.Filter(reparsedItems, "", "unknown").Length == 0, "parking search and group filter");
var groupedItems = ParkingTriage.Group(reparsedItems.Concat(new[]
    { ParkingTriage.SetCategory(triageItems[0] with { Id = "extra" }, "Future task") }));
Check(groupedItems.Select(group => group.Category).SequenceEqual(new[] { "Idea", "Follow-up", "Future task", "Unsorted" }) &&
    groupedItems.Single(group => group.Category == "Unsorted").Items.Length == 1, "parking grouping order and unsorted handling");
string promotedBlock = ParkingTriage.PromotionBlock("Study", triageItems[0]);
Check(promotedBlock.StartsWith("- [ ] Later: Check references", StringComparison.Ordinal) &&
    promotedBlock.Contains("promoted from task \"Study\"", StringComparison.Ordinal) &&
    promotedBlock.Contains("<!-- triage:Future task -->", StringComparison.Ordinal), "promotion retains text with a clear source link");
string destinationParked = "- [ ] Later: Existing note";
string onceParked = ParkingTriage.AppendPromotion(destinationParked, "Study", triageItems[1], out bool firstAdded);
string twiceParked = ParkingTriage.AppendPromotion(onceParked, "Study", triageItems[1], out bool secondAdded);
Check(firstAdded && !secondAdded && onceParked.StartsWith(destinationParked, StringComparison.Ordinal) && onceParked == twiceParked,
    "promotion appends once and retains existing destination text");
string longPromoted = ParkingTriage.PromotionBlock("Study", new ParkingItem("multi", "First line" + Environment.NewLine + "  continuation", ""));
Check(longPromoted.Contains("First line (promoted from task \"Study\")", StringComparison.Ordinal) &&
    longPromoted.Contains("  continuation", StringComparison.Ordinal) && ParkingTriage.Parse(longPromoted).Length == 1 &&
    ParkingTriage.Parse("- [ ] Later:" + Environment.NewLine + Environment.NewLine + "  first line" + Environment.NewLine +
        "  - nested").Length == 1, "multiline promotion and blank-separated continuation stay in one item");
Check(TaskHandoff.TryResolveDestination("Study", "Review", new[] { "Study", "Review" }, out string resolvedTask, out _) &&
    resolvedTask == "Review" &&
    !TaskHandoff.TryResolveDestination("Study", "study", new[] { "Study", "Review" }, out _, out string sameTaskError) &&
    sameTaskError.Contains("different task", StringComparison.Ordinal) &&
    !TaskHandoff.TryResolveDestination("Study", "Other", new[] { "Study" }, out _, out _) &&
    !TaskHandoff.TryCopyParkedItems("", "Study", Array.Empty<ParkingItem>(), out _, out _, out _),
    "handoff destination and selection validation");
Check(TaskHandoff.TryCopyParkedItems("", "Study", new[] { triageItems[0] }, out string handoffParked, out int handoffCopied, out _) &&
    handoffCopied == 1 && handoffParked.Contains("promoted from task \"Study\"", StringComparison.Ordinal) &&
    !TaskHandoff.TryCopyParkedItems(handoffParked, "Study", new[] { triageItems[0] }, out _, out _, out string duplicateError) &&
    duplicateError.Contains("already present", StringComparison.Ordinal), "handoff copy adds source link and skips duplicates");

// Retrospective summaries use only accepted checkpoints and explicit text; they never measure activity or attention.
var wrapUpProgress = new FocusProgress("pages", 10, 4, "Check citations", 0) { MinimumTarget = 3 };
var wrapUpCompanion = FocusCompanion.Empty with
{
    Steps = new[] { new FocusStep("Read notes", true), new FocusStep("Draft outline", false) },
    Parked = triageSaved, Notebook = "Work notes", Intention = "Finish the draft",
    DefinitionOfDone = "One clear section"
};
var retrospective = SessionRetrospectives.Create("Study", wrapUpProgress, wrapUpCompanion, " Noise ", " Start earlier ");
string retrospectiveText = retrospective.Compose();
Check(retrospectiveText.Contains("Session retrospective · Study", StringComparison.Ordinal) &&
    retrospectiveText.Contains("Recorded progress: 4/10 pages · 6 remaining", StringComparison.Ordinal) &&
    retrospectiveText.Contains("Minimum viable progress: 3 pages · reached", StringComparison.Ordinal) &&
    retrospectiveText.Contains("Checklist: 1/2 completed", StringComparison.Ordinal) &&
    retrospectiveText.Contains("Next action: Check citations", StringComparison.Ordinal) &&
    retrospectiveText.Contains("Intention: Finish the draft", StringComparison.Ordinal) &&
    retrospectiveText.Contains("Stopping point: One clear section", StringComparison.Ordinal) &&
    retrospectiveText.Contains("Notes saved: 1 notebook page(s), 3 parked item(s)", StringComparison.Ordinal) &&
    retrospectiveText.Contains("Obstacles or friction:" + Environment.NewLine + "Noise", StringComparison.Ordinal) &&
    retrospectiveText.Contains("Reflection:" + Environment.NewLine + "Start earlier", StringComparison.Ordinal) &&
    retrospectiveText.Contains("no activity or attention tracking was performed", StringComparison.Ordinal) &&
    !retrospectiveText.Contains("elapsed", StringComparison.OrdinalIgnoreCase),
    "retrospective composes accepted progress, notes, obstacles and reflection without tracking claims");
string handoffSummary = TaskHandoff.BuildTransitionSummary("Study", wrapUpProgress, wrapUpCompanion);
Check(handoffSummary.Contains("Task handoff · Study", StringComparison.Ordinal) &&
    handoffSummary.Contains("3 parked item(s)", StringComparison.Ordinal) &&
    handoffSummary.Contains("Nothing starts automatically", StringComparison.Ordinal) &&
    !handoffSummary.Contains("elapsed", StringComparison.OrdinalIgnoreCase), "handoff summary names explicit choices without activity claims");

// Optional flashcard decks preserve explicit sources, schedule only from user ratings and never extract notes.
var cardToday = new DateOnly(2026, 12, 17);
var manualCard = StudyCards.Create(Guid.NewGuid(), " Study ", " What is 2+2? ", " 4 ", "math; recall, Math ,,", "", "", "", cardToday, out string manualCardError)
    ?? throw new InvalidOperationException("manual card should be valid");
Check(manualCard.IsValid && manualCard.Deck == "Study" && manualCard.Front == "What is 2+2?" && manualCard.Back == "4" &&
    manualCard.Tags.SequenceEqual(new[] { "math", "recall" }) && !manualCard.HasSource && manualCard.Stage == 0 &&
    manualCard.NextReview == cardToday && manualCard.LastDifficulty.Length == 0 && manualCardError.Length == 0 &&
    manualCard.ListLabel.Contains("next 2026-12-17", StringComparison.Ordinal),
    "manual flashcard validation trims content, normalizes tags and starts due today");
Check(StudyCards.Create(Guid.Empty, "Deck", "Front", "Back", "", "", "", "", cardToday, out string emptyIdError) is null &&
    emptyIdError.Contains("identity", StringComparison.Ordinal) &&
    StudyCards.Create(Guid.NewGuid(), " ", "Front", "Back", "", "", "", "", cardToday, out string blankDeckError) is null &&
    blankDeckError.Contains("deck", StringComparison.Ordinal) &&
    StudyCards.Create(Guid.NewGuid(), "Deck", " ", "Back", "", "", "", "", cardToday, out _) is null &&
    StudyCards.Create(Guid.NewGuid(), "Deck", "Front", "\n", "", "", "", "", cardToday, out _) is null,
    "flashcard creation rejects missing identity, deck, question and answer");
var capturePageId = Guid.Empty;
const string captureExcerpt = "  Term: entropy.\nSecond line stays exact. ";
var capturedCard = StudyCards.Capture(Guid.NewGuid(), "Exam", "Define entropy", "Measure of disorder", "terms",
    capturePageId, "Lecture <1> & notes", captureExcerpt, cardToday, out string captureError)
    ?? throw new InvalidOperationException("captured card should be valid");
Check(capturedCard.IsValid && capturedCard.HasSource && capturedCard.SourcePageKey == StudyCards.SourceKey(capturePageId) &&
    capturedCard.SourceTitle == "Lecture <1> & notes" && capturedCard.SourceExcerpt == captureExcerpt &&
    capturedCard.SourceExcerpt == "  Term: entropy.\nSecond line stays exact. " && captureError.Length == 0 &&
    StudyCards.Capture(Guid.NewGuid(), "Exam", "Front", "Back", "", capturePageId, "Notes", " \n ", cardToday, out string noSelectionError) is null &&
    noSelectionError.Contains("Select text", StringComparison.Ordinal) &&
    StudyCards.Create(Guid.NewGuid(), "Deck", "Front", "Back", "", "not-a-guid", "Title", "Excerpt", cardToday, out _) is null &&
    StudyCards.Create(Guid.NewGuid(), "Deck", "Front", "Back", "", "00000000-0000-0000-0000-000000000000", "Title", "", cardToday, out _) is null,
    "selection capture preserves exact notebook excerpt and validates source references");
Check(StudyCards.Capture(Guid.NewGuid(), "Exam", "Front", "Back", "", capturePageId, "", captureExcerpt, cardToday, out string missingTitleError) is null &&
    !StudyCards.ValidDifficultyName("") && !StudyCards.ValidDifficultyName("Numeric") &&
    !(capturedCard with { Tags = new[] { "term", "TERM" } }).IsValid &&
    !(capturedCard with { SourceExcerpt = "" }).IsValid && missingTitleError.Contains("title", StringComparison.Ordinal),
    "source validation rejects missing title and inconsistent or duplicate tags");
var goodRatedCaptured = StudyCards.Rate(capturedCard, RecallDifficulty.Good, cardToday, out string goodRatingError)
    ?? throw new InvalidOperationException("good rating should be valid");
Check(goodRatedCaptured.Stage == 1 && goodRatedCaptured.NextReview == cardToday.AddDays(3) &&
    goodRatedCaptured.LastReviewedOn == cardToday && goodRatedCaptured.LastDifficulty == "Good" &&
    goodRatedCaptured.SourceExcerpt == captureExcerpt && goodRatingError.Length == 0 &&
    goodRatedCaptured.ScheduleLabel.Contains("Last rating Good on 2026-12-17", StringComparison.Ordinal) &&
    goodRatedCaptured.ScheduleLabel.Contains("next review 2026-12-20", StringComparison.Ordinal),
    "Good rating raises stage and schedules the matching local review date");
var editedCaptured = StudyCards.Edit(goodRatedCaptured, "Exam", "Updated front", "Updated back", "new, Terms", out string editError)
    ?? throw new InvalidOperationException("edit should be valid");
Check(editedCaptured.IsValid && editedCaptured.Front == "Updated front" && editedCaptured.Back == "Updated back" &&
    editedCaptured.Tags.SequenceEqual(new[] { "new", "Terms" }) && editedCaptured.SourcePageKey == capturedCard.SourcePageKey &&
    editedCaptured.SourceTitle == capturedCard.SourceTitle && editedCaptured.SourceExcerpt == captureExcerpt &&
    editedCaptured.Stage == goodRatedCaptured.Stage && editedCaptured.NextReview == goodRatedCaptured.NextReview &&
    editedCaptured.LastDifficulty == "Good" && editError.Length == 0 &&
    StudyCards.Edit(goodRatedCaptured, "", "Front", "Back", "", out _) is null,
    "editing card text and tags preserves source reference and review schedule");
var againRated = StudyCards.Rate(goodRatedCaptured, RecallDifficulty.Again, cardToday, out _)
    ?? throw new InvalidOperationException("Again rating should be valid");
var hardRated = StudyCards.Rate(goodRatedCaptured, RecallDifficulty.Hard, cardToday, out _)
    ?? throw new InvalidOperationException("Hard rating should be valid");
var easyRated = StudyCards.Rate(goodRatedCaptured, RecallDifficulty.Easy, cardToday, out _)
    ?? throw new InvalidOperationException("Easy rating should be valid");
Check(againRated.Stage == 0 && againRated.NextReview == cardToday.AddDays(1) && againRated.LastDifficulty == "Again" &&
    hardRated.Stage == 0 && hardRated.NextReview == cardToday.AddDays(1) && hardRated.LastDifficulty == "Hard" &&
    easyRated.Stage == 3 && easyRated.NextReview == cardToday.AddDays(14) && easyRated.LastDifficulty == "Easy",
    "Again resets, Hard floors at stage zero and Easy raises two stages");
var topStageCard = capturedCard with { Stage = 5, NextReview = cardToday, LastReviewedOn = cardToday, LastDifficulty = "Easy" };
var cappedGood = StudyCards.Rate(topStageCard, RecallDifficulty.Good, cardToday, out _) ?? throw new InvalidOperationException();
var cappedEasy = StudyCards.Rate(topStageCard, RecallDifficulty.Easy, cardToday, out _) ?? throw new InvalidOperationException();
var loweredHard = StudyCards.Rate(topStageCard, RecallDifficulty.Hard, cardToday, out _) ?? throw new InvalidOperationException();
Check(cappedGood.Stage == 5 && cappedGood.NextReview == cardToday.AddDays(60) &&
    cappedEasy.Stage == 5 && cappedEasy.NextReview == cardToday.AddDays(60) &&
    loweredHard.Stage == 4 && loweredHard.NextReview == cardToday.AddDays(30) &&
    StudyCards.Rate(capturedCard, (RecallDifficulty)99, cardToday, out string badRatingError) is null &&
    badRatingError.Contains("Again", StringComparison.Ordinal),
    "review stages cap safely and reject undefined difficulty values");
var postponedOne = StudyCards.Postpone(goodRatedCaptured, 1, cardToday, out string postponeError) ?? throw new InvalidOperationException();
var postponedThree = StudyCards.Postpone(goodRatedCaptured, 3, cardToday, out _) ?? throw new InvalidOperationException();
var postponedSeven = StudyCards.Postpone(goodRatedCaptured, 7, cardToday, out _) ?? throw new InvalidOperationException();
Check(postponedOne.NextReview == cardToday.AddDays(1) && postponedThree.NextReview == cardToday.AddDays(3) &&
    postponedSeven.NextReview == cardToday.AddDays(7) && postponedThree.Stage == goodRatedCaptured.Stage &&
    postponedThree.LastDifficulty == "Good" && postponeError.Length == 0 &&
    StudyCards.Postpone(goodRatedCaptured, 2, cardToday, out string badPostponeError) is null &&
    badPostponeError.Contains("1, 3 or 7", StringComparison.Ordinal),
    "postpone moves the review from today by 1, 3 or 7 days without changing stage");
var resetCaptured = StudyCards.ResetSchedule(goodRatedCaptured, cardToday, out string resetError) ?? throw new InvalidOperationException();
Check(resetCaptured.Stage == 0 && resetCaptured.NextReview == cardToday && resetCaptured.LastReviewedOn is null &&
    resetCaptured.LastDifficulty.Length == 0 && resetCaptured.SourceExcerpt == captureExcerpt &&
    resetCaptured.Tags.SequenceEqual(goodRatedCaptured.Tags) && resetError.Length == 0,
    "schedule reset clears rating history and preserves card text, tags and source");
var filterBiology = StudyCards.Create(Guid.NewGuid(), "Biology", "Cell organelle", "Mitochondria", "exam, cells; Exam", "", "", "", cardToday, out _)
    ?? throw new InvalidOperationException();
var filterHistory = StudyCards.Create(Guid.NewGuid(), "History", "Treaty year", "1919", "exam", "", "", "", cardToday, out _)
    ?? throw new InvalidOperationException();
var mixedDeck = new[] { filterHistory, capturedCard, filterBiology };
Check(StudyCards.Decks(mixedDeck).SequenceEqual(new[] { "Biology", "Exam", "History" }) &&
    StudyCards.Tags(mixedDeck).SequenceEqual(new[] { "cells", "exam", "terms" }) &&
    StudyCards.Filter(mixedDeck, "biology", "", "").Length == 1 &&
    StudyCards.Filter(mixedDeck, "", "EXAM", "").Length == 2 &&
    StudyCards.Filter(mixedDeck, "", "", "lecture entropy").Length == 1 &&
    StudyCards.Filter(mixedDeck, "", "", "lecture second").Length == 1 &&
    StudyCards.Filter(mixedDeck, "", "", "missing").Length == 0 &&
    StudyCards.Filter(mixedDeck, "Unknown", "", "").Length == 0 &&
    StudyCards.Filter(mixedDeck, "", "unknown", "").Length == 0,
    "deck, tag and literal search filters preserve order and reject unknown filters");
var dueCard = capturedCard with { NextReview = cardToday.AddDays(-1) };
var futureCard = manualCard with { Id = Guid.NewGuid(), NextReview = cardToday.AddDays(4) };
var mixedSchedule = new[] { futureCard, dueCard, manualCard };
var dueQueue = StudyCards.DueQueue(mixedSchedule, cardToday);
Check(StudyCards.IsDue(dueCard, cardToday) && StudyCards.IsDue(manualCard, cardToday) && !StudyCards.IsDue(futureCard, cardToday) &&
    dueQueue.Length == 2 && dueQueue[0].Id == dueCard.Id && dueQueue[1].Id == manualCard.Id &&
    StudyCards.Summary(mixedSchedule, cardToday).Contains("3 card(s)", StringComparison.Ordinal) &&
    StudyCards.Summary(mixedSchedule, cardToday).Contains("2 due on or before 2026-12-17", StringComparison.Ordinal) &&
    StudyCards.Summary(mixedSchedule, cardToday).Contains("earliest due 2026-12-16", StringComparison.Ordinal) &&
    StudyCards.Summary(new[] { futureCard }, cardToday).Contains("next review 2026-12-21", StringComparison.Ordinal) &&
    StudyCards.Summary(Array.Empty<Flashcard>(), cardToday) == "No cards saved.",
    "due queue orders dates and summary shows due count and next review date");

Flashcard[] exportCards = { editedCaptured, filterBiology };
Check(FlashcardExport.TrySerialize(exportCards, out string exportedJson, out string serialError) &&
    serialError.Length == 0 && exportedJson.Contains("Updated front", StringComparison.Ordinal) &&
    exportedJson.Contains("Term: entropy.", StringComparison.Ordinal),
    "flashcard export writes versioned local JSON with source text");
var parsedCards = FlashcardExport.Parse(exportedJson, out string parseError) ?? throw new InvalidOperationException("export should parse");
Check(parsedCards.Length == 2 && parsedCards[0].SourcePageKey == editedCaptured.SourcePageKey &&
    parsedCards[0].SourceTitle == editedCaptured.SourceTitle && parsedCards[0].SourceExcerpt == captureExcerpt &&
    parsedCards[0].Stage == editedCaptured.Stage && parsedCards[0].NextReview == editedCaptured.NextReview &&
    parsedCards[0].LastDifficulty == "Good" && parsedCards[0].Tags.SequenceEqual(editedCaptured.Tags) &&
    StudyCards.SameCard(parsedCards[0], editedCaptured) && parseError.Length == 0 &&
    !FlashcardExport.TrySerialize(Array.Empty<Flashcard>(), out _, out string emptyExportError) &&
    emptyExportError.Contains("no cards", StringComparison.OrdinalIgnoreCase),
    "flashcard import round trips content, source, tags and schedule");
Check(FlashcardExport.Parse("{ not json", out string malformedError) is null &&
    malformedError.Contains("Could not read", StringComparison.Ordinal) &&
    FlashcardExport.Parse("{\"Version\":2,\"Cards\":[]}", out string versionError) is null &&
    versionError.Contains("Unsupported", StringComparison.Ordinal) &&
    FlashcardExport.Parse("{\"Version\":1,\"Cards\":[]}", out _) is null &&
    FlashcardExport.Parse(System.Text.Json.JsonSerializer.Serialize(new FlashcardFile(1, new[] { manualCard, manualCard })), out _) is null &&
    FlashcardExport.Parse(System.Text.Json.JsonSerializer.Serialize(new FlashcardFile(1, new[] { manualCard with { Front = " " } })), out _) is null &&
    FlashcardExport.Parse("", out _) is null,
    "flashcard import rejects malformed, wrong-version, duplicate and invalid cards");
var replacementId = Guid.NewGuid();
var mergedCards = FlashcardExport.Merge(new[] { manualCard }, new[] { manualCard, filterBiology }, out int importedCount,
    out string mergeError, () => replacementId) ?? throw new InvalidOperationException("import merge should succeed");
Check(importedCount == 2 && mergedCards.Length == 3 && mergedCards[0].Id == manualCard.Id &&
    mergedCards[1].Id == replacementId && mergedCards[1].Front == manualCard.Front &&
    mergedCards[1].Back == manualCard.Back && mergedCards[2].Id == filterBiology.Id && mergeError.Length == 0 &&
    FlashcardExport.Merge(new[] { manualCard }, new[] { manualCard with { Front = "x" } }, out _,
        out string collisionError, () => manualCard.Id) is null && collisionError.Contains("fresh identity", StringComparison.Ordinal),
    "import merge preserves existing cards and renews colliding identities without changing content");

var notePageOne = new NotebookPage(capturePageId, "Lecture notes", "Entropy always increases.\nSecond line.");
var notePageTwo = new NotebookPage(Guid.NewGuid(), "Unselected notes", "Private note not selected.");
var reviewItems = StudyReviewQueue.Build(new[] { manualCard, dueCard, futureCard }, true, "", cardToday,
    new[] { notePageOne, notePageTwo }, new[] { notePageOne.Id }, new[] { "  Why does entropy increase?  ", "  ", "" });
Check(reviewItems.Length == 4 && reviewItems.Select(item => item.Kind).SequenceEqual(new[]
        { StudyReviewItemKind.Card, StudyReviewItemKind.Card, StudyReviewItemKind.Note, StudyReviewItemKind.Question }) &&
    reviewItems[0].Prompt == dueCard.Front && reviewItems[0].Answer == dueCard.Back &&
    reviewItems[0].Detail.Contains("source: Lecture <1> & notes", StringComparison.Ordinal) &&
    reviewItems[1].Prompt == manualCard.Front && !reviewItems[2].CanReveal && reviewItems[2].Title == "Lecture notes" &&
    reviewItems[2].Prompt == "Entropy always increases.\nSecond line." && reviewItems[2].Detail.Contains("read-only", StringComparison.Ordinal) &&
    reviewItems[3].Prompt == "Why does entropy increase?" && reviewItems[3].Answer.Length == 0 &&
    reviewItems.All(item => item.Kind != StudyReviewItemKind.Note || item.Title != "Unselected notes"),
    "review queue includes only explicitly selected cards, notes and nonblank temporary questions");
var allDeckReview = StudyReviewQueue.Build(new[] { manualCard, dueCard, futureCard }, false, "Exam", cardToday,
    Array.Empty<NotebookPage>(), Array.Empty<Guid>(), Array.Empty<string>());
Check(allDeckReview.Length == 1 && allDeckReview[0].Kind == StudyReviewItemKind.Card &&
    allDeckReview[0].Prompt == dueCard.Front &&
    StudyReviewQueue.Build(null, true, "", cardToday, null, null, null).Length == 0,
    "review queue respects deck scope and handles empty sources");

var reviewSession = StudyReviewSession.Create(reviewItems);
Check(reviewSession.Current?.Prompt == dueCard.Front && reviewSession.PositionLabel == "Item 1 of 4" &&
    !reviewSession.AnswerShown && reviewSession.CanReveal,
    "review session starts at the first card with its answer hidden");
var revealedSession = reviewSession.Reveal();
Check(revealedSession.AnswerShown && !revealedSession.CanReveal && revealedSession.Current?.Answer == dueCard.Back,
    "review reveal exposes only the current answer");
var nextSession = revealedSession.Next();
Check(nextSession.Index == 1 && !nextSession.AnswerShown && nextSession.PositionLabel == "Item 2 of 4",
    "review navigation hides the prior answer and advances one item");
var pausedSession = nextSession.TogglePause();
Check(pausedSession.Paused && !pausedSession.CanReveal && ReferenceEquals(pausedSession.Next(), pausedSession) &&
    ReferenceEquals(pausedSession.Previous(), pausedSession) && ReferenceEquals(pausedSession.Reveal(), pausedSession) &&
    pausedSession.PositionLabel.Contains("paused", StringComparison.Ordinal),
    "review pause blocks navigation and reveal without losing position");
var resumedSession = pausedSession.TogglePause();
Check(!resumedSession.Paused && resumedSession.Index == 1 && !resumedSession.AnswerShown,
    "review resume returns to the same item with its answer hidden");
var firstSession = resumedSession.Previous();
var endSession = reviewSession.Next().Next().Next();
Check(firstSession.Index == 0 && firstSession.Previous().Index == 0 && endSession.Index == 3 &&
    endSession.Next().Index == 3 && endSession.PositionLabel == "Item 4 of 4",
    "review keyboard bounds never wrap at the first or last item");
var noteSession = reviewSession.Next().Next();
Check(noteSession.Current?.Kind == StudyReviewItemKind.Note && !noteSession.CanReveal &&
    ReferenceEquals(noteSession.Reveal(), noteSession) && noteSession.Current?.Prompt == notePageOne.Text,
    "review notes stay read-only and have no reveal control");
var emptyReviewSession = StudyReviewSession.Create(Array.Empty<StudyReviewItem>());
Check(emptyReviewSession.Current is null && emptyReviewSession.PositionLabel == "No review items" &&
    ReferenceEquals(emptyReviewSession.Next(), emptyReviewSession) &&
    ReferenceEquals(emptyReviewSession.Previous(), emptyReviewSession) &&
    ReferenceEquals(emptyReviewSession.Reveal(), emptyReviewSession) &&
    ReferenceEquals(emptyReviewSession.TogglePause(), emptyReviewSession),
    "empty review session is safe for every keyboard action");

// Cloze exercises hide exact selected spans, preserve punctuation and keep editable alternatives.
const string clozePassage = "Entropy always increases in an isolated system.\n  Cells store energy.";
int increasesStart = clozePassage.IndexOf("increases", StringComparison.Ordinal);
var clozeBlankOne = new ClozeBlank(0, 7, new[] { "Thermal disorder" });
var clozeBlankTwo = new ClozeBlank(increasesStart, 9, Array.Empty<string>());
ClozeExercise? clozeDraft = new(Guid.NewGuid(), "Entropy draft", clozePassage, "", "", Array.Empty<ClozeBlank>(), "");
var clozeAdded = ClozeExercises.ToggleSelection(clozeDraft, 0, 7, out string clozeError) ?? throw new InvalidOperationException();
var clozeDuplicateToggle = ClozeExercises.ToggleSelection(clozeAdded, 0, 7, out _) ?? throw new InvalidOperationException();
var clozeOverlap = ClozeExercises.ToggleSelection(clozeAdded, 2, 8, out string overlapError);
var clozeWhitespace = ClozeExercises.ToggleSelection(clozeAdded, 7, 1, out string whitespaceError);
Check(clozeAdded.Blanks.Length == 1 && clozeAdded.Blanks[0].Start == 0 && clozeAdded.Blanks[0].Length == 7 &&
    clozeDuplicateToggle.Blanks.Length == 0 && clozeOverlap is null && overlapError.Contains("overlaps", StringComparison.Ordinal) &&
    clozeWhitespace is null && whitespaceError.Contains("nonblank", StringComparison.Ordinal) && clozeError.Length == 0,
    "cloze selection toggles exact spans and rejects overlap or whitespace");
var clozeManual = ClozeExercises.Create(Guid.NewGuid(), " Entropy cloze ", clozePassage, "", "",
    new[] { clozeBlankOne, clozeBlankTwo }, " Study note ", out string clozeCreateError)
    ?? throw new InvalidOperationException("cloze exercise should be valid");
Check(clozeManual.IsValid && clozeManual.Title == "Entropy cloze" && !clozeManual.HasSource &&
    clozeManual.SourceText == clozePassage && clozeManual.Blanks.Length == 2 && clozeManual.Notes == " Study note " &&
    clozeCreateError.Length == 0 &&
    ClozeExercises.Render(clozeManual).Contains("[Blank 1] always [Blank 2] in an isolated system.", StringComparison.Ordinal) &&
    ClozeExercises.Render(clozeManual, true) == clozePassage &&
    ClozeExercises.Render(clozeManual, false, new HashSet<int> { 0 }).Contains("Entropy always [Blank 2] in an isolated system.", StringComparison.Ordinal) &&
    ClozeExercises.AnswerKey(clozeManual).Contains("Blank 1: Entropy · also accepts: Thermal disorder", StringComparison.Ordinal),
    "cloze creation masks selected spans while revealing exact punctuation and answers");
var clozeWithAlternatives = ClozeExercises.SetAlternatives(clozeManual, 1, "rises\n Increases \nrises", out string clozeAltError)
    ?? throw new InvalidOperationException();
Check(clozeWithAlternatives.Blanks[1].Alternatives.SequenceEqual(new[] { "rises", "Increases" }) &&
    clozeAltError.Length == 0 && ClozeExercises.SetAlternatives(clozeManual, 9, "x", out _) is null &&
    clozeWithAlternatives.IsValid, "cloze editable alternatives normalize duplicates without touching source");
Check(ClozeExercises.Check(clozeManual, 0, " entropy ") == StudyAnswerState.Correct &&
    ClozeExercises.Check(clozeManual, 0, "Thermal disorder") == StudyAnswerState.Correct &&
    ClozeExercises.Check(clozeManual, 0, "Entropy!") == StudyAnswerState.Incorrect &&
    ClozeExercises.Check(clozeManual, 1, "   ") == StudyAnswerState.Unanswered &&
    ClozeExercises.Check(clozeManual, 1, "INCREASES") == StudyAnswerState.Correct &&
    ClozeExercises.CheckAll(clozeManual, new[] { "wrong" }).SequenceEqual(new[] { StudyAnswerState.Incorrect, StudyAnswerState.Unanswered }) &&
    ClozeExercises.StateLabel(StudyAnswerState.Unanswered) == "Unanswered",
    "cloze answer checking preserves punctuation and distinguishes unanswered and incorrect");
var clozeCaptured = ClozeExercises.Create(Guid.NewGuid(), "Captured cloze", clozePassage,
    ClozeExercises.SourceKey(Guid.Empty), "Lecture <1> notes", new[] { clozeBlankOne }, "", out string clozeCaptureError)
    ?? throw new InvalidOperationException();
Check(clozeCaptured.HasSource && clozeCaptured.SourcePageKey == "00000000-0000-0000-0000-000000000000" &&
    clozeCaptured.SourceTitle == "Lecture <1> notes" && clozeCaptured.SourceText == clozePassage && clozeCaptureError.Length == 0 &&
    ClozeExercises.Create(Guid.NewGuid(), "Bad", clozePassage, "", "Orphan title", new[] { clozeBlankOne }, "", out _) is null &&
    ClozeExercises.Create(Guid.NewGuid(), "Bad", clozePassage, "not-a-guid", "Title", new[] { clozeBlankOne }, "", out _) is null &&
    ClozeExercises.Create(Guid.NewGuid(), "Bad", clozePassage, "", "", Array.Empty<ClozeBlank>(), "", out _) is null &&
    ClozeExercises.Create(Guid.NewGuid(), "Bad", clozePassage, "", "",
        new[] { clozeBlankOne, new ClozeBlank(5, 4, Array.Empty<string>()) }, "", out _) is null &&
    ClozeExercises.SameDeck(new[] { clozeManual }, new[] { clozeManual }) &&
    !ClozeExercises.SameDeck(new[] { clozeManual }, new[] { clozeWithAlternatives }) &&
    !StudyTools.ValidClozeDeck(new[] { clozeManual, clozeManual }),
    "cloze source validation preserves page identity and rejects invalid or duplicate exercises");
var clozeRoundTrip = System.Text.Json.JsonSerializer.Deserialize<ClozeExercise[]>(
    System.Text.Json.JsonSerializer.Serialize(new[] { clozeManual })) ?? Array.Empty<ClozeExercise>();
Check(clozeRoundTrip.Length == 1 && ClozeExercises.SameExercise(clozeRoundTrip[0], clozeManual) &&
    StudyTools.ValidClozeDeck(clozeRoundTrip), "cloze exercises round trip through local JSON shape");

// Vocabulary notebook keeps exact context and citations separate from the spelling dictionary.
StringBuilder vocabularySource = new();
vocabularySource.Append("First line\n  Entropy is a measure of disorder. More text\nLast");
string vocabularyText = vocabularySource.ToString();
int wordStart = vocabularyText.IndexOf("Entropy", StringComparison.Ordinal);
int multiStart = vocabularyText.IndexOf("line", StringComparison.Ordinal);
int multiEnd = vocabularyText.IndexOf("Last", StringComparison.Ordinal) + 4;
string multiSelected = vocabularyText.Substring(multiStart, multiEnd - multiStart);
Check(VocabularyNotebook.SuggestWord("  Entropy ") == "Entropy" && VocabularyNotebook.SuggestWord("a phrase") == "" &&
    VocabularyNotebook.ContextExcerpt(vocabularyText, wordStart, 7) == "  Entropy is a measure of disorder. More text" &&
    VocabularyNotebook.ContextExcerpt(vocabularyText, multiStart, multiEnd - multiStart) == multiSelected &&
    VocabularyNotebook.ContextExcerpt(vocabularyText, 999, 4) == "",
    "vocabulary capture suggests single words and preserves exact line or multiline context");
var vocabularyManual = VocabularyNotebook.CreateManual(Guid.NewGuid(), "  Entropy ", " Measure of disorder. ", "Context sentence.", "New", out string vocabularyError)
    ?? throw new InvalidOperationException("manual vocabulary entry should be valid");
Check(vocabularyManual.IsValid && vocabularyManual.Word == "Entropy" && vocabularyManual.Meaning == "Measure of disorder." &&
    vocabularyManual.SourceKind == "Manual" && vocabularyManual.SourcePageKey.Length == 0 &&
    vocabularyManual.SourceTitle.Length == 0 && vocabularyManual.ReviewStatus == "New" && vocabularyError.Length == 0 &&
    VocabularyNotebook.CreateManual(Guid.NewGuid(), "Word", "", "Excerpt", "New", out string noMeaningError) is null &&
    noMeaningError.Contains("meaning", StringComparison.Ordinal) &&
    VocabularyNotebook.CreateManual(Guid.NewGuid(), "Word", "Meaning", " ", "New", out _) is null &&
    VocabularyNotebook.CreateManual(Guid.NewGuid(), "Word", "Meaning", "Excerpt", "Mastered", out _) is null,
    "manual vocabulary entries require a word, confirmed meaning, excerpt and valid status");
var vocabularyNotebookEntry = VocabularyNotebook.CaptureNotebook(Guid.NewGuid(), "Entropy", "Measure of disorder",
    Guid.Empty, "Lecture notes", "  Entropy is a measure of disorder. More text", "Learning", out string notebookCaptureError)
    ?? throw new InvalidOperationException();
var vocabularyEdited = VocabularyNotebook.Edit(vocabularyNotebookEntry, "Entropy", "Amount of disorder", "Changed excerpt", "Reviewing", out string vocabularyEditError)
    ?? throw new InvalidOperationException();
Check(vocabularyNotebookEntry.SourceKind == "Notebook" && vocabularyNotebookEntry.SourcePageKey == VocabularyNotebook.SourceKey(Guid.Empty) &&
    vocabularyNotebookEntry.SourceTitle == "Lecture notes" && vocabularyNotebookEntry.ContextExcerpt == "  Entropy is a measure of disorder. More text" &&
    notebookCaptureError.Length == 0 && vocabularyEdited.IsValid && vocabularyEdited.Meaning == "Amount of disorder" &&
    vocabularyEdited.ReviewStatus == "Reviewing" && vocabularyEdited.ContextExcerpt == vocabularyNotebookEntry.ContextExcerpt &&
    vocabularyEdited.SourceTitle == vocabularyNotebookEntry.SourceTitle && vocabularyEditError.Length == 0,
    "vocabulary notebook capture and edit preserve exact citation and excerpt");
var vocabularyWebsite = VocabularyNotebook.CaptureWebsite(Guid.NewGuid(), "Entropy", "Measure of disorder",
    "Reading notes", "https://example.org/notes", "Selected page excerpt.", "New", out string websiteCaptureError)
    ?? throw new InvalidOperationException();
var vocabularyManualEdited = VocabularyNotebook.Edit(vocabularyManual, "Entropy", "Measure of disorder", "Updated manual context", "Known", out _)
    ?? throw new InvalidOperationException();
Check(vocabularyWebsite.SourceKind == "Website" && vocabularyWebsite.SourceLocator == "https://example.org/notes" &&
    vocabularyWebsite.SourcePageKey.Length == 0 && vocabularyWebsite.ContextExcerpt == "Selected page excerpt." &&
    websiteCaptureError.Length == 0 && vocabularyManualEdited.ContextExcerpt == "Updated manual context" &&
    vocabularyManualEdited.ReviewStatus == "Known" &&
    VocabularyNotebook.CaptureWebsite(Guid.NewGuid(), "Word", "Meaning", "Title", "ftp://example.org/file", "Excerpt", "New", out _) is null &&
    VocabularyNotebook.CaptureWebsite(Guid.NewGuid(), "Word", "Meaning", "Title", "not a url", "Excerpt", "New", out _) is null &&
    VocabularyNotebook.CaptureWebsite(Guid.NewGuid(), "Word", "Meaning", "", "https://example.org", "Excerpt", "New", out _) is null,
    "website vocabulary capture requires verified address and title while manual context stays editable");
var vocabularyStatusUpdated = VocabularyNotebook.SetStatus(vocabularyManual, "Reviewing", out string statusEditError) ?? throw new InvalidOperationException();
Check(vocabularyStatusUpdated.ReviewStatus == "Reviewing" && vocabularyStatusUpdated.Word == vocabularyManual.Word &&
    vocabularyStatusUpdated.Meaning == vocabularyManual.Meaning && statusEditError.Length == 0 &&
    VocabularyNotebook.SetStatus(vocabularyManual, "mastered", out _) is null &&
    VocabularyNotebook.Filter(new[] { vocabularyManual, vocabularyNotebookEntry, vocabularyWebsite }, "measure disorder", "Learning").Length == 1 &&
    VocabularyNotebook.Filter(new[] { vocabularyManual, vocabularyNotebookEntry, vocabularyWebsite }, "example.org", "").Length == 1 &&
    VocabularyNotebook.Filter(new[] { vocabularyManual, vocabularyNotebookEntry, vocabularyWebsite }, "", "All").Length == 3 &&
    VocabularyNotebook.Summary(new[] { vocabularyManual, vocabularyNotebookEntry }) == "2 word(s) · 1 new · 1 learning · 0 reviewing · 0 known" &&
    VocabularyNotebook.SameEntry(vocabularyManual, vocabularyManual) && !VocabularyNotebook.SameEntry(vocabularyManual, vocabularyManualEdited) &&
    !StudyTools.ValidVocabularyDeck(new[] { vocabularyManual, vocabularyManual }),
    "vocabulary status, filters, summary and uniqueness remain explicit");
var vocabularyRoundTrip = System.Text.Json.JsonSerializer.Deserialize<VocabularyEntry[]>(
    System.Text.Json.JsonSerializer.Serialize(new[] { vocabularyNotebookEntry, vocabularyWebsite })) ?? Array.Empty<VocabularyEntry>();
Check(vocabularyRoundTrip.Length == 2 && VocabularyNotebook.SameEntry(vocabularyRoundTrip[0], vocabularyNotebookEntry) &&
    VocabularyNotebook.SameEntry(vocabularyRoundTrip[1], vocabularyWebsite) &&
    StudyTools.ValidVocabularyDeck(vocabularyRoundTrip), "vocabulary entries round trip through local JSON shape");

// Practice tests keep editable answer keys separate, group feedback by section and distinguish unanswered from incorrect.
var algebraCorrect = PracticeTests.CreateQuestion(Guid.NewGuid(), " Algebra ", " Solve x + 3 = 7. ", "4\n5\n6", " Subtract 3 from both sides. ", out string questionError)
    ?? throw new InvalidOperationException("practice question should be valid");
var algebraWrong = PracticeTests.CreateQuestion(Guid.NewGuid(), "Algebra", " Which number is even? ", "3\n8", " 8 is divisible by two. ", out _)
    ?? throw new InvalidOperationException();
var geometryQuestion = PracticeTests.CreateQuestion(Guid.NewGuid(), "", " How many sides does a triangle have? ", "3\n4\n5", " A triangle has three sides. ", out _)
    ?? throw new InvalidOperationException();
Check(algebraCorrect.IsValid && algebraCorrect.Section == "Algebra" && algebraCorrect.Prompt == "Solve x + 3 = 7." &&
    algebraCorrect.Options.SequenceEqual(new[] { "4", "5", "6" }) && algebraCorrect.Explanation == "Subtract 3 from both sides." &&
    geometryQuestion.Section == "General" && algebraCorrect.ListLabel == "Algebra · Solve x + 3 = 7." && questionError.Length == 0 &&
    PracticeTests.CreateQuestion(Guid.NewGuid(), "S", "Prompt", "Same\nsame", "Explanation", out string duplicateOptionsError) is null &&
    duplicateOptionsError.Contains("distinct", StringComparison.Ordinal) &&
    PracticeTests.CreateQuestion(Guid.NewGuid(), "S", "Prompt", "Only one", "Explanation", out _) is null &&
    PracticeTests.CreateQuestion(Guid.NewGuid(), "S", "Prompt", "A\nB", "", out _) is null,
    "practice questions validate manual alternatives and explanation without choosing a key");
var algebraKey = new PracticeAnswerKey(algebraCorrect.Id, 0);
var wrongKey = new PracticeAnswerKey(algebraWrong.Id, 1);
var geometryKey = new PracticeAnswerKey(geometryQuestion.Id, 0);
var practiceTest = PracticeTests.CreateTest(Guid.NewGuid(), " Midterm ", new[] { algebraCorrect, algebraWrong, geometryQuestion },
    new[] { algebraKey, wrongKey, geometryKey }, out string testError)
    ?? throw new InvalidOperationException("practice test should be valid");
var rekeyedTest = PracticeTests.SetAnswerKey(practiceTest, algebraCorrect.Id, 2, out string rekeyError) ?? throw new InvalidOperationException();
Check(practiceTest.IsValid && practiceTest.Title == "Midterm" && practiceTest.Questions.Length == 3 &&
    practiceTest.AnswerKeys.Length == 3 && testError.Length == 0 && rekeyedTest.AnswerKeys.Length == 3 &&
    PracticeTests.CorrectIndex(rekeyedTest, algebraCorrect.Id) == 2 && PracticeTests.CorrectIndex(practiceTest, algebraCorrect.Id) == 0 &&
    rekeyedTest.Questions[0].Prompt == algebraCorrect.Prompt && rekeyError.Length == 0 &&
    PracticeTests.SetAnswerKey(practiceTest, algebraCorrect.Id, 9, out _) is null &&
    PracticeTests.CreateTest(Guid.NewGuid(), "Bad", new[] { algebraCorrect, algebraWrong }, new[] { algebraKey }, out _) is null &&
    !StudyTools.ValidPracticeTests(new[] { practiceTest, practiceTest }),
    "practice test answer keys stay separately editable and validated");
var unansweredReview = PracticeTests.Evaluate(practiceTest, Array.Empty<PracticeResponse>(), out string evaluateError)
    ?? throw new InvalidOperationException();
Check(unansweredReview.Questions.All(item => item.State == StudyAnswerState.Unanswered) &&
    unansweredReview.Sections.Length == 2 && unansweredReview.Sections[0].Section == "Algebra" &&
    unansweredReview.Sections[0].Total == 2 && unansweredReview.Sections[0].Unanswered == 2 &&
    unansweredReview.Sections[1].Section == "General" && unansweredReview.Sections[1].Unanswered == 1 &&
    evaluateError.Length == 0, "untimed review marks omitted answers as unanswered and groups sections");
var reviewResult = PracticeTests.Evaluate(rekeyedTest,
    new[] { new PracticeResponse(algebraCorrect.Id, 2), new PracticeResponse(algebraWrong.Id, 0) }, out string reviewError)
    ?? throw new InvalidOperationException();
Check(reviewResult.Questions.Length == 3 && reviewResult.Questions[0].State == StudyAnswerState.Correct &&
    reviewResult.Questions[0].SelectedOption == "6" && reviewResult.Questions[0].CorrectOption == "6" &&
    reviewResult.Questions[1].State == StudyAnswerState.Incorrect && reviewResult.Questions[1].SelectedOption == "3" &&
    reviewResult.Questions[1].CorrectOption == "8" && reviewResult.Questions[1].Explanation == "8 is divisible by two." &&
    reviewResult.Questions[2].State == StudyAnswerState.Unanswered && reviewResult.Questions[2].SelectedIndex is null &&
    reviewResult.Sections[0].Correct == 1 && reviewResult.Sections[0].Incorrect == 1 && reviewResult.Sections[0].Unanswered == 0 &&
    reviewResult.Sections[1].Unanswered == 1 && reviewResult.Sections[1].Correct == 0 && reviewError.Length == 0 &&
    PracticeTests.SectionSummary(reviewResult.Sections[0]) == "Algebra: 1 correct · 1 incorrect · 0 unanswered · 2 total",
    "practice review distinguishes correct, incorrect and unanswered with section totals and explanations");
Check(PracticeTests.Evaluate(practiceTest, new[] { new PracticeResponse(Guid.NewGuid(), 0) }, out string unknownResponseError) is null &&
    unknownResponseError.Contains("outside", StringComparison.Ordinal) &&
    PracticeTests.Evaluate(practiceTest, new[] { new PracticeResponse(algebraCorrect.Id, 99) }, out _) is null &&
    PracticeTests.Evaluate(practiceTest, new[] { new PracticeResponse(algebraCorrect.Id, 0), new PracticeResponse(algebraCorrect.Id, 1) }, out _) is null,
    "practice review rejects unknown, out-of-range and duplicate responses");
var practiceRoundTrip = System.Text.Json.JsonSerializer.Deserialize<PracticeTest[]>(
    System.Text.Json.JsonSerializer.Serialize(new[] { rekeyedTest })) ?? Array.Empty<PracticeTest>();
Check(practiceRoundTrip.Length == 1 && PracticeTests.SameTest(practiceRoundTrip[0], rekeyedTest) &&
    StudyTools.ValidPracticeTests(practiceRoundTrip) && PracticeTests.SameDeck(new[] { rekeyedTest }, practiceRoundTrip) &&
    !PracticeTests.SameDeck(new[] { rekeyedTest }, new[] { practiceTest }) &&
    StudyTools.ValidWebsiteAddress("https://example.org/path") && !StudyTools.ValidWebsiteAddress("mailto:user@example.org") &&
    StudyTools.NormalizeTextLines(" A \r\n\n B \nA").SequenceEqual(new[] { "A", "B", "A" }),
    "practice tests round trip through local JSON shape and shared validation helpers");

// Research synthesis keeps explicit passages, separate claim/analysis fields, reversible question statuses and citation associations.
var researchPageOne = new NotebookPage(Guid.NewGuid(), "Research page",
    "# Methods\r\nAlpha beta gamma.\r\n\r\n## Results\r\nAlpha beta gamma.\r\nOther text.");
var researchPageTwo = new NotebookPage(Guid.Empty, "Raw notes", "# Intro\nQuantum note.");
var researchPages = new[] { researchPageOne, researchPageTwo };
Check(ResearchPassages.Slug(" Methods & More ") == "methods-more" && ResearchPassages.Slug("C#") == "c" &&
    ResearchPassages.InferAnchor(researchPageOne.Text, researchPageOne.Text.IndexOf("Alpha", StringComparison.Ordinal)) == "methods" &&
    ResearchPassages.InferAnchor(researchPageOne.Text, researchPageOne.Text.LastIndexOf("Alpha", StringComparison.Ordinal)) == "results" &&
    ResearchPassages.InferAnchor("No headings\nText.", 4) == "", "passage slugs and nearest preceding heading anchors");
var researchLink = ResearchPassages.CreateLink(researchPageOne.Id, "Results", "Alpha beta gamma.", out string researchLinkError)
    ?? throw new InvalidOperationException("passage link should be valid");
var researchLocated = ResearchPassages.Locate(researchLink, researchPages);
var headingOnlyLink = ResearchPassages.CreateLink(researchPageOne.Id, "## Results", "", out _) ?? throw new InvalidOperationException();
var headingOnlyLocated = ResearchPassages.Locate(headingOnlyLink, researchPages);
var missingHeadingLink = new ResearchPassageLink(researchPageOne.Id, "missing-heading", "Other text.");
var fallbackExcerpt = ResearchPassages.Locate(missingHeadingLink, researchPages);
var changedExcerptLink = new ResearchPassageLink(researchPageOne.Id, "methods", "Removed text.");
var fallbackAnchor = ResearchPassages.Locate(changedExcerptLink, researchPages);
var missingPageLink = new ResearchPassageLink(Guid.NewGuid(), "", "Other text.");
var missingPageLocated = ResearchPassages.Locate(missingPageLink, researchPages);
var noHeadingLocated = ResearchPassages.Locate(null, researchPages);
Check(researchLink.IsValid && researchLink.Anchor == "results" && researchLink.Excerpt == "Alpha beta gamma." &&
    researchLinkError.Length == 0 && researchLocated.Verified && researchLocated.ExactExcerpt && researchLocated.AnchorFound &&
    researchLocated.Offset == researchPageOne.Text.LastIndexOf("Alpha beta gamma.", StringComparison.Ordinal) &&
    researchLocated.Length == "Alpha beta gamma.".Length && researchLocated.Line == 4 &&
    researchLocated.Message.Contains("Verified exact saved excerpt", StringComparison.Ordinal),
    "exact excerpt resolves to the occurrence nearest its saved heading anchor");
Check(headingOnlyLink.IsValid && headingOnlyLocated.Verified && headingOnlyLocated.AnchorFound && !headingOnlyLocated.ExcerptFound &&
    headingOnlyLocated.Length == 0 && headingOnlyLocated.Offset == NotebookMarkdownParser.OutlineLineOffset(researchPageOne.Text, 3),
    "heading-only passages verify without selecting text");
Check(ResearchPassages.CreateLink(researchPageOne.Id, "", "", out string noLocatorError) is null &&
    noLocatorError.Contains("Select notebook text", StringComparison.Ordinal) &&
    ResearchPassages.CreateLink(researchPageOne.Id, "", "  ", out string blankExcerptError) is null &&
    blankExcerptError.Length > 0 && !new ResearchPassageLink(Guid.NewGuid(), "anchor", " ").IsValid,
    "passage links require a verified locator and reject blank excerpts");
Check(fallbackExcerpt.PageFound && !fallbackExcerpt.AnchorFound && fallbackExcerpt.ExcerptFound && fallbackExcerpt.Verified &&
    fallbackExcerpt.Message.Contains("Heading anchor is missing", StringComparison.Ordinal) &&
    fallbackAnchor.PageFound && fallbackAnchor.AnchorFound && !fallbackAnchor.ExcerptFound && fallbackAnchor.Verified &&
    fallbackAnchor.Message.Contains("Saved excerpt changed", StringComparison.Ordinal) &&
    !missingPageLocated.PageFound && !missingPageLocated.Verified &&
    missingPageLocated.Message.Contains("missing", StringComparison.Ordinal) &&
    !noHeadingLocated.PageFound && !noHeadingLocated.Verified, "passage navigation reports fallback and missing associations explicitly");

var cardQuestionId = Guid.NewGuid();
var card = EvidenceCards.Create(Guid.NewGuid(), "  Claim one  ", " Source claim ", " support ", " counter ",
    " uncertainty ", " personal analysis ", " Smith ", cardQuestionId, out string cardError)
    ?? throw new InvalidOperationException("evidence card should be valid");
var unlinkedCard = EvidenceCards.Create(Guid.NewGuid(), "Claim two", "", "", "", "", "", "", null, out _)
    ?? throw new InvalidOperationException();
Check(card.IsValid && card.Claim == "Claim one" && card.SourceClaim == "Source claim" &&
    card.PersonalAnalysis == "personal analysis" && card.QuestionId == cardQuestionId && card.HasCounterevidence &&
    !unlinkedCard.HasCounterevidence && cardError.Length == 0 && EvidenceCards.Summary(new[] { card, unlinkedCard }) ==
    "2 card(s) · 1 with counterevidence · 1 linked to a question" &&
    EvidenceCards.Create(Guid.NewGuid(), " ", "", "", "", "", "", "", null, out string emptyClaimError) is null &&
    emptyClaimError.Contains("Enter the claim", StringComparison.Ordinal), "evidence cards trim fields and separate source claims from analysis");
var editedCard = EvidenceCards.Edit(card, card.Claim, card.SourceClaim, card.SupportingEvidence, card.Counterevidence,
    card.Uncertainty, " revised analysis ", card.SourceLabel, card.QuestionId, out string cardEditError)
    ?? throw new InvalidOperationException();
Check(editedCard.Id == card.Id && editedCard.PersonalAnalysis == "revised analysis" &&
    editedCard.SourceClaim == card.SourceClaim && cardEditError.Length == 0 && !EvidenceCards.SameCard(card, editedCard) &&
    EvidenceCards.SameCard(card, card) && !EvidenceCards.SameDeck(new[] { card, unlinkedCard }, new[] { unlinkedCard, card }) &&
    EvidenceCards.ValidDeck(new[] { card, unlinkedCard }) && !EvidenceCards.ValidDeck(new[] { card, card }) &&
    EvidenceCards.Edit(new EvidenceCard(Guid.Empty, "Claim", "", "", "", "", "", "", null),
        "Claim", "", "", "", "", "", "", null, out string invalidCardError) is null && invalidCardError.Length > 0 &&
    EvidenceCards.Filter(new[] { card, unlinkedCard }, "counter", cardQuestionId).Length == 1 &&
    EvidenceCards.Filter(new[] { card, unlinkedCard }, "claim").Length == 2 &&
    EvidenceCards.Filter(new[] { card, unlinkedCard }, "", cardQuestionId).Length == 1,
    "evidence card editing, filtering, summaries and snapshots stay explicit");
var cardRoundTrip = System.Text.Json.JsonSerializer.Deserialize<EvidenceCard[]>(
    System.Text.Json.JsonSerializer.Serialize(new[] { card, unlinkedCard })) ?? Array.Empty<EvidenceCard>();
Check(EvidenceCards.SameDeck(cardRoundTrip, new[] { card, unlinkedCard }) && EvidenceCards.ValidDeck(cardRoundTrip),
    "evidence cards round trip through local JSON shape");

var questionA = ResearchQuestions.Create(Guid.NewGuid(), "  How reliable?  ", "", " working answer ",
    new[] { "keyA", " keyA ", "keyB", "" }, new[] { researchLink, headingOnlyLink }, " note ", out string questionError)
    ?? throw new InvalidOperationException("research question should be valid");
var partialQuestion = ResearchQuestions.Create(Guid.NewGuid(), "What is next?", "Partial", "",
    new[] { "keyB" }, Array.Empty<ResearchPassageLink>(), "", out _) ?? throw new InvalidOperationException();
Check(questionA.IsValid && questionA.Text == "How reliable?" && questionA.Status == ResearchQuestionStatuses.Open &&
    questionA.ResourceKeys.SequenceEqual(new[] { "keyA", "keyB" }) && questionA.Passages.Length == 2 &&
    questionA.Resolution == "working answer" && questionA.Notes == "note" && questionError.Length == 0 &&
    ResearchQuestions.Summary(new[] { questionA, partialQuestion }) == "2 question(s) · 1 open · 1 partial · 0 resolved" &&
    ResearchQuestions.Create(Guid.NewGuid(), "Text", "Bad", "", null, null, "", out string statusError) is null &&
    statusError.Contains("Open, Partial or Resolved", StringComparison.Ordinal),
    "research questions validate user status, text, associations and summaries");
var resolvedQuestion = ResearchQuestions.SetStatus(questionA, ResearchQuestionStatuses.Resolved, out string resolutionError)
    ?? throw new InvalidOperationException();
var reopenedQuestion = ResearchQuestions.SetStatus(resolvedQuestion, ResearchQuestionStatuses.Open, out _)
    ?? throw new InvalidOperationException();
var newQuestionPassage = new ResearchPassageLink(researchPageTwo.Id, "intro", "Quantum note.");
var questionWithPassage = ResearchQuestions.AddPassage(questionA, newQuestionPassage, out string addPassageError)
    ?? throw new InvalidOperationException();
var questionWithoutPassage = ResearchQuestions.RemovePassage(questionA, 0, out string removePassageError)
    ?? throw new InvalidOperationException();
Check(resolvedQuestion.Status == ResearchQuestionStatuses.Resolved && resolvedQuestion.Resolution == "working answer" &&
    resolvedQuestion.Notes == "note" && resolvedQuestion.Passages.Length == 2 && resolutionError.Length == 0 &&
    reopenedQuestion.Status == ResearchQuestionStatuses.Open && reopenedQuestion.Resolution == "working answer" &&
    ResearchQuestions.SetStatus(questionA, "Unknown", out _) is null && questionWithPassage.Passages.Length == 3 &&
    addPassageError.Length == 0 && questionWithoutPassage.Passages.Length == 1 && removePassageError.Length == 0 &&
    ResearchQuestions.AddPassage(questionA, researchLink, out string duplicatePassageError) is null &&
    duplicatePassageError.Contains("already linked", StringComparison.Ordinal) &&
    ResearchQuestions.RemovePassage(questionA, 9, out _) is null,
    "question status changes stay reversible and preserve resolution text and links");
Check(ResearchQuestions.Filter(new[] { questionA, partialQuestion }, "keyA", "").Length == 1 &&
    ResearchQuestions.Filter(new[] { questionA, partialQuestion }, "", ResearchQuestionStatuses.Partial).Length == 1 &&
    ResearchQuestions.Filter(new[] { questionA, partialQuestion }, "", ResearchQuestionStatuses.All).Length == 2 &&
    ResearchQuestions.MissingResources(questionA, new HashSet<string> { "keyA" }).SequenceEqual(new[] { "keyB" }) &&
    ResearchQuestions.MissingPassageCount(questionA, researchPages) == 0 &&
    ResearchQuestions.MissingPassageCount(questionA with { Passages = new[] { missingPageLink } }, researchPages) == 1 &&
    ResearchQuestions.SameQuestion(questionA, questionA) && !ResearchQuestions.SameQuestion(questionA, resolvedQuestion) &&
    ResearchQuestions.ValidDeck(new[] { questionA, partialQuestion }) && !ResearchQuestions.ValidDeck(new[] { questionA, questionA }) &&
    !ResearchQuestions.SameDeck(new[] { questionA, partialQuestion }, new[] { partialQuestion, questionA }),
    "question filters, missing associations and snapshots remain explicit");
var questionRoundTrip = System.Text.Json.JsonSerializer.Deserialize<ResearchQuestion[]>(
    System.Text.Json.JsonSerializer.Serialize(new[] { questionA, partialQuestion })) ?? Array.Empty<ResearchQuestion>();
Check(ResearchQuestions.SameDeck(questionRoundTrip, new[] { questionA, partialQuestion }) &&
    ResearchQuestions.ValidDeck(questionRoundTrip), "research questions round trip through local JSON shape");

var citationNote = ResearchNote.Empty with
{
    Citation = "Smith, A. Article.", Reviewed = true,
    Source = new SourceFields(Title: "Article", Author: "A. Smith", Style: "APA")
};
var citationLink = CitationPassages.Create(Guid.NewGuid(), "SOURCE-KEY", " (Smith 2020) ", researchPageOne.Id,
    "Results", "Alpha beta gamma.", " passage note ", out string citationError)
    ?? throw new InvalidOperationException("citation passage should be valid");
Check(citationLink.IsValid && citationLink.Anchor == "results" && citationLink.CitationUse == "(Smith 2020)" &&
    citationLink.Excerpt == "Alpha beta gamma." && citationLink.Notes == "passage note" && citationError.Length == 0 &&
    CitationPassages.Create(Guid.Empty, "KEY", "use", researchPageOne.Id, "", "Alpha beta gamma.", "", out _) is null &&
    CitationPassages.Create(Guid.NewGuid(), "", "use", researchPageOne.Id, "", "Alpha beta gamma.", "", out _) is null &&
    CitationPassages.Create(Guid.NewGuid(), "KEY", "", researchPageOne.Id, "", "Alpha beta gamma.", "", out _) is null &&
    CitationPassages.Create(Guid.NewGuid(), "KEY", "use", researchPageOne.Id, "", "   ", "", out _) is null,
    "citation passage creation requires source, use and exact excerpt while normalizing anchors");
var citationStatus = CitationPassages.Evaluate("SOURCE-KEY", "Article page", citationNote, new[] { citationLink }, researchPages).Single();
var draftCitationStatus = CitationPassages.Evaluate("SOURCE-KEY", "Article page", citationNote with { Reviewed = false },
    Array.Empty<CitationPassageLink>(), researchPages).Single();
var missingCitationStatus = CitationPassages.Evaluate("OTHER-KEY", "Other page", null, null, researchPages).Single();
var incompleteCitationStatus = CitationPassages.Evaluate("SOURCE-KEY", "Article page",
    citationNote with { Source = new SourceFields() }, new[] { citationLink }, researchPages).Single();
Check(citationStatus.CitationState == "Reviewed" && citationStatus.MetadataComplete && !citationStatus.HasIssues &&
    citationStatus.Issues.Length == 0 && citationStatus.Link == citationLink &&
    citationStatus.Label.Contains("verified", StringComparison.Ordinal) &&
    draftCitationStatus.CitationState == "Draft" && draftCitationStatus.Link is null &&
    draftCitationStatus.Issues.Contains("Citation not reviewed") && draftCitationStatus.Issues.Contains("Notebook passage not linked") &&
    missingCitationStatus.CitationState == "Missing" && !missingCitationStatus.MetadataComplete &&
    missingCitationStatus.Issues.Contains("Citation missing") && missingCitationStatus.Issues.Contains("Source metadata title missing") &&
    missingCitationStatus.Issues.Contains("Notebook passage not linked") &&
    incompleteCitationStatus.Issues.SequenceEqual(new[] { "Source metadata title missing" }),
    "citation association analysis separates missing citation, draft review, incomplete metadata and unlinked passages");
var missingExcerptLink = CitationPassages.Create(Guid.NewGuid(), "SOURCE-KEY", "use", researchPageOne.Id,
    "Results", "not present", out _) ?? throw new InvalidOperationException();
var brokenAnchorLink = CitationPassages.Create(Guid.NewGuid(), "SOURCE-KEY", "use", researchPageOne.Id,
    "missing", "Alpha beta gamma.", out _) ?? throw new InvalidOperationException();
var missingPageCitationLink = CitationPassages.Create(Guid.NewGuid(), "SOURCE-KEY", "use", Guid.NewGuid(),
    "", "Alpha beta gamma.", out _) ?? throw new InvalidOperationException();
var brokenCitationStatuses = CitationPassages.Evaluate("SOURCE-KEY", "Article page", citationNote,
    new[] { missingExcerptLink, brokenAnchorLink, missingPageCitationLink }, researchPages);
Check(brokenCitationStatuses.Length == 3 &&
    brokenCitationStatuses[0].Issues.Contains("Excerpt not found or changed") &&
    !brokenCitationStatuses[0].Issues.Contains("Heading anchor missing") &&
    brokenCitationStatuses[1].Issues.Contains("Heading anchor missing") &&
    brokenCitationStatuses[2].Issues.Contains("Linked notebook page missing") &&
    CitationPassages.Summary(brokenCitationStatuses) == "3 citation row(s) · 3 linked passage(s) · 3 with missing associations or review notices",
    "citation analysis reports missing pages, headings and changed excerpts without opening resources");
var metadataText = CitationPassages.MetadataText("Article page", "https://example.org/a", citationNote, citationStatus,
    ResearchPassages.Locate(citationLink, researchPages));
Check(metadataText.Contains("Citation state · Reviewed", StringComparison.Ordinal) &&
    metadataText.Contains("Exact notebook excerpt · Alpha beta gamma.", StringComparison.Ordinal) &&
    metadataText.Contains("Missing associations · None", StringComparison.Ordinal) &&
    metadataText.Contains("https://example.org/a", StringComparison.Ordinal) &&
    CitationPassages.SameLink(citationLink, citationLink) && !CitationPassages.SameLink(citationLink, missingExcerptLink) &&
    CitationPassages.ValidDeck(new[] { citationLink, missingExcerptLink }) &&
    !CitationPassages.ValidDeck(new[] { citationLink, citationLink }) &&
    !CitationPassages.SameDeck(new[] { citationLink, missingExcerptLink }, new[] { missingExcerptLink, citationLink }),
    "citation metadata text and snapshots stay explicit and read-only");
var citationRoundTrip = System.Text.Json.JsonSerializer.Deserialize<CitationPassageLink[]>(
    System.Text.Json.JsonSerializer.Serialize(new[] { citationLink, missingExcerptLink })) ?? Array.Empty<CitationPassageLink>();
Check(CitationPassages.ValidDeck(citationRoundTrip) &&
    CitationPassages.SameDeck(citationRoundTrip, new[] { citationLink, missingExcerptLink }),
    "citation passages round trip through local JSON shape");

string researchSynthesisDir = Path.Combine(Path.GetTempPath(), "laf-research-" + Guid.NewGuid().ToString("N"));
try
{
    var synthesisStore = new FocusLocalStore(researchSynthesisDir);
    Check(synthesisStore.LoadEvidenceCards("Research").Length == 0 && !Directory.Exists(researchSynthesisDir),
        "research synthesis store reads without creating files");
    synthesisStore.SaveEvidenceCards("Research", Array.Empty<EvidenceCard>(), new[] { card, unlinkedCard });
    Check(EvidenceCards.SameDeck(new FocusLocalStore(researchSynthesisDir).LoadEvidenceCards("research"), new[] { card, unlinkedCard }) &&
        synthesisStore.LoadEvidenceCards("Other").Length == 0, "evidence card persistence, restart round trip and task isolation");
    bool staleCards = false;
    try { synthesisStore.SaveEvidenceCards("Research", Array.Empty<EvidenceCard>(), new[] { card }); }
    catch (IOException) { staleCards = true; }
    Check(staleCards, "evidence cards reject stale snapshots");
    synthesisStore.SaveEvidenceCards("Research", new[] { card, unlinkedCard }, new[] { editedCard });
    Check(EvidenceCards.SameDeck(synthesisStore.LoadEvidenceCards("Research"), new[] { editedCard }) &&
        Directory.GetFiles(researchSynthesisDir, "*.bak").Length >= 1, "evidence card save keeps a backup");
    bool invalidCards = false;
    try { synthesisStore.SaveEvidenceCards("Research", new[] { editedCard }, new[] { card, card }); }
    catch (ArgumentException) { invalidCards = true; }
    Check(invalidCards, "evidence card store rejects duplicate identities");
    synthesisStore.SaveResearchQuestions("Research", Array.Empty<ResearchQuestion>(), new[] { questionA });
    Check(ResearchQuestions.SameDeck(synthesisStore.LoadResearchQuestions("Research"), new[] { questionA }) &&
        synthesisStore.LoadResearchQuestions("Other").Length == 0, "research question persistence, restart round trip and task isolation");
    bool staleQuestions = false;
    try { synthesisStore.SaveResearchQuestions("Research", Array.Empty<ResearchQuestion>(), new[] { partialQuestion }); }
    catch (IOException) { staleQuestions = true; }
    Check(staleQuestions, "research questions reject stale snapshots");
    synthesisStore.SaveCitationPassages("Research", Array.Empty<CitationPassageLink>(), new[] { citationLink });
    Check(CitationPassages.SameDeck(synthesisStore.LoadCitationPassages("Research"), new[] { citationLink }) &&
        synthesisStore.LoadCitationPassages("Other").Length == 0, "citation passage persistence, restart round trip and task isolation");
    bool staleCitations = false;
    try { synthesisStore.SaveCitationPassages("Research", Array.Empty<CitationPassageLink>(), new[] { missingExcerptLink }); }
    catch (IOException) { staleCitations = true; }
    Check(staleCitations && synthesisStore.LoadCitationPassages("Research").Length == 1,
        "citation passages reject stale snapshots without overwriting");
}
finally
{
    try { Directory.Delete(researchSynthesisDir, true); }
    catch (IOException) { }
}

// Passage comments keep private notes separate from page source and detect stale anchors.
var commentPageId = Guid.NewGuid();
var commentPage = new NotebookPage(commentPageId, "Comment page", "# Intro\nQuantum note.\nSecond line.\n");
var commentPages = new[] { commentPage };
var createdComment = PassageComments.Create(Guid.NewGuid(), commentPageId, "intro", "Quantum note.", "  check this claim  ",
    DateTimeOffset.Now, out string commentCreateError) ?? throw new InvalidOperationException("passage comment should be valid");
var editedComment = PassageComments.Edit(createdComment, "revised note", out string commentEditError)
    ?? throw new InvalidOperationException("passage comment edit should be valid");
var resolvedComment = PassageComments.SetResolved(createdComment with { Id = Guid.NewGuid() }, true);
var missingComment = PassageComments.Create(Guid.NewGuid(), commentPageId, "", "not in page", "missing locator",
    DateTimeOffset.Now, out _) ?? throw new InvalidOperationException("comment may reference a stale excerpt");
var commentMarkers = PassageComments.Markers(new[] { createdComment, resolvedComment, missingComment }, commentPages, commentPageId);
var commentLocation = PassageComments.Locate(createdComment, commentPages);
Check(createdComment.IsValid && createdComment.Note == "check this claim" && commentCreateError.Length == 0 &&
    createdComment.Excerpt == "Quantum note." && createdComment.Anchor == "intro" &&
    editedComment.Id == createdComment.Id && editedComment.Note == "revised note" && editedComment.Excerpt == createdComment.Excerpt &&
    commentEditError.Length == 0 && resolvedComment.Resolved && !createdComment.Resolved &&
    PassageComments.Edit(createdComment, "  ", out string blankCommentError) is null && blankCommentError.Length > 0 &&
    PassageComments.SetResolved(new PassageComment(Guid.Empty, commentPageId, "", "x", "note", false, DateTimeOffset.Now), true).Id == Guid.Empty,
    "passage comments validate trimmed notes, preserve locators and toggle resolved state reversibly");
Check(commentLocation.Verified && commentLocation.ExcerptFound && !PassageComments.IsStale(createdComment, commentLocation) &&
    PassageComments.IsStale(missingComment, PassageComments.Locate(missingComment, commentPages)) &&
    commentMarkers.Length == 3 && commentMarkers.Count(marker => marker.Stale) == 1 &&
    commentMarkers.Any(marker => marker.Id == resolvedComment.Id && marker.Glyph == "✓" && marker.Line == 1) &&
    commentMarkers.Any(marker => marker.Id == createdComment.Id && marker.Glyph == "●" && marker.Line == 1),
    "passage comment markers resolve verified lines and flag stale anchors");
Check(PassageComments.Filter(new[] { createdComment, resolvedComment, missingComment }, "quantum", PassageComments.All).Length == 2 &&
    PassageComments.Filter(new[] { createdComment, resolvedComment }, "", PassageComments.Resolved).Single().Id == resolvedComment.Id &&
    PassageComments.Filter(new[] { createdComment, resolvedComment }, "", PassageComments.Open).Single().Id == createdComment.Id &&
    PassageComments.Summary(new[] { createdComment, resolvedComment }) == "2 comments · 1 open · 1 resolved" &&
    PassageComments.ExportMarkdown(new[] { createdComment, resolvedComment }, commentPages, commentPageId, false).Contains("check this claim", StringComparison.Ordinal) &&
    !PassageComments.ExportMarkdown(new[] { resolvedComment }, commentPages, commentPageId, false).Contains("revised note", StringComparison.Ordinal) &&
    PassageComments.ExportMarkdown(new[] { resolvedComment }, commentPages, commentPageId, true).Contains("revised note", StringComparison.Ordinal) &&
    !PassageComments.ExportMarkdown(new[] { createdComment }, commentPages, Guid.NewGuid(), true).Contains("check this claim", StringComparison.Ordinal),
    "passage comment filtering, summaries and explicit exports stay separated from ordinary Markdown");
Check(PassageComments.ValidDeck(new[] { createdComment, resolvedComment }) && !PassageComments.ValidDeck(new[] { createdComment, createdComment }) &&
    PassageComments.SameDeck(new[] { createdComment, resolvedComment }, new[] { createdComment, resolvedComment }) &&
    !PassageComments.SameDeck(new[] { createdComment, resolvedComment }, new[] { resolvedComment, createdComment }) &&
    !PassageComments.SameDeck(new[] { editedComment }, new[] { createdComment }),
    "passage comment snapshots require unique identities and ordered equality");

// Source comparison keeps exact originals and labels only textual differences.
var textDiff = SourceComparison.Compare("Left", "A\nkeep\nold\n", "Right", "A\nkeep\nnew");
var sameDiff = SourceComparison.Compare("", "same", " ", "same");
Check(!textDiff.Identical && textDiff.Changes.Length == 1 && textDiff.Changes[0].Kind == "Replacement" &&
    textDiff.Changes[0].LeftLine == 3 && textDiff.Changes[0].RightLine == 3 &&
    textDiff.Changes[0].LeftLines.Single() == "old\n" && textDiff.Changes[0].RightLines.Single() == "new" &&
    textDiff.Disclaimer.Contains("Textual difference only", StringComparison.Ordinal) &&
    textDiff.LeftSource == "A\nkeep\nold\n" && textDiff.RightSource == "A\nkeep\nnew" &&
    sameDiff.Identical && sameDiff.LeftLabel == "Left source" && sameDiff.RightLabel == "Right source" &&
    sameDiff.Changes.Length == 0, "source comparison labels exact textual differences and retains both originals");
var decoratedLeft = SourceComparison.Decorate(textDiff.LeftSource, true, textDiff);
var decoratedRight = SourceComparison.Decorate(textDiff.RightSource, false, textDiff);
Check(decoratedLeft.Split('\n').Length == 3 && decoratedLeft.Contains("≠", StringComparison.Ordinal) &&
    decoratedRight.Contains("≠", StringComparison.Ordinal) &&
    SourceComparison.ChangedLines(textDiff, true).SetEquals(new[] { 3 }) &&
    SourceComparison.ChangedLines(textDiff, false).SetEquals(new[] { 3 }) &&
    SourceComparison.LineCount("a\r\nb\rc\n") == 3 && SourceComparison.LineCount("") == 0 &&
    SourceComparison.Decorate("", true, sameDiff) == "" && textDiff.Summary.Contains("1 textual difference block", StringComparison.Ordinal),
    "source comparison decoration marks changed lines without altering text");
string comparisonFile = Path.Combine(Path.GetTempPath(), "laf-compare-" + Guid.NewGuid().ToString("N") + ".txt");
File.WriteAllText(comparisonFile, "first\nsecond\n");
try
{
    Check(SourceComparison.TryReadLocalText(comparisonFile, out string localCompared, out string localCompareError) &&
        localCompared == "first\nsecond\n" && localCompareError.Length == 0 &&
        !SourceComparison.TryReadLocalText(comparisonFile + ".missing", out _, out string missingCompareError) &&
        missingCompareError.Length > 0 && !SourceComparison.TryReadLocalText("", out _, out string emptyCompareError) &&
        emptyCompareError.Length > 0, "source comparison reads explicit local documents and reports missing paths");
}
finally
{
    try { File.Delete(comparisonFile); }
    catch (IOException) { }
}

// Research export bundles include an explicit manifest and exclude secrets, annotations and unselected comments.
var bundlePageId = Guid.NewGuid();
var bundlePageTwoId = Guid.NewGuid();
var bundleComment = PassageComments.Create(Guid.NewGuid(), bundlePageId, "heading", "Body text", "private passage comment",
    DateTimeOffset.Now, out _) ?? throw new InvalidOperationException("export comment should be valid");
var bundlePages = new[]
{
    new NotebookPage(bundlePageId, "Bundle page", "# Heading\nBody text"),
    new NotebookPage(bundlePageTwoId, "Bundle: page", "# Second\nMore")
};
var bundleNote = new ResearchNote("Reading", "To read", "private annotation text", "Author. Work. 2025.", true, null)
    { Locator = "p. 2" };
var bundleResource = new ResearchExportResource("res-key-1", "Example source", "Reading group", bundleNote);
var bundleCitation = CitationPassages.Create(Guid.NewGuid(), "res-key-1", "Claim", bundlePageId, "heading",
    "Body text", "citation note", out string bundleCitationError) ?? throw new InvalidOperationException();
var bundleQuestion = ResearchQuestions.Create(Guid.NewGuid(), "Why?", "Open", "", new[] { "res-key-1" },
    new[] { new ResearchPassageLink(bundlePageId, "heading", "Body text") }, "", out _) ?? throw new InvalidOperationException();
var bundleRequest = new ResearchExportRequest("Study", bundlePages, new[] { bundlePageId, bundlePageTwoId },
    new[] { bundleResource }, new[] { "res-key-1" }, new[] { bundleCitation }, new[] { bundleQuestion },
    new[] { bundleComment }, true, true, true, false);
var bundle = ResearchExportBundle.Build(bundleRequest, new DateTimeOffset(2026, 12, 18, 10, 0, 0, TimeSpan.Zero), out string bundleError)
    ?? throw new InvalidOperationException("research export bundle should build: " + bundleError);
var bundlePaths = bundle.Files.Select(file => file.Path).ToArray();
Check(bundle.IsValid && bundleError.Length == 0 && bundle.FileCount == bundle.Files.Length &&
    bundlePaths.Contains(ResearchExportBundle.ManifestPath) && bundlePaths.Count(path => path.StartsWith("notes/", StringComparison.Ordinal)) == 2 &&
    bundlePaths.Distinct(StringComparer.OrdinalIgnoreCase).Count() == bundlePaths.Length &&
    bundlePaths.Contains("metadata/resources.json") && bundlePaths.Contains("citations/citations.md") &&
    bundlePaths.Contains("excerpts/captured-excerpts.md") && !bundlePaths.Any(path => path.StartsWith("comments/", StringComparison.Ordinal)) &&
    !bundle.Manifest.Contains("private annotation text", StringComparison.Ordinal) &&
    !bundle.Files.Single(file => file.Category == "Group metadata").Content.Contains("private annotation text", StringComparison.Ordinal) &&
    bundle.Files.Single(file => file.Category == "Group metadata").Content.Contains("Example source", StringComparison.Ordinal) &&
    bundle.Files.Any(file => file.Category == "Citations" && file.Content.Contains("Author. Work. 2025.", StringComparison.Ordinal)) &&
    bundle.Files.Any(file => file.Category == "Captured excerpts" && file.Content.Contains("Body text", StringComparison.Ordinal)) &&
    bundle.Manifest.Contains("lockdown-research-export-v1", StringComparison.Ordinal) && bundleCitationError.Length == 0,
    "research export bundle builds manifest, selected notes, metadata, citations and excerpts without private annotations");
using (var bundleStream = new MemoryStream(bundle.ZipBytes))
using (var bundleArchive = new System.IO.Compression.ZipArchive(bundleStream, System.IO.Compression.ZipArchiveMode.Read))
{
    var entryNames = bundleArchive.Entries.Select(entry => entry.FullName).ToArray();
    Check(entryNames.Length == bundle.Files.Length && entryNames.SequenceEqual(bundlePaths) &&
        new StreamReader(bundleArchive.GetEntry(ResearchExportBundle.ManifestPath)!.Open()).ReadToEnd() == bundle.Manifest,
        "research export ZIP contains every selected file plus the exact manifest");
}
var explicitCommentRequest = bundleRequest with { IncludeComments = true };
var explicitCommentBundle = ResearchExportBundle.Build(explicitCommentRequest, DateTimeOffset.Now, out string explicitCommentError)
    ?? throw new InvalidOperationException("explicit comment bundle should build: " + explicitCommentError);
Check(explicitCommentError.Length == 0 && explicitCommentBundle.Files.Any(file => file.Path == "comments/passage-comments.md" &&
    file.Content.Contains("private passage comment", StringComparison.Ordinal)) &&
    ResearchExportBundle.Build(bundleRequest with { SelectedPageIds = Array.Empty<Guid>(), SelectedResourceKeys = Array.Empty<string>(),
        CitationPassages = Array.Empty<CitationPassageLink>(), ResearchQuestions = Array.Empty<ResearchQuestion>(), Comments = Array.Empty<PassageComment>(),
        IncludeGroupMetadata = false, IncludeCitations = false, IncludeExcerpts = false, IncludeComments = false }, DateTimeOffset.Now, out string emptyBundleError) is null &&
    emptyBundleError.Length > 0 && ResearchExportBundle.Build(null, DateTimeOffset.Now, out string nullBundleError) is null &&
    nullBundleError.Length > 0 && ResearchExportBundle.SafeSegment(" a/b:c ", "fallback") == "a_b_c" &&
    ResearchExportBundle.SafeSegment("   ", "fallback") == "fallback",
    "research export bundle excludes comments unless explicitly selected and rejects empty or invalid selections");

string readingSourcesDir = Path.Combine(Path.GetTempPath(), "laf-reading-sources-" + Guid.NewGuid().ToString("N"));
try
{
    var readingStore = new FocusLocalStore(readingSourcesDir);
    Check(readingStore.LoadPassageComments("Study").Length == 0 && !Directory.Exists(readingSourcesDir),
        "passage comment store reads without creating files");
    readingStore.SavePassageComments("Study", Array.Empty<PassageComment>(), new[] { createdComment });
    Check(PassageComments.SameDeck(new FocusLocalStore(readingSourcesDir).LoadPassageComments("study"), new[] { createdComment }) &&
        readingStore.LoadPassageComments("Other").Length == 0, "passage comment persistence, restart round trip and task isolation");
    bool staleComments = false;
    try { readingStore.SavePassageComments("Study", Array.Empty<PassageComment>(), new[] { resolvedComment }); }
    catch (IOException) { staleComments = true; }
    Check(staleComments, "passage comments reject stale snapshots");
    readingStore.SavePassageComments("Study", new[] { createdComment }, new[] { resolvedComment });
    Check(PassageComments.SameDeck(readingStore.LoadPassageComments("Study"), new[] { resolvedComment }) &&
        Directory.GetFiles(readingSourcesDir, "*.bak").Length >= 1, "passage comment save keeps a backup");
    bool invalidComments = false;
    try { readingStore.SavePassageComments("Study", new[] { resolvedComment }, new[] { createdComment, createdComment }); }
    catch (ArgumentException) { invalidComments = true; }
    Check(invalidComments, "passage comment store rejects duplicate identities");
}
finally
{
    try { Directory.Delete(readingSourcesDir, true); }
    catch (IOException) { }
}

// Planning and review helpers use explicit local drafts, selected snapshots and entered values only.
var planningDate = new DateOnly(2026, 12, 18);
var planningFirstId = Guid.NewGuid();
var planningSecondId = Guid.NewGuid();
Check(WeeklyPlanning.Priorities.SequenceEqual(new[] { "Low", "Normal", "High" }) &&
    WeeklyPlanning.NormalizePriority(" high ") == "High" && WeeklyPlanning.NormalizePriority("urgent").Length == 0 &&
    WeeklyPlanning.Summary(Array.Empty<WeeklyAssignment>()) == "No dated assignments planned." &&
    !WeeklyPlanning.ValidBoard(null) && WeeklyPlanning.ValidBoard(Array.Empty<WeeklyAssignment>()),
    "weekly planning priority normalization and empty board");
WeeklyAssignment planningFirst = WeeklyPlanning.Create(planningFirstId, "  Review notes  ", " Study ", planningDate, "high",
    out string planningCreateError) ?? throw new InvalidOperationException("valid assignment rejected: " + planningCreateError);
WeeklyAssignment planningSecond = WeeklyPlanning.Create(planningSecondId, "General cleanup", "", planningDate.AddDays(1), "Low",
    out string planningSecondError) ?? throw new InvalidOperationException("valid assignment rejected: " + planningSecondError);
Check(planningCreateError.Length == 0 && planningFirst.Id == planningFirstId && planningFirst.Title == "Review notes" &&
    planningFirst.TaskName == "Study" && planningFirst.Priority == "High" && planningFirst.DateLabel == "2026-12-18" &&
    planningFirst.IsValid && planningFirst.Label.Contains("Task: Study") && planningSecond.Label.Contains("General assignment"),
    "weekly planning create trims fields and labels linked and general assignments");
string planningEmptyIdError = "";
string planningBlankTitleError = "";
string planningInvalidDateError = "";
string planningInvalidPriorityError = "";
string planningLongTitleError = "";
Check(WeeklyPlanning.Create(Guid.Empty, "Title", "", planningDate, "Normal", out planningEmptyIdError) is null &&
    planningEmptyIdError.Length > 0 &&
    WeeklyPlanning.Create(Guid.NewGuid(), "   ", "", planningDate, "Normal", out planningBlankTitleError) is null &&
    planningBlankTitleError.Length > 0 &&
    WeeklyPlanning.Create(Guid.NewGuid(), "Title", "", null, "Normal", out planningInvalidDateError) is null &&
    planningInvalidDateError.Length > 0 &&
    WeeklyPlanning.Create(Guid.NewGuid(), "Title", "", planningDate, "Urgent", out planningInvalidPriorityError) is null &&
    planningInvalidPriorityError.Length > 0 &&
    WeeklyPlanning.Create(Guid.NewGuid(), new string('x', WeeklyPlanning.MaximumTextLength + 1), "", planningDate, "Low", out planningLongTitleError) is null &&
    planningLongTitleError.Length > 0, "weekly planning create rejects invalid identity, text, date and priority");
WeeklyAssignment planningEdited = WeeklyPlanning.Edit(planningFirst, "Revised notes", "", planningDate, "normal",
    out string planningEditError) ?? throw new InvalidOperationException("valid edit rejected: " + planningEditError);
Check(planningEditError.Length == 0 && planningEdited.Id == planningFirstId && planningEdited.Title == "Revised notes" &&
    planningEdited.TaskName == "" && planningEdited.Priority == "Normal" && !WeeklyPlanning.SameAssignment(planningFirst, planningEdited) &&
    WeeklyPlanning.Edit(planningFirst with { Title = "" }, "Title", "", planningDate, "Low", out string invalidEditError) is null &&
    invalidEditError.Length > 0, "weekly planning edit preserves identity and rejects invalid originals");
WeeklyAssignment[] planningBoard = { planningFirst, planningSecond };
Check(WeeklyPlanning.Move(planningBoard, 0, 1, out WeeklyAssignment[] planningMoved) &&
    planningMoved[0].Id == planningSecondId && planningMoved[1].Id == planningFirstId && planningBoard[0].Id == planningFirstId &&
    !WeeklyPlanning.Move(planningBoard, 0, -1, out _) && !WeeklyPlanning.Move(planningBoard, 1, 1, out _) &&
    !WeeklyPlanning.Move(planningBoard, 2, -1, out _) && !WeeklyPlanning.Move(planningBoard, 0, 0, out _),
    "weekly planning moves one explicit step without mutating the snapshot");
Check(WeeklyPlanning.ValidBoard(planningBoard) && !WeeklyPlanning.ValidBoard(new[] { planningFirst, planningFirst }) &&
    !WeeklyPlanning.ValidBoard(new[] { planningFirst, planningFirst with { Title = "" } }) &&
    WeeklyPlanning.SameBoard(planningBoard, planningBoard.ToArray()) && !WeeklyPlanning.SameBoard(planningBoard, planningMoved) &&
    WeeklyPlanning.Summary(planningBoard) == "2 assignments · 1 high · 0 normal · 1 low · 2026-12-18 to 2026-12-19" &&
    WeeklyPlanning.Summary(new[] { planningEdited }) == "1 assignment · 0 high · 1 normal · 0 low · 2026-12-18",
    "weekly planning validation, order-sensitive snapshots and summaries");
string planningMarkdown = WeeklyPlanning.Markdown(planningBoard);
Check(planningMarkdown.Contains("# Weekly planning board") &&
    planningMarkdown.Contains("- 2026-12-18 · High · Review notes · Task: Study") &&
    planningMarkdown.Contains("- 2026-12-19 · Low · General cleanup · General assignment") &&
    planningMarkdown.Contains("Nothing was scheduled, timed, launched or switched automatically."),
    "weekly planning Markdown keeps explicit order and local-only wording");
string planningDir = Path.Combine(Path.GetTempPath(), "laf-planning-" + Guid.NewGuid().ToString("N"));
try
{
    var planningStore = new FocusLocalStore(planningDir);
    Check(planningStore.LoadWeeklyPlanning().Length == 0 && !Directory.Exists(planningDir),
        "weekly planning reads empty without creating files");
    planningStore.SaveWeeklyPlanning(Array.Empty<WeeklyAssignment>(), planningBoard);
    Check(new FocusLocalStore(planningDir).LoadWeeklyPlanning().SequenceEqual(planningBoard),
        "weekly planning save and restart round trip");
    bool stalePlanning = false;
    try { planningStore.SaveWeeklyPlanning(Array.Empty<WeeklyAssignment>(), new[] { planningEdited }); }
    catch (IOException) { stalePlanning = true; }
    Check(stalePlanning && planningStore.LoadWeeklyPlanning().SequenceEqual(planningBoard), "weekly planning rejects stale snapshots");
    WeeklyAssignment[] planningUpdated = { planningEdited, planningSecond };
    planningStore.SaveWeeklyPlanning(planningBoard, planningUpdated);
    string planningPath = Path.Combine(planningDir, "weekly-planning-v1.json");
    Check(planningStore.LoadWeeklyPlanning().SequenceEqual(planningUpdated) &&
        File.Exists(planningPath + ".bak") && File.ReadAllText(planningPath + ".bak").Contains("Review notes"),
        "weekly planning save keeps the prior board as backup");
    bool invalidPlanningSave = false;
    try { planningStore.SaveWeeklyPlanning(planningUpdated, new[] { planningEdited, planningEdited }); }
    catch (ArgumentException) { invalidPlanningSave = true; }
    Check(invalidPlanningSave, "weekly planning store rejects invalid boards");
    File.WriteAllText(planningPath, System.Text.Json.JsonSerializer.Serialize(new[] { planningEdited, planningEdited }));
    bool invalidPlanningFile = false;
    try { planningStore.LoadWeeklyPlanning(); }
    catch (FormatException) { invalidPlanningFile = true; }
    Check(invalidPlanningFile, "weekly planning load rejects duplicate identities");
}
finally
{
    try { Directory.Delete(planningDir, true); }
    catch (IOException) { }
}

var estimateStart = new DateTimeOffset(2026, 12, 18, 9, 0, 0, TimeSpan.Zero);
FocusSessionRecord[] estimateRecords =
{
    new FocusSessionRecord(Guid.NewGuid(), "Study", estimateStart, estimateStart.AddHours(1), 3600, 600, 2, "", 0, 0, 0, 0, "Ended session"),
    new FocusSessionRecord(Guid.NewGuid(), " study ", estimateStart.AddHours(1), estimateStart.AddHours(2), 1800, 0, 0, "", 0, 0, 0, 0, FocusSessionRecord.InProgress),
    new FocusSessionRecord(Guid.NewGuid(), "Other", estimateStart, estimateStart.AddHours(3), 9999, 0, 0, "", 0, 0, 0, 0, "Ended session")
};
EstimateReviewResult estimateReview = EstimateReview.Summarize(" study ", 60, estimateRecords, 2);
Check(estimateReview.TaskName == "study" && estimateReview.EnteredEstimateMinutes == 60 && estimateReview.HasEnteredEstimate &&
    estimateReview.SessionCount == 2 && estimateReview.ElapsedSeconds == 5400m && estimateReview.BreakSeconds == 600m &&
    estimateReview.NonBreakSeconds == 4800m && estimateReview.UnfinalizedCount == 1 && estimateReview.SkippedFiles == 2,
    "estimate review filters task case-insensitively and aggregates opted-in sessions");
Check(estimateReview.Summary.Contains("entered estimate 1 h") && estimateReview.Summary.Contains("2 recorded sessions") &&
    estimateReview.Summary.Contains("no-break elapsed 1:20:00") &&
    estimateReview.Details.Contains("not measured elapsed time") &&
    estimateReview.Details.Contains("includes 1 unfinished checkpoint record(s)") &&
    estimateReview.Details.Contains("0:20:00 more than the entered estimate") &&
    estimateReview.Details.Contains("Unreadable local history files omitted: 2") &&
    estimateReview.Details.Contains("not a measurement of work") && estimateReview.Details.Contains("applies no score"),
    "estimate review labels entered estimate, elapsed limits and skipped history");
EstimateReviewResult estimateUnset = EstimateReview.Summarize("Study", null, estimateRecords);
EstimateReviewResult estimateEmpty = EstimateReview.Summarize("Other", 30, new[] { estimateRecords[0] });
Check(!estimateUnset.HasEnteredEstimate && estimateUnset.EnteredEstimateMinutes is null &&
    estimateUnset.Summary.Contains("no entered estimate") && estimateUnset.Details.Contains("Entered remaining-time estimate: not set") &&
    estimateUnset.Details.Contains("Comparison: enter an optional remaining-time estimate") &&
    EstimateReview.Summarize("Study", -5, estimateRecords).EnteredEstimateMinutes is null &&
    estimateEmpty.SessionCount == 0 && estimateEmpty.Details.Contains("no opted-in sessions are recorded for this task yet") &&
    EstimateReview.Summarize("Clamped", null, new[]
    {
        new FocusSessionRecord(Guid.NewGuid(), "Clamped", estimateStart, estimateStart.AddMinutes(2), 100, 500, 1, "", 0, 0, 0, 0, "Ended session")
    }).NonBreakSeconds == 0m, "estimate review handles unset estimates, no sessions and clamped breaks");

var eodDay = new DateOnly(2026, 12, 18);
var eodProgress = new FocusProgress("pages", 20, 8, "Review notes", 25) { MinimumTarget = 5 };
var eodSteps = new[] { new FocusStep("Outline", true), new FocusStep("Draft", false) };
var eodObjectives = new[]
{
    new StudyObjective(Guid.NewGuid(), "cards", 4, 10),
    new StudyObjective(Guid.NewGuid(), "drafts", 3, 0),
    new StudyObjective(Guid.NewGuid(), "quizzes", 5, 5)
};
var eodPlan = new StudyPlan(eodDay.AddDays(-1), new TimeOnly(9, 30), eodObjectives) { EstimatedRemainingMinutes = 45 };
var eodEntry = new EndOfDayEntry("Study", eodProgress, eodSteps, eodPlan, true, "");
string eodEntryText = string.Join(Environment.NewLine, EndOfDayReview.EntryMarkdown(eodEntry, eodDay));
Check(eodEntryText.StartsWith("## Study · active session") && eodEntryText.Contains("- Progress: 8/20 pages · 12 remaining") &&
    eodEntryText.Contains("- Minimum viable progress: 5 pages · reached") &&
    eodEntryText.Contains("- Deadline: 2026-12-17 09:30 · past due") &&
    eodEntryText.Contains("- Entered remaining-time estimate: 45 min (entered, not elapsed time)") &&
    eodEntryText.Contains("- Additional objective: 4/10 cards") &&
    eodEntryText.Contains("- Additional objective: 3 drafts · open-ended") &&
    eodEntryText.Contains("- Additional objective: 5/5 quizzes · reached") &&
    eodEntryText.Contains("- Checklist: 1/2 completed") && eodEntryText.Contains("- Next action: Review notes"),
    "end-of-day entry lists selected progress, minimum, deadline, estimate, objectives and next action");
var eodMinimumOpen = new EndOfDayEntry("Study", new FocusProgress("pages", 20, 3, "", 25) { MinimumTarget = 12 }, eodSteps,
    new StudyPlan(eodDay, null, Array.Empty<StudyObjective>()), false, "");
string eodMinimumText = string.Join(Environment.NewLine, EndOfDayReview.EntryMarkdown(eodMinimumOpen, eodDay));
Check(eodMinimumText.StartsWith("## Study") && eodMinimumText.Contains("- Progress: 3/20 pages · 17 remaining") &&
    eodMinimumText.Contains("- Minimum viable progress: 12 pages · 9 remaining") &&
    eodMinimumText.Contains("- Deadline: 2026-12-18") && !eodMinimumText.Contains("past due") &&
    eodMinimumText.Contains("- Next action: Draft"),
    "end-of-day entry falls back to the first unchecked step and does not mark today past due");
var eodNoTarget = new EndOfDayEntry("Open", new FocusProgress("notes", 0, 2, "", 0), Array.Empty<FocusStep>(), null, false, "");
Check(string.Join(Environment.NewLine, EndOfDayReview.EntryMarkdown(eodNoTarget, eodDay)).Contains("- Progress: 2 notes · no numerical target") &&
    string.Join(Environment.NewLine, EndOfDayReview.EntryMarkdown(eodNoTarget, eodDay)).Contains("- Next action: not set"),
    "end-of-day entry handles open-ended progress without deadline or checklist");
var eodBroken = new EndOfDayEntry("Broken", null, null, null, false, "Could not read saved local data: invalid JSON");
string eodBrokenText = string.Join(Environment.NewLine, EndOfDayReview.EntryMarkdown(eodBroken, eodDay));
Check(eodBrokenText.StartsWith("## Broken") && eodBrokenText.Contains("- Local data note: Could not read saved local data: invalid JSON") &&
    !eodBrokenText.Contains("Progress:"), "end-of-day entry reports local read errors without inventing data");
var eodEmptyData = new EndOfDayEntry("Nothing", null, null, null, false, "");
Check(string.Join(Environment.NewLine, EndOfDayReview.EntryMarkdown(eodEmptyData, eodDay)).Contains("- No saved progress, deadline or next action recorded."),
    "end-of-day entry describes unavailable data honestly");
string eodMarkdown = EndOfDayReview.Build(eodDay, new[] { eodEntry });
string eodNone = EndOfDayReview.Build(eodDay, Array.Empty<EndOfDayEntry>());
Check(eodMarkdown.StartsWith("# End-of-day review · 2026-12-18") && eodMarkdown.Contains("## Study · active session") &&
    !eodMarkdown.Contains("## Other") && eodMarkdown.Contains("adds no automatic grading") &&
    eodMarkdown.Contains("Nothing was saved") &&
    eodNone.Contains("No tasks selected for review.") && eodNone.Contains("adds no automatic grading"),
    "end-of-day Markdown includes only selected tasks and states local-only limits");

// Progress details: optional nested subtasks, deliberate correction ledger and milestone notes.
var pdChecklist = new[] { new FocusStep("Read source", false), new FocusStep("Draft", false) };
Check(ProgressDetails.Empty.IsValid && !ProgressDetails.Empty.RetainCorrectionLedger &&
    ProgressDetails.Empty.Subtasks.Length == 0 && ProgressDetails.Empty.Corrections.Length == 0 &&
    ProgressDetails.Empty.MilestoneNotes.Length == 0 && ProgressDetails.Empty.SameAs(ProgressDetails.Empty),
    "progress details default to empty with correction ledger off");
Guid pdSub1 = Guid.NewGuid(), pdSub2 = Guid.NewGuid(), pdSub3 = Guid.NewGuid(), pdSub4 = Guid.NewGuid();
Check(ProgressDetails.TryAddSubtask(ProgressDetails.Empty, pdChecklist, pdSub1, 0, null, "  Collect notes  ", out var pdOne, out string pdAddError) &&
    pdAddError.Length == 0 && pdOne.Subtasks.Single().Text == "Collect notes" && pdOne.Subtasks.Single().ChecklistText == "Read source" &&
    ProgressDetails.TryAddSubtask(pdOne, pdChecklist, pdSub2, 0, pdSub1, "Summarize", out var pdTwo, out string pdNestedError) &&
    pdTwo.Subtasks.Single(item => item.Id == pdSub2).ParentId == pdSub1 &&
    ProgressDetails.TryAddSubtask(pdTwo, pdChecklist, pdSub3, 1, null, "Outline", out var pdThree, out string pdThirdError) &&
    ProgressDetails.TryAddSubtask(pdThree, pdChecklist, pdSub4, 0, null, "Second root", out var pdFour, out string pdFourthError),
    "subtasks accept trimmed descriptions, same-step parents and separate original checklist anchors");
Check(!ProgressDetails.TryAddSubtask(pdFour, pdChecklist, pdSub2, 0, null, "Duplicate", out var pdDuplicate, out string pdDuplicateError) &&
    !ProgressDetails.TryAddSubtask(pdFour, pdChecklist, Guid.NewGuid(), 0, pdSub3, "Wrong anchor", out _, out string pdWrongAnchorError) &&
    !ProgressDetails.TryAddSubtask(pdFour, pdChecklist, Guid.NewGuid(), 0, null, "   ", out _, out string pdEmptyTextError) &&
    pdDuplicateError.Length > 0 && pdWrongAnchorError.Length > 0 && pdEmptyTextError.Length > 0,
    "subtask creation rejects duplicate identities, cross-anchor parents and empty text");
Check(ProgressDetails.TryMoveSubtask(pdFour, pdSub4, -1, out var pdMoved, out string pdMoveError) &&
    ProgressDetails.Flatten(pdMoved, pdChecklist).Single(row => row.Item.Id == pdSub2).Depth == 1 &&
    ProgressDetails.Flatten(pdMoved, pdChecklist).Any(row => row.Item.Id == pdSub4 && row.Depth == 0) &&
    !ProgressDetails.TryMoveSubtask(pdMoved, pdSub4, -1, out var pdFirstBlocked, out string pdMoveEdgeError) &&
    ProgressDetails.TryMoveSubtask(pdMoved, pdSub4, 1, out var pdBack, out string pdMoveBackError),
    "subtask sibling keyboard reorder swaps only siblings and reports edge positions");
Check(ProgressDetails.TryEditSubtask(pdBack, pdSub2, "Summarize sources", false, pdSub1, new[] { pdSub3 },
        out var pdEdited, out string pdEditError) &&
    pdEdited.Subtasks.Single(item => item.Id == pdSub2).PrerequisiteIds.SequenceEqual(new[] { pdSub3 }) &&
    !ProgressDetails.TryEditSubtask(pdEdited, pdSub1, "Collect notes", false, pdSub2, Array.Empty<Guid>(), out _, out string pdParentCycleError) &&
    !ProgressDetails.TryEditSubtask(pdEdited, pdSub1, "Collect notes", false, null, new[] { pdSub2 }, out _, out string pdPrereqCycleError) &&
    pdParentCycleError.Contains("cycle", StringComparison.Ordinal) && pdPrereqCycleError.Contains("cycle", StringComparison.Ordinal),
    "subtask edits show prerequisite labels and reject parent or prerequisite cycles");
Check(ProgressDetails.ToggleSubtask(pdEdited, pdSub2, out var pdToggled, out string pdToggleError) &&
    pdToggled.Subtasks.Single(item => item.Id == pdSub2).Completed && !pdToggled.Subtasks.Single(item => item.Id == pdSub3).Completed &&
    ProgressDetails.Flatten(pdToggled, pdChecklist).Single(row => row.Item.Id == pdSub2).PrerequisiteLine == "Prerequisites: Outline",
    "subtask completion works out of order without waiting for unchecked prerequisites");
var pdStaleViews = ProgressDetails.Flatten(pdToggled, Array.Empty<FocusStep>());
Check(pdStaleViews.All(view => !view.AnchorAvailable) &&
    pdStaleViews[0].Summary.Contains("step changed or unavailable", StringComparison.Ordinal),
    "flattening reports stale checklist anchors without dropping saved subtasks");
Check(!ProgressDetails.TryRemoveSubtask(pdToggled, pdSub1, out var pdRemoveParentBlocked, out string pdRemoveParentError) &&
    !ProgressDetails.TryRemoveSubtask(pdToggled, pdSub3, out var pdRemovePrereqBlocked, out string pdRemovePrereqError) &&
    ProgressDetails.TryEditSubtask(pdToggled, pdSub2, "Summarize sources", true, pdSub1, Array.Empty<Guid>(), out var pdCleared, out string pdClearPrereqError) &&
    ProgressDetails.TryRemoveSubtask(pdCleared, pdSub3, out var pdRemoved, out string pdRemoveOkError) &&
    ProgressDetails.TryRemoveSubtask(pdRemoved, pdSub2, out var pdRemovedChild, out string pdRemoveChildError) &&
    ProgressDetails.TryRemoveSubtask(pdRemovedChild, pdSub1, out var pdRemovedRoot, out string pdRemoveRootError) &&
    pdRemovedRoot.Subtasks.Count == 1 && pdChecklist[0].Text == "Read source" && !pdChecklist[0].Completed &&
    pdChecklist[1].Text == "Draft" && !pdChecklist[1].Completed,
    "subtask removal protects children and prerequisite references while original checklist data stays intact");
Guid pdCorrId = Guid.NewGuid();
DateTimeOffset pdCorrAt = new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
var pdBefore = new FocusProgress("pages", 100, 40, "Next", 25) { MinimumTarget = 20 };
var pdAfter = pdBefore with { Target = 80, Completed = 35 };
Check(!ProgressDetails.TryAddCorrection(ProgressDetails.Empty, pdCorrId, pdCorrAt, pdBefore, pdAfter, "Reworked", out var pdLedgerOff, out string pdLedgerOffError) &&
    pdLedgerOffError.Contains("preference", StringComparison.Ordinal) &&
    ProgressDetails.TrySetCorrectionLedger(ProgressDetails.Empty, true, out var pdLedgerOn, out string pdLedgerOnError) && pdLedgerOn.RetainCorrectionLedger,
    "correction ledger requires explicit opt-in before recording");
Check(ProgressDetails.TryAddCorrection(pdLedgerOn, pdCorrId, pdCorrAt, pdBefore, pdAfter, "  Reworked target and reconciled count  ",
        out var pdWithCorrection, out string pdCorrectionError) &&
    pdCorrectionError.Length == 0 && pdWithCorrection.Corrections.Single().Reason == "Reworked target and reconciled count" &&
    pdWithCorrection.Corrections.Single().ChangeLine == "target 100 → 80; completed 40 → 35" &&
    pdWithCorrection.Corrections.Single().Summary.Contains("Reworked target and reconciled count", StringComparison.Ordinal) &&
    ProgressDetails.MilestoneOffers(pdAfter, pdChecklist).All(offer => !offer.Key.StartsWith("correction", StringComparison.Ordinal)),
    "correction entries require a reason, record changed values and stay separate from milestones");
Check(!ProgressDetails.TryAddCorrection(pdLedgerOn, Guid.NewGuid(), pdCorrAt, pdBefore, pdBefore, "Nothing changed", out _, out string pdNoChangeError) &&
    !ProgressDetails.TryAddCorrection(pdLedgerOn, Guid.NewGuid(), pdCorrAt, pdBefore, pdAfter, "   ", out _, out string pdNoReasonError) &&
    !ProgressDetails.TryAddCorrection(pdLedgerOn, pdCorrId, pdCorrAt, pdBefore, pdAfter, "Duplicate identity", out _, out string pdDuplicateCorrectionError) &&
    !ProgressCorrection.TryCreate(Guid.NewGuid(), pdCorrAt, pdBefore, pdAfter with { Target = -1 }, "Bad target", out _, out string pdNegativeCorrectionError) &&
    !ProgressCorrection.TryCreate(Guid.NewGuid(), pdCorrAt, pdBefore, pdAfter with { Target = 10 }, "Below minimum", out _, out string pdMinimumCorrectionError) &&
    pdNoChangeError.Length > 0 && pdNoReasonError.Length > 0 && pdDuplicateCorrectionError.Length > 0 &&
    pdNegativeCorrectionError.Length > 0 && pdMinimumCorrectionError.Length > 0,
    "correction validation rejects unchanged values, blank reasons, duplicate identities, negative counts and minimum conflicts");
Check(!ProgressDetails.TrySetCorrectionLedger(pdWithCorrection, false, out var pdDisableBlocked, out string pdDisableError) &&
    pdDisableError.Contains("Delete", StringComparison.Ordinal) &&
    !(pdWithCorrection with { RetainCorrectionLedger = false }).IsValid,
    "correction entries cannot be retained while the explicit preference is off");
Check(!ProgressDetails.TryUndoCorrection(pdWithCorrection, pdCorrId, pdBefore, out var pdUnsafeUndo, out var pdUnsafeRestored, out string pdUnsafeUndoError) &&
    pdUnsafeUndoError.Contains("no longer matches", StringComparison.Ordinal) &&
    ProgressDetails.TryUndoCorrection(pdWithCorrection, pdCorrId, pdAfter, out var pdUndone, out var pdRestored, out string pdUndoError) &&
    pdUndoError.Length == 0 && pdRestored == pdBefore && pdUndone.Corrections.Length == 0,
    "correction undo is allowed only while current values match and restores previous target and count");
var pdBeforeWide = new FocusProgress("pages", 80, 40, "", 25);
var pdAfterWide = pdBeforeWide with { Target = 100 };
Check(ProgressCorrection.TryCreate(Guid.NewGuid(), pdCorrAt, pdBeforeWide, pdAfterWide, "Raised target", out var pdWideCorrection, out string pdWideError) &&
    !pdWideCorrection.TryUndo(pdAfterWide with { MinimumTarget = 90 }, out _, out string pdMinimumUndoError) &&
    pdMinimumUndoError.Contains("minimum", StringComparison.Ordinal),
    "correction undo declines when restoring the previous target conflicts with the minimum stopping point");
Check(ProgressDetails.TryDeleteCorrection(pdWithCorrection, pdCorrId, out var pdDeletedCorrection, out string pdDeleteCorrectionError) &&
    pdDeletedCorrection.Corrections.Length == 0 && pdDeletedCorrection.RetainCorrectionLedger &&
    ProgressDetails.TrySetCorrectionLedger(pdDeletedCorrection, false, out var pdLedgerDisabled, out string pdDisableOkError) && !pdLedgerDisabled.RetainCorrectionLedger &&
    ProgressDetails.ClearCorrections(pdWithCorrection).Corrections.Length == 0,
    "correction entries support explicit deletion and preference disable after removal");
var pdMilestoneProgress = new FocusProgress("pages", 40, 20, "", 0);
var pdMilestoneSteps = new[] { new FocusStep("A", true), new FocusStep("B", false), new FocusStep("C", false), new FocusStep("D", false) };
var pdOffers = ProgressDetails.MilestoneOffers(pdMilestoneProgress, pdMilestoneSteps);
Check(pdOffers.Select(offer => offer.Key).SequenceEqual(new[] { "goal:25", "goal:50", "checklist:25" }) &&
    pdOffers.Select(offer => offer.Label).SequenceEqual(new[] { "Goal milestone: 25%", "Goal milestone: 50%", "Checklist milestone: 25%" }) &&
    ProgressDetails.MilestoneOffers(FocusProgress.Empty, Array.Empty<FocusStep>()).Length == 0,
    "reached goal and checklist milestones use existing wording without creating new milestone rules");
var pdPages = new[] { new NotebookPage(Guid.Empty, "Notes", ""), new NotebookPage(Guid.NewGuid(), "Plan", "") };
Guid pdMilestoneNoteId = Guid.NewGuid();
DateTimeOffset pdMilestoneAt = pdCorrAt;
Check(ProgressDetails.TrySaveMilestoneNote(pdLedgerOn, pdMilestoneNoteId, "goal:50", "Goal milestone: 50%", "", null, "", pdMilestoneAt,
        out var pdMilestoneAcked, out string pdMilestoneError) &&
    pdMilestoneError.Length == 0 && pdMilestoneAcked.MilestoneNotes.Single().Note == "" &&
    pdMilestoneAcked.MilestoneNotes.Single().Summary(pdPages).Contains("no note", StringComparison.Ordinal) &&
    ProgressDetails.TrySaveMilestoneNote(pdMilestoneAcked, pdMilestoneNoteId, "goal:50", "Goal milestone: 50%", "  Halfway reflection  ",
        Guid.Empty, "Notes", pdMilestoneAt, out var pdMilestoneEdited, out string pdMilestoneEditError) &&
    pdMilestoneEdited.MilestoneNotes.Single().Note == "Halfway reflection" &&
    pdMilestoneEdited.MilestoneNotes.Single().NotebookLinkLabel(pdPages) == "Notebook: Notes" &&
    pdMilestoneEdited.MilestoneNotes.Single().Summary(pdPages).Contains("Halfway reflection", StringComparison.Ordinal),
    "milestone acknowledgement is valid without a note and can add an annotation and notebook link");
Check(!ProgressDetails.TrySaveMilestoneNote(pdMilestoneEdited, Guid.NewGuid(), "goal:50", "Goal milestone: 50%", "Duplicate", null, "", pdMilestoneAt,
        out _, out string pdDuplicateMilestoneError) &&
    !ProgressDetails.TrySaveMilestoneNote(pdMilestoneEdited, pdMilestoneNoteId, "goal:50", "Goal milestone: 50%", "Bad link", pdPages[1].Id, "   ",
        pdMilestoneAt, out _, out string pdMissingPageTitleError) &&
    !new MilestoneNote(Guid.NewGuid(), "goal:25", "Goal milestone: 25%", "", null, "Stray title", pdMilestoneAt).IsValid &&
    new MilestoneNote(Guid.NewGuid(), "checklist:25", "Checklist milestone: 25%", "check", Guid.NewGuid(), "Deleted page", pdMilestoneAt)
        .Summary(pdPages).Contains("Notebook link unavailable: Deleted page", StringComparison.Ordinal) &&
    pdDuplicateMilestoneError.Length > 0 && pdMissingPageTitleError.Length > 0,
    "milestone notes reject duplicate keys and malformed links while reporting removed notebook pages honestly");
Check(ProgressDetails.TryDeleteMilestoneNote(pdMilestoneEdited, pdMilestoneNoteId, out var pdMilestoneRemoved, out string pdMilestoneDeleteError) &&
    pdMilestoneRemoved.MilestoneNotes.Length == 0 &&
    !ProgressDetails.TryDeleteMilestoneNote(pdMilestoneRemoved, pdMilestoneNoteId, out _, out string pdMissingMilestoneDeleteError) &&
    pdMilestoneDeleteError.Length == 0 && pdMissingMilestoneDeleteError.Length > 0,
    "milestone acknowledgements support explicit deletion without touching milestone logic");
string pdStoreDir = Path.Combine(Path.GetTempPath(), "laf-progress-details-" + Guid.NewGuid().ToString("N"));
try
{
    var pdStore = new FocusLocalStore(pdStoreDir);
    Check(pdStore.LoadProgressDetails("Study").SameAs(ProgressDetails.Empty) && !Directory.Exists(pdStoreDir),
        "progress details read absent creates nothing");
    var pdCombined = pdWithCorrection with { Subtasks = pdToggled.Subtasks, MilestoneNotes = pdMilestoneEdited.MilestoneNotes };
    Check(pdCombined.IsValid && pdCombined.Subtasks.Length == 4 && pdCombined.Corrections.Length == 1 && pdCombined.MilestoneNotes.Length == 1,
        "combined progress details snapshot is valid");
    pdStore.SaveProgressDetails("Study", ProgressDetails.Empty, pdCombined);
    var pdReloaded = new FocusLocalStore(pdStoreDir).LoadProgressDetails("study");
    Check(pdReloaded.SameAs(pdCombined) && pdStore.LoadProgressDetails("Other").SameAs(ProgressDetails.Empty),
        "progress details round trip, array comparison and task isolation");
    var pdUpdated = pdCombined with { Subtasks = Array.Empty<ChecklistSubtask>() };
    pdStore.SaveProgressDetails("Study", pdCombined, pdUpdated);
    Check(new FocusLocalStore(pdStoreDir).LoadProgressDetails("Study").Subtasks.Length == 0 &&
        Directory.GetFiles(pdStoreDir, "*.bak").Length >= 1, "progress details update creates backup");
    bool pdStaleRejected = false;
    try { pdStore.SaveProgressDetails("Study", pdCombined, pdCombined); }
    catch (IOException) { pdStaleRejected = true; }
    Check(pdStaleRejected && new FocusLocalStore(pdStoreDir).LoadProgressDetails("Study").SameAs(pdUpdated),
        "progress details stale snapshot rejected without overwriting newer data");
    bool pdInvalidRejected = false;
    try { pdStore.SaveProgressDetails("Study", pdUpdated, pdUpdated with { RetainCorrectionLedger = false }); }
    catch (ArgumentException) { pdInvalidRejected = true; }
    Check(pdInvalidRejected && new FocusLocalStore(pdStoreDir).LoadProgressDetails("Study").SameAs(pdUpdated),
        "progress details reject invalid snapshots before writing");
}
finally
{
    try { Directory.Delete(pdStoreDir, true); }
    catch (IOException) { }
}

// Workspace settings tools: comparison, scoped restore, presentation profiles and responsive model preview.
var wsSaved = WorkspacePreferences.Default with
{
    HeadingSize = 34, InstructionSize = 30, ContentMargin = 12, AutoFitInstructions = false, MinimumInstructionSize = 20,
    ToolbarTextSize = 16, IconSize = 32, TabSpacing = 10, TabVerticalSpacing = 5, DetailSize = 16, FooterSize = 15,
    WorkspaceZoom = 110, NotebookFontSize = 16, NotebookPreviewZoom = 125, NotebookSpellCheck = false,
    PlainNotebookPreview = true, ShowNextAction = false, ShowHelper = false, ShowClock = false, ShowBreakReturn = true,
    ShowIcons = false, ShowQuickCapture = false, ShowProgressStrip = false, ShowLocalClock = false,
    LocalClock24Hour = true, LocalClockSeconds = true, FollowWindowsClock = true, ShowLocalDate = false,
    ShowSystemStatus = false, ShowEmojiPicker = false, CompactSystemStatus = true, StartCompact = true,
    ExtendedShortcuts = true, MaskWindowsKey = true, LegacyLocalKeys = true, RecordHistoryByDefault = true,
    SpokenRemindersByDefault = true, StatusAnnouncementLevel = "All", IntentionReminderMinutes = 35,
    ComfortMode = "Reading tint", ComfortStrength = 25, ComfortTint = "#A9D9BF", Background = "#111111",
    Toolbar = "#222222", Selection = "#333333", TextColor = "#FFFFFF", Accent = "#DDEEFF", Separator = "#555555",
    Typography = WorkspaceTypography.Default with { Heading = "Georgia" }, UseThemeTypography = false,
    FontOverrides = new WorkspaceFontOverrides(Interface: "Segoe UI", Heading: "Georgia", Source: "Consolas", Prose: "Georgia", Code: "Consolas")
};
Check(wsSaved.IsValid && WorkspaceSettingValues.All.Length >= 50 && WorkspaceSettingValues.All.Distinct().Count() == WorkspaceSettingValues.All.Length,
    "workspace settings catalog is unique and saved test draft is valid");
var wsRows = WorkspaceSettingsComparison.Build(WorkspacePreferences.Default, wsSaved);
Check(wsRows.Length == WorkspaceSettingValues.All.Length &&
    wsRows.Single(row => row.Key == WorkspaceSettingKey.HeadingSize).CurrentValue == "32" &&
    wsRows.Single(row => row.Key == WorkspaceSettingKey.HeadingSize).SavedValue == "34" &&
    wsRows.Single(row => row.Key == WorkspaceSettingKey.HeadingSize).DefaultValue == "32" &&
    wsRows.Single(row => row.Key == WorkspaceSettingKey.HeadingSize).DiffersFromSaved &&
    !wsRows.Single(row => row.Key == WorkspaceSettingKey.HeadingSize).DiffersFromDefault &&
    wsRows.Single(row => row.Key == WorkspaceSettingKey.ShowNextAction).Summary.Contains("DRAFT DIFF") &&
    wsRows.Single(row => row.Key == WorkspaceSettingKey.FollowWindowsClock).Summary.Contains("SAME") &&
    wsRows.Single(row => row.Key == WorkspaceSettingKey.ExtendedShortcuts).DiffersFromSaved,
    "settings comparison shows draft, saved and default values with diff markers");
Check(WorkspaceSettingsComparison.Filter(wsRows, "  title SIZE ").Single().Key == WorkspaceSettingKey.HeadingSize &&
    WorkspaceSettingsComparison.Filter(wsRows, "#DDEEFF").Single().Key == WorkspaceSettingKey.Accent &&
    WorkspaceSettingsComparison.Filter(wsRows, "   ").Length == wsRows.Length &&
    WorkspaceSettingsComparison.Filter(wsRows, "no such setting text").Length == 0,
    "settings comparison filter is literal, trimmed and case-insensitive");
var wsScoped = WorkspaceSettingsComparison.Restore(WorkspacePreferences.Default, wsSaved, WorkspacePreferences.Default,
    new[] { WorkspaceSettingKey.HeadingSize, WorkspaceSettingKey.Background, WorkspaceSettingKey.ExtendedShortcuts, WorkspaceSettingKey.HeadingSize }, false);
Check(wsScoped.HeadingSize == 34 && wsScoped.Background == "#111111" && wsScoped.ExtendedShortcuts &&
    wsScoped.Toolbar == WorkspacePreferences.Default.Toolbar && wsScoped.ShowNextAction && !wsScoped.StartCompact &&
    wsScoped.Typography == WorkspacePreferences.Default.Typography && wsScoped.FontOverrides == WorkspacePreferences.Default.FontOverrides,
    "scoped settings restore copies only selected keys from saved values");
var wsPartialReset = WorkspaceSettingsComparison.Restore(wsSaved, wsSaved, WorkspacePreferences.Default,
    new[] { WorkspaceSettingKey.HeadingSize, WorkspaceSettingKey.ExtendedShortcuts, WorkspaceSettingKey.Background }, true);
Check(wsPartialReset.HeadingSize == WorkspacePreferences.Default.HeadingSize && !wsPartialReset.ExtendedShortcuts &&
    wsPartialReset.Background == WorkspacePreferences.Default.Background && wsPartialReset.Toolbar == wsSaved.Toolbar &&
    wsPartialReset.RecordHistoryByDefault && wsPartialReset.FontOverrides == wsSaved.FontOverrides,
    "scoped settings restore copies only selected keys from defaults");
string wsMarkdown = WorkspaceSettingsComparison.Markdown(wsRows);
Check(wsMarkdown.StartsWith("# Workspace settings comparison") &&
    wsMarkdown.Contains("Title size") && wsMarkdown.Contains("differs from saved") &&
    wsMarkdown.Contains("Show next action") && !wsMarkdown.Contains("Follow Windows regional clock format") &&
    WorkspaceSettingsComparison.Markdown(
        WorkspaceSettingsComparison.Build(wsSaved, wsSaved)).Contains("matches saved settings"),
    "settings comparison Markdown includes only changed rows and reports matching drafts");
Check(WorkspaceProfiles.All.Length == 5 &&
    WorkspaceProfiles.All.Select(profile => profile.Id).SequenceEqual(new[] { "reading", "writing", "coding", "research", "revision" }) &&
    WorkspaceProfiles.Find("RESEARCH")?.Name == "Research" && WorkspaceProfiles.Find("unknown") is null,
    "five named focus profiles are stable and findable by identity");
var wsProfileBase = wsSaved with { Keybindings = new Dictionary<string, string> { ["exit"] = "Ctrl+Q" } };
foreach (var wsProfile in WorkspaceProfiles.All)
{
    WorkspaceProfileChange[] wsPreview = WorkspaceProfiles.Preview(wsProfileBase, wsProfile);
    WorkspacePreferences wsApplied = WorkspaceProfiles.Apply(wsProfileBase, wsProfile);
    Check(wsPreview.Length == WorkspaceProfiles.ChangedKeys.Length && wsPreview.Any(change => change.Changed) &&
        wsPreview.All(change => change.Summary.Contains("→")) &&
        WorkspaceSettingValues.All.All(key => WorkspaceProfiles.ChangedKeys.Contains(key) ||
            WorkspaceSettingValues.Display(wsApplied, key) == WorkspaceSettingValues.Display(wsProfileBase, key)) &&
        wsApplied.Background == wsProfileBase.Background && wsApplied.Typography == wsProfileBase.Typography &&
        wsApplied.FontOverrides == wsProfileBase.FontOverrides && wsApplied.ExtendedShortcuts == wsProfileBase.ExtendedShortcuts &&
        wsApplied.MaskWindowsKey == wsProfileBase.MaskWindowsKey && wsApplied.RecordHistoryByDefault == wsProfileBase.RecordHistoryByDefault &&
        wsApplied.StatusAnnouncementLevel == wsProfileBase.StatusAnnouncementLevel && wsApplied.NotebookSpellCheck == wsProfileBase.NotebookSpellCheck &&
        wsApplied.Keybindings == wsProfileBase.Keybindings && wsApplied.StartCompact == wsProfileBase.StartCompact,
        "profile applies presentation keys only and preserves personalization, behavior, history and restrictions: " + wsProfile.Id);
}
var wsResearch = WorkspaceProfiles.Apply(wsProfileBase, WorkspaceProfiles.All.Single(profile => profile.Id == "research"));
Check(wsResearch.ComfortMode == "Reading tint" && wsResearch.ComfortStrength == 25 && wsResearch.NotebookPreviewZoom == 115 &&
    wsResearch.PlainNotebookPreview && wsResearch.HeadingSize == 30 && wsResearch.ShowProgressStrip &&
    WorkspaceProfiles.Preview(wsProfileBase, WorkspaceProfiles.Find("research")!).Count(change => change.Changed) > 0,
    "research profile sets readable notebook, capture and comfort presentation values");
WorkspaceLayoutPreviewResult wsNarrow = WorkspaceLayoutPreview.Evaluate(360, 125, "Compact");
WorkspaceLayoutPreviewResult wsWide = WorkspaceLayoutPreview.Evaluate(1200, 75, "Comfortable");
Check(wsNarrow.IsPreviewOnly && wsNarrow.Density == "Compact" && wsNarrow.EdgePadding == 4 && wsNarrow.Gap == 4 &&
    wsNarrow.OverflowControls.Length > 0 && wsNarrow.VisibleControls.Contains("More") &&
    wsNarrow.OverflowMarkers.Any(marker => marker.Contains("Overflow marker")) &&
    wsNarrow.Summary.Contains("overflow") && WorkspaceLayoutPreviewResult.ValidationNote.Contains("validated on Windows"),
    "responsive layout simulator reports narrow overflow markers and preview-only limits");
Check(wsWide.Density == "Comfortable" && wsWide.EdgePadding == 12 && wsWide.Gap == 8 &&
    wsWide.OverflowControls.Length == 0 && wsWide.VisibleControls.SequenceEqual(WorkspaceLayoutPreview.Controls) &&
    wsWide.OverflowMarkers.Single().Contains("No overflow"),
    "responsive layout simulator fits all representative controls at wide width");
WorkspaceLayoutPreviewResult wsClamped = WorkspaceLayoutPreview.Evaluate(100, 500, "unknown");
Check(wsClamped.WindowWidth == 320 && wsClamped.ZoomPercent == 125 && wsClamped.Density == "Standard" &&
    wsClamped.EffectiveWidth == 256 && WorkspaceDensity.Options.SequenceEqual(new[] { "Comfortable", "Standard", "Compact" }),
    "responsive layout simulator clamps bounds and falls back to standard density");

// Diagnostics, performance health and local offline readiness: proposals 050, 096 and 097.
string diagnosticProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
string diagnosticStorage = Path.Combine(string.IsNullOrEmpty(diagnosticProfile) ? Path.GetTempPath() : diagnosticProfile, "PrivateDiagnosticFolder", "Focus");
var diagnosticSnapshot = new WorkspaceDiagnosticSnapshot
{
    WebView2Available = true, WebView2Version = "123.0.0.0", ConfiguredResources = 2, OpenTabs = 1,
    LocalExecutableResources = 1, WebsiteResources = 1, EmbeddingObservation = "Configured resources stay explicit.",
    StorageAvailable = true, StorageDirectory = diagnosticStorage, StorageBytes = 1536, StorageFiles = 3,
    NotebookPages = 2, NotebookRevisions = 4, StorageObservation = "No pending checkpoint error is shown.",
    SpeechAvailable = true, InstalledVoices = 2, SpokenRemindersPreferred = true, SpeechObservation = "Voice lookup only.",
    SpellCheckPreferred = true, PersonalDictionaryWords = 5, SpellingObservation = "No spelling worker started."
};
WorkspaceDiagnosticReport[] diagnosticReports = WorkspaceDiagnosticCenter.Build(diagnosticSnapshot);
Check(diagnosticReports.Length == 5 && diagnosticReports.Select(report => report.Id).SequenceEqual(WorkspaceDiagnosticCenter.ReportIds) &&
    diagnosticReports.All(report => report.IsValid) && diagnosticReports.Single(report => report.Id == "webview2").Text.Contains("123.0.0.0") &&
    diagnosticReports.Single(report => report.Id == "storage").Text.Contains("1.5 KB") && diagnosticReports.Single(report => report.Id == "storage").Text.Contains("PrivateDiagnosticFolder") &&
    (diagnosticProfile.Length == 0 || !diagnosticReports.Single(report => report.Id == "storage").Text.Contains(diagnosticProfile, StringComparison.OrdinalIgnoreCase)) &&
    diagnosticReports.All(report => report.Text.Contains("Boundary:")) &&
    diagnosticReports.Single(report => report.Id == "embedding").Text.Contains("does not establish native embedding"),
    "diagnostic centre builds five redacted local sections with explicit boundaries");
WorkspaceDiagnosticReport[] diagnosticSelected = WorkspaceDiagnosticCenter.Select(diagnosticReports, new[] { "storage", "webview2", "unknown" });
string diagnosticText = WorkspaceDiagnosticCenter.Compose(diagnosticSelected);
Check(diagnosticSelected.Length == 2 && diagnosticSelected[0].Id == "webview2" && diagnosticSelected[1].Id == "storage" &&
    diagnosticText.StartsWith("# Workspace diagnostic centre", StringComparison.Ordinal) &&
    diagnosticText.Contains("[Local storage]", StringComparison.Ordinal) && !diagnosticText.Contains("[Local speech]", StringComparison.Ordinal) &&
    diagnosticText.Contains("not a compatibility", StringComparison.Ordinal) &&
    WorkspaceDiagnosticCenter.Compose(Array.Empty<WorkspaceDiagnosticReport>()).Contains("No report sections are selected.", StringComparison.Ordinal),
    "diagnostic centre selective copy and export compose only selected sections");
string diagnosticTempRoot = Path.Combine(Path.GetTempPath(), "diagnostic-redact");
string diagnosticTempFile = Path.Combine(diagnosticTempRoot, "Secret", "Focus.txt");
string diagnosticRedacted = WorkspaceDiagnosticCenter.RedactPath(diagnosticTempFile, diagnosticTempRoot);
Check(diagnosticRedacted.StartsWith("%LOCALROOT%", StringComparison.Ordinal) && diagnosticRedacted.EndsWith("Focus.txt", StringComparison.Ordinal) &&
    !diagnosticRedacted.Contains(diagnosticTempRoot, StringComparison.OrdinalIgnoreCase) &&
    WorkspaceDiagnosticCenter.RedactPath("") == "Not available" &&
    WorkspaceDiagnosticCenter.RedactPath("relative/file.txt") == "Relative path omitted",
    "diagnostic centre redacts private path roots and omits relative paths");
var performanceSamples = new[]
{
    WorkspacePerformanceHealth.Create("Notebook save preparation", 12.34567, " 2 pages, in-memory only "),
    WorkspacePerformanceHealth.Create("Notebook preview parse", 0.5, "short source"),
    new WorkspacePerformanceSample("Unknown metric", 1, "ignored"),
    new WorkspacePerformanceSample("Notebook preview render", double.NaN, "ignored")
};
string performanceText = WorkspacePerformanceHealth.Compose(performanceSamples);
Check(performanceSamples[0].IsValid && performanceSamples[0].Milliseconds > 12.345 && performanceSamples[0].Milliseconds < 12.346 &&
    performanceSamples[0].Display.Contains("12.346 ms", StringComparison.Ordinal) && performanceSamples[0].Display.Contains("2 pages", StringComparison.Ordinal) &&
    !performanceSamples[2].IsValid && !performanceSamples[3].IsValid &&
    performanceText.Contains("- Notebook save preparation:", StringComparison.Ordinal) && performanceText.Contains("- Notebook preview parse:", StringComparison.Ordinal) &&
    !performanceText.Contains("Unknown metric", StringComparison.Ordinal) && performanceText.Contains(WorkspacePerformanceHealth.Boundary, StringComparison.Ordinal) &&
    WorkspacePerformanceHealth.Summary(performanceSamples) == "2 on-demand metric(s) measured in the last sample; conditions are shown with each value." &&
    WorkspacePerformanceHealth.Compose(Array.Empty<WorkspacePerformanceSample>()).Contains("No on-demand sample has been measured", StringComparison.Ordinal),
    "performance health reports one on-demand sample with conditions and limits");
WorkspaceOfflineItem offlineResource = WorkspaceOfflineReadiness.CreateLocal("Local resource", "Reader", diagnosticTempFile, true, "Exists locally; not launched.");
var offlineItems = new[]
{
    offlineResource,
    WorkspaceOfflineReadiness.Create("Icon", "Docs", "Cached site icon", false, "No cached icon was observed; no network request is made."),
    WorkspaceOfflineReadiness.Create("Soundscape", "Rainfall", "Cached PCM recording", true, "Cached PCM recording is available offline."),
    new WorkspaceOfflineItem("Unknown", "Invalid", "Invalid", true, "Ignored")
};
WorkspaceOfflineReadinessReport offlineReport = WorkspaceOfflineReadiness.Evaluate(offlineItems);
Check(offlineReport.IsValid && offlineReport.Items.Length == 3 && offlineReport.AvailableCount == 2 && offlineReport.UnavailableCount == 1 &&
    !offlineReport.AllAvailable && !offlineResource.Reference.Contains(diagnosticTempRoot, StringComparison.OrdinalIgnoreCase) &&
    offlineResource.Reference.EndsWith("Focus.txt", StringComparison.Ordinal) &&
    offlineReport.Summary.Contains("2 of 3", StringComparison.Ordinal) && offlineReport.Summary.Contains("no website is probed", StringComparison.Ordinal) &&
    offlineReport.Text.Contains("Available offline", StringComparison.Ordinal) && offlineReport.Text.Contains("Needs attention", StringComparison.Ordinal) &&
    offlineReport.Text.Contains("never delays puzzle skipping or recovery", StringComparison.Ordinal) &&
    WorkspaceOfflineReadiness.Evaluate(Array.Empty<WorkspaceOfflineItem>()).Summary.Contains("Nothing was downloaded or scanned", StringComparison.Ordinal),
    "offline readiness reports explicit local items with redacted references and no network probing");

// Reading positions, local reading desk and reading ruler: proposals 017, 073 and 079.
Check(themeFamilies.Where(group => group.Key is "Quartz rooftop observatory" or "Saffron conservatory atlas").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Quartz rooftop observatory" or "Saffron conservatory atlas").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit reading-desk theme families");
string[] readingDeskRemediations = { "Cantaloupe clay dawn", "Glacier jade dawn", "Raspberry ink dusk", "Blackwater kelp",
    "Custard recipe card", "Cherry blossom paper", "Pistachio chalkboard", "Midnight tram upholstery", "Cobalt ink terminal",
    "Saffron cellar", "Pear sorbet ledger", "Snowfield porcelain" };
Check(readingDeskRemediations.Length == 12 && readingDeskRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),     "twelve reading-desk historical families individually remediated");
Check(themeFamilies.Where(group => group.Key is "Cobalt ferry almanac" or "Ochre apiary ledger").Count() == 2 &&
    themeFamilies.Where(group => group.Key is "Cobalt ferry almanac" or "Ochre apiary ledger").All(group => group.Count() == 8 &&
        group.Select(item => item.Colors.PaletteSubphase).Distinct().Count() == 8 &&
        group.All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
    "two wholly explicit task-library theme families");
string[] taskLibraryRemediations = { "Periwinkle slate dawn", "Petrol sonar dusk", "Mulberry phonograph", "Rainy aquarium glass",
    "Apricot terracotta wash", "Fig orchard evening", "Burnished olive brass", "Violet spectrometer", "Lilac sugar glass",
    "Faded cinema ticket", "Hydrangea drafting paper", "Mauve typewriter ribbon" };
Check(taskLibraryRemediations.Length == 12 && taskLibraryRemediations.All(name =>
    themeFamilies.Single(group => group.Key == name).All(item => item.Colors.IsValid && item.Colors.MinimumTextContrast >= 4.5 &&
        !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))), "twelve task-library historical families individually remediated");
Check(BrowserReadingSettings.RulerModeNames.Length == 3 && new BrowserReadingSettings().Css() == "",
    "reading ruler default is off and leaves authored CSS unchanged");
var rulerGuide = new BrowserReadingSettings(ReadingRulerMode: 1, ReadingRulerPosition: 120).Normalize();
string rulerGuideCss = rulerGuide.Css();
Check(rulerGuide.ReadingRulerMode == 1 && rulerGuide.ReadingRulerPosition == 90 &&
    rulerGuideCss.Contains("html::after", StringComparison.Ordinal) && rulerGuideCss.Contains("top: 90vh", StringComparison.Ordinal) &&
    rulerGuideCss.Contains("pointer-events: none", StringComparison.Ordinal),
    "reading ruler line guide is movable, CSS-only and top-level guarded");
string rulerParagraphCss = new BrowserReadingSettings(ReadingRulerMode: 2).Css();
Check(new BrowserReadingSettings(ReadingRulerMode: 99, ReadingRulerPosition: 1).Normalize() is { ReadingRulerMode: 2, ReadingRulerPosition: 10 } &&
    rulerParagraphCss.Contains(":not(:hover)", StringComparison.Ordinal) && rulerParagraphCss.Contains("opacity: .62", StringComparison.Ordinal) &&
    rulerParagraphCss.Contains("transition: opacity", StringComparison.Ordinal),
    "reading ruler paragraph emphasis is reversible CSS presentation with clamped bounds");
var readingSavedAt = new DateTimeOffset(2026, 12, 18, 9, 0, 0, TimeSpan.Zero);
var webReading = ReadingDesk.CreateWeb(Guid.NewGuid(), " https://example.org/article?q=1#old ", " Article ",
    ReadingDesk.HeadingLocator, " Methods ", 34.56, " Return to methods ", readingSavedAt, out string webReadingError);
Check(webReading is { IsValid: true } && webReading.Kind == ReadingDesk.WebKind &&
    webReading.Reference == "https://example.org/article?q=1#old" && webReading.PositionPercent == 34.6 &&
    webReadingError.Length == 0 && webReading.ListLabel.Contains("heading \"Methods\"", StringComparison.Ordinal) &&
    ReadingDesk.FormatDetails(webReading).Contains("Return to methods", StringComparison.Ordinal) &&
    ReadingDesk.SamePage(webReading.Reference, "https://example.org/article?q=1#new") &&
    !ReadingDesk.SamePage(webReading.Reference, "https://example.org/other"),
    "web reading bookmark validates URL, locator, note and fallback");
ReadingResumeResult webResumeMatch = ReadingDesk.PlanWebResume(webReading!, "https://example.org/article?q=1#new");
ReadingResumeResult webResumeMismatch = ReadingDesk.PlanWebResume(webReading!, "https://example.org/other");
Check(webResumeMatch.PageMatched && !webResumeMatch.UsedFallback && webResumeMatch.Message.Contains("Methods", StringComparison.Ordinal) &&
    !webResumeMismatch.PageMatched && webResumeMismatch.UsedFallback && webResumeMismatch.Message.Contains("Saved page differs", StringComparison.Ordinal) &&
    webResumeMismatch.Message.Contains("34.6%", StringComparison.Ordinal), "web reading resume validates page and reports fallback on change");
Check(ReadingDesk.CreateWeb(Guid.NewGuid(), "file:///tmp/page.html", "Page", ReadingDesk.ScrollLocator, "", 10, "note", readingSavedAt, out _) is null &&
    ReadingDesk.CreateWeb(Guid.NewGuid(), "https://example.org/", "Page", ReadingDesk.HeadingLocator, "", 10, "note", readingSavedAt, out string headingError) is null &&
    headingError.Length > 0 &&
    ReadingDesk.CreateWeb(Guid.NewGuid(), "https://example.org/", "Page", ReadingDesk.ScrollLocator, "", 10, "  ", readingSavedAt, out _) is null &&
    !new ReadingDeskBookmark(Guid.NewGuid(), ReadingDesk.WebKind, "https://example.org/", "Page", ReadingDesk.ScrollLocator, "stale", 10, "note", readingSavedAt).IsValid,
    "reading bookmark creation rejects unsupported addresses, empty locators and missing notes");
string readingTemp = Path.Combine(Path.GetTempPath(), "laf-reading-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(readingTemp);
try
{
    string markdownPath = Path.Combine(readingTemp, "Reading notes.md");
    string markdownText = "# Intro\nBody\n```\n# Fenced heading stays ignored\n```\n## Detail\nEnd";
    File.WriteAllText(markdownPath, markdownText, new System.Text.UTF8Encoding(false));
    LocalReadingDocument? localDoc = ReadingDesk.OpenText(markdownPath, out string localDocError);
    Check(localDoc is not null && localDocError.Length == 0 && localDoc.LineCount == 7 && localDoc.Outline.Length == 2 &&
        localDoc.Outline[0] == new ReadingOutlineEntry(1, 1, "Intro") && localDoc.Outline[1] == new ReadingOutlineEntry(6, 2, "Detail") &&
        File.ReadAllText(markdownPath) == markdownText, "local reading desk opens text read-only and parses Markdown headings");
    var textReading = ReadingDesk.CreateLocal(Guid.NewGuid(), markdownPath, "Reading notes", ReadingDesk.LineLocator, "6",
        ReadingDesk.PercentForLine(6, localDoc!.LineCount), "Detail section", readingSavedAt, out string textReadingError);
    var pdfReading = ReadingDesk.CreateLocal(Guid.NewGuid(), Path.Combine(readingTemp, "Paper.pdf"), "Paper", ReadingDesk.PageLocator,
        "p. 12", 0, "Methods and results", readingSavedAt, out string pdfReadingError);
    Check(textReading is { IsValid: true } && pdfReading is { IsValid: true } && textReadingError.Length == 0 && pdfReadingError.Length == 0 &&
        textReading.Kind == ReadingDesk.TextKind && pdfReading.Kind == ReadingDesk.PdfKind &&
        ReadingDesk.CreateLocal(Guid.NewGuid(), markdownPath, "Reading notes", ReadingDesk.PageLocator, "p. 1", 0, "note", readingSavedAt, out _) is null &&
        ReadingDesk.CreateLocal(Guid.NewGuid(), "relative/notes.md", "Notes", ReadingDesk.LineLocator, "1", 0, "note", readingSavedAt, out _) is null &&
        ReadingDesk.CreateLocal(Guid.NewGuid(), Path.Combine(readingTemp, "image.png"), "Image", ReadingDesk.PageLocator, "p. 1", 0, "note", readingSavedAt, out _) is null,
        "local reading positions validate path kind, line locator, PDF page locator and note");
    ReadingDesk.ResolveLine(6, 0, localDoc.LineCount, out int resolvedLine, out bool usedFallback);
    ReadingDesk.ResolveLine(99, 20, 9, out int fallbackLine, out bool fallbackUsed);
    Check(resolvedLine == 6 && !usedFallback && fallbackUsed && fallbackLine == 3 &&
        Math.Abs(ReadingDesk.PercentForLine(6, 7) - 83.33333333333333) < .0001,
        "local line resolution uses saved line and bounded percentage fallback when the document changed");
    Check(ReadingDesk.OpenText(Path.Combine(readingTemp, "missing.txt"), out string missingDocError) is null &&
        missingDocError.Contains("could not be found", StringComparison.Ordinal) &&
        ReadingDesk.OpenText(Path.Combine(readingTemp, "Paper.pdf"), out string pdfReadError) is null &&
        pdfReadError.Contains("PDF", StringComparison.Ordinal),
        "local reading desk reports missing or PDF documents without reading them");
    var readingOriginal = Array.Empty<ReadingDeskBookmark>();
    var readingFirst = new[] { webReading!, textReading!, pdfReading! };
    Check(ReadingDesk.ValidDeck(readingFirst) && !ReadingDesk.SameDeck(readingOriginal, readingFirst) &&
        !ReadingDesk.ValidDeck(new[] { webReading!, webReading! }) &&
        ReadingDesk.Filter(readingFirst, "methods", "Web").Length == 1 &&
        ReadingDesk.Filter(readingFirst, "", "PDF").Single().Id == pdfReading!.Id &&
        ReadingDesk.Summary(readingFirst).Contains("1 web", StringComparison.Ordinal) &&
        ReadingDesk.Summary(readingFirst).Contains("saved only when you choose Save bookmarks", StringComparison.Ordinal),
        "reading bookmark deck validation, filtering and explicit-save summary");
    var readingStore = new FocusLocalStore(readingTemp);
    Check(readingStore.LoadReadingBookmarks("Study").Length == 0, "reading bookmark store reads empty without creating data");
    readingStore.SaveReadingBookmarks("Study", readingOriginal, readingFirst);
    Check(readingStore.LoadReadingBookmarks("Study").SequenceEqual(readingFirst),
        "reading bookmark store saves and reloads explicit task-local positions");
    bool staleRejected = false;
    try { readingStore.SaveReadingBookmarks("Study", readingOriginal, new[] { webReading! }); }
    catch (IOException exception) { staleRejected = exception.Message.Contains("changed", StringComparison.Ordinal); }
    Check(staleRejected && readingStore.LoadReadingBookmarks("Study").SequenceEqual(readingFirst),
        "reading bookmark store rejects stale snapshots without overwriting");
    readingStore.SaveReadingBookmarks("Study", readingFirst, new[] { webReading!, textReading! });
    Check(readingStore.LoadReadingBookmarks("Study").Length == 2 && Directory.GetFiles(readingTemp, "*.bak").Length == 1,
        "reading bookmark store backs up the prior snapshot before an explicit update");
}
finally
{
    try { Directory.Delete(readingTemp, true); } catch (IOException) { }
}

// Task library: recurring task templates, task archive and restore, and resource template sets: proposals 082, 086 and 087.
var librarySavedAt = new DateTimeOffset(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);
var libraryToolLesson = new FocusTool("Lesson", "https://example.org/lesson", true);
var libraryToolSheet = new FocusTool("Worksheet", "https://example.org/sheet", true);
var libraryTask = new FocusTask("Maths practice", new[] { libraryToolLesson }, "Drill fractions", "");
var weeklyTemplate = TaskLibrary.CreateTemplate(Guid.NewGuid(), "Weekday maths", libraryTask,
    new[] { " Read chapter ", "", "Review notes" }, "weekly", librarySavedAt, out string libraryTemplateError);
Check(weeklyTemplate is { IsValid: true } && libraryTemplateError.Length == 0 && weeklyTemplate.Cadence == "Weekly" &&
    weeklyTemplate.ChecklistItems.SequenceEqual(new[] { "Read chapter", "Review notes" }) &&
    weeklyTemplate.Tools.Single() == libraryToolLesson && !ReferenceEquals(weeklyTemplate.Tools.Single(), libraryTask.Tools.Single()) &&
    weeklyTemplate.UsedPeriods.Length == 0 && TaskLibrary.ValidTaskDefinition(weeklyTemplate.TaskDefinition),
    "recurring task template validates, trims checklist defaults and copies resources independently");
Check(TaskLibrary.CreateTemplate(Guid.Empty, "Bad", libraryTask, null, "Weekly", librarySavedAt, out _) is null &&
    TaskLibrary.CreateTemplate(Guid.NewGuid(), " ", libraryTask, null, "Weekly", librarySavedAt, out _) is null &&
    TaskLibrary.CreateTemplate(Guid.NewGuid(), "Bad cadence", libraryTask, null, "Yearly", librarySavedAt, out _) is null &&
    TaskLibrary.CreateTemplate(Guid.NewGuid(), "Bad checklist", libraryTask, new[] { "line\nbreak" }, "Manual", librarySavedAt, out _) is null &&
    TaskLibrary.CreateTemplate(Guid.NewGuid(), "Reserved", new FocusTask("Task Type", Array.Empty<FocusTool>(), "", ""), null, "Manual", librarySavedAt, out _) is null,
    "task template rejects invalid names, cadence, multiline checklist defaults and reserved CSV header names");
var libraryPeriod = new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
Check(TaskLibrary.PeriodKey("Manual", libraryPeriod) == "" && TaskLibrary.PeriodKey("daily", libraryPeriod) == "2026-01-01" &&
    TaskLibrary.PeriodKey("Weekly", libraryPeriod) == "2026-W01" && TaskLibrary.PeriodKey("MONTHLY", libraryPeriod) == "2026-01" &&
    TaskLibrary.NormalizeCadence(" weekly ") == "Weekly" && TaskLibrary.NormalizeCadence("Yearly") == "",
    "template cadence produces explicit bounded period keys and never schedules sessions");
Check(TaskLibrary.InstanceProblem(weeklyTemplate, Array.Empty<FocusTask>(), "Maths practice", libraryPeriod, out string firstKey) is null &&
    firstKey == "2026-W01" &&
    TaskLibrary.InstanceProblem(weeklyTemplate, new[] { libraryTask }, "maths PRACTICE", libraryPeriod, out _)!.Contains("already uses this name", StringComparison.Ordinal) &&
    TaskLibrary.InstanceProblem(weeklyTemplate, Array.Empty<FocusTask>(), "Task Type", libraryPeriod, out _)!.Contains("reserved", StringComparison.Ordinal) &&
    TaskLibrary.InstanceProblem(weeklyTemplate, Array.Empty<FocusTask>(), "bad\nname", libraryPeriod, out _) is not null,
    "template instance checks duplicate active names, reserved header and malformed names");
var usedTemplate = TaskLibrary.MarkPeriodUsed(weeklyTemplate!, libraryPeriod);
Check(usedTemplate.UsedPeriods.SequenceEqual(new[] { "2026-W01" }) &&
    TaskLibrary.MarkPeriodUsed(usedTemplate, libraryPeriod).UsedPeriods.Length == 1 &&
    TaskLibrary.InstanceProblem(usedTemplate, Array.Empty<FocusTask>(), "Maths practice", libraryPeriod, out string repeatedKey)!.Contains("already issued", StringComparison.Ordinal) &&
    repeatedKey == "2026-W01" &&
    TaskLibrary.InstanceProblem(usedTemplate, Array.Empty<FocusTask>(), "Maths practice", libraryPeriod.AddDays(7), out string nextKey) is null &&
    nextKey == "2026-W02" &&
    TaskLibrary.TemplateEquals(usedTemplate, usedTemplate with { ChecklistItems = new[] { "Read chapter", "Review notes" } }) &&
    !TaskLibrary.TemplateEquals(usedTemplate, usedTemplate with { Cadence = "Daily" }) &&
    TaskLibrary.InstanceFromTemplate(usedTemplate, "Fresh maths").TaskName == "Fresh maths",
    "weekly template tracks issued periods, blocks same-period duplicates and produces independent instances");
var archivedMaths = TaskLibrary.CreateArchivedTask(Guid.NewGuid(), libraryTask, "Paused this term", librarySavedAt, out string archiveError);
Check(archivedMaths is { IsValid: true } && archiveError.Length == 0 && archivedMaths.Reason == "Paused this term" &&
    TaskLibrary.ArchiveEquals(archivedMaths, archivedMaths with { Task = libraryTask with { Tools = new[] { libraryToolLesson with { } } } }) &&
    TaskLibrary.CreateArchivedTask(Guid.NewGuid(), libraryTask, "bad\nnote", librarySavedAt, out _) is null &&
    TaskLibrary.CreateArchivedTask(Guid.NewGuid(), new FocusTask("Task Type", Array.Empty<FocusTool>(), "", ""), "", librarySavedAt, out _) is null,
    "archive entry validates definition and single-line note without copying local task data");
Check(TaskLibrary.RestoreConflict(archivedMaths, new[] { libraryTask }) is not null &&
    TaskLibrary.RestoreConflict(archivedMaths, new[] { libraryTask with { TaskName = "Other" } }) is null &&
    TaskLibrary.UniqueTaskName("Maths practice", new[] { libraryTask, new FocusTask("Maths practice 2", Array.Empty<FocusTool>(), "", "") }) == "Maths practice 3" &&
    TaskLibrary.UniqueTaskName("", Array.Empty<FocusTask>()) == "Restored task" &&
    TaskLibrary.FilterArchives(new[] { archivedMaths! }, "fractions paused").Length == 1 &&
    TaskLibrary.FilterArchives(new[] { archivedMaths! }, "unrelated").Length == 0 &&
    TaskLibrary.FormatArchivedTask(archivedMaths!).Contains("never deleted by archiving", StringComparison.Ordinal) &&
    TaskLibrary.FormatArchivedTask(archivedMaths!).Contains("never copied into this archive", StringComparison.Ordinal),
    "archive restore conflict resolution offers unique names and keeps task-local data out of the archive");
var resourceSet = TaskLibrary.CreateResourceSet(Guid.NewGuid(), "Lesson pack", new[] { libraryToolLesson, libraryToolSheet }, librarySavedAt, out string resourceSetError);
Check(resourceSet is { IsValid: true } && resourceSetError.Length == 0 &&
    TaskLibrary.CreateResourceSet(Guid.NewGuid(), "", new[] { libraryToolSheet }, librarySavedAt, out _) is null &&
    TaskLibrary.CreateResourceSet(Guid.NewGuid(), "Empty", Array.Empty<FocusTool>(), librarySavedAt, out _) is null &&
    TaskLibrary.CreateResourceSet(Guid.NewGuid(), "Duplicate", new[] { libraryToolSheet, libraryToolSheet with { Name = "worksheet" } }, librarySavedAt, out _) is null,
    "resource template set validates names, nonempty resources and duplicate descriptors");
string? applyError = TaskLibrary.ApplyResourceSet(libraryTask, resourceSet, new[] { 0, 1 }, out FocusTask? appliedTask, out int applyAdded, out int applySkipped);
Check(applyError is null && appliedTask is not null && applyAdded == 1 && applySkipped == 1 &&
    appliedTask.Tools.Count == 2 && appliedTask.Tools[1] == libraryToolSheet && libraryTask.Tools.Count == 1 &&
    TaskLibrary.ApplyResourceSet(libraryTask, resourceSet, new[] { 0 }, out FocusTask? unchangedTask, out int noAdded, out int noSkipped) is not null &&
    unchangedTask is null && noAdded == 0 && noSkipped == 1 &&
    TaskLibrary.ApplyResourceSet(libraryTask, resourceSet, Array.Empty<int>(), out _, out _, out _) is not null &&
    TaskLibrary.FilterResourceSets(new[] { resourceSet! }, "worksheet example").Length == 1 &&
    TaskLibrary.FilterResourceSets(new[] { resourceSet! }, "lesson").Length == 1 &&
    TaskLibrary.ResourceSetEquals(resourceSet, resourceSet with { Tools = new[] { libraryToolLesson with { }, libraryToolSheet with { } } }) &&
    TaskLibrary.FormatResourceSet(resourceSet!).Contains("never launches", StringComparison.Ordinal) &&
    TaskLibrary.FormatTemplate(usedTemplate, Array.Empty<FocusTask>(), libraryPeriod).Contains("current period 2026-W01", StringComparison.Ordinal),
    "applying a resource set copies only new descriptors, skips duplicates and never launches or attaches resources");
var libraryData = new TaskLibraryData(new[] { usedTemplate }, new[] { resourceSet! }, new[] { archivedMaths! });
var libraryDuplicate = new TaskLibraryData(new[] { usedTemplate, usedTemplate with { Id = Guid.NewGuid() } }, Array.Empty<TaskLibraryResourceSet>(), Array.Empty<TaskArchivedTask>());
var libraryChanged = libraryData with { Templates = new[] { usedTemplate with { SavedAt = librarySavedAt.AddMinutes(1) } } };
Check(libraryData.IsValid && !libraryDuplicate.IsValid && TaskLibrary.SameDeck(libraryData, libraryData with { }) &&
    !TaskLibrary.SameDeck(libraryData, libraryChanged) && !TaskLibrary.SameDeck(TaskLibraryData.Empty, libraryData) &&
    TaskLibrary.FilterTemplates(new[] { usedTemplate }, "weekday fractions").Length == 1 &&
    TaskLibrary.FilterTemplates(new[] { usedTemplate }, "daily").Length == 0,
    "task library validates unique identities and names, filters templates and compares snapshots field by field");
string taskLibraryTemp = Path.Combine(Path.GetTempPath(), "laf-library-" + Guid.NewGuid().ToString("N"));
try
{
    var libraryStore = new FocusLocalStore(taskLibraryTemp);
    Check(!Directory.Exists(taskLibraryTemp) && libraryStore.LoadTaskLibrary() is { Templates.Length: 0, ResourceSets.Length: 0, ArchivedTasks.Length: 0 } &&
        !Directory.Exists(taskLibraryTemp), "task library store reads empty without creating files or reading task-local content");
    libraryStore.SaveTemplate("Maths practice", new[] { new FocusStep("Read chapter", false) });
    string librarySummaryBefore = libraryStore.TaskLocalDataSummary("Maths practice");
    Check(librarySummaryBefore.Contains("1 associated task-local stored item", StringComparison.Ordinal) &&
        librarySummaryBefore.Contains("never copied into the archive or deleted", StringComparison.Ordinal),
        "task-local data summary counts associated items without reading or deleting them");
    libraryStore.SaveTaskLibrary(TaskLibraryData.Empty, libraryData);
    var reloadedLibrary = libraryStore.LoadTaskLibrary();
    Check(TaskLibrary.SameDeck(reloadedLibrary, libraryData) && reloadedLibrary.Templates.Single().UsedPeriods.SequenceEqual(new[] { "2026-W01" }) &&
        reloadedLibrary.ResourceSets.Single().Tools.Length == 2 && reloadedLibrary.ArchivedTasks.Single().Reason == "Paused this term",
        "task library store round-trips validated templates, resource sets and archive entries");
    bool libraryStaleRejected = false;
    try { libraryStore.SaveTaskLibrary(TaskLibraryData.Empty, libraryChanged); }
    catch (IOException exception) { libraryStaleRejected = exception.Message.Contains("changed", StringComparison.Ordinal); }
    Check(libraryStaleRejected && TaskLibrary.SameDeck(libraryStore.LoadTaskLibrary(), libraryData),
        "task library store rejects stale snapshots without overwriting explicit saved data");
    var libraryNext = libraryData with { ArchivedTasks = Array.Empty<TaskArchivedTask>() };
    libraryStore.SaveTaskLibrary(libraryData, libraryNext);
    Check(TaskLibrary.SameDeck(libraryStore.LoadTaskLibrary(), libraryNext) && File.Exists(Path.Combine(taskLibraryTemp, "task-library-v1.json.bak")) &&
        libraryStore.TaskLocalDataSummary("Maths practice").Contains("1 associated task-local stored item", StringComparison.Ordinal) &&
        libraryStore.LoadTemplate("Maths practice").Single().Text == "Read chapter",
        "task library store backs up the prior snapshot and leaves task-local notebooks, checkpoints and templates in place");
}
finally
{
    try { Directory.Delete(taskLibraryTemp, true); } catch (IOException) { }
}

// Local data safety: interruption recovery, selective local backup/restore and storage/revision management: proposals 041, 094 and 095; independent feature UX-LOCALDATA-001.
var safetyStamp = new DateTimeOffset(2026, 12, 18, 9, 30, 0, TimeSpan.Zero);
var safetyTool = new FocusTool("Lesson", "https://example.org/lesson", true);
var safetyTask = new FocusTask("Maths practice", new[] { safetyTool }, "Practise fractions", "");
var safetyTaskEdited = safetyTask with { Instructions = "Practise decimals" };
var safetyEssay = new FocusTask("Essay", Array.Empty<FocusTool>(), "Draft essay", "");
var safetyExtra = new FocusTask("Revision", Array.Empty<FocusTool>(), "Review notes", "");
Check(LocalDataSafety.SelectionProblem(new LocalDataBackupSelection(false, false, false, false, Array.Empty<string>())) is not null &&
    LocalDataSafety.SelectionProblem(new LocalDataBackupSelection(true, false, false, false, Array.Empty<string>())) is not null &&
    LocalDataSafety.SelectionProblem(new LocalDataBackupSelection(false, false, true, false, Array.Empty<string>())) is null &&
    LocalDataSafety.ValidArchivePath("payload/0001-settings.bin") &&
    !LocalDataSafety.ValidArchivePath("payload/../settings.bin") && !LocalDataSafety.ValidArchivePath("payload/0001-settings.exe") &&
    LocalDataSafety.IsValidTarget("settings", "workspace.json") && !LocalDataSafety.IsValidTarget("settings", "browser-cache.bin") &&
    LocalDataSafety.IsValidTarget("palette", "theme-favorites.json") &&
    LocalDataSafety.TaskTargetMatches("task-workspace-" + LocalDataSafety.TaskHash("Maths practice") + ".json", "maths practice") &&
    !LocalDataSafety.TaskTargetMatches("task-workspace-" + LocalDataSafety.TaskHash("Maths practice") + ".json", "Essay") &&
    LocalDataSafety.CompareEntry(new LocalDataBackupEntry("payload/0001-settings.bin", "settings", "", "workspace.json", 2, LocalDataSafety.Sha256(new byte[] { 1, 2 })),
        new byte[] { 1, 2 }, new byte[] { 1, 2 }) == LocalRestoreState.Same &&
    LocalDataSafety.CompareEntry(new LocalDataBackupEntry("payload/0001-settings.bin", "settings", "", "workspace.json", 2, LocalDataSafety.Sha256(new byte[] { 1, 2 })),
        new byte[] { 1, 3 }, null) == LocalRestoreState.Different,
    "local data validation rejects unsafe paths, categories, hashes and mismatched task targets");
var safetyMergeConflict = LocalDataSafety.MergeTaskDefinitions(new[] { safetyTask, safetyEssay }, new[] { safetyTaskEdited }, false);
var safetyMergeApproved = LocalDataSafety.MergeTaskDefinitions(new[] { safetyTask, safetyEssay }, new[] { safetyTaskEdited }, true);
var safetyMergeNew = LocalDataSafety.MergeTaskDefinitions(new[] { safetyTask, safetyEssay }, new[] { safetyExtra }, false);
Check(safetyMergeConflict.Error is not null && safetyMergeApproved.Error is null && safetyMergeApproved.Tasks.Length == 2 &&
    safetyMergeApproved.Tasks[0].Instructions == safetyTaskEdited.Instructions &&
    safetyMergeApproved.Tasks[1].TaskName == "Essay" && safetyMergeApproved.Tasks[1].Instructions == "Draft essay" &&
    safetyMergeNew.Error is null && safetyMergeNew.Tasks.Length == 3 && safetyMergeNew.Tasks[2].TaskName == "Revision" &&
    LocalDataSafety.CompareTaskDefinition(safetyExtra, null) == LocalRestoreState.New &&
    LocalDataSafety.CompareTaskDefinition(safetyTask, safetyTask) == LocalRestoreState.Same,
    "task-definition merge preserves unrelated tasks, blocks unreviewed conflicts and adds reviewed new tasks");
string safetyTemp = Path.Combine(Path.GetTempPath(), "laf-safety-" + Guid.NewGuid().ToString("N"));
try
{
    var safetyStore = new FocusLocalStore(safetyTemp);
    Check(!Directory.Exists(safetyTemp) && safetyStore.LoadInterruptedSession() is null && !Directory.Exists(safetyTemp),
        "interrupted-session notice reads empty without creating files");
    var safetySession = Guid.NewGuid();
    safetyStore.SaveInterruptedSession("Maths practice", safetySession, safetyStamp);
    var safetyNotice = safetyStore.LoadInterruptedSession();
    Check(safetyNotice is { IsValid: true } && safetyNotice.SessionId == safetySession && safetyNotice.TaskName == "Maths practice" && safetyNotice.StartedAt == safetyStamp &&
        !new InterruptedSessionMarker(Guid.Empty, "Maths practice", safetyStamp).IsValid &&
        !new InterruptedSessionMarker(Guid.NewGuid(), "bad\ntask", safetyStamp).IsValid,
        "interrupted-session marker round-trips explicit session identity and validates input");
    string markerPath = Path.Combine(safetyTemp, "interrupted-session-v1.json");
    File.WriteAllText(markerPath, "not valid json");
    bool badNoticeRejected = false;
    try { safetyStore.LoadInterruptedSession(); } catch (FormatException) { badNoticeRejected = true; }
    Check(badNoticeRejected, "malformed interruption notice is rejected with a visible error and no session start");
    safetyStore.ClearInterruptedSession();
    Check(safetyStore.LoadInterruptedSession() is null && !File.Exists(markerPath), "clearing the interruption notice removes only its marker");
    string safetyHash = LocalDataSafety.TaskHash("Maths practice");
    string safetyPaletteTarget = "task-palette-" + safetyHash + ".json";
    Guid safetyPageId = Guid.NewGuid();
    var safetyCheckpoint = new FocusTaskCheckpoint(new FocusProgress("pages", 4, 2, "Draft", 25), new[] { new FocusStep("Plan", true) }, "Parked item")
    {
        Notebook = "Notes",
        NotebookPages = new[] { new NotebookPage(safetyPageId, "Notes", "Current accepted text") },
        NotebookRevisions = new[] { new NotebookRevision(new NotebookPage(safetyPageId, "Notes", "Earlier accepted text"), safetyStamp) }
    };
    Check(safetyStore.SaveTaskCheckpoint("Maths practice", safetyCheckpoint) is null,
        "task checkpoint saves current notebook pages and retained revision batch");
    string safetyRevisionDirectory = Path.Combine(safetyTemp, "task-notebook-revisions-" + safetyHash);
    var loadedSafetyCheckpoint = safetyStore.LoadTaskCheckpoint("Maths practice");
    Check(Directory.Exists(safetyRevisionDirectory) && loadedSafetyCheckpoint is { NotebookRevisions.Length: 1 } &&
        loadedSafetyCheckpoint.NotebookPages.Single().Text == "Current accepted text",
        "checkpoint retains one linked revision without replacing current accepted page");
    var safetyRecovery = safetyStore.InspectRecovery("Maths practice");
    string safetyReport = LocalDataSafety.FormatRecoveryReport(safetyNotice!, safetyRecovery);
    Check(safetyRecovery.HasCheckpoint && safetyRecovery.NotebookPages == 1 && safetyRecovery.RevisionCount == 1 &&
        safetyReport.Contains("Pending-save limitation", StringComparison.Ordinal) &&
        safetyReport.Contains("Nothing was restarted automatically", StringComparison.Ordinal) &&
        safetyReport.Contains("cannot recover unsaved text", StringComparison.Ordinal),
        "recovery report states checkpoint details, retained revisions and honest pending-save limits");
    string configPath = Path.Combine(safetyTemp, "Configuration", "Contexts.csv");
    string initialConfig = FocusTasks.Serialize(new[] { safetyTask, safetyEssay });
    Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
    File.WriteAllText(configPath, initialConfig);
    string safetyWorkspacePath = Path.Combine(safetyTemp, "workspace.json");
    string safetyPalettePath = Path.Combine(safetyTemp, "theme-favorites.json");
    string safetyTaskPalettePath = Path.Combine(safetyTemp, safetyPaletteTarget);
    File.WriteAllText(safetyWorkspacePath, "{\"version\":1}");
    File.WriteAllText(safetyPalettePath, "{}");
    File.WriteAllText(safetyTaskPalettePath, "{}");
    File.WriteAllText(Path.Combine(safetyTemp, "secret.txt"), "excluded");
    File.WriteAllText(Path.Combine(safetyTemp, "last-task.json"), "\"Maths practice\"");
    File.WriteAllText(Path.Combine(safetyTemp, "browser-cache.bin"), "cache");
    var safetyInventory = safetyStore.ScanTaskStorage(new[] { "Maths practice" });
    Check(safetyInventory.Tasks.Length == 1 && safetyInventory.Tasks[0].RevisionFiles == 1 && safetyInventory.Tasks[0].RevisionCount == 1 &&
        safetyInventory.TotalBytes > 0 && safetyInventory.Summary.Contains("No automatic eviction or size ceiling", StringComparison.Ordinal) &&
        safetyInventory.Tasks[0].Details.Contains("Retained notebook revisions: 1", StringComparison.Ordinal),
        "storage inventory reports task-local files, revision batches and honest no-eviction boundaries");
    var safetySelection = new LocalDataBackupSelection(true, true, true, true, new[] { "Maths practice" });
    string backupPath = Path.Combine(safetyTemp, "backup", "safety.zip");
    var exportedManifest = safetyStore.ExportLocalBackup(backupPath, configPath, safetySelection, new[] { safetyTask, safetyEssay });
    Check(exportedManifest.IsValid && File.Exists(backupPath) &&
        exportedManifest.Entries.Any(entry => entry.Kind == "task-definitions" && entry.Target == "contexts.csv") &&
        exportedManifest.Entries.Any(entry => entry.Kind == "settings" && entry.Target == "workspace.json") &&
        exportedManifest.Entries.Any(entry => entry.Kind == "palette" && entry.Target == "theme-favorites.json") &&
        exportedManifest.Entries.Any(entry => entry.Kind == "palette" && entry.Task == "Maths practice" && entry.Target == safetyPaletteTarget) &&
        exportedManifest.Entries.Any(entry => entry.Kind == "notebook" && entry.Target == "task-checkpoint-" + safetyHash + ".json") &&
        exportedManifest.Entries.Any(entry => entry.Kind == "notebook" && entry.Target.StartsWith("task-notebook-revisions-" + safetyHash + "/", StringComparison.Ordinal)) &&
        exportedManifest.Entries.All(entry => entry.Target != "secret.txt" && entry.Target != "last-task.json" && entry.Target != "browser-cache.bin"),
        "selective backup manifest includes only selected allowlisted categories and excludes caches, session files and unknown files");
    string editedConfig = FocusTasks.Serialize(new[] { safetyTaskEdited, safetyEssay, safetyExtra });
    Check(FocusTasks.SaveConfiguration(configPath, initialConfig, editedConfig) is null,
        "local backup test setup edits current configuration with stale protection");
    string changedWorkspace = "{\"version\":2}";
    File.WriteAllText(safetyWorkspacePath, changedWorkspace);
    var safetyPreview = safetyStore.PreviewLocalRestore(backupPath, configPath);
    Check(safetyPreview.IsValid &&
        safetyPreview.Items.Any(item => item.Kind == "task-definitions" && item.Task == "Maths practice" && item.State == LocalRestoreState.Different) &&
        safetyPreview.Items.Any(item => item.Kind == "settings" && item.State == LocalRestoreState.Different) &&
        safetyPreview.ConflictCount >= 2 && safetyPreview.HasChanges,
        "restore preview lists task definition and workspace conflicts with explicit Different states");
    bool restoreBlocked = false;
    try { safetyStore.ApplyLocalRestore(backupPath, configPath, false); } catch (IOException) { restoreBlocked = true; }
    Check(restoreBlocked && File.ReadAllText(configPath).Contains("Practise decimals", StringComparison.Ordinal) &&
        File.ReadAllText(safetyWorkspacePath) == changedWorkspace,
        "restore without explicit approval blocks all differing entries and changes nothing");
    var safetyResult = safetyStore.ApplyLocalRestore(backupPath, configPath, true);
    var restoredSafetyConfig = FocusTasks.Parse(File.ReadAllText(configPath));
    Check(safetyResult.Added + safetyResult.Replaced >= 2 && safetyResult.Unchanged >= 1 &&
        File.ReadAllText(safetyWorkspacePath) == "{\"version\":1}" && File.Exists(safetyWorkspacePath + ".bak") &&
        File.ReadAllText(safetyWorkspacePath + ".bak") == changedWorkspace &&
        restoredSafetyConfig.Problems.Count == 0 && restoredSafetyConfig.Tasks.Count == 3 &&
        restoredSafetyConfig.Tasks.Single(task => task.TaskName == "Maths practice").Instructions == "Practise fractions" &&
        restoredSafetyConfig.Tasks.Single(task => task.TaskName == "Essay").Instructions == "Draft essay" &&
        restoredSafetyConfig.Tasks.Single(task => task.TaskName == "Revision").Instructions == "Review notes" &&
        File.Exists(Path.Combine(safetyTemp, "secret.txt")) && File.Exists(Path.Combine(safetyTemp, "browser-cache.bin")) &&
        File.Exists(Path.Combine(safetyTemp, "last-task.json")),
        "confirmed restore replaces reviewed conflicts with .bak copies, merges selected task definitions and preserves unrelated and unlisted local files");
    string tamperedPath = Path.Combine(safetyTemp, "backup", "tampered.zip");
    using (var sourceArchive = ZipFile.OpenRead(backupPath))
    using (var tamperedArchive = ZipFile.Open(tamperedPath, ZipArchiveMode.Create))
    {
        bool tamperedPayload = false;
        foreach (var sourceEntry in sourceArchive.Entries)
        {
            if (!tamperedPayload && sourceEntry.FullName.StartsWith("payload/", StringComparison.Ordinal))
            {
                using var tamperedStream = tamperedArchive.CreateEntry(sourceEntry.FullName).Open();
                tamperedStream.WriteByte(0xFF);
                tamperedPayload = true;
                continue;
            }
            using var sourceStream = sourceEntry.Open();
            using var destinationStream = tamperedArchive.CreateEntry(sourceEntry.FullName).Open();
            sourceStream.CopyTo(destinationStream);
        }
        Check(tamperedPayload, "tampered backup archive test setup changed one payload");
    }
    var tamperedPreview = safetyStore.PreviewLocalRestore(tamperedPath, configPath);
    Check(!tamperedPreview.IsValid && tamperedPreview.Error.Length > 0,
        "tampered backup payload fails integrity validation before any restore");
    string validSafetyConfig = File.ReadAllText(configPath);
    string malformedConfig = validSafetyConfig + "Malformed row with too few columns\n";
    File.WriteAllText(configPath, malformedConfig);
    var malformedPreview = safetyStore.PreviewLocalRestore(backupPath, configPath);
    bool malformedBlocked = false;
    try { safetyStore.ApplyLocalRestore(backupPath, configPath, true); } catch (InvalidOperationException) { malformedBlocked = true; }
    Check(!malformedPreview.IsValid && malformedPreview.Error.Contains("malformed", StringComparison.OrdinalIgnoreCase) &&
        malformedBlocked && File.ReadAllText(configPath) == malformedConfig,
        "malformed current task configuration blocks restore and is never rewritten or discarded");
    File.WriteAllText(configPath, validSafetyConfig);
    var beforeSafetyClear = safetyStore.LoadTaskCheckpoint("Maths practice");
    string? safetyClearWarning = safetyStore.ClearTaskRevisions("Maths practice");
    var afterSafetyClear = safetyStore.LoadTaskCheckpoint("Maths practice");
    Check(safetyClearWarning is null && beforeSafetyClear is not null && afterSafetyClear is not null &&
        afterSafetyClear.NotebookRevisions.Length == 0 && afterSafetyClear.NotebookRevisionHead is null &&
        afterSafetyClear.NotebookPages.Single().Text == "Current accepted text" &&
        afterSafetyClear.Progress == beforeSafetyClear.Progress && afterSafetyClear.Steps.SequenceEqual(beforeSafetyClear.Steps) &&
        afterSafetyClear.Parked == beforeSafetyClear.Parked && afterSafetyClear.Notebook == beforeSafetyClear.Notebook &&
        !Directory.Exists(safetyRevisionDirectory) && File.Exists(Path.Combine(safetyTemp, "secret.txt")),
        "explicit revision deletion clears retained history while preserving current accepted checkpoint content and unrelated files");
    var storageAfterSafetyClear = safetyStore.ScanTaskStorage(new[] { "Maths practice" });
    Check(storageAfterSafetyClear.Tasks.Single().RevisionCount == 0 && storageAfterSafetyClear.Tasks.Single().RevisionFiles == 0,
        "storage inventory reports cleared revisions without automatic eviction or ceiling");
}
finally
{
    try { Directory.Delete(safetyTemp, true); } catch (IOException) { }
}

// Workspace presentation cluster: proposals 043, 044 and 046.
Check(WorkspaceDensity.Options.SequenceEqual(new[] { "Comfortable", "Standard", "Compact" }) &&
    WorkspaceDensity.Profiles.Length == 3 && WorkspaceDensity.Profiles.All(profile => profile.MinimumHitTarget >= 28) &&
    WorkspaceDensity.Resolve(null).Name == "Standard" && WorkspaceDensity.Resolve("COMPACT").Name == "Compact" &&
    !WorkspaceDensity.IsValid("Tight") && WorkspaceDensity.ContentMargin(16, "Comfortable") == 20 &&
    WorkspaceDensity.ContentMargin(16, "Compact") == 12 && WorkspaceDensity.ContentMargin(0, "Compact") == 0 &&
    WorkspaceDensity.ContentMargin(30, "Comfortable") == 32 &&
    WorkspaceDensity.TabSpacing(2, "Compact") == 2 && WorkspaceDensity.TabSpacing(24, "Comfortable") == 24 &&
    WorkspaceDensity.TabVerticalSpacing(2, "Compact") == 2 && WorkspaceDensity.TabVerticalSpacing(12, "Comfortable") == 12 &&
    WorkspaceDensity.Summary("Compact").Contains("28 DIP"), "density presets clamp spacing and keep accessible hit targets independent of font and zoom");
var densityPreferences = WorkspacePreferences.Default with { DensityPreset = "Comfortable" };
Check(densityPreferences.IsValid && !(WorkspacePreferences.Default with { DensityPreset = "Invalid" }).IsValid &&
    WorkspaceSettingValues.Display(densityPreferences, WorkspaceSettingKey.DensityPreset) == "Comfortable" &&
    WorkspaceSettingsComparison.Build(densityPreferences, WorkspacePreferences.Default)
        .Single(row => row.Key == WorkspaceSettingKey.DensityPreset).DiffersFromSaved &&
    WorkspaceSettingValues.Apply(WorkspacePreferences.Default, WorkspaceSettingKey.DensityPreset, densityPreferences).DensityPreset == "Comfortable" &&
    WorkspaceProfiles.Apply(densityPreferences, WorkspaceProfiles.All[0]).DensityPreset == "Comfortable",
    "density preset persists in workspace settings, compares and resets independently from focus profiles");
Check(LocalDataSafety.SettingsFiles.Contains("command-toolbar-v1.json") && LocalDataSafety.SettingsFiles.Contains("dialog-geometry-v1.json") &&
    LocalDataSafety.SettingsFiles.Contains("document-export-profiles-v1.json") && LocalDataSafety.TaskFileKinds.Contains("research-inbox-v1") &&
    LocalDataSafety.TaskFileKinds.Contains("concept-board-v1"),
    "workspace chrome, export profile and research notes files join the explicit backup allowlist");
Check(WorkspaceCommandToolbar.Catalogue.Length == 10 && WorkspaceCommandToolbar.Catalogue.All(item =>
    WorkspaceCommandToolbar.IsKnown(item.Id) && !string.IsNullOrWhiteSpace(item.Label) && !string.IsNullOrWhiteSpace(item.Description)) &&
    !WorkspaceCommandToolbar.IsKnown("exit-session") && WorkspaceCommandToolbarState.Empty.IsValid,
    "secondary command catalogue is optional and excludes primary session or recovery controls");
var commandDraft = WorkspaceCommandToolbar.SetIncluded(WorkspaceCommandToolbarState.Empty, "history", true);
commandDraft = WorkspaceCommandToolbar.SetIncluded(commandDraft, "focus-tools", true);
commandDraft = WorkspaceCommandToolbar.SetIncluded(commandDraft, "focus-tools", true);
commandDraft = WorkspaceCommandToolbar.Move(commandDraft, "focus-tools", -1);
Check(commandDraft.IsValid && commandDraft.Commands.SequenceEqual(new[] { "focus-tools", "history" }) &&
    WorkspaceCommandToolbar.Move(commandDraft, "focus-tools", -1).Commands.SequenceEqual(commandDraft.Commands) &&
    WorkspaceCommandToolbar.SetIncluded(commandDraft, "unknown", true).Commands.SequenceEqual(commandDraft.Commands) &&
    WorkspaceCommandToolbar.SetIncluded(commandDraft, "history", false).Commands.SequenceEqual(new[] { "focus-tools" }) &&
    WorkspaceCommandToolbar.Same(commandDraft, new WorkspaceCommandToolbarState(1, new[] { "focus-tools", "history" })) &&
    !WorkspaceCommandToolbar.Same(commandDraft, WorkspaceCommandToolbarState.Empty) &&
    !new WorkspaceCommandToolbarState(1, new[] { "history", "history" }).IsValid &&
    !new WorkspaceCommandToolbarState(2, new[] { "history" }).IsValid &&
    WorkspaceCommandToolbar.Summary(WorkspaceCommandToolbarState.Empty).Contains("Primary footer") &&
    WorkspaceCommandToolbar.Summary(commandDraft).Contains("Focus tools") && WorkspaceCommandToolbar.Reset().Commands.Length == 0,
    "optional command composition validates, adds, removes, moves and resets without hiding primary controls");
Check(DialogGeometry.KeyFor("Lockdown_and_Focus.TaskLibraryWindow", "Task library · Private task") == "TaskLibraryWindow" &&
    DialogGeometry.KeyFor("Window", "Exit review · Private task") == "Exit review" &&
    DialogGeometry.KeyFor("Window", " ") == "Dialog" &&
    DialogGeometry.KeyFor("Window", "Title", "Custom:Key") == "Custom Key" &&
    DialogGeometry.CreateEntry("TaskLibraryWindow", 720, 520, 120, 90, true) is { IsValid: true } &&
    DialogGeometry.CreateEntry("TaskLibraryWindow", double.NaN, 500, 0, 0, true) is null &&
    DialogGeometry.CreateEntry("TaskLibraryWindow", 100, 100, 0, 0, true) is null,
    "dialog geometry keys avoid task titles and reject invalid dimensions");
var geometryArea = new DialogWorkArea(0, 0, 1280, 720);
var savedGeometry = new DialogGeometryEntry("TaskLibraryWindow", 600, 400, 5000, -200, true);
DialogPlacement geometryPlacement = DialogGeometry.Resolve(savedGeometry, geometryArea, 800, 500, 320, 240, double.PositiveInfinity, double.PositiveInfinity, 1);
Check(geometryPlacement.UsedSavedGeometry && geometryPlacement.HasPosition && geometryPlacement.Width == 600 && geometryPlacement.Height == 400 &&
    geometryPlacement.Left == 672 && geometryPlacement.Top == 8, "remembered off-screen dialog position clamps inside the current work area");
DialogPlacement oversizedPlacement = DialogGeometry.Resolve(new DialogGeometryEntry("Oversized", 5000, 4000, 20, 30, true),
    geometryArea, 700, 500, 320, 240, double.PositiveInfinity, double.PositiveInfinity, 1);
Check(oversizedPlacement.Width == 1264 && oversizedPlacement.Height == 704 && oversizedPlacement.Left == 8 && oversizedPlacement.Top == 8,
    "oversized dialog dimensions and disconnected-display locations clamp to monitor bounds");
DialogPlacement scaledPlacement = DialogGeometry.Resolve(savedGeometry, geometryArea, 600, 400, 360, 380, 1200, 700, 1.25);
Check(scaledPlacement.Width == 750 && scaledPlacement.Height == 500 && scaledPlacement.Left == 522 && scaledPlacement.Top == 8,
    "remembered logical dimensions scale with current zoom before clamping");
DialogPlacement centeredPlacement = DialogGeometry.Resolve(null, geometryArea, 600, 400, 320, 240, 900, 700, 1);
Check(!centeredPlacement.UsedSavedGeometry && !centeredPlacement.HasPosition && centeredPlacement.Left == 340 && centeredPlacement.Top == 160,
    "first-use dialogs center without implying a saved position");
var geometryBook = DialogGeometryBook.Empty.With(savedGeometry!);
Check(geometryBook.IsValid && geometryBook.With(new DialogGeometryEntry("TaskLibraryWindow", 650, 450, 100, 80, true)).Entries.Length == 1 &&
    geometryBook.With(new DialogGeometryEntry("OtherDialog", 640, 420, 100, 80, true)).Entries.Length == 2 &&
    DialogGeometry.SameBook(geometryBook, new DialogGeometryBook(1, geometryBook.Entries.ToArray())) &&
    !new DialogGeometryBook(1, new[] { savedGeometry!, savedGeometry! }).IsValid &&
    DialogGeometry.Summary(geometryBook).Contains("1 remembered"), "dialog geometry book replaces by stable key and validates uniqueness");
WorkspaceDensityProfile testProfile = WorkspaceDensity.Resolve("Comfortable");
Check(testProfile.MinimumHitTarget == 34 && testProfile.SectionGap == 10 && testProfile.ButtonPaddingX == 14,
    "comfortable density exposes representative preview spacing and hit targets");
string chromeTemp = Path.Combine(Path.GetTempPath(), "laf-chrome-" + Guid.NewGuid().ToString("N"));
try
{
    var chromeStore = new FocusLocalStore(chromeTemp);
    Check(!Directory.Exists(chromeTemp) && chromeStore.LoadWorkspaceCommandToolbar().Commands.Length == 0 &&
        chromeStore.LoadDialogGeometry().Entries.Length == 0, "workspace chrome stores read defaults without creating files");
    var emptyToolbar = WorkspaceCommandToolbarState.Empty;
    var savedToolbar = WorkspaceCommandToolbar.SetIncluded(emptyToolbar, "history", true);
    savedToolbar = WorkspaceCommandToolbar.SetIncluded(savedToolbar, "focus-tools", true);
    savedToolbar = WorkspaceCommandToolbar.Move(savedToolbar, "focus-tools", -1);
    chromeStore.SaveWorkspaceCommandToolbar(emptyToolbar, savedToolbar);
    Check(chromeStore.LoadWorkspaceCommandToolbar().Commands.SequenceEqual(new[] { "focus-tools", "history" }) &&
        File.Exists(Path.Combine(chromeTemp, "command-toolbar-v1.json")), "optional command toolbar round trip persists ordered commands");
    bool toolbarStaleBlocked = false;
    try { chromeStore.SaveWorkspaceCommandToolbar(emptyToolbar, WorkspaceCommandToolbar.SetIncluded(emptyToolbar, "compact", true)); }
    catch (IOException) { toolbarStaleBlocked = true; }
    Check(toolbarStaleBlocked && chromeStore.LoadWorkspaceCommandToolbar().Commands.SequenceEqual(savedToolbar.Commands),
        "optional command save rejects stale snapshots without overwriting");
    var resetToolbar = chromeStore.ResetWorkspaceCommandToolbar(savedToolbar);
    Check(resetToolbar.Commands.Length == 0 && chromeStore.LoadWorkspaceCommandToolbar().Commands.Length == 0 &&
        File.Exists(Path.Combine(chromeTemp, "command-toolbar-v1.json.bak")), "optional command reset clears commands and keeps a backup");
    chromeStore.SaveDialogGeometry(geometryBook);
    var loadedGeometry = chromeStore.LoadDialogGeometry();
    Check(loadedGeometry.Entries.Length == 1 && loadedGeometry.Find("TaskLibraryWindow") == savedGeometry,
        "remembered dialog geometry round trips by stable key");
    var updatedGeometry = geometryBook.With(new DialogGeometryEntry("OtherDialog", 640, 420, 100, 80, true));
    chromeStore.SaveDialogGeometry(updatedGeometry);
    Check(chromeStore.LoadDialogGeometry().Entries.Length == 2 &&
        File.Exists(Path.Combine(chromeTemp, "dialog-geometry-v1.json.bak")) &&
        File.ReadAllText(Path.Combine(chromeTemp, "dialog-geometry-v1.json.bak")).Contains("TaskLibraryWindow"),
        "dialog geometry saves a backup of the previous book");
    var resetGeometry = chromeStore.ResetDialogGeometry();
    Check(resetGeometry.Entries.Length == 0 && chromeStore.LoadDialogGeometry().Entries.Length == 0 &&
        File.Exists(Path.Combine(chromeTemp, "dialog-geometry-v1.json.bak")), "dialog geometry reset clears layouts and keeps a backup");
}
finally
{
    try { Directory.Delete(chromeTemp, true); } catch (IOException) { }
}

Check(NotebookSnippets.BuiltIn.Count >= 5 && NotebookSnippets.BuiltIn.Select(item => item.Id).Distinct().Count() == NotebookSnippets.BuiltIn.Count &&
    NotebookSnippets.BuiltIn.All(item => item.IsValid && item.Body.Length > 0) &&
    new[] { "Citation", "Code", "Note structure" }.All(category => NotebookSnippets.BuiltIn.Any(item => item.Category == category)) &&
    NotebookSnippets.ValidCatalogue(Array.Empty<NotebookSnippet>()) &&
    !NotebookSnippets.ValidCatalogue(new[] { NotebookSnippets.BuiltIn[0] }),
    "built-in plain-text snippets cover citations, code fences and note structures and stay read-only");
var snippetCitation = NotebookSnippets.BuiltIn.Single(item => item.Name == "Quotation citation shell");
Check(snippetCitation.Placeholders().SequenceEqual(new[] { "quote", "author", "title", "year", "locator" }) &&
    NotebookSnippets.Placeholders("{{author}} {{year}} {{author}}").SequenceEqual(new[] { "author", "year" }) &&
    NotebookSnippets.Render("{{quote}} — {{author}}", new Dictionary<string, string> { ["QUOTE"] = "Exact words", ["author"] = "Ada" }) == "Exact words — Ada" &&
    NotebookSnippets.Render("{{missing}}", null) == "{{missing}}" &&
    NotebookSnippets.MissingPlaceholders("{{a}} {{b}}", new Dictionary<string, string> { ["a"] = "x", ["b"] = "  " }).SequenceEqual(new[] { "b" }) &&
    NotebookSnippets.MissingPlaceholders("{{a}}", new Dictionary<string, string> { ["a"] = "x" }).Length == 0,
    "snippet placeholders render as plain text and require explicit non-empty values");
var customSnippet = NotebookSnippets.Create(Guid.NewGuid(), "  Source card  ", " Citation ", "> {{quote}}\n> — {{author}}", out string snippetCreateError);
Check(customSnippet is { IsValid: true } && customSnippet.Name == "Source card" && customSnippet.Category == "Citation" &&
    customSnippet.Body == "> {{quote}}\n> — {{author}}" && snippetCreateError.Length == 0 &&
    NotebookSnippets.Create(Guid.NewGuid(), "", "Citation", "body", out _) is null &&
    NotebookSnippets.Create(Guid.NewGuid(), "Bad", "Citation", "{{bad!}}", out _) is null &&
    NotebookSnippets.Edit(NotebookSnippets.BuiltIn[0], "x", "y", "z", out _) is null &&
    NotebookSnippets.Edit(customSnippet, "Source card 2", "Citation", "updated", out _) is { IsValid: true } editedSnippet && editedSnippet.Id == customSnippet!.Id,
    "snippet creation trims labels, rejects malformed placeholders and edits saved identities only");
var snippetCatalogue = new[] { customSnippet! };
Check(NotebookSnippets.ValidCatalogue(snippetCatalogue) &&
    !NotebookSnippets.ValidCatalogue(new[] { customSnippet!, NotebookSnippets.Create(Guid.NewGuid(), "source card", "citation", "other", out _)! }) &&
    NotebookSnippets.Filter(NotebookSnippets.BuiltIn.Concat(snippetCatalogue), "citation", "Citation").Length >= 3 &&
    NotebookSnippets.Filter(NotebookSnippets.BuiltIn.Concat(snippetCatalogue), "fence", "Code").Length == 1 &&
    NotebookSnippets.Categories(snippetCatalogue).SequenceEqual(new[] { "Citation" }) &&
    NotebookSnippets.Summary(customSnippet, false).Contains("Saved for this task") &&
    NotebookSnippets.Summary(customSnippet, false).Contains("plain text", StringComparison.OrdinalIgnoreCase) &&
    NotebookSnippets.SameCatalogue(snippetCatalogue, new[] { customSnippet! }) &&
    !NotebookSnippets.SameCatalogue(snippetCatalogue, Array.Empty<NotebookSnippet>()),
    "snippet catalogue validation, search, categories, summaries and stale comparison");
Check(DocumentExportProfiles.BuiltIn.Count >= 4 &&
    DocumentExportProfiles.BuiltIn.All(profile => DocumentExportProfiles.Validate(profile, out _)) &&
    DocumentExportProfiles.BuiltIn.Any(profile => profile.Format == DocumentExportFormats.Html && profile.Name.Contains("Study", StringComparison.OrdinalIgnoreCase)) &&
    DocumentExportProfiles.BuiltIn.Any(profile => profile.Format == DocumentExportFormats.Pdf && profile.Name.Contains("Research", StringComparison.OrdinalIgnoreCase)) &&
    DocumentExportProfiles.BuiltIn.Any(profile => profile.Format == DocumentExportFormats.Docx) &&
    DocumentExportProfiles.BuiltIn.Any(profile => profile.Format == DocumentExportFormats.Markdown) &&
    DocumentExportFormats.Canonical("htm") == DocumentExportFormats.Html && DocumentExportFormats.Extension("docx") == "docx" &&
    DocumentExportFormats.Filter("PDF").Contains("*.pdf") && DocumentExportFormats.Canonical("rtf").Length == 0,
    "built-in study, research, handout and Markdown export profiles cover all four formats");
var validExportProfile = DocumentExportProfiles.BuiltIn[0];
var copiedProfile = DocumentExportProfiles.CopyAs(validExportProfile, "  Custom report ", "pdf");
Check(DocumentExportProfiles.Validate(validExportProfile with { MarginMillimeters = 4 }, out _) == false &&
    DocumentExportProfiles.Validate(validExportProfile with { Format = "rtf" }, out _) == false &&
    DocumentExportProfiles.Validate(validExportProfile with { BodyFont = "Bad/Font" }, out _) == false &&
    DocumentExportProfiles.Validate(validExportProfile with { BodyPointSize = 30 }, out _) == false &&
    DocumentExportProfiles.Validate(validExportProfile with { LineSpacing = 3 }, out _) == false &&
    !DocumentExportProfiles.ValidCatalogue(new[] { validExportProfile }) &&
    copiedProfile.IsValid && copiedProfile.Id != validExportProfile.Id &&
    copiedProfile.Format == DocumentExportFormats.Pdf && copiedProfile.Name == "Custom report",
    "export profile validation rejects invalid bounds, fonts and duplicate built-in identities");
var exportProfile = copiedProfile with { IncludePageHeadings = true, PageBreakBetweenPages = true, IncludePrivateComments = false, IncludeTaskMetadata = false };
var exportPages = new[]
{
    new NotebookPage(Guid.NewGuid(), "First page", "# Heading\r\n\r\nVisible prose with **bold** and [link](https://example.com).\r\n<!-- hidden private note -->\r\n![remote](https://example.com/image.png)\r\n\r\n```html\r\n<!-- kept in code fence -->\r\n```\r\n\r\n<script>alert(1)</script>\r\n"),
    new NotebookPage(Guid.NewGuid(), "Second page", "Second page prose\r\n\r\n| A | B |\r\n| --- | --- |\r\n| 1 | 2 |\r\n")
};
var exportComment = new PassageComment(Guid.NewGuid(), exportPages[0].Id, "", "Visible prose", "Private comment note", false, DateTimeOffset.Now);
var markdownExport = DocumentExport.Build(new DocumentExportRequest("Private Task", exportProfile with { Format = DocumentExportFormats.Markdown },
    exportPages, new[] { exportComment }, DateTimeOffset.Parse("2026-12-18T10:00:00Z")), out string markdownExportError);
Check(markdownExport is { Format: "Markdown", Extension: "md" } && markdownExportError.Length == 0 &&
    markdownExport!.Bytes.Length > 0 && markdownExport.PreviewText.Contains("Visible prose", StringComparison.Ordinal) &&
    !markdownExport.PreviewText.Contains("hidden private note", StringComparison.Ordinal) &&
    !markdownExport.PreviewText.Contains("Private Task", StringComparison.Ordinal) &&
    !markdownExport.PreviewText.Contains("Private comment note", StringComparison.Ordinal) &&
    markdownExport.PreviewText.Contains("kept in code fence", StringComparison.Ordinal) &&
    markdownExport.PreviewText.Contains("# First page", StringComparison.Ordinal) &&
    markdownExport.PreviewText.Contains("\n---\n", StringComparison.Ordinal) &&
    markdownExport.Warnings.Any(warning => warning.Contains("Remote image not fetched", StringComparison.Ordinal)) &&
    markdownExport.Warnings.Any(warning => warning.Contains("Raw HTML", StringComparison.Ordinal)) &&
    markdownExport.Warnings.Any(warning => warning.Contains("Pipe tables", StringComparison.Ordinal)) &&
    exportPages[0].Text.Contains("hidden private note", StringComparison.Ordinal),
    "Markdown export excludes comments and metadata by default, reports assets and constructs and leaves source untouched");
var inclusiveExport = DocumentExport.Build(new DocumentExportRequest("Private Task", exportProfile with { Format = DocumentExportFormats.Markdown, IncludePrivateComments = true, IncludeTaskMetadata = true },
    exportPages, new[] { exportComment }, DateTimeOffset.Parse("2026-12-18T10:00:00Z")), out _);
Check(inclusiveExport is not null && inclusiveExport.PreviewText.Contains("Private Task", StringComparison.Ordinal) &&
    inclusiveExport.PreviewText.Contains("hidden private note", StringComparison.Ordinal) &&
    inclusiveExport.PreviewText.Contains("Private comment note", StringComparison.Ordinal) &&
    inclusiveExport.PreviewText.Contains("Source comment", StringComparison.Ordinal) &&
    inclusiveExport.PreviewText.Contains("Passage comment", StringComparison.Ordinal) &&
    inclusiveExport.PreviewText.Contains("Exported:", StringComparison.OrdinalIgnoreCase),
    "explicit comment and metadata opt-in includes source comments, passage comments and frontmatter");
var htmlProfile = exportProfile with { Format = DocumentExportFormats.Html, BodyFont = "Segoe UI", HeadingFont = "Georgia" };
var htmlExport = DocumentExport.Build(new DocumentExportRequest("Private Task", htmlProfile, exportPages, new[] { exportComment }, DateTimeOffset.Now), out _);
Check(htmlExport is not null && htmlExport.Format == "HTML" && htmlExport.Extension == "html" &&
    Encoding.UTF8.GetString(htmlExport.Bytes).Contains("<!DOCTYPE html>", StringComparison.Ordinal) &&
    Encoding.UTF8.GetString(htmlExport.Bytes).Contains("@page", StringComparison.Ordinal) &&
    Encoding.UTF8.GetString(htmlExport.Bytes).Contains("16mm", StringComparison.Ordinal) &&
    Encoding.UTF8.GetString(htmlExport.Bytes).Contains("Georgia", StringComparison.Ordinal) &&
    Encoding.UTF8.GetString(htmlExport.Bytes).Contains("First page", StringComparison.Ordinal) &&
    !Encoding.UTF8.GetString(htmlExport.Bytes).Contains("<img", StringComparison.OrdinalIgnoreCase) &&
    !Encoding.UTF8.GetString(htmlExport.Bytes).Contains("<script>", StringComparison.OrdinalIgnoreCase) &&
    Encoding.UTF8.GetString(htmlExport.Bytes).Contains("[Image not embedded: remote]", StringComparison.Ordinal) &&
    !Encoding.UTF8.GetString(htmlExport.Bytes).Contains("Private comment note", StringComparison.Ordinal) &&
    htmlExport.Warnings.Any(warning => warning.Contains("Remote image not fetched", StringComparison.Ordinal)),
    "HTML export embeds margins and typography, escapes raw HTML and never emits remote image elements");
var pdfExport = DocumentExport.Build(new DocumentExportRequest("Private Task", exportProfile with { Format = DocumentExportFormats.Pdf, PageBreakBetweenPages = true },
    exportPages, new[] { exportComment }, DateTimeOffset.Now), out _);
string pdfText = pdfExport is null ? "" : Encoding.ASCII.GetString(pdfExport.Bytes);
Check(pdfExport is not null && pdfText.StartsWith("%PDF-1.4", StringComparison.Ordinal) && pdfText.Contains("%%EOF", StringComparison.Ordinal) &&
    pdfText.Contains("/Type /Pages", StringComparison.Ordinal) && pdfText.Contains("First page", StringComparison.Ordinal) &&
    pdfText.Contains("Second page", StringComparison.Ordinal) && !pdfText.Contains("Private comment note", StringComparison.Ordinal) &&
    pdfExport.Warnings.Any(warning => warning.Contains("built-in PDF font", StringComparison.Ordinal)) &&
    pdfExport.PreviewText.Contains("Visible prose", StringComparison.Ordinal),
    "PDF export writes a structured built-in-font document with page breaks, preview and honest font warnings");
var docxExport = DocumentExport.Build(new DocumentExportRequest("Private Task", exportProfile with { Format = DocumentExportFormats.Docx },
    exportPages, new[] { exportComment }, DateTimeOffset.Now), out _);
string docxDocument = "";
bool docxStyles = false, docxCore = false;
if (docxExport is not null)
{
    using var docxStream = new MemoryStream(docxExport.Bytes);
    using var docxArchive = new ZipArchive(docxStream, ZipArchiveMode.Read);
    docxStyles = docxArchive.GetEntry("word/styles.xml") is not null;
    docxCore = docxArchive.GetEntry("docProps/core.xml") is not null;
    var entry = docxArchive.GetEntry("word/document.xml");
    if (entry is not null)
        using (var reader = new StreamReader(entry.Open(), Encoding.UTF8)) docxDocument = reader.ReadToEnd();
}
Check(docxExport is not null && docxExport.Extension == "docx" && docxArchiveContains(docxExport.Bytes) && docxStyles && !docxCore &&
    docxDocument.Contains("First page", StringComparison.Ordinal) && docxDocument.Contains("Visible prose", StringComparison.Ordinal) &&
    docxDocument.Contains("w:pgMar", StringComparison.Ordinal) && docxDocument.Contains("w:type=\"page\"", StringComparison.Ordinal) &&
    !docxDocument.Contains("Private Task", StringComparison.Ordinal) && !docxDocument.Contains("Private comment note", StringComparison.Ordinal) &&
    !docxDocument.Contains("hidden private note", StringComparison.Ordinal),
    "DOCX export writes a valid editable package with styles, margins, page breaks and default exclusion of comments and metadata");
var docxInclusive = DocumentExport.Build(new DocumentExportRequest("Private Task", exportProfile with { Format = DocumentExportFormats.Docx, IncludeTaskMetadata = true, IncludePrivateComments = true },
    exportPages, new[] { exportComment }, DateTimeOffset.Now), out _);
using (var inclusiveStream = new MemoryStream(docxInclusive!.Bytes))
using (var inclusiveArchive = new ZipArchive(inclusiveStream, ZipArchiveMode.Read))
{
    var coreEntry = inclusiveArchive.GetEntry("docProps/core.xml");
    string core = coreEntry is null ? "" : new StreamReader(coreEntry.Open(), Encoding.UTF8).ReadToEnd();
    Check(core.Contains("Private Task", StringComparison.Ordinal), "DOCX explicit metadata opt-in writes core task title");
}
Check(DocumentExport.Build(new DocumentExportRequest("Task", exportProfile, Array.Empty<NotebookPage>(), Array.Empty<PassageComment>(), DateTimeOffset.Now), out _) is null &&
    DocumentExport.Build(new DocumentExportRequest("Task", exportProfile with { MarginMillimeters = 1 }, exportPages, Array.Empty<PassageComment>(), DateTimeOffset.Now), out _) is null,
    "document export rejects empty selections and invalid profiles");
Check(NotebookSnippets.Filter(NotebookSnippets.BuiltIn, "citation").Length >= 2, "snippet search finds citation shells");
string writingExportTemp = Path.Combine(Path.GetTempPath(), "laf-writing-export-" + Guid.NewGuid().ToString("N"));
try
{
    var writingStore = new FocusLocalStore(writingExportTemp);
    string writingTask = "Private Task";
    Check(!Directory.Exists(writingExportTemp) && writingStore.LoadNotebookSnippets(writingTask).Length == 0 &&
        writingStore.LoadDocumentExportProfiles().Length == 0, "writing export stores read defaults without creating files");
    writingStore.SaveNotebookSnippets(writingTask, Array.Empty<NotebookSnippet>(), snippetCatalogue);
    Check(new FocusLocalStore(writingExportTemp).LoadNotebookSnippets(writingTask).SequenceEqual(snippetCatalogue) &&
        File.Exists(Path.Combine(writingExportTemp, "notebook-snippets-v1.json")) == false,
        "snippets round trip through the task-local store path");
    var storedSnippets = writingStore.LoadNotebookSnippets(writingTask);
    var updatedSnippets = storedSnippets.Append(NotebookSnippets.Create(Guid.NewGuid(), "Code note", "Code", "```\ncode\n```", out _)!).ToArray();
    writingStore.SaveNotebookSnippets(writingTask, storedSnippets, updatedSnippets);
    bool snippetStaleBlocked = false;
    try { writingStore.SaveNotebookSnippets(writingTask, storedSnippets, storedSnippets); }
    catch (IOException) { snippetStaleBlocked = true; }
    Check(writingStore.LoadNotebookSnippets(writingTask).Length == 2 &&
        Directory.EnumerateFiles(writingExportTemp, "notebook-snippets-v1-*.json*").Any(path => path.EndsWith(".bak", StringComparison.Ordinal)) && snippetStaleBlocked,
        "saved snippets keep a backup and reject stale snapshots");
    var savedProfile = exportProfile with { Id = Guid.NewGuid(), Name = "My export" };
    writingStore.SaveDocumentExportProfiles(Array.Empty<DocumentExportProfile>(), new[] { savedProfile });
    Check(writingStore.LoadDocumentExportProfiles().Single() == savedProfile &&
        File.Exists(Path.Combine(writingExportTemp, "document-export-profiles-v1.json")), "export profiles round trip");
    var changedProfile = savedProfile with { MarginMillimeters = 22 };
    writingStore.SaveDocumentExportProfiles(new[] { savedProfile }, new[] { changedProfile });
    bool profileStaleBlocked = false;
    try { writingStore.SaveDocumentExportProfiles(Array.Empty<DocumentExportProfile>(), Array.Empty<DocumentExportProfile>()); }
    catch (IOException) { profileStaleBlocked = true; }
    Check(writingStore.LoadDocumentExportProfiles().Single().MarginMillimeters == 22 &&
        File.Exists(Path.Combine(writingExportTemp, "document-export-profiles-v1.json.bak")) && profileStaleBlocked,
        "export profile updates keep a backup and reject stale snapshots");
}
finally
{
    try { Directory.Delete(writingExportTemp, true); } catch (IOException) { }
}
var inboxNow = new DateTimeOffset(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);
Guid inboxPageId = Guid.NewGuid();
ResearchInboxItem? stagedLink = ResearchInbox.Create(Guid.NewGuid(), "url", "Source", "https://example.org/a", "Note {{not rendered}}", inboxNow, inboxPageId, out string inboxError);
ResearchInboxItem? stagedExcerpt = ResearchInbox.Create(Guid.NewGuid(), "passage", "Quote", "Book", "Exact\r\ntext", inboxNow, null, out inboxError);
Check(stagedLink is { IsValid: true, IsLink: true } && stagedExcerpt is { IsValid: true, IsExcerpt: true } && inboxError.Length == 0 &&
    ResearchInbox.FormatForNotebook(stagedExcerpt!).Contains("Exact\r\ntext") &&
    ResearchInbox.Create(Guid.NewGuid(), "link", "", "https://example.org", "", inboxNow, null, out _) is null &&
    ResearchInbox.Create(Guid.NewGuid(), "excerpt", "Quote", "", "   ", inboxNow, null, out _) is null &&
    ResearchInbox.Create(Guid.NewGuid(), "link", "Bad\nTitle", "https://example.org", "", inboxNow, null, out _) is null,
    "research inbox validates explicit captures and preserves exact excerpt text");
ResearchInboxItem? editedInbox = ResearchInbox.Edit(stagedExcerpt, "Quote edited", "Book 2", "Exact\r\ntext", out string inboxEditError);
Check(editedInbox is { IsValid: true } && editedInbox.Id == stagedExcerpt!.Id && editedInbox.CapturedAt == inboxNow &&
    editedInbox.SourcePageId is null && inboxEditError.Length == 0, "research inbox edit keeps stable identity and source link");
var stagedItems = new[] { stagedLink!, editedInbox! };
Check(ResearchInbox.Filter(stagedItems, "quote", "Excerpt").Length == 1 && ResearchInbox.Filter(stagedItems, "", "Link").Single().Id == stagedLink!.Id &&
    ResearchInbox.Summary(stagedItems).Contains("staged capture") &&
    ResearchInbox.SourceDetails(stagedLink!, new Dictionary<Guid, string> { [inboxPageId] = "Notes page" }).Contains("Notes page") &&
    ResearchInbox.SourceDetails(editedInbox!, null).Contains("No notebook page association") &&
    ResearchInbox.ValidCatalogue(stagedItems) &&
    !ResearchInbox.ValidCatalogue(new[] { stagedItems[0], stagedItems[1] with { Id = stagedItems[0].Id } }) &&
    ResearchInbox.SameCatalogue(stagedItems, stagedItems.ToArray()) && !ResearchInbox.ValidKind("Note"),
    "research inbox filters, summarizes, validates and detects stale duplicates");
string inboxTemp = Path.Combine(Path.GetTempPath(), "laf-research-inbox-" + Guid.NewGuid().ToString("N"));
try
{
    var inboxStore = new FocusLocalStore(inboxTemp);
    string inboxTask = "Private Task";
    Check(!Directory.Exists(inboxTemp) && inboxStore.LoadResearchInbox(inboxTask).Length == 0,
        "research inbox store reads defaults without creating files");
    inboxStore.SaveResearchInbox(inboxTask, Array.Empty<ResearchInboxItem>(), stagedItems);
    Check(new FocusLocalStore(inboxTemp).LoadResearchInbox(inboxTask).SequenceEqual(stagedItems) &&
        Directory.EnumerateFiles(inboxTemp, "research-inbox-v1-*.json").Any(), "research inbox round trips in task-local storage");
    inboxStore.SaveResearchInbox(inboxTask, stagedItems, new[] { stagedLink! });
    bool inboxStaleBlocked = false;
    try { inboxStore.SaveResearchInbox(inboxTask, stagedItems, stagedItems); }
    catch (IOException) { inboxStaleBlocked = true; }
    Check(inboxStore.LoadResearchInbox(inboxTask).Length == 1 && inboxStaleBlocked &&
        Directory.EnumerateFiles(inboxTemp, "research-inbox-v1-*.json*").Any(path => path.EndsWith(".bak", StringComparison.Ordinal)),
        "research inbox keeps a backup and rejects stale queue snapshots");
}
finally
{
    try { Directory.Delete(inboxTemp, true); } catch (IOException) { }
}
RetainedNotePage searchRetainedPage = new("Alpha", Guid.NewGuid(), "Second page", "First line\nA needle here and needle again");
RetainedNoteSearchResult? retainedTitle = RetainedNoteSearch.SearchPage(new RetainedNoteSearchQuery("Second", "", RetainedNoteSearchField.Title), searchRetainedPage);
RetainedNoteSearchResult? retainedWhole = RetainedNoteSearch.SearchPage(new RetainedNoteSearchQuery("needle", "", RetainedNoteSearchField.Body, false, true), searchRetainedPage);
RetainedNoteSearchResult? retainedCase = RetainedNoteSearch.SearchPage(new RetainedNoteSearchQuery("NEEDLE", "", RetainedNoteSearchField.All, true, false), searchRetainedPage);
Check(RetainedNoteSearch.Validate(new RetainedNoteSearchQuery(" ")) is not null && RetainedNoteSearch.TaskMatchesFilter("Alpha", " alpha ") &&
    retainedTitle is { LineNumber: 0, TitleMatched: true } && retainedWhole is { LineNumber: 2, MatchCount: 2, TitleMatched: false } &&
    retainedCase is null, "retained note search validates literal whole-word, case and title/body fields");
Check(RetainedNoteSearch.SearchPage(new RetainedNoteSearchQuery("needle", "", RetainedNoteSearchField.Title), searchRetainedPage) is null &&
    RetainedNoteSearch.SearchPage(new RetainedNoteSearchQuery("needle", "", RetainedNoteSearchField.Body, true, false), searchRetainedPage) is null &&
    RetainedNoteSearch.FindBodyMatch("first\nneedle", new RetainedNoteSearchQuery("needle")) == 6 &&
    RetainedNoteSearch.LineNumberAt("a\r\nb", 3) == 2 &&
    RetainedNoteSearch.Snippet(new string('x', 300) + "needle" + new string('y', 40), 300, 6).Length <= RetainedNoteSearch.MaximumSnippetLength,
    "retained note search bounds snippets and computes source lines without full documents");
string retainedTemp = Path.Combine(Path.GetTempPath(), "laf-retained-search-" + Guid.NewGuid().ToString("N"));
try
{
    var retainedStore = new FocusLocalStore(retainedTemp);
    Guid secondRetainedPage = Guid.NewGuid();
    retainedStore.SaveTaskCheckpoint("Alpha", new FocusTaskCheckpoint(FocusProgress.Empty, Array.Empty<FocusStep>(), "")
    {
        Notebook = "Needle in alpha body\nSecond line",
        NotebookPages = new[] { new NotebookPage(secondRetainedPage, "Second page", "Another needle here") }
    });
    retainedStore.SaveTaskCheckpoint("Beta", new FocusTaskCheckpoint(FocusProgress.Empty, Array.Empty<FocusStep>(), "") { Notebook = "Beta has NEEDLE too" });
    retainedStore.SaveTaskCheckpoint("Gamma", new FocusTaskCheckpoint(FocusProgress.Empty, Array.Empty<FocusStep>(), "") { Notebook = "No match" });
    var retainedTasks = new[]
    {
        new FocusTask("Alpha", Array.Empty<FocusTool>(), "", ""),
        new FocusTask("Beta", Array.Empty<FocusTool>(), "", ""),
        new FocusTask("Gamma", Array.Empty<FocusTool>(), "", "")
    };
    RetainedNoteSearchOutcome alphaOutcome = RetainedNoteSearch.SearchTasks(new RetainedNoteSearchQuery("needle", "Alpha", RetainedNoteSearchField.Body, false, true), retainedTasks, retainedTemp);
    RetainedNoteSearchOutcome betaOutcome = RetainedNoteSearch.SearchTasks(new RetainedNoteSearchQuery("NEEDLE", "", RetainedNoteSearchField.Body, true, false), retainedTasks, retainedTemp);
    RetainedNoteSearchOutcome cancelledOutcome = RetainedNoteSearch.SearchTasks(new RetainedNoteSearchQuery("needle"), retainedTasks, retainedTemp, new CancellationToken(true));
    Check(alphaOutcome.Results.Length == 2 && alphaOutcome.Results.All(item => item.Task == "Alpha") &&
        alphaOutcome.Results.Any(item => item.PageId == Guid.Empty && item.LineNumber == 1) &&
        alphaOutcome.Results.Any(item => item.PageId == secondRetainedPage && item.Snippet.Contains("needle")) &&
        alphaOutcome.Results.All(item => item.Snippet.Length <= RetainedNoteSearch.MaximumSnippetLength) &&
        betaOutcome.Results.Length == 1 && betaOutcome.Results[0].Task == "Beta" &&
        RetainedNoteSearch.Summary(alphaOutcome).Contains("page(s) scanned") && cancelledOutcome.Cancelled &&
        cancelledOutcome.Results.Length == 0, "retained note search scans configured task checkpoints with filters, isolation and cancellation");
    string brokenHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("BROKEN TASK")));
    File.WriteAllText(Path.Combine(retainedTemp, "task-checkpoint-" + brokenHash + ".json"), "{not json");
    var brokenTasks = retainedTasks.Append(new FocusTask("Broken Task", Array.Empty<FocusTool>(), "", "")).ToArray();
    RetainedNoteSearchOutcome brokenOutcome = RetainedNoteSearch.SearchTasks(new RetainedNoteSearchQuery("needle"), brokenTasks, retainedTemp);
    Check(brokenOutcome.Errors.Length == 1 && brokenOutcome.Errors[0].Task == "Broken Task" && brokenOutcome.Results.Length == 3,
        "retained note search reports malformed task checkpoints without hiding valid task results");
}
finally
{
    try { Directory.Delete(retainedTemp, true); } catch (IOException) { }
}
Guid conceptFirstId = Guid.NewGuid(), conceptSecondId = Guid.NewGuid(), conceptPageId = Guid.NewGuid();
ConceptBoardNode? conceptFirst = ConceptBoard.CreateNode(conceptFirstId, "First idea", "Plain note", conceptPageId, 30, 40, out string conceptError);
ConceptBoardNode? conceptSecond = ConceptBoard.CreateNode(conceptSecondId, "Second idea", "", null, 200, 80, out conceptError);
ConceptBoardEdge? conceptEdge = ConceptBoard.CreateEdge(Guid.NewGuid(), conceptFirstId, conceptSecondId, "relates to", out conceptError);
Check(conceptFirst is { IsValid: true } && conceptSecond is { IsValid: true } && conceptEdge is { IsValid: true } && conceptError.Length == 0 &&
    ConceptBoard.CreateEdge(Guid.NewGuid(), conceptFirstId, conceptFirstId, "self", out _) is null &&
    ConceptBoard.CreateNode(Guid.NewGuid(), " ", "", null, 0, 0, out _) is null &&
    ConceptBoard.CreateNode(Guid.NewGuid(), "Outside", "", null, 9999, 0, out _) is null,
    "concept board validates nodes, positions, labeled edges and no self-links");
var conceptBoard1 = ConceptBoard.AddNode(ConceptBoard.Empty, conceptFirst!, out conceptError);
var conceptBoard2 = ConceptBoard.AddNode(conceptBoard1, conceptSecond!, out conceptError);
var conceptBoardWithEdge = ConceptBoard.AddEdge(conceptBoard2, conceptEdge!, out conceptError);
Check(ConceptBoard.ValidBoard(conceptBoardWithEdge) && ConceptBoard.AddEdge(conceptBoardWithEdge, conceptEdge! with { Id = Guid.NewGuid() }, out _) is null &&
    ConceptBoard.DeleteNode(conceptBoardWithEdge, conceptFirstId, false, out _, out _) is null &&
    ConceptBoard.DeleteEdge(conceptBoardWithEdge, conceptEdge!.Id, false, out _) is null,
    "concept board rejects duplicate or unconfirmed deletions");
ConceptBoardData? conceptAfterDelete = ConceptBoard.DeleteNode(conceptBoardWithEdge, conceptFirstId, true, out conceptError, out int conceptRemovedEdges);
ConceptBoardData? conceptMoved = ConceptBoard.NudgeNode(conceptBoardWithEdge, conceptFirstId, 1000, -1000, out conceptError);
Check(conceptAfterDelete is { Nodes.Length: 1, Edges.Length: 0 } && conceptRemovedEdges == 1 &&
    conceptMoved is not null && conceptMoved.Nodes[0].X == ConceptBoard.MaxX && conceptMoved.Nodes[0].Y == ConceptBoard.MinY &&
    ConceptBoard.NudgeNode(conceptBoardWithEdge, conceptFirstId, double.NaN, 0, out _) is null &&
    ConceptBoard.ZoomBy(new ConceptBoardViewport(), 5).Zoom == ConceptBoard.MaxZoom &&
    ConceptBoard.PanBy(new ConceptBoardViewport(), 1000, -1000).PanX == ConceptBoard.PanLimit &&
    ConceptBoard.Project(conceptFirst!, new ConceptBoardViewport(1, 10, 20)) == (40d, 60d),
    "concept board explicit deletion removes incident edges and movement, zoom and pan clamp safely");
var conceptPages = new[] { new NotebookPage(conceptPageId, "Linked page", "Body") };
ConceptBoardNode? conceptMissing = ConceptBoard.CreateNode(Guid.NewGuid(), "Missing", "", Guid.NewGuid(), 10, 10, out conceptError);
string conceptText = ConceptBoard.TextAlternative(conceptBoardWithEdge, conceptPages);
Check(ConceptBoard.PageState(conceptFirst, conceptPages) == ConceptPageState.Linked &&
    ConceptBoard.PageState(conceptSecond, conceptPages) == ConceptPageState.Unlinked &&
    ConceptBoard.PageState(conceptMissing, conceptPages) == ConceptPageState.Missing &&
    ConceptBoard.NodeLabel(conceptFirst, conceptPages).Contains("Linked page") &&
    ConceptBoard.NodeLabel(conceptMissing, conceptPages).Contains("missing linked page") &&
    conceptText.Contains("First idea") && conceptText.Contains("relates to") &&
    conceptText.Contains("No automatic relationships") && conceptText.Contains("Labeled edges") &&
    ConceptBoard.Summary(conceptBoardWithEdge, conceptPages).Contains("1 linked page") &&
    ConceptBoard.SameBoard(conceptBoardWithEdge, new ConceptBoardData(conceptBoardWithEdge!.Nodes.ToArray(), conceptBoardWithEdge.Edges.ToArray())) &&
    !ConceptBoard.ValidBoard(new ConceptBoardData(conceptBoardWithEdge.Nodes, new[] { conceptEdge!, conceptEdge! with { Id = Guid.NewGuid() } })),
    "concept board preserves stable page references, accessible text alternative and no semantic claims");
string conceptTemp = Path.Combine(Path.GetTempPath(), "laf-concept-board-" + Guid.NewGuid().ToString("N"));
try
{
    var conceptStore = new FocusLocalStore(conceptTemp);
    string conceptTask = "Private Task";
    Check(!Directory.Exists(conceptTemp) && conceptStore.LoadConceptBoard(conceptTask) is { Nodes.Length: 0, Edges.Length: 0 },
        "concept board store reads empty defaults without creating files");
    conceptStore.SaveConceptBoard(conceptTask, ConceptBoard.Empty, conceptBoardWithEdge!);
    Check(ConceptBoard.SameBoard(new FocusLocalStore(conceptTemp).LoadConceptBoard(conceptTask), conceptBoardWithEdge) &&
        Directory.EnumerateFiles(conceptTemp, "concept-board-v1-*.json").Any(), "concept board round trips in task-local storage");
    conceptStore.SaveConceptBoard(conceptTask, conceptBoardWithEdge!, conceptMoved!);
    bool conceptStaleBlocked = false;
    try { conceptStore.SaveConceptBoard(conceptTask, ConceptBoard.Empty, ConceptBoard.Empty); }
    catch (IOException) { conceptStaleBlocked = true; }
    Check(ConceptBoard.SameBoard(conceptStore.LoadConceptBoard(conceptTask), conceptMoved) && conceptStaleBlocked &&
        Directory.EnumerateFiles(conceptTemp, "concept-board-v1-*.json*").Any(path => path.EndsWith(".bak", StringComparison.Ordinal)),
        "concept board keeps a backup and rejects stale snapshots");
}
finally
{
    try { Directory.Delete(conceptTemp, true); } catch (IOException) { }
}
// Puzzle studio cluster: proposals 056, 058, 059, 098, 099 and 100; independent feature UX-PUZZLESTUDIO-001.
Check(PuzzleCatalogue.Families.Count == FocusExitPuzzleSpec.SelectableFamilyCount &&
        PuzzleCatalogue.Families.Count == 810 && PuzzleCatalogue.Summary().TotalFamilies == 810 &&
    PuzzleCatalogue.Summary().Groups.Count == 9 && PuzzleCatalogue.Summary().Groups.All(group => group.Count == 90) &&
    PuzzleCatalogue.IsSelectable(128) && !PuzzleCatalogue.IsSelectable(129) &&
    PuzzleCatalogue.Find(128).VariantCount == 17 && PuzzleCatalogue.Find(128).IdLabel.Contains("17 variant IDs") &&
    PuzzleCatalogue.Find(664).Name == "Sum of consecutive squares" && PuzzleCatalogue.Find(664).Parameters.Length > 0 &&
    PuzzleCatalogue.Filter("consecutive squares", null, null).Length == 1 &&
    PuzzleCatalogue.Filter(null, "Numerical", null).All(info => info.Category == "Numerical") &&
    PuzzleCatalogue.Filter(null, null, PuzzleDifficulty.Advanced).All(info => info.BaselineDifficulty == PuzzleDifficulty.Advanced) &&
    PuzzleCatalogue.Example(664, null).Puzzle.Question == PuzzleCatalogue.Example(664, null).Puzzle.Question &&
    !PuzzleCatalogue.TryParseDifficulty("1", out _) && PuzzleCatalogue.TryParseDifficulty(" advanced ", out var parsedTier) && parsedTier == PuzzleDifficulty.Advanced,
    "puzzle collection catalogues only selectable families with category, variants, parameters, filters and deterministic examples");
int calibrationSeed = 12345;
Check(PuzzleDifficultyCalibration.Replay(664, calibrationSeed, PuzzleDifficulty.Standard) ==
        FocusExitPuzzleSpec.Generate(new Random(calibrationSeed), 664) &&
    PuzzleDifficultyCalibration.Replay(664, calibrationSeed, PuzzleDifficulty.Gentle) ==
        PuzzleDifficultyCalibration.Replay(664, calibrationSeed, PuzzleDifficulty.Gentle) &&
    PuzzleDifficultyCalibration.Replay(664, calibrationSeed, PuzzleDifficulty.Advanced) ==
        PuzzleDifficultyCalibration.Replay(664, calibrationSeed, PuzzleDifficulty.Advanced),
    "difficulty calibration leaves standard draws unchanged and replays candidate tiers deterministically");
PuzzleDifficultyEntry[] calibrationEntries = PuzzleDifficultyCalibration.SetDifficulty(Array.Empty<PuzzleDifficultyEntry>(), 1, PuzzleDifficulty.Gentle);
calibrationEntries = PuzzleDifficultyCalibration.SetDifficulty(calibrationEntries, 664, PuzzleDifficulty.Advanced);
var calibrationRemoved = PuzzleDifficultyCalibration.SetDifficulty(calibrationEntries, 1, null);
Check(PuzzleDifficultyCalibration.ValidPreferences(calibrationEntries) && calibrationEntries.Length == 2 &&
    calibrationEntries[0].FamilyId == 1 && calibrationEntries[1].FamilyId == 664 &&
    calibrationRemoved.Length == 1 && calibrationRemoved[0].FamilyId == 664 &&
    PuzzleDifficultyCalibration.SamePreferences(calibrationEntries, calibrationEntries.Reverse().ToArray()) &&
    PuzzleDifficultyCalibration.EffectiveDifficulty(calibrationEntries, 664) == PuzzleDifficulty.Advanced &&
    PuzzleDifficultyCalibration.EffectiveDifficulty(calibrationEntries, 4) == PuzzleCatalogue.Find(4).BaselineDifficulty &&
    !PuzzleDifficultyCalibration.ValidPreferences(new[] { new PuzzleDifficultyEntry(129, "Gentle") }) &&
    !PuzzleDifficultyCalibration.ValidPreferences(new[] { new PuzzleDifficultyEntry(1, "Gentle"), new PuzzleDifficultyEntry(1, "Advanced") }),
    "calibration preferences validate selectable unique families, baseline fallback and sorted replacement");
Check(PuzzleSeedCodec.TryParse("LDF-1-664-12345-advanced", out var parsedChallenge, out string seedError) &&
    parsedChallenge is not null && seedError.Length == 0 && parsedChallenge.Code == "LDF-1-664-12345-advanced" &&
    PuzzleSeedCodec.Replay(parsedChallenge) == PuzzleDifficultyCalibration.Replay(664, calibrationSeed, PuzzleDifficulty.Advanced) &&
    PuzzleSeedCodec.Describe(parsedChallenge).Contains("Generator version: 1") &&
    PuzzleSeedCodec.Describe(parsedChallenge).Contains("reviewed local fixture") &&
    !PuzzleSeedCodec.TryParse("LDF-2-664-12345-advanced", out _, out _) &&
    !PuzzleSeedCodec.TryParse("LDF-1-129-12345-standard", out _, out _) &&
    !PuzzleSeedCodec.TryParse("LDF-1-664--1-standard", out _, out _) &&
    !PuzzleSeedCodec.TryParse("LDF-1-664-12345-2", out _, out _),
    "seed challenge codes round trip, replay exactly and reject unsupported versions, variants and invalid fields");
var rulebookEntry = PuzzleRulebook.Entry(128);
Check(rulebookEntry.FamilyId == 128 && rulebookEntry.ExampleQuestion.Contains("Accessible cabinet text board") &&
    rulebookEntry.ExampleQuestion.Contains("Direct damage preview") && rulebookEntry.AnswerMode.Contains("Cabinet board") &&
    rulebookEntry.Rules.Contains("no mods") && rulebookEntry.Keyboard.Contains("Alt+1") &&
    PuzzleRulebook.SigilReference().Length > 0 && PuzzleRulebook.SigilReference().Select(row => row.Name).Distinct().Count() == PuzzleRulebook.SigilReference().Length &&
    PuzzleRulebook.Coverage("Airborne") == InscryptionSliderBoard.SigilCoverage("Airborne") &&
    PuzzleRulebook.Entry(664).ExampleQuestion.Length > 0,
    "accessible rulebook ties every family to live examples, keyboard controls, sigil coverage and text board alternatives");
var fixtureResults = PuzzleSandbox.Fixtures.Select(PuzzleSandbox.Run).ToArray();
Check(PuzzleSandbox.Fixtures.Count == 5 && fixtureResults.All(result => result.Passed && result.Steps.Count >= 2) &&
    fixtureResults.Any(result => result.Fixture.Counterexample && !result.MatchesClaim) &&
    fixtureResults.All(result => PuzzleFixtureResult.Boundary.Contains("never gates exit")),
    "puzzle sandbox runs reviewed fixtures and counterexamples without session, network or file dependency");
var bossEncounter = new PuzzleBossEncounter(BossDifficulty.Standard, 4);
Check(bossEncounter.TurnCount == 3 && bossEncounter.TargetDamage == 12 && bossEncounter.CurrentOptions.Length == 3 &&
    bossEncounter.CurrentOptions.All(option => option.Preview.Contains("direct damage") && option.BoardText.Contains("Direct damage preview")) &&
    bossEncounter.Resolve(-1).Contains("Choose one") && !bossEncounter.Finished,
    "optional boss encounter previews three turn plans and validates explicit choices");
for (int turn = 0; turn < 3; turn++) bossEncounter.Resolve(0);
var skippedBoss = new PuzzleBossEncounter(BossDifficulty.Challenging, 7);
skippedBoss.Skip();
Check(bossEncounter.Finished && bossEncounter.CurrentOptions.Length == 0 &&
    bossEncounter.Summary.Contains("Encounter complete") && skippedBoss.TargetDamage == 16 &&
    skippedBoss.Finished && skippedBoss.Skipped && skippedBoss.Summary.Contains("Nothing further is required") &&
    new PuzzleBossEncounter(BossDifficulty.Gentle, 4).TargetDamage == 8 &&
    new PuzzleBossEncounter(BossDifficulty.Standard, 4).CurrentOptions.Select(option => option.Id)
        .SequenceEqual(bossEncounter.CurrentOptions.Select(option => option.Id)) == false,
    "boss encounter completes three turns without requiring a win and skips immediately");
Check(LocalDataSafety.TaskFileKinds.Contains("puzzle-calibration-v1") &&
    LocalDataSafety.TaskFileKinds.Contains("break-suggestions-v1") && LocalDataSafety.TaskFileKinds.Contains("tool-purposes-v1") &&
    LocalDataSafety.TaskFileKinds.Contains("workspace-snapshots-v1"),
    "workspace review and earlier optional stores join the explicit backup allowlist");
string puzzleTemp = Path.Combine(Path.GetTempPath(), "laf-puzzle-studio-" + Guid.NewGuid().ToString("N"));
try
{
    var puzzleStore = new FocusLocalStore(puzzleTemp);
    Check(!Directory.Exists(puzzleTemp) && puzzleStore.LoadPuzzleCalibration("Private Task").Length == 0,
        "puzzle calibration store reads empty defaults without creating files");
    puzzleStore.SavePuzzleCalibration("Private Task", Array.Empty<PuzzleDifficultyEntry>(), calibrationEntries);
    var loadedCalibration = new FocusLocalStore(puzzleTemp).LoadPuzzleCalibration("Private Task");
    Check(PuzzleDifficultyCalibration.SamePreferences(loadedCalibration, calibrationEntries) &&
        Directory.EnumerateFiles(puzzleTemp, "puzzle-calibration-v1-*.json").Any(), "puzzle calibration round trips in task-local storage");
    puzzleStore.SavePuzzleCalibration("Private Task", calibrationEntries, calibrationRemoved);
    bool calibrationStaleBlocked = false;
    try { puzzleStore.SavePuzzleCalibration("Private Task", Array.Empty<PuzzleDifficultyEntry>(), Array.Empty<PuzzleDifficultyEntry>()); }
    catch (IOException) { calibrationStaleBlocked = true; }
    Check(calibrationStaleBlocked && puzzleStore.LoadPuzzleCalibration("Private Task").Length == 1 &&
        Directory.EnumerateFiles(puzzleTemp, "puzzle-calibration-v1-*.json*").Any(path => path.EndsWith(".bak", StringComparison.Ordinal)),
        "puzzle calibration keeps a backup and rejects stale snapshots");
}
finally
{
    try { Directory.Delete(puzzleTemp, true); } catch (IOException) { }
}
Check(LocalDataSafety.TaskFileKinds.Contains("break-suggestions-v1") && LocalDataSafety.TaskFileKinds.Contains("tool-purposes-v1"),
    "break activity and tool purpose stores use explicit local task files");
Check(BreakSuggestions.Active(BreakSuggestionPreferences.Default).Length == BreakSuggestions.All.Count &&
    BreakSuggestions.Pick(BreakSuggestionPreferences.Default, 0)?.Id == "water" &&
    BreakSuggestions.Pick(new BreakSuggestionPreferences(true, new[] { "bad" }, ""), 0) is null,
    "optional break suggestions cycle built-ins by default");
var suggestionPrefs = BreakSuggestionPreferences.Default;
suggestionPrefs = BreakSuggestions.SetHidden(suggestionPrefs, "water", true);
suggestionPrefs = BreakSuggestions.SetHidden(suggestionPrefs, "movement", true);
suggestionPrefs = suggestionPrefs with { CustomText = "  Walk to the window  " };
Check(suggestionPrefs.IsValid && BreakSuggestions.Active(suggestionPrefs).All(item => item.Id is not ("water" or "movement")) &&
    BreakSuggestions.Active(suggestionPrefs).Last() is { Id: "custom", Title: "Your suggestion" } customPick &&
    customPick.Detail == "Walk to the window" &&
    BreakSuggestions.Pick(suggestionPrefs with { Enabled = false }, 0) is null,
    "break suggestion hide, custom text and disable settings stay optional");
var purposeSet = ToolPurposes.Set(Array.Empty<ToolPurposeEntry>(), "https://example.test", "  Read sources  ");
Check(ToolPurposes.Normalize("  Read sources  ") == "Read sources" && ToolPurposes.Normalize(" ") == "" &&
    ToolPurposes.Valid(Array.Empty<ToolPurposeEntry>()) && !ToolPurposes.Valid(new[] { new ToolPurposeEntry("a", "A"), new ToolPurposeEntry("A", "B") }) &&
    !ToolPurposes.Valid(new[] { new ToolPurposeEntry("a", "two\nlines") }) &&
    ToolPurposes.LabelFor(purposeSet, "HTTPS://EXAMPLE.TEST") == "Read sources" &&
    ToolPurposes.Tooltip(purposeSet, "https://example.test", "https://example.test") == "Read sources · https://example.test" &&
    ToolPurposes.PreviewLine(purposeSet, "https://example.test") == "Purpose: Read sources" &&
    ToolPurposes.Same(ToolPurposes.Set(purposeSet, "https://example.test", "Read notes"), ToolPurposes.Set(purposeSet, "https://example.test", "Read notes")) &&
    ToolPurposes.Set(purposeSet, "https://example.test", "").Length == 0,
    "tool purpose labels validate, update and clear without changing navigation");
Check(WorkspaceOnboarding.Steps.Length == 6 &&
    WorkspaceOnboarding.Steps.Select(step => step.Number).SequenceEqual(Enumerable.Range(1, 6)) &&
    WorkspaceOnboarding.Steps.Select(step => step.Target).Distinct().Count() == 6 &&
    WorkspaceOnboarding.Steps.All(step => step.Guidance.Length > 0 && step.Keyboard.Length > 0 && step.Boundary.Length > 0) &&
    WorkspaceOnboarding.CopyText(WorkspaceOnboarding.Steps).Contains("1. Choose or configure a task") &&
    WorkspaceOnboarding.Summary(WorkspaceOnboarding.Steps).Contains("Nothing changes"),
    "replayable walkthrough steps reference real controls and disclose keyboard and safety boundaries");
string guidanceTemp = Path.Combine(Path.GetTempPath(), "laf-guidance-" + Guid.NewGuid().ToString("N"));
try
{
    var guidanceStore = new FocusLocalStore(guidanceTemp);
    Check(!Directory.Exists(guidanceTemp) &&
        FocusLocalStore.SameBreakSuggestions(guidanceStore.LoadBreakSuggestions("Private Task"), BreakSuggestionPreferences.Default) &&
        guidanceStore.LoadToolPurposes("Private Task").Length == 0,
        "optional guidance stores read defaults without creating files");
    guidanceStore.SaveBreakSuggestions("Private Task", BreakSuggestionPreferences.Default, suggestionPrefs);
    guidanceStore.SaveToolPurposes("Private Task", Array.Empty<ToolPurposeEntry>(), purposeSet);
    var guidanceReloaded = new FocusLocalStore(guidanceTemp);
    Check(guidanceReloaded.LoadBreakSuggestions("Private Task") is var loadedSuggestions &&
        FocusLocalStore.SameBreakSuggestions(loadedSuggestions, suggestionPrefs) &&
        ToolPurposes.Same(guidanceReloaded.LoadToolPurposes("Private Task"), purposeSet),
        "optional guidance stores round trip in task-local files");
    bool suggestionStale = false;
    try { guidanceStore.SaveBreakSuggestions("Private Task", BreakSuggestionPreferences.Default, BreakSuggestionPreferences.Default); }
    catch (IOException) { suggestionStale = true; }
    bool purposeStale = false;
    try { guidanceStore.SaveToolPurposes("Private Task", Array.Empty<ToolPurposeEntry>(), Array.Empty<ToolPurposeEntry>()); }
    catch (IOException) { purposeStale = true; }
    Check(suggestionStale && purposeStale &&
        Directory.EnumerateFiles(guidanceTemp, "break-suggestions-v1-*.json*").Any(path => path.EndsWith(".bak", StringComparison.Ordinal)) &&
        Directory.EnumerateFiles(guidanceTemp, "tool-purposes-v1-*.json*").Any(path => path.EndsWith(".bak", StringComparison.Ordinal)),
        "optional guidance stores keep backups and reject stale snapshots");
}
finally
{
    try { Directory.Delete(guidanceTemp, true); } catch (IOException) { }
}
Check(string.Join("\n", DocumentComparison.Lines("a\n\nb")) == "a\n\nb" && DocumentComparison.Lines("").Length == 0, "document comparison line splitter keeps blank lines and empty text");
var comparisonLeft = new DocumentComparisonSide("Left (read-only)", "alpha beta\ngamma\ndelta", true, null);
var comparisonRight = new DocumentComparisonSide("Right (read-only)", "alpha beta\ngamma changed\ndelta\nepsilon", false, null);
var lineComparison = DocumentComparison.Compare(comparisonLeft, comparisonRight, DocumentComparisonMode.Line);
Check(lineComparison.AddedLines == 2 && lineComparison.RemovedLines == 1 && lineComparison.ChangedRows == 1 && lineComparison.Rows.Any(row => row.Marker == "~" && row.Left == "gamma" && row.Right == "gamma changed") && lineComparison.Rows.Any(row => row.Marker == "+" && row.Right == "epsilon"), "line comparison reports paired changes and additions");
var wordComparison = DocumentComparison.Compare(comparisonLeft, comparisonRight, DocumentComparisonMode.Word);
Check(wordComparison.ChangedWords == 2 && wordComparison.Summary.Contains("word") && wordComparison.Rows.Single(row => row.Marker == "~").Left == "gamma" && wordComparison.Rows.Single(row => row.Marker == "~").Right.Contains("[-changed-]"), "word comparison marks changed tokens on both read-only sides");
var identicalComparison = DocumentComparison.Compare(comparisonLeft, new DocumentComparisonSide("Same", "alpha beta\ngamma\ndelta", true, null), DocumentComparisonMode.Word);
Check(identicalComparison.Rows.All(row => row.Marker == "=") && !identicalComparison.Rows.Any(row => row.Changed) && identicalComparison.ChangedWords == 0 && identicalComparison.Summary.Contains("Documents are identical") && identicalComparison.CopyText().Contains("Left (read-only)"), "identical comparison is clean and never presents an edit target");
var editedSideCopy = comparisonLeft with { Label = "Another label" };
Check(comparisonLeft.IsNotebookPage && !comparisonRight.IsNotebookPage && comparisonLeft.Label == "Left (read-only)" && editedSideCopy.Label == "Another label" &&
    !comparisonLeft.GetType().GetProperties().Any(property => property.Name.Contains("Handle", StringComparison.OrdinalIgnoreCase) || property.Name.Contains("Process", StringComparison.OrdinalIgnoreCase)), "comparison sides are immutable read-only snapshots with no native handles or edit target");
var sampleSnapshot = new WorkspaceSnapshot("Desk", new[] { new WorkspaceSnapshotTab("Research", "https://example.org/research", true, false, "Study", "Research", 240) }, true, true, false, 320, 0.5, 0.4, false, true, false, true, true);
Check(WorkspaceSnapshots.Preview(sampleSnapshot, new WorkspaceSnapshotSelection(true, true, true)).Contains("Restore selection: tabs and groups; panel arrangement; presentation;"), "snapshot preview explains selected restore sections");
var snapshotTabs = new[] { new WorkspaceSnapshotTab("Research", "https://example.org/research", true, false, "Study", "Research", 240), new WorkspaceSnapshotTab("Draft", "https://example.org/draft", false, false, "Study", "Draft", null) };
var retainedTabs = snapshotTabs.Select(tab => new RetainedWorkspaceTab("configured", tab.Name, tab.Target, false, null, tab.Width) { Pinned = tab.Pinned, Hidden = tab.Hidden, Group = tab.Group, DisplayName = tab.DisplayName }).ToArray();
var snapshot = WorkspaceSnapshots.Capture("Focus desk", retainedTabs, true, true, false, 320, new NotebookLayoutPreferences(320, 0.5, true) { SideBySide = false, DockLeft = false, HorizontalRatio = 0.4 }, false, true);
Check(snapshot.IsValid && new WorkspaceSnapshotSelection(true, true, true).Any && snapshot.Tabs.Length == 2 && WorkspaceSnapshots.MatchCount(snapshot, new[] { retainedTabs[0] }).Matched == 1 && WorkspaceSnapshots.MatchCount(snapshot, new[] { retainedTabs[0] }).Skipped == 1, "snapshot captures configured tabs and matches current task without launching them");
var updatedSnapshots = WorkspaceSnapshots.Upsert(new[] { snapshot }, snapshot with { NotebookWidth = 360 });
Check(updatedSnapshots.Length == 1 && updatedSnapshots[0].NotebookWidth == 360 && WorkspaceSnapshots.Same(new[] { snapshot }, new[] { snapshot with { Name = "Focus desk" } }) && !WorkspaceSnapshots.Remove(updatedSnapshots, "Focus desk").Any(), "snapshot upsert replaces by name and delete removes only requested snapshot");
Check(!new WorkspaceSnapshot("", Array.Empty<WorkspaceSnapshotTab>(), true, true, false, 320, 0.5, 0.4, false, true, false, true, true).IsValid && !new WorkspaceSnapshotTab("", "https://example.org/", true, false, "", "", null).IsValid && !WorkspaceSnapshots.Valid(new[] { snapshot, null! }), "snapshot validation rejects empty names and null entries");
string snapshotTemp = Path.Combine(Path.GetTempPath(), "laf-snapshots-" + Guid.NewGuid().ToString("N"));
try
{
    var snapshotStore = new FocusLocalStore(snapshotTemp);
    Check(snapshotStore.LoadWorkspaceSnapshots("Private Task").Length == 0 && !Directory.Exists(snapshotTemp), "workspace snapshot store reads defaults without creating files");
    snapshotStore.SaveWorkspaceSnapshots("Private Task", Array.Empty<WorkspaceSnapshot>(), new[] { snapshot });
    var reloadedStore = new FocusLocalStore(snapshotTemp);
    var reloadedSnapshots = reloadedStore.LoadWorkspaceSnapshots("Private Task");
    Check(reloadedSnapshots.Length == 1 && reloadedSnapshots[0].Name == "Focus desk" && reloadedSnapshots[0].Tabs.Length == 2 &&
        !reloadedSnapshots[0].Tabs.Any(tab => tab.GetType().GetProperties().Any(property => property.Name.Contains("Handle", StringComparison.OrdinalIgnoreCase) || property.Name.Contains("Process", StringComparison.OrdinalIgnoreCase))), "workspace snapshots round trip tab metadata without native handles or process IDs");
    bool snapshotStale = false;
    try { snapshotStore.SaveWorkspaceSnapshots("Private Task", Array.Empty<WorkspaceSnapshot>(), Array.Empty<WorkspaceSnapshot>()); }
    catch (IOException) { snapshotStale = true; }
    Check(snapshotStale && Directory.EnumerateFiles(snapshotTemp, "workspace-snapshots-v1-*.json*").Any(path => path.EndsWith(".bak", StringComparison.Ordinal)) &&
        LocalDataSafety.TaskFileKinds.Contains("workspace-snapshots-v1"), "workspace snapshot store keeps backups, rejects stale writes and joins the backup allowlist");
}
finally
{
    try { Directory.Delete(snapshotTemp, true); } catch (IOException) { }
}
var mergePages = new[] { new NotebookPage(Guid.NewGuid(), "One", "Alpha\r\nline"), new NotebookPage(Guid.NewGuid(), "Two", "Beta\n") };
var mergeRequest = new NotebookMergeRequest(" Merged ", mergePages, true, true);
Check(NotebookPageMerge.Valid(mergeRequest, mergePages) && !NotebookPageMerge.Valid(mergeRequest with { Sources = new[] { mergePages[0], mergePages[0] } }, mergePages) && !NotebookPageMerge.Valid(mergeRequest with { Title = " " }, mergePages), "merged page validation requires a title and distinct sources");
var mergedText = NotebookPageMerge.Build(mergePages, true, true);
Check(mergedText.Contains("## One\n\nAlpha\r\nline") && mergedText.Contains("\n\n---\n\n## Two\n\nBeta\n") && NotebookPageMerge.TitleExists(" one ", mergePages) &&
    NotebookPageMerge.CountLabel(mergePages).Contains("2 source page(s)") && NotebookPageMerge.CountLabel(new[] { mergePages[0] }).Contains("at least two"), "merged page preview preserves exact source and warns about duplicate titles");
var mergedPage = NotebookPageMerge.CreatePage(mergeRequest, mergePages);
Check(mergedPage.Id != Guid.Empty && mergePages.All(page => page.Id != mergedPage.Id) && mergedPage.Title == "Merged" && mergedPage.Text == mergedText &&
    mergePages[0].Text == "Alpha\r\nline" && NotebookPageMerge.Build(mergePages, false, false) == "Alpha\r\nline\n\nBeta\n", "merged page creation uses fresh identity and leaves source pages unchanged");
var extractSourceText = "# Overview\r\nIntro\r\n## Details\r\nA\r\n```md\r\n# not a heading\r\n```\r\n### Nested\r\nB\r\n## Tail\r\nC\r\n";
var extractSource = new NotebookPage(Guid.NewGuid(), "Source", extractSourceText);
var extractSections = NotebookSectionExtract.Sections(extractSource);
Check(extractSections.Length == 4 && extractSections.Select(section => section.Heading).SequenceEqual(new[] { "Overview", "Details", "Nested", "Tail" }) &&
    extractSections.Select(section => section.Level).SequenceEqual(new[] { 1, 2, 3, 2 }) &&
    extractSections[0].Markdown == extractSourceText && extractSections[1].StartLine == 2 && extractSections[1].EndLine == 9 &&
    extractSections[1].Markdown == "## Details\r\nA\r\n```md\r\n# not a heading\r\n```\r\n### Nested\r\nB\r\n" &&
    extractSections[2].Markdown == "### Nested\r\nB\r\n" && extractSections[3].Markdown == "## Tail\r\nC\r\n" &&
    NotebookSectionExtract.Sections("## Closed ##\r\n# C#\r\n").Select(section => section.Heading).SequenceEqual(new[] { "Closed", "C#" }) &&
    NotebookSectionExtract.Sections((string?)null).Length == 0 && NotebookSectionExtract.Summary("plain", Array.Empty<NotebookSection>()).Contains("No Markdown headings"),
    "heading section extraction preserves exact source, nested ranges, closing hashes and ignores fenced headings");
var extractPage = NotebookSectionExtract.CreatePage(extractSource, extractSections[3], " Tail copy ", new[] { extractSource });
Check(extractPage.Id != Guid.Empty && extractPage.Id != extractSource.Id && extractPage.Title == "Tail copy" && extractPage.Text == "## Tail\r\nC\r\n" &&
    extractSource.Text == extractSourceText && NotebookSectionExtract.TitleExists(" tail copy ", new[] { extractPage }) &&
    NotebookSectionExtract.DefaultTitle(extractSections[3]) == "Tail" && NotebookSectionExtract.SelectedLabel(extractSections[3]).Contains("Level 2") &&
    NotebookSectionExtract.SelectedLabel(null).Contains("Select"), "extracted heading section creates a fresh page without changing source");
bool staleSectionRejected = false;
try { NotebookSectionExtract.CreatePage(extractSource with { Text = extractSourceText.Replace("C\r\n", "C changed\r\n") }, extractSections[3], "Tail", new[] { extractSource }); }
catch (ArgumentException) { staleSectionRejected = true; }
Check(staleSectionRejected && NotebookSectionExtract.BelongsTo(extractSource, extractSections[2]) &&
    !NotebookSectionExtract.BelongsTo(extractSource, extractSections[3] with { Markdown = "## Tail\r\nchanged\r\n" }),
    "stale or altered heading sections are rejected");
Check(NotebookSectionExport.OutputText(extractSource, extractSections[3]) == "## Tail\r\nC\r\n" &&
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
Check(staleExportRejected, "heading section export rejects stale source text");
var appendTarget = new NotebookPage(Guid.NewGuid(), "Target", "Lead\r\n");
var appendedPage = NotebookSectionAppend.Append(extractSource, extractSections[3], appendTarget, true);
Check(appendedPage.Id == appendTarget.Id && appendedPage.Title == "Target" &&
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
Check(staleAppendRejected && invalidAppendTargetRejected, "heading section append rejects stale source text and invalid targets");
var insertTarget = new NotebookPage(Guid.NewGuid(), "Target", "# Lead\r\nOpen\r\n## Middle\r\nMid\r\n## End\r\nLast\r\n");
var insertAnchors = NotebookSectionExtract.Sections(insertTarget);
var insertedBefore = NotebookSectionInsert.Insert(extractSource, extractSections[3], insertTarget, insertAnchors[1], false, true);
var insertedAfter = NotebookSectionInsert.Insert(extractSource, extractSections[3], insertTarget, insertAnchors[1], true, false);
Check(insertedBefore.Id == insertTarget.Id && insertedBefore.Title == "Target" &&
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
Check(staleInsertSourceRejected && staleInsertAnchorRejected && invalidInsertTargetRejected, "heading section insert rejects stale source text, stale target headings and invalid targets");
var moveTarget = new NotebookPage(Guid.NewGuid(), "Target", "Lead\r\n");
var movedSection = NotebookSectionMove.Move(extractSource, extractSections[3], moveTarget, true);
var movedWithoutRule = NotebookSectionMove.Move(extractSource, extractSections[2], moveTarget, false);
Check(movedSection.Source.Id == extractSource.Id && movedSection.Source.Title == "Source" &&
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
Check(staleMoveSourceRejected && sameMovePageRejected && invalidMoveTargetRejected, "heading section move rejects stale source text, the same page and invalid targets");
const string swapTargetText = "# Lead\r\nOpen\r\n## Middle\r\nMid\r\n### Deep\r\nD\r\n## End\r\nLast\r\n";
var swapTarget = new NotebookPage(Guid.NewGuid(), "Swap target", swapTargetText);
var swapTargetSections = NotebookSectionExtract.Sections(swapTarget);
var swappedSections = NotebookSectionSwap.Swap(extractSource, extractSections[3], swapTarget, swapTargetSections[1]);
Check(swappedSections.Source.Id == extractSource.Id && swappedSections.Source.Title == "Source" &&
    swappedSections.Target.Id == swapTarget.Id && swappedSections.Target.Title == "Swap target" &&
    swappedSections.SourceSection == extractSections[3] && swappedSections.TargetSection == swapTargetSections[1] &&
    swapTarget.Text == swapTargetText && extractSource.Text == extractSourceText &&
    swappedSections.Source.Text == "# Overview\r\nIntro\r\n## Details\r\nA\r\n```md\r\n# not a heading\r\n```\r\n### Nested\r\nB\r\n## Middle\r\nMid\r\n### Deep\r\nD\r\n" &&
    swappedSections.Target.Text == "# Lead\r\nOpen\r\n## Tail\r\nC\r\n## End\r\nLast\r\n" &&
    NotebookSectionSwap.Summary(extractSource, extractSections[3], swapTarget, swapTargetSections[1]).Contains("Swap") &&
    NotebookSectionSwap.Summary(extractSource, extractSections[3], swapTarget, swapTargetSections[1]).Contains("Source") &&
    NotebookSectionSwap.Summary(extractSource, extractSections[3], swapTarget, swapTargetSections[1]).Contains("Target") &&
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
Check(staleSwapSourceRejected && staleSwapTargetRejected && sameSwapPageRejected && invalidSwapTargetRejected, "heading section swap rejects stale source text, stale target section, the same page and invalid targets");
const string reorderText = "# Alpha\r\nA\r\n## Sub\r\nS\r\n# Beta\r\nB\r\n# Gamma\r\nC\r\n";
var reorderPage = new NotebookPage(Guid.NewGuid(), "Reorder page", reorderText);
var reorderSections = NotebookSectionExtract.Sections(reorderPage);
var gammaBeforeAlpha = NotebookSectionReorder.Reorder(reorderPage, reorderSections[3], reorderSections[0], false);
var alphaAfterGamma = NotebookSectionReorder.Reorder(reorderPage, reorderSections[0], reorderSections[3], true);
var betaBeforeSub = NotebookSectionReorder.Reorder(reorderPage, reorderSections[2], reorderSections[1], false);
Check(gammaBeforeAlpha.Page.Id == reorderPage.Id && gammaBeforeAlpha.Page.Title == "Reorder page" &&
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
Check(noOpReorderRejected && nestedReorderRejected && sameReorderAnchorRejected && staleReorderRejected && staleReorderAnchorRejected,
    "heading section reorder rejects no-op, nested, same-section, stale-text and stale-anchor requests");
const string levelText = "# Alpha\r\nA\r\n## Sub\r\nS\r\n# Beta\r\nB\r\n";
var levelPage = new NotebookPage(Guid.NewGuid(), "Level page", levelText);
var levelSections = NotebookSectionExtract.Sections(levelPage);
var subDemoted = NotebookSectionLevel.Change(levelPage, levelSections[1], 3);
var betaDemoted = NotebookSectionLevel.Change(levelPage, levelSections[2], 2);
Check(subDemoted.Page.Id == levelPage.Id && subDemoted.Page.Title == "Level page" && levelPage.Text == levelText &&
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
Check(sameLevelRejected && invalidLevelRejected && highInvalidLevelRejected && staleLevelRejected && invalidLevelSectionRejected,
    "heading level change rejects no-op levels, out-of-range levels, stale text and missing sections");
const string renameText = "# Alpha\r\nA\r\n## Sub\r\nS\r\n# Beta\r\nB\r\n";
var renamePage = new NotebookPage(Guid.NewGuid(), "Rename page", renameText);
var renameSections = NotebookSectionExtract.Sections(renamePage);
var renamedSub = NotebookSectionRename.Rename(renamePage, renameSections[1], "  Renamed Sub  ");
var renamedBeta = NotebookSectionRename.Rename(renamePage, renameSections[2], "Final");
var styledRenamePage = new NotebookPage(Guid.NewGuid(), "Styled", "  ## Indented ##  \r\nbody\r\n");
var styledRename = NotebookSectionRename.Rename(styledRenamePage, NotebookSectionExtract.Sections(styledRenamePage)[0], "Fresh");
Check(renamedSub.Page.Id == renamePage.Id && renamedSub.Page.Title == "Rename page" && renamePage.Text == renameText &&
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
Check(sameRenameRejected && emptyRenameRejected && newlineRenameRejected && closingHashRenameRejected && staleRenameRejected && nullRenameSectionRejected,
    "heading rename rejects unchanged, blank, multiline, closing-hash, stale-text and missing-section requests");
const string duplicateText = "# Alpha\r\nA\r\n## Sub\r\nS\r\n# Beta\r\nB\r\n";
var duplicatePage = new NotebookPage(Guid.NewGuid(), "Duplicate page", duplicateText);
var duplicateSections = NotebookSectionExtract.Sections(duplicatePage);
var duplicatedSub = NotebookSectionDuplicate.Duplicate(duplicatePage, duplicateSections[1]);
var duplicatedParent = NotebookSectionDuplicate.Duplicate(duplicatePage, duplicateSections[0]);
var noNewlineDuplicatePage = new NotebookPage(Guid.NewGuid(), "Last section", "# Last\nBody");
var eofDuplicate = NotebookSectionDuplicate.Duplicate(noNewlineDuplicatePage, NotebookSectionExtract.Sections(noNewlineDuplicatePage)[0]);
Check(duplicatedSub.Page.Id == duplicatePage.Id && duplicatedSub.Page.Title == "Duplicate page" && duplicatePage.Text == duplicateText &&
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
Check(staleDuplicateRejected && nullDuplicateRejected,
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
Check(shiftedSub.Page.Id == sectionShiftPage.Id && shiftedSub.Page.Title == "Shift page" && sectionShiftPage.Text == sectionShiftText &&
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
Check(shiftZeroRejected && shiftRangeRejected && shiftNegativeRangeRejected && shiftPromoteRootRejected && shiftDemoteSixRejected && shiftStaleRejected && shiftNullRejected,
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
Check(deletedSub.Page.Id == sectionDeletePage.Id && deletedSub.Page.Title == "Delete page" && sectionDeletePage.Text == sectionDeleteText &&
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
Check(deleteNullRejected && deleteStaleRejected && deleteStaleSectionRejected && deleteInvalidPageRejected,
    "heading delete rejects missing sections, stale text, stale ranges and invalid pages");
var recapSolved = new PuzzlePracticeAttempt("Sum of multiples", "Numerical", "Numerical", "2 + 2?", "4", "Add the values.", 1, false, PuzzlePracticeOutcome.Solved);
var recapRevealed = recapSolved with { Attempts = 0, HintRevealed = true, Outcome = PuzzlePracticeOutcome.SolutionRevealed };
var recapSkipped = recapSolved with { Attempts = 0, Outcome = PuzzlePracticeOutcome.Skipped };
Check(PuzzlePracticeRecap.ValidAll(new[] { recapSolved, recapRevealed, recapSkipped }) &&
    !PuzzlePracticeRecap.ValidAll(new[] { recapSolved with { Question = "" } }) &&
    !PuzzlePracticeRecap.ValidAll(new[] { recapSolved with { Attempts = -1 } }) && !PuzzlePracticeRecap.ValidAll(null), "practice recap validation checks fields without length ceilings");
var recapSummary = PuzzlePracticeRecap.Summarize(new[] { recapSolved, recapRevealed, recapSkipped });
Check(recapSummary.Total == 3 && recapSummary.Solved == 1 && recapSummary.Revealed == 1 && recapSummary.Skipped == 1 && recapSummary.CheckedAttempts == 1 &&
    recapSummary.Text.Contains("Memory-only") && PuzzlePracticeRecap.Format(recapSolved).Contains("Answer: 4") && PuzzlePracticeRecap.Format(recapSolved).Contains("Question:"), "practice recap summary and detail are memory-only and readable");
var recapCopy = PuzzlePracticeRecap.CopyText(new[] { recapSolved, recapRevealed, recapSkipped });
Check(recapCopy.Contains("1. Solved") && recapCopy.Contains("Solution revealed") && recapCopy.Contains("Skipped · not finished") && recapCopy.Contains("Explanation: Add the values.") &&
    PuzzlePracticeRecap.CopyText(Array.Empty<PuzzlePracticeAttempt>()).Contains("No completed or skipped"), "practice recap copy includes ordered outcomes and an honest empty state");
static bool docxArchiveContains(byte[] bytes)
{
    try
    {
        using var stream = new MemoryStream(bytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        return archive.GetEntry("[Content_Types].xml") is not null && archive.GetEntry("word/document.xml") is not null;
    }
    catch (InvalidDataException) { return false; }
}
