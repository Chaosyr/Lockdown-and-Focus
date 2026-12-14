using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace Lockdown_and_Focus;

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
        _ => "\uE946"
    };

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
        if (element is not Button button)
            return;
        var panel = new FrameworkElementFactory(typeof(StackPanel));
        panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        var icon = new FrameworkElementFactory(typeof(TextBlock));
        icon.SetValue(TextBlock.TextProperty, Symbol(name));
        icon.SetValue(TextBlock.FontFamilyProperty, new FontFamily("Segoe MDL2 Assets"));
        icon.SetValue(TextBlock.FontSizeProperty, 14.0);
        icon.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        icon.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 6, 0));
        icon.SetValue(UIElement.IsHitTestVisibleProperty, false);
        panel.AppendChild(icon);
        var label = new FrameworkElementFactory(typeof(TextBlock));
        label.SetBinding(TextBlock.TextProperty, new Binding());
        label.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        label.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        panel.AppendChild(label);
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
