using Lockdown_and_Focus;

static void Check(bool condition, string name)
{
    if (!condition)
        throw new InvalidOperationException("Failed: " + name);
    Console.WriteLine("PASS: " + name);
}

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

var exitPrompts = new FocusExitPrompts();
Check(FocusExitPrompts.Count == 32, "reflective exit template count");
string lastPrompt = "";
for (int index = 0; index < 100; index++)
{
    string nextPrompt = exitPrompts.Next("Raven", "Reading {chapter}", "exit");
    Check(nextPrompt != lastPrompt && nextPrompt.Contains("Reading {chapter}") && nextPrompt.Contains("exit"), "fresh personalized exit statement");
    lastPrompt = nextPrompt;
}
Check(exitPrompts.Next("Raven", "Reading", "end this session").Contains("end this session"), "session termination wording");
