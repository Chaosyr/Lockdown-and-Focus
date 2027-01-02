using Lockdown_and_Focus.History;
using Lockdown_and_Focus.Markdown;
using Lockdown_and_Focus.Notebook;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Puzzles;
using Lockdown_and_Focus.Settings;

namespace Lockdown_and_Focus.Tests;

/// <summary>Exercises workspace modules with no WPF dependency or persisted user data.</summary>
internal static class WorkspaceChecks
{
    /// <summary>Runs the workspace suite both independently and as part of the full regression run.</summary>
    /// <param name="check">Assertion reporter shared with the main test runner.</param>
    internal static void Run(Action<bool, string> check)
    {
        Editor(check);
        Settings(check);
        History(check);
        Content(check);
    }

    /// <summary>Checks selection transformations, Markdown offsets and newline handling.</summary>
    /// <param name="check">Receives each assertion and its description.</param>
    private static void Editor(Action<bool, string> check)
    {
        foreach (var (operation, input, expected) in new[]
        {
            ("Make checklist", "Read\n2. Write\n- [x] Plan", "- [ ] Read\n- [ ] Write\n- [x] Plan"),
            ("Number paragraphs", "Read\n\nWrite", "1. Read\n\n2. Write"),
            ("Strip list markers", "1. Plan\n* Read\n  - [x] Done", "Plan\nRead\n  Done"),
            ("Keep pending tasks", "Notes\n- [ ] Read\n- [x] Draft", "- [ ] Read"),
            ("Clear completed checks", "+ [X] Plan\n- [ ] Visit", "+ [ ] Plan\n- [ ] Visit"),
            ("Quote selection", "A\n\nB", "> A\n>\n> B"),
            ("Remove quote layer", "> A\n> > B", "A\n> B"),
            ("Demote headings", "# Part\n## Topic\nText", "## Part\n### Topic\nText"),
            ("Keep headings", "# Part\nText\n## Topic", "# Part\n## Topic"),
            ("Remove common indent", "    One\n      Two", "One\n  Two"),
            ("Unwrap paragraphs", "One line\ncontinues\n\nNext", "One line continues\n\nNext"),
            ("Remove empty lines", "One\n\n  \nTwo", "One\nTwo"),
            ("Expand leading tabs", "\tOne\nA\tB", "    One\nA\tB"),
            ("Reverse order", "Third\nSecond\nFirst", "First\nSecond\nThird"),
            ("Keep repeated lines", "A\nB\nA\nC\nC", "A\nC"),
        })
        {
            check(DraftLines.Prepare(input, operation) == expected, operation);
        }

        check(NotebookMarkdownParser.Outline("Start\n=====\n\n## Middle\n\nLast\n----")
            .Select(heading => heading.Line).SequenceEqual(new[] { 0, 3, 5 }), "mixed heading styles navigate to the text");
        var outline = NotebookMarkdownParser.Outline("# First\r\n\r\n\x60\x60\x60\r\n# Not heading\r\n\x60\x60\x60\r\n\r\nSecond\r\n------");
        check(NotebookMinimap.NextHeading(outline, 0)?.Line == 6 && NotebookMinimap.NextHeading(outline, 6)?.Line == 0 &&
            NotebookMinimap.NextHeading(Array.Empty<NotebookMarkdownParser.OutlineHeading>(), 0) is null,
            "minimap heading navigation wraps and handles no headings");
        check(outline.Length == 2 && outline[0].Line == 0 && outline[1].Line == 6 && outline[1].Level == 2 &&
            outline[0].Text == "First" && outline[1].Text == "Second", "outline includes setext, readable labels and excludes fenced code");
        Guid page = Guid.NewGuid();
        check(NotebookInternalLinks.TryParseTarget(NotebookInternalLinks.FormatTarget(page), out var parsed, out var anchor)
            && parsed == page && anchor is null, "whole-page link round trip");
        check(!NotebookInternalLinks.TryParseTarget(NotebookInternalLinks.FormatTarget(page) + "#!!!", out _, out _),
            "invalid anchor cannot silently target a whole page");
        var folded = NotebookStructure.FoldRegions("# Parent\n## Child\nText\n# Peer\n");
        check(folded.Length == 2 && folded[0].HiddenLines == 2 && folded[1].HiddenLines == 1, "fold includes nested heading and stops at peer");
        check(DraftLines.Prepare("one  \r\ntwo\t", "Trim line endings") == "one\r\ntwo", "trailing whitespace preview");
        check(DraftLines.Prepare("a\n\n \nb", "Collapse blank runs") == "a\n\nb", "fold blank runs");
        check(DraftLines.Prepare("A\na\nA\n", "Remove duplicate lines") == "A\na\n", "deduplicate case sensitively");
        check(DraftLines.Prepare("8. read\n  4) write", "Renumber list") == "1. read\n  2) write", "preserve indentation and punctuation");
        check(DraftLines.Prepare("- [x] one\n* [ ] two\n  code", "Toggle checklist") == "- [ ] one\n* [x] two\n  code", "toggle checkboxes");
        check(DraftLines.Prepare("Z\r\nA\r\n", "Sort lines A–Z") == "A\r\nZ\r\n", "stable sorted lines");

        check(DraftLines.Prepare("A\r\nB\r\n", "Quote selection") == "> A\r\n> B\r\n", "preserve final CRLF");
        check(DraftLines.Prepare("A\rB\r", "Reverse order") == "B\rA\r", "preserve lone CR");
        check(DraftLines.Prepare("1. [x] Plan\n2. [ ] Do", "Keep pending tasks") == "2. [ ] Do", "numbered checkboxes");
        check(DraftLines.Prepare("###### Six\n#tag", "Demote headings") == "###### Six\n#tag", "respect level six and hashtags");
        check(DraftLines.Prepare("\tA\n  B", "Remove common indent") == "\tA\n  B", "mixed prefixes stay intact");
        check(DraftLines.Prepare("  \n\t", "Remove empty lines") == "", "preview empty output");
        check(DraftLines.Prepare("\nstart\nend\n\n", "Unwrap paragraphs") == "\nstart end\n\n", "preserve leading and trailing blank lines");
        check(new[] { "Keep pending tasks", "Keep headings", "Keep repeated lines" }.All(action =>
            DraftLines.MissingMatches(action, DraftLines.Prepare("A single sentence.", action))) &&
            !DraftLines.MissingMatches("Remove empty lines", ""), "empty filters cannot erase a selection");
        check(DraftLines.Prepare("- [x] Read\n- [ ] Write", "Keep completed tasks") == "- [x] Read", "Keep completed tasks");
        check(DraftLines.Prepare("A note\n> Text", "Keep quotes") == "> Text", "Keep quotes");
        check(DraftLines.Prepare("See [notes](notes.md)\nNo link", "Keep links") == "See [notes](notes.md)", "Keep links");
        check(DraftLines.Prepare("Done.\nWhy?", "Keep questions") == "Why?", "Keep questions");
        check(DraftLines.Prepare("A\nB\nA", "Keep unique lines") == "B", "Keep unique lines");
        check(DraftLines.Prepare("1. Check\nNext", "Make bullets") == "- Check\n- Next", "Make bullets");
        check(DraftLines.Prepare("- [ ] Read\nNotes", "Mark tasks complete") == "- [x] Read\nNotes", "Mark tasks complete");
        check(DraftLines.Prepare("A\n  B", "Indent one level") == "    A\n      B", "Indent one level");
        check(DraftLines.Prepare("## Title\n# Part", "Promote headings") == "# Title\n# Part", "Promote headings");
        check(DraftLines.Prepare("## Draft\n#tag", "Remove heading markers") == "Draft\n#tag", "Remove heading markers");
        check(DraftLines.Prepare("A\nB", "Separate paragraphs") == "A\n\nB", "Separate paragraphs");
        check(DraftLines.Prepare("\nA\n\nB\n\n", "Trim outer blank lines") == "A\n\nB\n", "Trim outer blank lines");
        check(DraftLines.Prepare("Name\tPage\nA\t2", "Convert tabs to columns") == "Name | Page\nA | 2", "Convert tabs to columns");
        check(DraftLines.Prepare("Part i", "Uppercase selection") == "PART I", "Uppercase selection");
        check(DraftLines.Prepare("PAGE II", "Lowercase selection") == "page ii", "Lowercase selection");
        check(DraftLines.Groups.Single(group => group.Group == "Extract").Actions.All(action =>
            DraftLines.MissingMatches(action, DraftLines.Prepare("Same\r\nSame\r\n", action))), "protect all empty extractions");
        check(DraftLines.Groups.SelectMany(group => group.Actions).Distinct().Count() == 36, "distinct selection commands");
    }

    /// <summary>Compares every record field, with dictionary content compared independently of instance identity.</summary>
    /// <param name="actual">Settings loaded from storage.</param>
    /// <param name="expected">Original settings.</param>
    /// <returns>Whether all bindings and remaining properties match.</returns>
    internal static bool SameSettings(WorkspacePreferences? actual, WorkspacePreferences expected) =>
        actual is { Keybindings: not null } && actual.Keybindings.Count == expected.Keybindings.Count &&
        expected.Keybindings.All(pair => actual.Keybindings.TryGetValue(pair.Key, out var value) && value == pair.Value) &&
        actual with { Keybindings = expected.Keybindings } == expected;

    /// <summary>Checks palette identity, filter descriptions and navigation shortcuts.</summary>
    /// <param name="check">Receives each assertion and its description.</param>
    private static void Settings(Action<bool, string> check)
    {
        var themeFamilies = WorkspacePreferences.Palettes.GroupBy(palette => WorkspacePreferences.ThemeFamilyName(palette.Name, palette.Category), StringComparer.Ordinal).ToArray();
        check(WorkspacePreferences.AuthoredPaletteCount == 2968 && themeFamilies.Length == 1445 &&
            WorkspacePreferences.Palettes.Count == 11560 &&
            WorkspacePreferences.Palettes.Count == themeFamilies.Length * 8 &&
            themeFamilies.All(group => group.Count() == 8 && group.Select(palette => palette.Colors.PaletteSubphase).Distinct().Count() == 8 &&
                group.Select(palette => palette.Colors.PalettePhase).Distinct().Count() == 4), "all named theme families span exactly eight subphases");
        var custom = WorkspacePreferences.Default with { Keybindings = new() { ["home"] = "Ctrl+F4" } };
        check(SameSettings(custom with { Keybindings = new(custom.Keybindings) }, custom) &&
            !SameSettings(custom with { Keybindings = new() { ["home"] = "Ctrl+F5" } }, custom) &&
            !SameSettings(custom with { ShowClock = !custom.ShowClock }, custom), "settings equality checks bindings and scalars");
        var referencePreferences = WorkspacePreferences.Default with { InstructionSize = 20 };
        check(SettingsChanges.ChangedSections(referencePreferences, referencePreferences).Length == 0 &&
            SettingsChanges.ChangedSections(referencePreferences with { Accent = "#345678" }, referencePreferences)
                .SequenceEqual(new[] { "Theme" }) &&
            ToolFilters.FilterSummary("", "All tools", "All visibility", null, null, "Toolbar order", 4, 4).Contains("no filters applied", StringComparison.Ordinal) &&
            ToolFilters.FilterSummary("read", "Active", "Visible", "Study", "Toggle", "Toolbar order", 0, 12).Contains("No matching tools. Clear 5 active filter(s)", StringComparison.Ordinal) &&
            ToolFilters.FilterSummary("", "All tools", "All visibility", "", null, "Toolbar order", 3, 4).Contains("1 active filter(s): ungrouped only", StringComparison.Ordinal),
            "workspace preference changed-section summary and tab filter recovery copy");
        check(new[] { "Tide glass", "Mulberry kiln", "Maple bindery", "Evening iris", "Fern alcove", "Briar stationery", "Honeycomb press", "Cobalt observatory", "Orchid letterpress", "Fjord lantern", "Saffron arcade", "Wisteria tide", "Jade pergola", "Coral marquetry", "Amber sundial", "Lilac radio" }.All(name => themeFamilies.Single(group => group.Key == name)
            .All(item => item.Colors.MinimumTextContrast >= 4.5 && !WorkspacePreferences.IsLegacyThemeCompanion(item.Name))),
            "quiet workspace palettes retain readable authored appearances");
        check(ThemeVariants.Families.Length == themeFamilies.Length && WorkspacePreferences.Palettes.All(item =>
            ThemeVariants.Find(WorkspacePreferences.ThemeFamilyName(item.Name, item.Category), ThemeVariants.Label(item.Colors)) == item.Colors),
            "each preset round trips through the family selector");
        check(ThemeVariants.Families.All(family => ThemeVariants.Appearances.All(appearance =>
            ThemeVariants.Find(family, appearance) is { } preset && ThemeVariants.Label(preset) == appearance)),
            "every quick selector combination resolves");
        check(ThemeVariants.Find("Unknown family", "Soft daylight") is null && ThemeVariants.Find("Fjord lantern", "Unknown phase") is null,
            "custom colors and unknown variants never select a fallback family");
        check(ThemeVariants.Find("Orchid letterpress", "Deep night") != ThemeVariants.Find("Orchid letterpress", "Soft daylight"),
            "quick switching changes appearance within a family");
        string[] navigationActionIds = { "focus-toolbar", "focus-resource", "focus-notebook", "focus-footer", "navigation-map" };
        check(navigationActionIds.All(id => WorkspaceKeybindings.Actions.Any(action => action.Id == id && action.Scope == "Workspace" && action.Default.Length > 0)) &&
            WorkspaceKeybindings.Actions.Where(action => navigationActionIds.Contains(action.Id)).Select(action => action.Default).Distinct().Count() == 5,
            "five local focus-region and map shortcuts are registered");

        check(WorkspaceKeybindings.Actions.Select(binding => binding.Id).Distinct().Count() == WorkspaceKeybindings.Actions.Length,
            "unique command IDs");
        check(SettingsChanges.ChangedSections(referencePreferences with { ShowClock = !referencePreferences.ShowClock },
            referencePreferences).SequenceEqual(new[] { "Visibility" }), "clock changes only visibility");
        check(ToolFilters.FilterSummary("", "All tools", "All visibility", null, null, "Toolbar order", 0, 0) == "No matching tools.",
            "empty gallery has no imaginary filters");
    }

    /// <summary>Checks filtered sessions and exported CSV without opening the history window.</summary>
    /// <param name="check">Receives each assertion and its description.</param>
    private static void History(Action<bool, string> check)
    {
        var sampleTime = new DateTimeOffset(2026, 11, 17, 10, 0, 0, TimeSpan.Zero).ToLocalTime();
        var sampleRecord = new FocusSessionRecord(Guid.NewGuid(), "Literature", sampleTime, sampleTime.AddHours(1),
            3600, 600, 1, "pages", 242, 60, 4, 1, "Ended");
        var sampleRows = new[] { sampleRecord, sampleRecord with { Id = Guid.NewGuid(), Started = sampleTime.AddDays(7),
            Ended = sampleTime.AddDays(7).AddHours(1), Completed = 84, BreakCount = 2 } };
        check(SessionReview.Describe(sampleRows, 0).Contains("0:50:00"), "daily net time");
        check(SessionReview.Describe(sampleRows, 1).Contains("1:40:00"), "weekday grouping");
        check(SessionReview.Describe(sampleRows, 2).Contains("2 dates"), "task span");
        check(SessionReview.Describe(sampleRows, 3).Contains("84/242") && !SessionReview.Describe(sampleRows, 3).Contains("60/242"),
            "latest cumulative checkpoint only");
        check(SessionReview.Describe(sampleRows, 4).Contains("2+ breaks"), "break frequency buckets");
        var csvRecord = new FocusSessionRecord(Guid.NewGuid(), "Read, \"quote\"", new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
            new DateTimeOffset(2026, 1, 2, 4, 5, 6, TimeSpan.Zero), 3600, 60, 2, "pages", 5, 3, 4, 2, "Ended session");
        string csv = SessionExport.Csv(new[] { csvRecord }, csvRecord.Id);
        check(csv.StartsWith("Task,Started,Ended,Outcome,ElapsedSeconds,BreakSeconds,Breaks,Unit,Target,Completed,Steps,CompletedSteps", StringComparison.Ordinal) &&
            csv.Contains("\"Read, \"\"quote\"\"\"", StringComparison.Ordinal) && csv.Contains(",3600,60,2,pages,5,3,4,2", StringComparison.Ordinal) &&
            csv.Split(Environment.NewLine).Length == 2, "history CSV copy escapes task text and keeps invariant numeric fields");

        check(SessionExport.Csv([], null).Split(Environment.NewLine).Length == 1, "empty export includes only the header");
        check(SessionExport.Csv([csvRecord with { Task = "A\nB" }], null).Contains("\"A\nB\""), "quote embedded newlines");
        check(SessionReview.Describe([], 0).Contains("No matching sessions."), "empty history explains the filter result");
    }

    /// <summary>Replays the seeded question banks and verifies the accepted tense is offered.</summary>
    /// <param name="check">Receives each assertion and its description.</param>
    private static void Content(Action<bool, string> check)
    {
        int[] curatedPoolFamilies = Enumerable.Range(18, 17).Append(47).Append(94).ToArray();
        int[] curatedPoolCounts = { 177, 176, 176, 174, 180, 173, 175, 174, 173, 183, 171, 176, 176, 176, 174, 178, 172, 174, 176 };
        for (int index = 0; index < curatedPoolFamilies.Length; index++)
        {
            int family = curatedPoolFamilies[index];
            var poolRandom = new Random(7919 + family);
            var observed = Enumerable.Range(0, 8192).Select(_ => FocusExitPuzzleSpec.Generate(poolRandom, family))
                .Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count();
            check(observed == curatedPoolCounts[index], $"curated pool tax (not choice order): {FocusExitPuzzleSpec.Families[family]} ({observed} pairs)");
        }
        var suffixRandom = new Random(3571);
        check(Enumerable.Range(0, 8192).Select(_ => FocusExitPuzzleSpec.Generate(suffixRandom, 53)).Select(puzzle => (puzzle.Question, puzzle.Answer)).Distinct().Count() == 172, "equalized suffix curated pool");
        foreach (int family in new[] { 63, 68, 73, 78, 83, 88 })
        {
            var poolRandom = new Random(7171 + family);
            int expectedPool = family switch { 63 => 176, 68 => 176, 73 => 172, 78 => 174, 83 => 168, 88 => 167, _ => 80 };
            int observed = Enumerable.Range(0, 8192).Select(_ => FocusExitPuzzleSpec.Generate(poolRandom, family)).Select(p => (p.Question, p.Answer)).Distinct().Count();
            check(observed == expectedPool,
                $"equalized vocabulary bank: {FocusExitPuzzleSpec.Families[family]} ({observed} pairs)");
        }

        foreach (int sides in new[] { 4, 6, 8, 12 })
        {
            var totals = (from left in Enumerable.Range(1, sides)
                          from right in Enumerable.Range(1, sides)
                          select left + right).ToArray();
            check(Enumerable.Range(2, sides * 2 - 1).All(target =>
                PracticeVariants.Count(sides, target, false) == totals.Count(sum => sum == target) &&
                PracticeVariants.Count(sides, target, true) == totals.Count(sum => sum >= target)), $"all ordered totals for d{sides}");
        }
        check(PracticeVariants.Increasing("ZABCD", 1, 4) && !PracticeVariants.Increasing("ZABCD", 0, 5) &&
            !PracticeVariants.Increasing("ABBCE", 0, 3), "increasing runs respect positions and exclude ties");
        check(FocusExitPuzzleSpec.Families.Distinct().Count() == FocusExitPuzzleSpec.Families.Count, "distinct family display names");
        int tense = Array.IndexOf(FocusExitPuzzleSpec.Families.ToArray(), "Verb tense identification");
        var random = new Random(312);
        check(tense >= 0 && Enumerable.Range(0, 2048).Select(_ => FocusExitPuzzleSpec.Generate(random, tense))
            .All(puzzle => puzzle.Choices.Count == 6 && puzzle.Choices.Count(puzzle.Matches) == 1),
            "every sampled tense question offers exactly one answer among six choices");
    }
}
