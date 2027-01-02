namespace Lockdown_and_Focus.Settings;

/// <summary>Compares accepted settings with a draft without opening a window.</summary>
internal static class SettingsChanges
{
    /// <summary>Lists the settings sections that differ between a draft and accepted preferences.</summary>
    /// <param name="draft">Current settings draft.</param>
    /// <param name="accepted">Last accepted settings.</param>
    /// <returns>Ordered section names that contain at least one changed value.</returns>
    internal static string[] ChangedSections(WorkspacePreferences draft, WorkspacePreferences accepted)
    {
        accepted = accepted with { InstructionSize = accepted.InstructionSize ?? accepted.HeadingSize };
        var changed = new List<string>();
        if (draft.Background != accepted.Background || draft.Toolbar != accepted.Toolbar || draft.Selection != accepted.Selection ||
            draft.TextColor != accepted.TextColor || draft.Accent != accepted.Accent || draft.Separator != accepted.Separator)
            changed.Add("Theme");
        if (draft.HeadingSize != accepted.HeadingSize || draft.InstructionSize != accepted.InstructionSize ||
            draft.AutoFitInstructions != accepted.AutoFitInstructions || draft.MinimumInstructionSize != accepted.MinimumInstructionSize ||
            draft.ToolbarTextSize != accepted.ToolbarTextSize || draft.IconSize != accepted.IconSize ||
            draft.TabSpacing != accepted.TabSpacing || draft.TabVerticalSpacing != accepted.TabVerticalSpacing ||
            draft.DetailSize != accepted.DetailSize || draft.FooterSize != accepted.FooterSize ||
            draft.WorkspaceZoom != accepted.WorkspaceZoom || draft.ContentMargin != accepted.ContentMargin ||
            !string.Equals(WorkspaceDensity.Resolve(draft.DensityPreset).Name, WorkspaceDensity.Resolve(accepted.DensityPreset).Name, StringComparison.Ordinal))
            changed.Add("Sizing & spacing");
        if (draft.ShowBreakReturn != accepted.ShowBreakReturn || draft.ShowNextAction != accepted.ShowNextAction ||
            draft.ShowHelper != accepted.ShowHelper || draft.ShowClock != accepted.ShowClock ||
            draft.ShowLocalClock != accepted.ShowLocalClock || draft.FollowWindowsClock != accepted.FollowWindowsClock ||
            draft.LocalClock24Hour != accepted.LocalClock24Hour || draft.LocalClockSeconds != accepted.LocalClockSeconds ||
            draft.ShowLocalDate != accepted.ShowLocalDate || draft.ShowSystemStatus != accepted.ShowSystemStatus ||
            draft.ShowEmojiPicker != accepted.ShowEmojiPicker || draft.CompactSystemStatus != accepted.CompactSystemStatus ||
            draft.ShowIcons != accepted.ShowIcons || draft.ShowQuickCapture != accepted.ShowQuickCapture ||
            draft.ShowProgressStrip != accepted.ShowProgressStrip || draft.StartCompact != accepted.StartCompact)
            changed.Add("Visibility");
        if (draft.ExtendedShortcuts != accepted.ExtendedShortcuts || draft.MaskWindowsKey != accepted.MaskWindowsKey ||
            draft.LegacyLocalKeys != accepted.LegacyLocalKeys || draft.RecordHistoryByDefault != accepted.RecordHistoryByDefault ||
            draft.SpokenRemindersByDefault != accepted.SpokenRemindersByDefault || draft.IntentionReminderMinutes != accepted.IntentionReminderMinutes ||
            draft.StatusAnnouncementLevel != accepted.StatusAnnouncementLevel)
            changed.Add("Session behavior");
        if (draft.ComfortMode != accepted.ComfortMode || draft.ComfortStrength != accepted.ComfortStrength || draft.ComfortTint != accepted.ComfortTint)
            changed.Add("Visual comfort");
        if (draft.Typography != accepted.Typography || draft.UseThemeTypography != accepted.UseThemeTypography || draft.FontOverrides != accepted.FontOverrides)
            changed.Add("Typography");
        if (draft.NotebookFontSize != accepted.NotebookFontSize || draft.NotebookPreviewZoom != accepted.NotebookPreviewZoom ||
            draft.NotebookSpellCheck != accepted.NotebookSpellCheck || draft.PlainNotebookPreview != accepted.PlainNotebookPreview)
            changed.Add("Notebook");
        return changed.ToArray();
    }
}
