using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private WindowsStatus.Snapshot? systemSnapshot;
    private bool systemStatusReading;
    private long nextSystemStatusRead;
    private DateTimeOffset? systemSampleTime;
    private readonly List<string> recentCharacters = new();

    /// <summary>Updates local status at a bounded cadence without blocking the session clock or polling the network externally.</summary>
    private async void RefreshSystemStatus()
    {
        if (closing) return;
        SystemStatusButton.Visibility = workspacePreferences.ShowSystemStatus ? Visibility.Visible : Visibility.Collapsed;
        EmojiPickerButton.Visibility = workspacePreferences.ShowEmojiPicker ? Visibility.Visible : Visibility.Collapsed;
        if (!workspacePreferences.ShowSystemStatus) return;
        UpdateSystemStatusText();
        if (systemStatusReading || Environment.TickCount64 < nextSystemStatusRead) return;
        systemStatusReading = true;
        nextSystemStatusRead = Environment.TickCount64 + 5000;
        try
        {
            var snapshot = await Task.Run(WindowsStatus.Read);
            if (!closing)
            {
                systemSnapshot = snapshot;
                systemSampleTime = DateTimeOffset.Now;
                UpdateSystemStatusText();
            }
        }
        catch { }
        finally { systemStatusReading = false; }
    }

    /// <summary>Reports the workspace input language rather than an inferred global keyboard layout.</summary>
    private static string WorkspaceInputLanguage()
    {
        try { return InputLanguageManager.Current.CurrentInputLanguage?.Name ?? "Unknown"; }
        catch { return "Unknown"; }
    }

    private void UpdateSystemStatusText()
    {
        string text = WorkspaceInputLanguage().ToUpperInvariant() + "  ·  " +
            (systemSnapshot is { } status ? $"{status.Network}  ·  {status.Audio}  ·  {status.Battery}" : "Reading status…");
        string label = workspacePreferences.CompactSystemStatus ? "Quick settings" : text;
        if (!Equals(SystemStatusButton.Content, label)) SystemStatusButton.Content = label;
        string tip = text + "\nSelect for quick settings and read-only details.";
        if (!Equals(SystemStatusButton.ToolTip, tip)) SystemStatusButton.ToolTip = tip;
    }

    /// <summary>Shows the most recently sampled indicators without changing OS controls.</summary>
    private void ShowSystemStatus()
    {
        var status = systemSnapshot;
        WorkspaceDialog.ShowReport(this, "System status",
            $"Workspace input language: {WorkspaceInputLanguage()}\n" +
            (status is null ? "System indicators have not been sampled yet. Enable the status strip to read them." :
                $"{status.NetworkDetail}\n{status.AudioDetail}\n{status.BatteryDetail}") +
            "\n\nRead-only local status; updates approximately every five seconds while visible. Network access is not tested by sending requests.");
    }

    private void SystemStatus_Click(object sender, RoutedEventArgs e) => ShowQuickSettings();
    /// <summary>Opens quick settings from Configuration even when the status area is hidden.</summary>
    private void QuickSettingsMenu_Click(object sender, RoutedEventArgs e) => ShowQuickSettings();

    /// <summary>Exposes header visibility and existing workspace controls without changing operating-system settings.</summary>
    private void InitializeSystemStatus()
    {
        var menu = new ContextMenu();
        menu.Items.Add(new MenuItem { Header = "System status", IsEnabled = false });
        SystemStatusButton.ContextMenu = menu;
        menu.Opened += (_, _) =>
        {
            menu.Items.Clear();
            WorkspacePicker.MenuAction(menu, "Quick settings…", ShowQuickSettings, glyph: "Settings");
            WorkspacePicker.MenuAction(menu, "View status report…", ShowSystemStatus, glyph: "Info");
            WorkspacePicker.MenuAction(menu, workspacePreferences.CompactSystemStatus ? "Expand indicators" : "Compact indicators",
                () => SaveClockPreferences(workspacePreferences with { CompactSystemStatus = !workspacePreferences.CompactSystemStatus }));
            WorkspacePicker.MenuAction(menu, "Hide system status", () => SaveClockPreferences(workspacePreferences with { ShowSystemStatus = false }));
            WorkspacePicker.MenuAction(menu, "Visibility settings…", () => OpenWorkspaceSettings(WorkspaceSettingsPage.Visibility), glyph: "Settings");
        };
    }

    /// <summary>Provides a live status view and shortcuts to the existing application-local settings.</summary>
    private void ShowQuickSettings()
    {
        if (closing) return;
        var dialog = new Window { Title = "Workspace quick settings", Width = 570, MinWidth = 340 };
        var body = new StackPanel();
        var statusText = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
        body.Children.Add(statusText);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        WrapPanel Group(string title)
        {
            body.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 4) });
            var panel = new WrapPanel();
            body.Children.Add(panel);
            return panel;
        }
        var utilities = Group("Desktop utilities");
        var appearance = Group("Workspace appearance");
        var audioControls = Group("Audio");
        Action? next = null;
        void OpenAfterClose(Action action) { next = action; dialog.DialogResult = true; }
        WorkspacePicker.Action(utilities, "Calendar", "Calendar", () => OpenAfterClose(ShowLocalCalendar));
        WorkspacePicker.Action(utilities, "Notifications", "Bell", () => OpenAfterClose(ToggleNotificationDrawer));
        WorkspacePicker.Action(utilities, "Emoji and more", "Note", () => OpenAfterClose(ShowEmojiPicker));
        WorkspacePicker.Action(appearance, "Theme", "Appearance", () => OpenAfterClose(() => OpenWorkspaceSettings(WorkspaceSettingsPage.Theme)));
        WorkspacePicker.Action(appearance, "Visual comfort", "Appearance", () => OpenAfterClose(() => OpenWorkspaceSettings(WorkspaceSettingsPage.Comfort)));
        WorkspacePicker.Action(appearance, "Visibility", "Settings", () => OpenAfterClose(() => OpenWorkspaceSettings(WorkspaceSettingsPage.Visibility)));
        var audio = WorkspacePicker.Action(audioControls, "Soundscape mixer", "Volume", () => OpenAfterClose(ShowAmbientMixer));
        var media = WorkspacePicker.Action(audioControls, "Toggle media controls", "Play", () => OpenAfterClose(ToggleMediaStrip));
        audio.IsEnabled = media.IsEnabled = activeTask is not null;
        WorkspacePicker.Action(appearance, "Sizing & spacing", "Expand", () => OpenAfterClose(() => OpenWorkspaceSettings(WorkspaceSettingsPage.Sizing)));
        WorkspacePicker.Action(appearance, "Typography", "Edit", () => OpenAfterClose(() => OpenWorkspaceSettings(WorkspaceSettingsPage.Typography)));
        var preferences = Group("Session & notebook");
        WorkspacePicker.Action(preferences, "Session behavior", "Focus", () => OpenAfterClose(() => OpenWorkspaceSettings(WorkspaceSettingsPage.Behavior)));
        WorkspacePicker.Action(preferences, "Notebook settings", "Note", () => OpenAfterClose(() => OpenWorkspaceSettings(WorkspaceSettingsPage.Notebook)));
        if (MainContentFrame.Content is Browser currentBrowser)
        {
            var website = Group("Current website");
            WorkspacePicker.Action(website, "Appearance", "Appearance", () => OpenAfterClose(currentBrowser.ShowAppearanceOptions));
            WorkspacePicker.Action(website, "Accessibility", "Note", () => OpenAfterClose(currentBrowser.ShowReadingOptions));
            WorkspacePicker.Action(website, "Saved profiles", "Settings", () => OpenAfterClose(currentBrowser.ShowWebsiteProfiles));
        }
        string Report()
        {
            var snapshot = systemSnapshot;
            return "Input language: " + WorkspaceInputLanguage() + Environment.NewLine +
                (snapshot is null ? "Status not sampled." : snapshot.NetworkDetail + Environment.NewLine + snapshot.AudioDetail + Environment.NewLine + snapshot.BatteryDetail) +
                Environment.NewLine + (systemSampleTime is { } sampled ? "Last read: " + FormatLocalTime(sampled) : "");
        }
        void Refresh()
        {
            string value = Report();
            if (statusText.Text != value) statusText.Text = value;
        }
        var actions = WorkspaceDialog.Actions();
        WorkspacePicker.Action(actions, "Copy status", "Copy", () => WorkspacePicker.CopyText(Report(), message => feedback.Text = message));
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        var footer = new StackPanel();
        footer.Children.Add(feedback);
        footer.Children.Add(actions);
        dialog.Content = WorkspaceDialog.Form(WorkspaceDialog.Heading(dialog.Title, "Settings", "Read-only Windows indicators and application-local controls."), body, footer);
        var update = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        update.Tick += (_, _) => Refresh();
        Refresh();
        update.Start();
        try { WorkspaceDialog.Show(dialog, this); }
        finally { update.Stop(); }
        if (!closing) next?.Invoke();
    }
    private void EmojiPicker_Click(object sender, RoutedEventArgs e) => ShowEmojiPicker();

    private sealed record CharacterChoice(string Value, string Name, string Group)
    {
        public string Label => Value + "   " + Name;
    }

    /// <summary>Local searchable character palette. Copies only on explicit selection; no keyboard injection or external GIF requests.</summary>
    private void ShowEmojiPicker()
    {
        var entries = new List<CharacterChoice>();
        void Add(string group, string items)
        {
            foreach (string item in items.Split('|', StringSplitOptions.RemoveEmptyEntries))
            {
                int separator = item.IndexOf(':');
                entries.Add(new CharacterChoice(item[..separator], item[(separator + 1)..], group));
            }
        }
        Add("Emoji", "😀:Grinning face|😄:Smile|😂:Tears of joy|🥰:Smiling with hearts|😍:Heart eyes|🙂:Slight smile|🙃:Upside down|😉:Wink|😊:Blush|🤔:Thinking|😅:Sweat smile|😴:Sleep|😭:Crying|😎:Sunglasses|😤:Determined|🥺:Pleading|🤩:Star eyes|😇:Halo|👀:Eyes|✨:Sparkles|💖:Sparkling heart|❤️:Red heart|💜:Purple heart|💙:Blue heart|💚:Green heart|🖤:Black heart|🤍:White heart|👍:Thumbs up|👎:Thumbs down|👏:Clap|🙌:Celebration|🤝:Handshake|🙏:Thanks|💪:Strength|🎉:Party|🎊:Confetti|🔥:Fire|⭐:Star|🌙:Moon|☀️:Sun|🌈:Rainbow|🌿:Herb|🍀:Clover|🌸:Blossom|🐈:Cat|🐦‍⬛:Black bird raven|🦉:Owl|🦊:Fox|🐉:Dragon|📚:Books|📖:Open book|📝:Memo|✏️:Pencil|💻:Laptop|🧠:Brain|💡:Idea|🔍:Search|🎵:Music|🎧:Headphones|☕:Coffee|🍵:Tea|⏰:Clock|✅:Check|❌:Cross|⚠️:Warning|🔖:Bookmark|🗂️:Folders");
        Add("Kaomoji", "(＾▽＾):Happy|(≧▽≦):Excited|(｡♥‿♥｡):Love|(￣▽￣):Grin|(¬‿¬):Smirk|(・_・):Neutral|(；ω；):Sad|(╥﹏╥):Crying|(ง •̀_•́)ง:Determined|¯\\_(ツ)_/¯:Shrug|(づ｡◕‿‿◕｡)づ:Hug|(•̀ᴗ•́)و:Victory|ฅ^•ﻌ•^ฅ:Cat|ʕ•ᴥ•ʔ:Bear|<3:Heart");
        Add("Symbols", "©:Copyright|®:Registered|™:Trademark|§:Section|¶:Paragraph|†:Dagger|‡:Double dagger|°:Degree|±:Plus minus|×:Multiply|÷:Divide|≠:Not equal|≤:Less or equal|≥:Greater or equal|≈:Approximately|∞:Infinity|√:Square root|π:Pi|µ:Micro|→:Right arrow|←:Left arrow|↑:Up arrow|↓:Down arrow|↔:Both directions|•:Bullet|…:Ellipsis|–:En dash|—:Em dash|✓:Check|✗:Cross|★:Star|☆:Outline star|♥:Heart|♠:Spade|♦:Diamond|♣:Club|♩:Music|€:Euro|£:Pound|¥:Yen|¢:Cent|«:Left quote|»:Right quote|“:Opening quote|”:Closing quote");
        var dialog = new Window { Title = "Emoji and more", Width = 620, Height = 560, MinWidth = 320, MinHeight = 300 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = WorkspaceDialog.Heading("Emoji and more", "Note", "Search characters or choose a category. Copy explicitly, then paste into your editor or website.");
        var list = new ListBox { DisplayMemberPath = nameof(CharacterChoice.Label), FontFamily = new System.Windows.Media.FontFamily("Segoe UI Emoji, Segoe UI"), FontSize = 18 };
        var search = WorkspacePicker.Search(header, "Search by name or character", list);
        var groups = new ComboBox { ItemsSource = new[] { "All", "Recent", "Emoji", "Kaomoji", "Symbols" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 6) };
        header.Children.Add(new Label { Content = "Category", Target = groups });
        header.Children.Add(groups);
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        header.Children.Add(feedback);
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var actions = WorkspaceDialog.Actions();
        // Wire the refresh callback only after both action buttons have been constructed.
        Action refreshResults = () => { };
        void Copy()
        {
            if (list.SelectedItem is CharacterChoice selected)
                WorkspacePicker.CopyText(selected.Value, message =>
                {
                    feedback.Text = message == "Copied." ? "Copied " + selected.Value : message;
                    if (message != "Copied.") return;
                    recentCharacters.Remove(selected.Value);
                    recentCharacters.Insert(0, selected.Value);
                    if (recentCharacters.Count > 24) recentCharacters.RemoveAt(recentCharacters.Count - 1);
                    refreshResults();
                    feedback.Text = "Copied " + selected.Value;
                });
        }
        var copy = WorkspacePicker.Action(actions, "Copy selected", "Copy", Copy);
        var clearRecent = WorkspacePicker.Action(actions, "Clear recent", "Undo", () => { recentCharacters.Clear(); refreshResults(); });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = true).IsCancel = true;
        root.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        void Filter()
        {
            var old = list.SelectedItem as CharacterChoice;
            bool recent = Equals(groups.SelectedItem, "Recent");
            var source = recent ? recentCharacters.Select(value => entries.First(item => item.Value == value)) : entries.AsEnumerable();
            var matches = source.Where(item => (recent || groups.SelectedIndex == 0 || Equals(groups.SelectedItem, item.Group)) &&
                FocusCompanion.ResourceSearchMatches(item.Name + " " + item.Value, search.Text)).ToArray();
            list.ItemsSource = matches;
            list.SelectedItem = old is not null && matches.Contains(old) ? old : null;
            copy.IsEnabled = list.SelectedItem is CharacterChoice;
            clearRecent.IsEnabled = recentCharacters.Count > 0;
            feedback.Text = matches.Length == 0 ? recent && recentCharacters.Count == 0 ? "No recent characters. Copy one from another category." : "No matching characters. Change the category or search." : $"{matches.Length} characters";
        }
        refreshResults = Filter;
        search.TextChanged += (_, _) => Filter();
        groups.SelectionChanged += (_, _) => Filter();
        list.SelectionChanged += (_, _) => copy.IsEnabled = list.SelectedItem is CharacterChoice;
        list.PreviewKeyDown += (_, args) => { if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None) { args.Handled = true; Copy(); } };
        list.MouseDoubleClick += (_, args) =>
        {
            if (args.OriginalSource is DependencyObject hit && ItemsControl.ContainerFromElement(list, hit) is ListBoxItem) Copy();
        };
        WorkspacePicker.RowMenu(list, menu => WorkspacePicker.MenuButton(menu, copy));
        dialog.Content = root;
        dialog.Loaded += (_, _) => search.Focus();
        Filter();
        WorkspaceDialog.Show(dialog, this);
    }
}
