namespace Lockdown_and_Focus.Settings;

/// <summary>Shared command definitions for shortcut editing and validation.</summary>
internal static partial class WorkspaceKeybindings
{
    /// <summary>Command identity, visible label, input scope and initial chord.</summary>
    internal sealed record Binding(string Id, string Name, string Scope, string Default);

    /// <summary>Available workspace and editor shortcuts in display order.</summary>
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
}
