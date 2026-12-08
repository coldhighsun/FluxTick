using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace FluxTick.App.Views;

/// <summary>
/// Moves the keyboard focus with an editor that opens in place: into its first text box when it opens, and back to the
/// control that opened it when it closes. Without it the focus stays outside the editor, where the keys of the editor do
/// not reach and Escape closes the window.
/// </summary>
public sealed class EditorFocus
{
    /// <summary>
    /// Whether the editor is open. Set on the panel of the editor.
    /// </summary>
    public static readonly AttachedProperty<bool> IsOpenProperty =
        AvaloniaProperty.RegisterAttached<EditorFocus, Control, bool>("IsOpen");

    /// <summary>
    /// The control that gets the focus back when the editor closes.
    /// </summary>
    public static readonly AttachedProperty<Control?> ReturnToProperty =
        AvaloniaProperty.RegisterAttached<EditorFocus, Control, Control?>("ReturnTo");

    /// <summary>
    /// Initializes static members of the <see cref="EditorFocus"/> class.
    /// </summary>
    static EditorFocus() => IsOpenProperty.Changed.AddClassHandler<Control>(OnIsOpenChanged);

    /// <summary>
    /// Prevents instances of the <see cref="EditorFocus"/> class, which only holds attached properties.
    /// </summary>
    private EditorFocus()
    {
    }

    /// <summary>
    /// Gets whether the editor is open.
    /// </summary>
    /// <param name="editor">
    /// The panel of the editor.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when it is open.
    /// </returns>
    public static bool GetIsOpen(Control editor) => editor.GetValue(IsOpenProperty);

    /// <summary>
    /// Sets whether the editor is open.
    /// </summary>
    /// <param name="editor">
    /// The panel of the editor.
    /// </param>
    /// <param name="value">
    /// Whether it is open.
    /// </param>
    public static void SetIsOpen(Control editor, bool value) => editor.SetValue(IsOpenProperty, value);

    /// <summary>
    /// Gets the control that gets the focus back.
    /// </summary>
    /// <param name="editor">
    /// The panel of the editor.
    /// </param>
    /// <returns>
    /// The control, or <see langword="null"/>.
    /// </returns>
    public static Control? GetReturnTo(Control editor) => editor.GetValue(ReturnToProperty);

    /// <summary>
    /// Sets the control that gets the focus back.
    /// </summary>
    /// <param name="editor">
    /// The panel of the editor.
    /// </param>
    /// <param name="value">
    /// The control.
    /// </param>
    public static void SetReturnTo(Control editor, Control? value) => editor.SetValue(ReturnToProperty, value);

    /// <summary>
    /// Moves the focus once the editor was shown or hidden, which has to have happened before a control can take it.
    /// </summary>
    /// <param name="editor">
    /// The panel of the editor.
    /// </param>
    /// <param name="e">
    /// The change.
    /// </param>
    private static void OnIsOpenChanged(Control editor, AvaloniaPropertyChangedEventArgs e)
    {
        var open = e.GetNewValue<bool>();
        Dispatcher.UIThread.Post(
            () =>
            {
                if (TopLevel.GetTopLevel(editor) is not { } topLevel || GetIsOpen(editor) != open)
                {
                    return;
                }

                if (open)
                {
                    // The template of a combo box holds a text box too, which is hidden unless the box is editable.
                    if (editor.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(b => b.IsEffectivelyVisible) is { } box)
                    {
                        box.Focus(NavigationMethod.Tab);
                        box.SelectAll();
                    }

                    return;
                }

                // The focus is only taken back when the editor still had it, or lost it by being hidden: when the user
                // went on to another control, such as the edit button of another rule, it stays there.
                var focused = topLevel.FocusManager?.GetFocusedElement();
                if (focused is null || (focused is Visual visual && (visual == editor || editor.IsVisualAncestorOf(visual))))
                {
                    GetReturnTo(editor)?.Focus();
                }
            },
            DispatcherPriority.Loaded);
    }
}
