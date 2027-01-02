using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Lockdown_and_Focus.Presentation;

/// <summary>Shared visual hierarchy for the workspace and owned dialogs. Retains native Fluent templates.</summary>
public static class WorkspaceDesign
{
    /// <summary>Marks a primary action without changing its keyboard or confirmation behavior.</summary>
    public static readonly DependencyProperty PrimaryProperty = DependencyProperty.RegisterAttached(
        "Primary", typeof(bool), typeof(WorkspaceDesign), new PropertyMetadata(false));

    /// <summary>Reads the presentation role.</summary>
    /// <param name="target">Control to inspect.</param>
    /// <returns>Whether the control is visually emphasized.</returns>
    public static bool GetPrimary(DependencyObject target) => (bool)target.GetValue(PrimaryProperty);

    /// <summary>Assigns emphasis independently of IsDefault.</summary>
    /// <param name="target">Action control.</param>
    /// <param name="value">True for a primary action.</param>
    public static void SetPrimary(DependencyObject target, bool value) => target.SetValue(PrimaryProperty, value);

    /// <summary>Installs local implicit styles over the active application theme. Explicit styles win.</summary>
    /// <param name="window">Workspace or dialog with accepted palette resources.</param>
    internal static void Apply(Window window)
    {
        var app = System.Windows.Application.Current;
        if (app is null) return;

        var styles = new List<Style>();
        Style Native(Type type)
        {
            var style = new Style(type, app.TryFindResource(type) as Style);
            styles.Add(style);
            return style;
        }

        void AccentOnFocus(Style style)
        {
            if (SystemParameters.HighContrast) return;
            var focus = new Trigger { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true };
            focus.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("WorkspaceConfigurationBrush")));
            style.Triggers.Add(focus);
        }

        // Palette roles stay live when the user changes theme. Keep system states in high contrast.
        void Paint(Style style, string background, string foreground = "WorkspaceTextBrush")
        {
            if (SystemParameters.HighContrast) return;
            var enabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = true };
            enabled.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(background)));
            enabled.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(foreground)));
            enabled.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("WorkspaceSeparatorBrush")));
            style.Triggers.Add(enabled);
        }

        void Highlight(Style style, DependencyProperty property)
        {
            if (SystemParameters.HighContrast) return;
            var state = new MultiTrigger();
            state.Conditions.Add(new Condition(UIElement.IsEnabledProperty, true));
            state.Conditions.Add(new Condition(property, true));
            state.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("WorkspaceSelectionBrush")));
            state.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("WorkspaceTextBrush")));
            state.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("WorkspaceConfigurationBrush")));
            style.Triggers.Add(state);
        }

        var buttons = Native(typeof(Button));
        Paint(buttons, "WorkspaceToolbarBrush");
        Highlight(buttons, UIElement.IsMouseOverProperty);
        buttons.Setters.Add(new Setter(Control.PaddingProperty, WorkspaceDialog.ButtonPadding));
        buttons.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        foreach (var role in new[] { PrimaryProperty, Button.IsDefaultProperty })
        {
            var emphasis = new MultiTrigger();
            emphasis.Conditions.Add(new Condition(role, true));
            emphasis.Conditions.Add(new Condition(UIElement.IsEnabledProperty, true));
            emphasis.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
            if (!SystemParameters.HighContrast)
            {
                emphasis.Conditions.Add(new Condition(UIElement.IsMouseOverProperty, false));
                emphasis.Conditions.Add(new Condition(ButtonBase.IsPressedProperty, false));
                emphasis.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("WorkspaceConfigurationBrush")));
                emphasis.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("WorkspaceHeaderBrush")));
                emphasis.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("WorkspaceConfigurationBrush")));
            }
            buttons.Triggers.Add(emphasis);
        }
        AccentOnFocus(buttons);
        foreach (var type in new[] { typeof(TextBox), typeof(RichTextBox), typeof(ComboBox), typeof(DatePicker), typeof(ListBox), typeof(TreeView) })
        {
            var field = Native(type);
            Paint(field, "WorkspaceHeaderBrush");
            AccentOnFocus(field);
            if (type == typeof(TextBox) && !SystemParameters.HighContrast)
            {
                field.Setters.Add(new Setter(TextBoxBase.SelectionBrushProperty, new DynamicResourceExtension("WorkspaceConfigurationBrush")));
                field.Setters.Add(new Setter(TextBoxBase.SelectionTextBrushProperty, new DynamicResourceExtension("WorkspaceHeaderBrush")));
            }
            if (type == typeof(TextBox))
                field.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 5, 8, 5)));
        }
        foreach (var type in new[] { typeof(TabItem), typeof(Expander), typeof(MenuItem), typeof(ListBoxItem), typeof(TreeViewItem) })
        {
            var item = Native(type);
            var state = type == typeof(Expander) ? Expander.IsExpandedProperty :
                type == typeof(MenuItem) ? MenuItem.IsSubmenuOpenProperty :
                type == typeof(TreeViewItem) ? TreeViewItem.IsSelectedProperty : Selector.IsSelectedProperty;
            if (type == typeof(TabItem) || type == typeof(ListBoxItem))
            {
                Highlight(item, UIElement.IsMouseOverProperty);
                Highlight(item, state);
            }
            if (type == typeof(ListBoxItem))
            {
                item.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 5, 8, 5)));
                item.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(2, 1, 2, 1)));
            }
            var active = new Trigger { Property = state, Value = true };
            if (type == typeof(Expander) || type == typeof(TabItem))
            {
                if (!SystemParameters.HighContrast)
                    active.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("WorkspaceConfigurationBrush")));
            }
            else active.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
            if (active.Setters.Count > 0) item.Triggers.Add(active);
            if (type == typeof(TabItem))
                item.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12, 7, 12, 7)));
        }
        var menus = Native(typeof(ContextMenu));
        Paint(menus, "WorkspaceToolbarBrush");
        menus.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(5)));
        var navigation = Native(typeof(TabControl));
        navigation.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        navigation.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        foreach (var type in new[] { typeof(CheckBox), typeof(RadioButton), typeof(Label) })
        {
            var option = Native(type);
            option.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
            if (!SystemParameters.HighContrast)
            {
                var readable = new Trigger { Property = UIElement.IsEnabledProperty, Value = true };
                readable.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("WorkspaceTextBrush")));
                option.Triggers.Add(readable);
            }
        }
        var progress = Native(typeof(ProgressBar));
        if (!SystemParameters.HighContrast)
        {
            progress.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("WorkspaceConfigurationBrush")));
            progress.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("WorkspaceSelectionBrush")));
        }
        var tips = Native(typeof(ToolTip));
        Paint(tips, "WorkspaceToolbarBrush");
        tips.Setters.Add(new Setter(FrameworkElement.MaxWidthProperty, 440d));
        tips.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(10, 7, 10, 7)));
        foreach (var style in styles)
            window.Resources[style.TargetType] = style;
    }

    /// <summary>Builds a native section navigator. Wide layouts use a stationary sidebar when all titles fit.</summary>
    /// <returns>Tab control that retains selection, content instances and keyboard commands across size changes.</returns>
    internal static TabControl Navigation()
    {
        var tabs = new TabControl();
        void Arrange()
        {
            bool useRail = tabs.Items.Count >= 4 && tabs.ActualWidth >= 1040 &&
                tabs.ActualHeight >= Math.Max(420, tabs.Items.Count * (tabs.FontSize + 34)) &&
                tabs.ActualHeight <= (Window.GetWindow(tabs)?.ActualHeight ?? double.PositiveInfinity) * 2;
            var placement = useRail ? Dock.Left : Dock.Top;
            if (placement != tabs.TabStripPlacement) tabs.TabStripPlacement = placement;
        }
        PageNavigation.Attach(tabs);
        tabs.Loaded += (_, _) => Arrange();
        tabs.SizeChanged += (_, _) => Arrange();
        return tabs;
    }

    /// <summary>Builds a compact icon well with a text label that can reflow independently.</summary>
    /// <param name="glyph">Local Windows symbol.</param>
    /// <param name="title">Original title control including its font binding.</param>
    /// <returns>A noninteractive heading row.</returns>
    internal static DockPanel Heading(string glyph, TextBlock title)
    {
        var row = new DockPanel { LastChildFill = true };
        var symbol = WorkspaceIcons.Create(glyph);
        symbol.Margin = new Thickness(0);
        symbol.HorizontalAlignment = HorizontalAlignment.Center;
        symbol.SetResourceReference(TextBlock.ForegroundProperty, "WorkspaceConfigurationBrush");
        var well = new Border
        {
            Width = 32, Height = 32, CornerRadius = new CornerRadius(8),
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0),
            Child = symbol, IsHitTestVisible = false
        };
        well.SetResourceReference(Border.BackgroundProperty, "WorkspaceSelectionBrush");
        DockPanel.SetDock(well, Dock.Left);
        row.Children.Add(well);
        title.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(title);
        return row;
    }
}
