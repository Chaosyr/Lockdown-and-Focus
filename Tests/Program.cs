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
