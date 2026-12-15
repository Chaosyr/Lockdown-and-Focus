using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace Lockdown_and_Focus;

/// <summary>Shared caret and selection presentation for application-owned text editors.</summary>
/// <remarks>Preserves native editing, IME, clipboard, keyboard focus, text content and Windows pointer preferences.</remarks>
internal static class WorkspaceTextEditors
{
    /// <summary>Applies the shared appearance when WPF editors are loaded, including dynamically created dialogs.</summary>
    internal static void Register() =>
        EventManager.RegisterClassHandler(typeof(TextBoxBase), FrameworkElement.LoadedEvent, new RoutedEventHandler(OnLoaded));

    /// <summary>Uses the effective foreground for the caret unless the editor explicitly supplies its own brush.</summary>
    private static void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (sender is not TextBoxBase editor || !ReferenceEquals(sender, args.OriginalSource)) return;
        if (editor.ReadLocalValue(TextBoxBase.CaretBrushProperty) == DependencyProperty.UnsetValue)
            BindingOperations.SetBinding(editor, TextBoxBase.CaretBrushProperty,
                new Binding(nameof(Control.Foreground)) { RelativeSource = RelativeSource.Self, Mode = BindingMode.OneWay });
        if (editor is RichTextBox || editor is TextBox { AcceptsReturn: true })
        {
            if (editor.ReadLocalValue(TextBoxBase.IsInactiveSelectionHighlightEnabledProperty) == DependencyProperty.UnsetValue)
                editor.SetCurrentValue(TextBoxBase.IsInactiveSelectionHighlightEnabledProperty, true);
        }
    }
}
