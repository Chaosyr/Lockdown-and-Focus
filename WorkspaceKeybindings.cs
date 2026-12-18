using System.Windows;
using System.Windows.Input;

namespace Lockdown_and_Focus;

/// <summary>Local application gesture definitions, independent of Windows shortcut filtering.</summary>
internal static class WorkspaceKeybindings
{
    internal sealed record Binding(string Id, string Name, string Scope, string Default);
    internal static readonly Binding[] Actions =
    {
        new("commands", "Find workspace actions", "Workspace", "Ctrl+Shift+F2"),
        new("home", "Task home", "Workspace", ""),
        new("desk", "Focus desk", "Workspace", ""),
        new("tabs", "Manage tabs", "Workspace", ""),
        new("park", "Park distraction", "Workspace", ""),
        new("parking", "Parking lot", "Workspace", ""),
        new("scratch", "Session scratchpad", "Workspace", ""),
        new("notes", "Toggle notebook", "Workspace", ""),
        new("focus-toolbar", "Focus task toolbar", "Workspace", "Ctrl+Shift+F3"),
        new("focus-resource", "Focus resource content", "Workspace", "Ctrl+Shift+F4"),
        new("focus-notebook", "Focus notebook editor", "Workspace", "Ctrl+Shift+F5"),
        new("focus-footer", "Focus footer actions", "Workspace", "Ctrl+Shift+F6"),
        new("navigation-map", "Keyboard navigation map", "Workspace", "Ctrl+Shift+M"),
        new("bold", "Bold", "Editor", "Ctrl+B"),
        new("italic", "Italic", "Editor", "Ctrl+I"),
        new("underline", "Underline", "Editor", "Ctrl+U"),
        new("strike", "Strikethrough", "Editor", ""),
        new("code", "Inline code", "Editor", ""),
        new("link", "Link template", "Editor", ""),
        new("find", "Find text", "Editor", "Ctrl+F"),
        new("outline", "Notebook outline (notebook only)", "Editor", ""),
        new("characters", "Insert emoji or symbol", "Editor", "")
    };

    /// <summary>Validates a safe local chord. Native editing, AltGr, Windows shortcuts and recovery remain reserved.</summary>
    internal static string? Chord(Key key, ModifierKeys modifiers, string scope)
    {
        bool letter = (int)key >= (int)Key.A && (int)key <= (int)Key.Z;
        bool function = (int)key >= (int)Key.F1 && (int)key <= (int)Key.F12;
        if (!letter && !function) return null;
        if (modifiers != ModifierKeys.Control && modifiers != (ModifierKeys.Control | ModifierKeys.Shift)) return null;
        bool shift = modifiers.HasFlag(ModifierKeys.Shift);
        if (scope == "Workspace" && !shift) return null;
        if (key == Key.F12 && shift) return null;
        if (letter && !shift && key is (Key.A or Key.C or Key.V or Key.X or Key.Z or Key.Y or Key.S or Key.P or Key.W or Key.N or Key.O)) return null;
        if (letter && shift && key is (Key.Z or Key.V)) return null;
        return "Ctrl+" + (shift ? "Shift+" : "") + key;
    }

    /// <summary>Returns a normalized complete snapshot, rejecting invalid or conflicting saved overrides.</summary>
    internal static Dictionary<string, string> Effective(Dictionary<string, string>? overrides)
    {
        var defaults = Actions.ToDictionary(action => action.Id, action => action.Default, StringComparer.Ordinal);
        if (overrides is null) return defaults;
        var result = new Dictionary<string, string>(defaults, StringComparer.Ordinal);
        foreach (var action in Actions)
            if (overrides.TryGetValue(action.Id, out string? value)) result[action.Id] = value ?? "";
        return Validate(result) is null ? result : defaults;
    }

    internal static string? Validate(Dictionary<string, string> bindings)
    {
        var used = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var action in Actions)
        {
            if (!bindings.TryGetValue(action.Id, out string? value)) value = action.Default;
            if (string.IsNullOrEmpty(value)) continue;
            string[] pieces = value.Split('+');
            if (pieces.Length is < 2 or > 3 || !Enum.TryParse<Key>(pieces[^1], out var key) ||
                value != Chord(key, pieces.Length == 3 ? ModifierKeys.Control | ModifierKeys.Shift : ModifierKeys.Control, action.Scope))
                return action.Name + ": unsupported or reserved key combination.";
            if (used.TryGetValue(value, out string? conflict)) return action.Name + " conflicts with " + conflict + " (" + value + ").";
            used[value] = action.Name;
        }
        return null;
    }

    /// <summary>Matches only an application-owned keyboard event in the requested scope.</summary>
    internal static string? Match(Dictionary<string, string>? overrides, string scope, KeyEventArgs args)
    {
        string? chord = Chord(args.Key, Keyboard.Modifiers, scope);
        if (chord is null) return null;
        var bindings = Effective(overrides);
        return Actions.FirstOrDefault(action => action.Scope == scope && bindings[action.Id] == chord)?.Id;
    }
}
