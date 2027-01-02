using Lockdown_and_Focus.Platform;
using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Settings;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Data;
using System.Windows.Media;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private WindowsStatus.Snapshot? systemSnapshot;
    private bool systemStatusReading;
    private long nextSystemStatusRead;
    private DateTimeOffset? systemSampleTime;
    /// <summary>Explicit character pins live only until the workspace closes, separately from recent use.</summary>
    private readonly HashSet<string> pinnedCharacters = new(StringComparer.Ordinal);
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

    private sealed record CharacterChoice(string Value, string Name, string Group, string Subgroup = "", string SearchText = "")
    {
        public string Label => Value + "   " + Name + " · " +
            string.Join(" ", Value.EnumerateRunes().Select(rune => $"U+{rune.Value:X4}"));
    }

    /// <summary>Global character picker retains explicit copy-only behavior.</summary>
    private void ShowEmojiPicker() => ShowEmojiPicker(this, null);

    /// <summary>Opens the same local picker for copying or explicit insertion into an editor.</summary>
    private void ShowEmojiPicker(Window owner, Func<string, bool>? insert)
    {
        if (closing) return;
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
        string? catalogueWarning = null;
        try
        {
            var oldNames = entries.GroupBy(item => item.Value, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => string.Join(" ", group.Select(item => item.Name)),
                    StringComparer.Ordinal);
            var expanded = UnicodeCharacterCatalog.Entries.Select(item => new CharacterChoice(
                item.Value, item.Name, item.Group, item.Subgroup,
                item.SearchText + " " + oldNames.GetValueOrDefault(item.Value, ""))).ToList();
            var known = new HashSet<string>(expanded.Select(item => item.Value), StringComparer.Ordinal);
            expanded.AddRange(entries.Where(item => known.Add(item.Value)));
            entries = expanded;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or DecoderFallbackException)
        {
            catalogueWarning = "Expanded catalogue unavailable: " + error.Message;
        }
        var searchIndex = entries.ToDictionary(item => item.Value,
            item => item.Name + " " + item.Value + " " + item.Group + " " + item.Subgroup + " " + item.SearchText,
            StringComparer.Ordinal);
        var lookup = entries.ToDictionary(entry => entry.Value, StringComparer.Ordinal);
        var dialog = new Window { Title = "Emoji and more", Width = 760, Height = 650, MinWidth = 420, MinHeight = 450 };
        var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
        var header = new StackPanel();
        var list = new ListBox { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        System.Windows.Automation.AutomationProperties.SetName(list, "Characters");
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        list.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(WrapPanel)));
        var tile = new FrameworkElementFactory(typeof(StackPanel));
        tile.SetValue(FrameworkElement.WidthProperty, 118.0);
        tile.SetValue(FrameworkElement.MarginProperty, new Thickness(2));
        tile.SetBinding(FrameworkElement.ToolTipProperty, new Binding(nameof(CharacterChoice.Label)));
        tile.SetBinding(System.Windows.Automation.AutomationProperties.NameProperty, new Binding(nameof(CharacterChoice.Label)));
        var glyph = new FrameworkElementFactory(typeof(TextBlock));
        glyph.SetBinding(TextBlock.TextProperty, new Binding(nameof(CharacterChoice.Value)));
        glyph.SetValue(TextBlock.FontFamilyProperty, new FontFamily("Segoe UI Emoji, Segoe UI Symbol, Segoe UI"));
        glyph.SetValue(TextBlock.FontSizeProperty, 23.0);
        glyph.SetValue(TextBlock.TextAlignmentProperty, TextAlignment.Center);
        glyph.SetValue(TextBlock.TextWrappingProperty, TextWrapping.NoWrap);
        tile.AppendChild(glyph);
        var name = new FrameworkElementFactory(typeof(TextBlock));
        name.SetBinding(TextBlock.TextProperty, new Binding(nameof(CharacterChoice.Name)));
        name.SetValue(TextBlock.FontSizeProperty, 10.0);
        name.SetValue(TextBlock.TextAlignmentProperty, TextAlignment.Center);
        name.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
        tile.AppendChild(name);
        list.ItemTemplate = new DataTemplate { VisualTree = tile };
        var search = WorkspacePicker.Search(header, "Search by name or character", list);
        var navigation = new WrapPanel();
        header.Children.Add(navigation);
        var categories = new ComboBox { ItemsSource = new[] { "All", "Recent", "Pinned", "Emoji", "Kaomoji", "Symbols" },
            SelectedIndex = 0, MinWidth = 110, VerticalAlignment = VerticalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetName(categories, "Character category");
        navigation.Children.Add(categories);
        var count = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(count, System.Windows.Automation.AutomationLiveSetting.Polite);
        int page = 0;
        const int pageSize = 128;
        Action refreshResults = () => { };
        var previous = WorkspacePicker.Action(navigation, "Previous", "Back", () => { page--; refreshResults(); });
        var next = WorkspacePicker.Action(navigation, "Next", "Forward", () => { page++; refreshResults(); });
        navigation.Children.Add(count);
        var options = new WrapPanel();
        options.Children.Add(WorkspaceDialog.RememberSize(dialog, "characters"));
        var sequence = new ComboBox { ItemsSource = new[] { "All sequences", "Single scalar", "Joined with ZWJ",
            "Skin tone", "Emoji selector", "Regional pairs", "ASCII only" }, SelectedIndex = 0 };
        var subgroup = new ComboBox { ItemsSource = new[] { "All subgroups" }.Concat(entries.Select(row => row.Subgroup)
            .Where(label => label.Length > 0).Distinct().OrderBy(label => label)).ToArray(), SelectedIndex = 0, MaxWidth = 210 };
        System.Windows.Automation.AutomationProperties.SetName(sequence, "Unicode sequence filter");
        System.Windows.Automation.AutomationProperties.SetName(subgroup, "Character subgroup");
        options.Children.Add(sequence);
        options.Children.Add(subgroup);
        var alphabetical = new CheckBox { Content = "Sort by name", Margin = new Thickness(6) };
        var exact = new CheckBox { Content = "Exact name or value", Margin = new Thickness(6) };
        options.Children.Add(alphabetical);
        options.Children.Add(exact);
        var first = WorkspacePicker.Action(options, "First page", "Back", () => { page = 0; refreshResults(); });
        var last = WorkspacePicker.Action(options, "Last page", "Forward", () => { page = int.MaxValue; refreshResults(); });
        WorkspacePicker.Action(navigation, "Reset", "Undo", () =>
        {
            sequence.SelectedIndex = subgroup.SelectedIndex = categories.SelectedIndex = 0;
            exact.IsChecked = alphabetical.IsChecked = false;
            search.Clear();
            page = 0;
            refreshResults();
            search.Focus();
        });
        options.Children.Add(new TextBlock { Text = "Right-click or Shift+F10 to pin or copy a format. Pins last until the workspace closes.",
            TextWrapping = TextWrapping.Wrap, MaxWidth = 280 });
        header.Children.Add(new Expander { Header = "Filters, sorting and recent history", Content = options });
        if (catalogueWarning is not null)
            header.Children.Add(new TextBlock { Text = catalogueWarning, TextWrapping = TextWrapping.Wrap });
        root.Children.Add(WorkspaceDialog.Band(header, Dock.Top));
        var footer = new StackPanel();
        var selection = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
        System.Windows.Automation.AutomationProperties.SetLiveSetting(feedback, System.Windows.Automation.AutomationLiveSetting.Polite);
        footer.Children.Add(selection);
        footer.Children.Add(feedback);
        var actions = WorkspaceDialog.Actions();
        footer.Children.Insert(0, actions);
        string? accepted = null;
        void Remember(CharacterChoice selected)
        {
            recentCharacters.Remove(selected.Value);
            recentCharacters.Insert(0, selected.Value);
            if (recentCharacters.Count > 24) recentCharacters.RemoveAt(recentCharacters.Count - 1);
        }
        void Copy()
        {
            if (list.SelectedItem is not CharacterChoice selected) return;
            WorkspacePicker.CopyText(selected.Value, message =>
            {
                if (message == "Copied.") { Remember(selected); refreshResults(); }
                feedback.Text = message == "Copied." ? "Copied " + selected.Value : message;
            });
        }
        void Choose()
        {
            if (list.SelectedItem is not CharacterChoice selected) return;
            if (insert is null) { Copy(); return; }
            accepted = selected.Value;
            dialog.DialogResult = true;
        }
        var primary = WorkspacePicker.Action(actions, insert is null ? "Copy selected" : "Insert selected", insert is null ? "Copy" : "Check", Choose);
        Button? copy = insert is null ? null : WorkspacePicker.Action(actions, "Copy", "Copy", Copy);
        var clearRecent = WorkspacePicker.Action(options, "Clear recent", "Undo", () =>
        {
            recentCharacters.Clear(); refreshResults(); feedback.Text = "Recent characters cleared.";
        });
        WorkspacePicker.Action(actions, "Close", "Close", () => dialog.DialogResult = false).IsCancel = true;
        root.Children.Add(WorkspaceDialog.Band(footer, Dock.Bottom));
        root.Children.Add(WorkspaceDialog.Surface(list, 4));
        void UpdateSelection()
        {
            primary.IsEnabled = list.SelectedItem is CharacterChoice;
            if (copy is not null) copy.IsEnabled = primary.IsEnabled;
            selection.Text = list.SelectedItem is CharacterChoice item ? item.Label + (pinnedCharacters.Contains(item.Value) ? " · Pinned" : "") : "Select a character.";
        }
        void Filter()
        {
            var old = list.SelectedItem as CharacterChoice;
            string group = categories.SelectedItem as string ?? "All";
            bool recent = group == "Recent";
            var source = recent ? recentCharacters.Where(lookup.ContainsKey).Select(value => lookup[value]) : entries.AsEnumerable();
            string[] terms = search.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            var query = source.Where(item => (recent || group == "All" || group == item.Group ||
                (group == "Pinned" && pinnedCharacters.Contains(item.Value))) &&
                (subgroup.SelectedIndex == 0 || item.Subgroup == subgroup.SelectedItem as string) &&
                UnicodeCharacterCatalog.MatchesSequence(item.Value, sequence.SelectedIndex) &&
                (terms.Length == 0 || (exact.IsChecked == true
                    ? item.Value == search.Text || item.Name.Equals(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)
                    : terms.All(term => searchIndex[item.Value].Contains(term, StringComparison.OrdinalIgnoreCase)))));
            if (alphabetical.IsChecked == true) query = query.OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase);
            var matches = query.ToArray();
            page = Math.Clamp(page, 0, Math.Max(0, (matches.Length - 1) / pageSize));
            int start = page * pageSize;
            var visible = matches.Skip(start).Take(pageSize).ToArray();
            first.IsEnabled = previous.IsEnabled = page > 0;
            last.IsEnabled = next.IsEnabled = start + visible.Length < matches.Length;
            list.ItemsSource = visible;
            list.SelectedItem = old is not null && visible.Contains(old) ? old : null;
            if (visible.Length > 0) list.ScrollIntoView(list.SelectedItem ?? visible[0]);
            clearRecent.IsEnabled = recentCharacters.Count > 0;
            count.Text = matches.Length == 0 ? recent && recentCharacters.Count == 0 ?
                "No recent characters yet." : "No matches." : $"{start + 1}–{start + visible.Length} of {matches.Length}";
            UpdateSelection();
        }
        root.SizeChanged += (_, _) =>
        {
            bool compact = root.ActualWidth < 510 || root.ActualHeight < 480;
            categories.MinWidth = compact ? 90 : 120;
            navigation.Margin = new Thickness(0, 0, 0, compact ? 0 : WorkspaceDialog.SmallGap);
        };
        refreshResults = Filter;
        sequence.SelectionChanged += (_, _) => { page = 0; Filter(); };
        subgroup.SelectionChanged += (_, _) => { page = 0; Filter(); };
        foreach (var toggle in new[] { exact, alphabetical })
        {
            toggle.Checked += (_, _) => { page = 0; Filter(); };
            toggle.Unchecked += (_, _) => { page = 0; Filter(); };
        }
        categories.SelectionChanged += (_, _) => { page = 0; Filter(); };
        search.TextChanged += (_, _) => { page = 0; Filter(); };
        list.SelectionChanged += (_, _) => UpdateSelection();
        list.PreviewKeyDown += (_, args) =>
        { if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None) { args.Handled = true; Choose(); } };
        list.MouseDoubleClick += (_, args) =>
        { if (args.OriginalSource is DependencyObject hit && ItemsControl.ContainerFromElement(list, hit) is ListBoxItem) Choose(); };
        WorkspacePicker.RowMenu(list, menu =>
        {
            WorkspacePicker.MenuButton(menu, primary);
            if (copy is not null) WorkspacePicker.MenuButton(menu, copy);
            if (list.SelectedItem is not CharacterChoice row) return;
            WorkspacePicker.MenuAction(menu, pinnedCharacters.Contains(row.Value) ? "Unpin" : "Pin for this workspace", () =>
            {
                bool added = pinnedCharacters.Add(row.Value);
                if (!added) pinnedCharacters.Remove(row.Value);
                Filter();
                feedback.Text = (added ? "Pinned " : "Unpinned ") + row.Name;
            }, glyph: "Note");
            var formats = WorkspacePicker.MenuGroup(menu, "Copy as", "Copy");
            void AddFormat(string label, string value) => WorkspacePicker.MenuAction(formats, label,
                () => WorkspacePicker.CopyText(value, message => feedback.Text = message), glyph: "Copy");
            AddFormat("Name", row.Name);
            foreach (var format in UnicodeCharacterCatalog.Representations(row.Value))
                AddFormat(format.Label, format.Text);
            WorkspacePicker.MenuAction(menu, "Inspect sequence…", () => WorkspaceDialog.ShowReport(dialog, row.Name,
                $"{row.Group} · {row.Subgroup}\n{row.Value}\n{row.Value.Length} UTF-16 units · {Encoding.UTF8.GetByteCount(row.Value)} UTF-8 bytes\n" +
                string.Join("\n", row.Value.EnumerateRunes().Select(r => $"U+{r.Value:X4} · {Rune.GetUnicodeCategory(r)}"))), glyph: "Info");
        });
        dialog.Content = root;
        dialog.Loaded += (_, _) => search.Focus();
        Filter();
        if (WorkspaceDialog.Show(dialog, owner) == true && accepted is not null && !closing && insert?.Invoke(accepted) == true &&
            entries.FirstOrDefault(item => item.Value == accepted) is { } chosen)
            Remember(chosen);
    }
}
