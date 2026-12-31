using Avalonia;
using Avalonia.Data;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using System;

namespace RenPyTranslator.Views.Editor;

public static class TextEditorExtensions
{
    private static bool _isNormalizingText;
    public static readonly AttachedProperty<string> TextProperty =
        AvaloniaProperty.RegisterAttached<TextEditor, string>(
            "Text",
            typeof(TextEditorExtensions),
            defaultValue: string.Empty,
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly AttachedProperty<bool> ShowTabsProperty =
        AvaloniaProperty.RegisterAttached<TextEditor, bool>(
            "ShowTabs",
            typeof(TextEditorExtensions),
            defaultValue: false);

    public static readonly AttachedProperty<bool> EnableRenpySyntaxProperty =
        AvaloniaProperty.RegisterAttached<TextEditor, bool>(
            "EnableRenpySyntax",
            typeof(TextEditorExtensions),
            defaultValue: false);

    static TextEditorExtensions()
    {
        TextProperty.Changed.AddClassHandler<TextEditor>(OnTextChanged);
        ShowTabsProperty.Changed.AddClassHandler<TextEditor>(OnShowTabsChanged);
        EnableRenpySyntaxProperty.Changed.AddClassHandler<TextEditor>(OnEnableRenpySyntaxChanged);
    }

    public static string GetText(TextEditor element) =>
        element.GetValue(TextProperty);
    public static void SetText(TextEditor element, string value) =>
        element.SetValue(TextProperty, value);

    public static bool GetShowTabs(TextEditor element) =>
        element.GetValue(ShowTabsProperty);
    public static void SetShowTabs(TextEditor element, bool value) =>
        element.SetValue(ShowTabsProperty, value);

    public static bool GetEnableRenpySyntax(TextEditor element) =>
        element.GetValue(EnableRenpySyntaxProperty);
    public static void SetEnableRenpySyntax(TextEditor element, bool value) =>
        element.SetValue(EnableRenpySyntaxProperty, value);

    private static void OnTextChanged(TextEditor editor, AvaloniaPropertyChangedEventArgs e)
    {
        string newText = e.NewValue as string ?? string.Empty;

        if (editor.Document == null)
        {
            editor.Document = new TextDocument(newText);
        }
        else if (editor.Document.Text != newText)
        {
            int caretOffset = Math.Min(editor.CaretOffset, newText.Length);
            editor.Document.Text = newText;
            editor.CaretOffset = caretOffset;
        }

        editor.TextChanged -= EditorOnTextChanged;
        editor.TextChanged += EditorOnTextChanged;
    }

    private static void EditorOnTextChanged(object? sender, EventArgs e)
    {
        if (sender is not TextEditor editor || editor.Document == null)
        {
            return;
        }

        if (!_isNormalizingText && !editor.IsReadOnly)
        {
            string current = editor.Text;
            if (current.Contains('\n') || current.Contains('\r') || current.Contains('\t'))
            {
                _isNormalizingText = true;
                try
                {
                    int caretOffset = Math.Min(editor.CaretOffset, current.Length);

                    string beforeCaret = current[..caretOffset]
                        .Replace("\r\n", "\\n")
                        .Replace("\n", "\\n")
                        .Replace("\r", "\\n")
                        .Replace("\t", "\\t");

                    string normalized = current
                        .Replace("\r\n", "\\n")
                        .Replace("\n", "\\n")
                        .Replace("\r", "\\n")
                        .Replace("\t", "\\t");

                    editor.Document.Text = normalized;
                    editor.CaretOffset = Math.Min(beforeCaret.Length, normalized.Length);
                }
                finally
                {
                    _isNormalizingText = false;
                }
            }
        }

        SetText(editor, editor.Text);
    }

    private static void OnShowTabsChanged(TextEditor editor, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is bool showTabs && editor.Options != null)
        {
            editor.Options.ShowTabs = showTabs;
        }
    }

    private static void OnEnableRenpySyntaxChanged(TextEditor editor, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            editor.TextArea.TextView.LineTransformers.Add(new RenpyStringColorizer());
            editor.TextArea.TextView.BackgroundRenderers.Add(new SpaceDotRenderer());
        }
    }
}
