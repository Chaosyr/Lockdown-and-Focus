using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Lockdown_and_Focus.Presentation;

/// <summary>Provides consistent Windows vector-font symbols without external image downloads or generated artwork.</summary>
public static class WorkspaceIcons
{
    /// <summary>Attached icon name for string-content buttons and menu items.</summary>
    public static readonly DependencyProperty GlyphProperty = DependencyProperty.RegisterAttached(
        "Glyph", typeof(string), typeof(WorkspaceIcons), new PropertyMetadata(null, GlyphChanged));

    /// <summary>Gets the attached symbol name.</summary>
    public static string? GetGlyph(DependencyObject element) => (string?)element.GetValue(GlyphProperty);

    /// <summary>Sets the attached symbol name, preserving the original dynamic label.</summary>
    public static void SetGlyph(DependencyObject element, string value) => element.SetValue(GlyphProperty, value);

    /// <summary>Displays a glyph alone while preserving the button's content and automation name.</summary>
    public static readonly DependencyProperty IconOnlyProperty = DependencyProperty.RegisterAttached(
        "IconOnly", typeof(bool), typeof(WorkspaceIcons), new PropertyMetadata(false, IconOnlyChanged));

    /// <summary>Gets whether a button displays its icon without a visible label.</summary>
    public static bool GetIconOnly(DependencyObject element) => (bool)element.GetValue(IconOnlyProperty);

    /// <summary>Sets whether a button displays only its icon.</summary>
    public static void SetIconOnly(DependencyObject element, bool value) => element.SetValue(IconOnlyProperty, value);

    /// <summary>Rebuilds the glyph template regardless of attached-property initialization order.</summary>
    private static void IconOnlyChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
    {
        if (element is Button button && GetGlyph(button) is string name)
            ApplyButtonGlyph(button, name);
    }

    /// <summary>Maps named symbols to the Windows Segoe MDL2 Assets font.</summary>
    private static string Symbol(string? name) => name switch
    {
        "Settings" => "\uE713",
        "Home" => "\uE80F",
        "Desk" => "\uE7F4",
        "Web" => "\uE774",
        "App" => "\uE8A7",
        "Tasks" => "\uE8FD",
        "Appearance" => "\uE790",
        "Focus" => "\uE7C1",
        "History" => "\uE81C",
        "Session" => "\uE768",
        "Edit" => "\uE70F",
        "Add" => "\uE710",
        "Minus" => "\uE738",
        "Check" => "\uE73E",
        "Undo" => "\uE7A7",
        "Break" => "\uE916",
        "Note" => "\uE70B",
        "Back" => "\uE72B",
        "Forward" => "\uE72A",
        "Refresh" => "\uE72C",
        "External" => "\uE8A7",
        "Close" => "\uE711",
        "Expand" => "\uE740",
        "Save" => "\uE74E",
        "Copy" => "\uE8C8",
        "Search" => "\uE721",
        "Exit" => "\uE8AC",
        "Play" => "\uE768",
        "Menu" => "\uE700",
        "Volume" => "\uE767",
        "Zoom" => "\uE71E",
        "List" => "\uE8FD",
        "Info" => "\uE946",
        "Bell" => "\uE7ED",
        "Calendar" => "\uE787",
        "Clock" => "\uE823",
        "Emoji" => "\uE899",
        "Network" => "\uE701",
        "Battery" => "\uE83F",
        "Pin" => "\uE718",
        "Hide" => "\uED1A",
        "Previous" => "\uE892",
        "Next" => "\uE893",
        "Pause" => "\uE769",
        "Mute" => "\uE74F",
        "Bold" => "\uE8DD",
        "Italic" => "\uE8DB",
        "Underline" => "\uE8DC",
        "Strike" => "\uEDE0",
        "Link" => "\uE71B",
        "Image" => "\uE8B9",
        "Code" => "\uE943",
        "Heading" => "\uE8D2",
        "Bullets" => "\uE8FD",
        "Numbered" => "\uEA1C",
        "Indent" => "\uE7E1",
        "Outdent" => "\uE7E0",
        "Quote" => "\uE8DD",
        "Table" => "\uE80A",
        "Align" => "\uE8E3",
        "Warning" => "\uE7BA",
        "Delete" => "\uE74D",
        "Filter" => "\uE71C",
        "Cut" => "\uE8C6",
        "Paste" => "\uE77F",
        "Redo" => "\uE7A6",
        _ => "\uE946"
    };

    /// <summary>Chooses a semantic fallback for plain action labels when no explicit icon is supplied.</summary>
    internal static string ForLabel(string? label)
    {
        string value = (label ?? "").Trim().ToLowerInvariant();
        if (value.StartsWith("copy")) return "Copy";
        if (value.StartsWith("cut")) return "Cut";
        if (value.StartsWith("paste")) return "Paste";
        if (value.StartsWith("undo")) return "Undo";
        if (value.StartsWith("redo")) return "Redo";
        if (value.Contains("notification") || value.Contains("remind")) return "Bell";
        if (value.Contains("calendar") || value.Contains("date")) return "Calendar";
        if (value.Contains("clock") || value.Contains("time zone") || value.Contains("snooze")) return "Clock";
        if (value.Contains("emoji")) return "Emoji";
        if (value.Contains("delete") || value.Contains("remove") || value.StartsWith("clear")) return "Delete";
        if (value.Contains("close") || value.Contains("cancel") || value.StartsWith("dismiss")) return "Close";
        if (value.Contains("exit")) return "Exit";
        if (value.Contains("save") || value.Contains("export")) return "Save";
        if (value.Contains("pin")) return "Pin";
        if (value.StartsWith("hide")) return "Hide";
        if (value.Contains("search") || value.StartsWith("find")) return "Search";
        if (value.Contains("theme") || value.Contains("color") || value.Contains("comfort")) return "Appearance";
        if (value.Contains("volume") || value.Contains("audio") || value.Contains("sound")) return "Volume";
        if (value.Contains("mute")) return "Mute";
        if (value.Contains("previous") || value.StartsWith("back")) return "Back";
        if (value.StartsWith("next") || value.StartsWith("forward")) return "Forward";
        if (value.Contains("zoom") || value.Contains("size")) return "Zoom";
        if (value.Contains("refresh") || value.Contains("reload") || value.Contains("reset") || value.Contains("restore")) return "Refresh";
        if (value.Contains("check") || value.Contains("validate") || value.Contains("complete") || value.Contains("confirm")) return "Check";
        if (value.Contains("edit") || value.Contains("rename")) return "Edit";
        if (value.StartsWith("add") || value.StartsWith("new") || value.Contains("create") || value.StartsWith("+")) return "Add";
        if (value.StartsWith("−") || value.StartsWith("-")) return "Minus";
        if (value.Contains("break")) return "Break";
        if (value.Contains("start") || value.Contains("play") || value.Contains("resume") || value.Contains("run") || value.Contains("focus")) return "Play";
        if (value.Contains("setting") || value.Contains("option") || value.Contains("manage")) return "Settings";
        if (value.Contains("web") || value.Contains("url") || value.Contains("address")) return "Web";
        if (value.Contains("note") || value.Contains("page") || value.Contains("markdown")) return "Note";
        if (value.Contains("history") || value.Contains("recent")) return "History";
        if (value.Contains("filter")) return "Filter";
        if (value.Contains("open") || value.Contains("view") || value.Contains("details")) return "Info";
        return "Menu";
    }

    /// <summary>Supplies missing icons on ordinary string-content controls without replacing custom resource icons or templates.</summary>
    internal static void RegisterDefaults()
    {
        EventManager.RegisterClassHandler(typeof(Button), FrameworkElement.LoadedEvent, new RoutedEventHandler((sender, _) =>
        {
            if (sender is Button button && GetGlyph(button) is null && button.Content is string label &&
                button.ContentTemplate is null && button.ContentTemplateSelector is null)
                SetGlyph(button, ForLabel(label));
        }));
        EventManager.RegisterClassHandler(typeof(MenuItem), FrameworkElement.LoadedEvent, new RoutedEventHandler((sender, _) =>
        {
            if (sender is MenuItem item && GetGlyph(item) is null && item.Header is string label &&
                item.Icon is null && !item.IsCheckable)
                SetGlyph(item, ForLabel(label));
        }));
    }

    /// <summary>Creates a palette-inheriting symbol with no separate keyboard or mouse target.</summary>
    /// <param name="name">Named glyph.</param>
    /// <param name="tool">Whether to honor workspace tool icon size and visibility.</param>
    internal static TextBlock Create(string name, bool tool = false)
    {
        var icon = new TextBlock
        {
            Text = Symbol(name),
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 16,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0),
            IsHitTestVisible = false
        };
        if (tool)
        {
            icon.SetResourceReference(TextBlock.FontSizeProperty, "WorkspaceIconSize");
            icon.SetResourceReference(UIElement.VisibilityProperty, "WorkspaceIconVisibility");
        }
        return icon;
    }

    /// <summary>Builds an icon and label template; subsequent Content changes remain visible.</summary>
    private static void GlyphChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
    {
        if (args.NewValue is not string name)
            return;
        if (element is MenuItem menu)
        {
            menu.Icon = Create(name);
            return;
        }
        if (element is Button button)
            ApplyButtonGlyph(button, name);
    }

    /// <summary>Builds the requested icon-only or icon-and-label presentation without replacing the button content.</summary>
    private static void ApplyButtonGlyph(Button button, string name)
    {
        bool iconOnly = GetIconOnly(button);
        var panel = new FrameworkElementFactory(typeof(DockPanel));
        if (iconOnly)
            panel.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        panel.SetValue(DockPanel.LastChildFillProperty, true);
        var icon = new FrameworkElementFactory(typeof(TextBlock));
        icon.SetValue(TextBlock.TextProperty, Symbol(name));
        icon.SetValue(TextBlock.FontFamilyProperty, new FontFamily("Segoe MDL2 Assets"));
        icon.SetValue(TextBlock.FontSizeProperty, 14.0);
        icon.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        icon.SetValue(FrameworkElement.MarginProperty, iconOnly ? new Thickness(0) : new Thickness(0, 0, 6, 0));
        icon.SetValue(UIElement.IsHitTestVisibleProperty, false);
        icon.SetValue(DockPanel.DockProperty, Dock.Left);
        panel.AppendChild(icon);
        if (!iconOnly)
        {
            var label = new FrameworkElementFactory(typeof(TextBlock));
            label.SetBinding(TextBlock.TextProperty, new Binding());
            label.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            label.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
            panel.AppendChild(label);
        }
        button.ContentTemplate = new DataTemplate { VisualTree = panel };
    }

    /// <summary>Creates a fresh resource icon or a recognizable fallback when no associated file icon exists.</summary>
    internal static FrameworkElement Resource(ImageSource? source, bool website)
    {
        if (source is null)
            return Create(website ? "Web" : "App", true);
        var image = new Image { Source = source, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
        image.SetResourceReference(FrameworkElement.WidthProperty, "WorkspaceIconSize");
        image.SetResourceReference(FrameworkElement.HeightProperty, "WorkspaceIconSize");
        image.SetResourceReference(UIElement.VisibilityProperty, "WorkspaceIconVisibility");
        return image;
    }
}
