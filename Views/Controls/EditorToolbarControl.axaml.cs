using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using AvaloniaEdit;
using RenPyTranslator.Services;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RenPyTranslator.Views.Controls;

public partial class EditorToolbarControl : UserControl
{
    public static readonly StyledProperty<TextEditor?> TargetEditorProperty =
        AvaloniaProperty.Register<EditorToolbarControl, TextEditor?>(nameof(TargetEditor));

    public TextEditor? TargetEditor
    {
        get => GetValue(TargetEditorProperty);
        set => SetValue(TargetEditorProperty, value);
    }

    private static readonly List<double> FontSizes = [10, 11, 12, 13, 14, 15, 16, 18, 20, 22, 24, 28, 32];
    private static readonly List<string> FontFamilies = ["Consolas", "Cascadia Mono", "Courier New", "Segoe UI", "Arial"];

    private string _selectedHexColor = "#FF0000";

    public EditorToolbarControl()
    {
        InitializeComponent();

        FontFamilyComboBox.ItemsSource = FontFamilies;
        FontFamilyComboBox.SelectedItem = FontFamilies.Contains(AppSettings.Instance.EditorFontFamilyName)
            ? AppSettings.Instance.EditorFontFamilyName
            : "Consolas";

        FontSizeComboBox.ItemsSource = FontSizes;
        FontSizeComboBox.SelectedItem = FontSizes.FirstOrDefault(s => Math.Abs(s - AppSettings.Instance.EditorFontSize) < 0.1) is > 0 and var found
            ? found
            : 14.0;

        foreach (var btn in this.GetLogicalDescendants().OfType<Button>())
        {
            if (btn.Classes.Contains("ToolbarBtn"))
            {
                btn.Classes.Add("accent");
            }
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == TargetEditorProperty)
        {
            if (change.OldValue is TextEditor oldEd)
            {
                oldEd.KeyDown -= OnEditorKeyDown;
            }

            if (change.NewValue is TextEditor newEd)
            {
                newEd.KeyDown += OnEditorKeyDown;
            }
        }
    }

    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.Control)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.B:
                WrapSelection("{b}", "{/b}");
                e.Handled = true;
                break;
            case Key.I:
                WrapSelection("{i}", "{/i}");
                e.Handled = true;
                break;
            case Key.U:
                WrapSelection("{u}", "{/u}");
                e.Handled = true;
                break;
        }
    }

    private void WrapSelection(string openTag, string closeTag)
    {
        if (TargetEditor is not { Document: not null } editor)
        {
            return;
        }

        int start = editor.SelectionStart;
        int length = editor.SelectionLength;
        string selected = editor.SelectedText ?? string.Empty;

        string replacement = $"{openTag}{selected}{closeTag}";
        editor.Document.Replace(start, length, replacement);

        if (length == 0)
        {
            editor.CaretOffset = start + openTag.Length;
        }
        else
        {
            editor.Select(start + openTag.Length, length);
        }

        editor.Focus();
    }

    private void SelectAll_Click(object? sender, RoutedEventArgs e) => TargetEditor?.SelectAll();
    private void Cut_Click(object? sender, RoutedEventArgs e) => TargetEditor?.Cut();
    private void Copy_Click(object? sender, RoutedEventArgs e) => TargetEditor?.Copy();
    private void Paste_Click(object? sender, RoutedEventArgs e) => TargetEditor?.Paste();

    private void Bold_Click(object? sender, RoutedEventArgs e) => WrapSelection("{b}", "{/b}");
    private void Italic_Click(object? sender, RoutedEventArgs e) => WrapSelection("{i}", "{/i}");
    private void Underline_Click(object? sender, RoutedEventArgs e) => WrapSelection("{u}", "{/u}");
    private void Strikethrough_Click(object? sender, RoutedEventArgs e) => WrapSelection("{s}", "{/s}");

    private void FontFamilyComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (FontFamilyComboBox.SelectedItem is string familyName)
        {
            AppSettings.Instance.EditorFontFamilyName = familyName;
        }
    }

    private void FontSizeComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (FontSizeComboBox.SelectedItem is double size)
        {
            AppSettings.Instance.EditorFontSize = size;
        }
    }

    private void DecreaseFont_Click(object? sender, RoutedEventArgs e)
    {
        double next = Math.Max(10, AppSettings.Instance.EditorFontSize - 1);
        AppSettings.Instance.EditorFontSize = next;
        FontSizeComboBox.SelectedItem = FontSizes.FirstOrDefault(s => Math.Abs(s - next) < 0.1);
    }

    private void IncreaseFont_Click(object? sender, RoutedEventArgs e)
    {
        double next = Math.Min(36, AppSettings.Instance.EditorFontSize + 1);
        AppSettings.Instance.EditorFontSize = next;
        FontSizeComboBox.SelectedItem = FontSizes.FirstOrDefault(s => Math.Abs(s - next) < 0.1);
    }

    private void PresetColor_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string hex })
        {
            _selectedHexColor = hex;
            if (Color.TryParse(hex, out var color))
            {
                ColorSquare.Background = new SolidColorBrush(color);
            }

            WrapSelection($"{{color={_selectedHexColor}}}", "{/color}");
        }
    }
}