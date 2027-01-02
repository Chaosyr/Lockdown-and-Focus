using Lockdown_and_Focus.Tasks;
using System.IO;

namespace Lockdown_and_Focus.Session;

/// <summary>A locally retained toolbar entry, independent of session history and task configuration.</summary>
/// <param name="Kind">Configured resource, temporary website or additional document.</param>
/// <param name="Name">Configured resource name or last visible temporary title.</param>
/// <param name="Target">Configured target or temporary URL/executable.</param>
/// <param name="Open">Whether the entry represented an opened view.</param>
/// <param name="Address">Last restorable browser address, if present.</param>
/// <param name="Width">Optional explicit toolbar width in device-independent pixels.</param>
internal sealed record RetainedWorkspaceTab(string Kind, string Name, string Target, bool Open, string? Address = null, double? Width = null)
{
    /// <summary>Whether to show a fixed resource shortcut.</summary>
    public bool Pinned { get; init; }
    /// <summary>Presentation-only toolbar visibility; older descriptors default to visible.</summary>
    public bool Hidden { get; init; }
    /// <summary>Optional user-defined resource group; independent of tab order and pin state.</summary>
    public string Group { get; init; } = "";
    /// <summary>Optional presentation-only name, separate from the configured or live resource identity.</summary>
    public string DisplayName { get; init; } = "";
    /// <summary>Gets the visible name, falling back to the original name.</summary>
    internal string VisibleName => string.IsNullOrWhiteSpace(DisplayName) ? Name : DisplayName;
    /// <summary>Maximum fixed shortcuts, to protect workspace navigation space.</summary>
    internal const int MaximumPins = 3;

    /// <summary>Minimum explicit tab width.</summary>
    internal const double MinimumWidth = 96;
    /// <summary>Maximum explicit tab width.</summary>
    internal const double MaximumWidth = 640;
    /// <summary>Maximum automatic tab width.</summary>
    internal const double AutomaticMaximumWidth = 260;

    /// <summary>Whether the entry belongs to the current task configuration rather than a temporary tab.</summary>
    internal bool Configured => Kind == "configured";
    /// <summary>Validates supported targets and presentation metadata without creating a view.</summary>
    internal bool IsValid => !string.IsNullOrWhiteSpace(Name) &&
        !string.IsNullOrWhiteSpace(Target) && Target.Length <= 65536 &&
        Group is not null && DisplayName is not null && (Width is null || Width.Value >= MinimumWidth && Width.Value <= MaximumWidth) &&
        (Kind switch
        {
            "configured" => RestorableAddress(Target) || IsExecutable(Target),
            "web" => RestorableAddress(Target) && Open,
            "document" => IsExecutable(Target) && Open && Address is null,
            _ => false
        }) && (Address is null || (Open && RestorableAddress(Address) && (Kind == "web" || RestorableAddress(Target))));

    /// <summary>Accepts ordinary HTTP(S) addresses and blank tabs, excluding embedded URL credentials.</summary>
    internal static bool RestorableAddress(string? address) => address == "about:blank" ||
        (address is not null && address.Length <= 65536 && FocusTasks.TryWebUri(address, out Uri? uri) &&
            uri is not null && string.IsNullOrEmpty(uri.UserInfo));

    /// <summary>Checks an absolute executable target without launching it.</summary>
    private static bool IsExecutable(string target) => Path.IsPathFullyQualified(target) &&
        Path.GetExtension(target).Equals(".exe", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Per-task ordered workspace descriptors; never stores native handles, process identifiers or capture consent.</summary>
/// <param name="Tabs">Toolbar entries in visual order.</param>
/// <param name="LastIndex">Last used open entry index, or -1.</param>
internal sealed record RetainedWorkspace(RetainedWorkspaceTab[] Tabs, int LastIndex)
{
    /// <summary>Checks file bounds and the optional resume target.</summary>
    internal bool IsValid => Tabs is not null && Tabs.Length <= 1024 &&
        Tabs.All(tab => tab is not null && tab.IsValid) &&
        Tabs.Count(tab => tab.Open) <= 32 && Tabs.Count(tab => tab.Pinned) <= RetainedWorkspaceTab.MaximumPins &&
        (LastIndex == -1 || LastIndex >= 0 && LastIndex < Tabs.Length && Tabs[LastIndex].Open);
}
