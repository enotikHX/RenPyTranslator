using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace RenPyTranslator.Views.Editor;

public partial class RenpyStringColorizer : DocumentColorizingTransformer
{
    [GeneratedRegex(
        """
        ^
        (?<opening_bracket>\{)
        (?<closing_bracket_slash>/)?
        (?<tag_name>[a-zA-Z\d_]+)?
        (?<equals_sign>=)?
        (?<attribute>(?:[^\}\\]|\\.)*)?
        (?<!\\)
        (?<closing_bracket>\})
        $
        """,
        RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex SingleTagStructureRegex();

    private static readonly SearchValues<char> EscapableChars = SearchValues.Create(@"n\'"" {}[]");

    private readonly record struct TagSpan(int StartIndex, int Length, Match StructureMatch);
    private readonly record struct EscapeSpan(int StartIndex, int Length, bool IsEscapedSpace);

    protected override void ColorizeLine(DocumentLine line)
    {
        int lineStartOffset = line.Offset;
        string text = CurrentContext.Document.GetText(line);

        ParseLineTokens(text, out var tags, out var escapes);

        // Содержимое тегов i, b, u, s, plain, color
        ColorizeTextContent(text, lineStartOffset, tags);

        // Экранированные символы \n, {{, %% и т.д.
        ColorizeEscapes(lineStartOffset, escapes);

        // Сами теги
        ColorizeTags(lineStartOffset, tags);
    }

    private static void ParseLineTokens(string text, out List<TagSpan> tags, out List<EscapeSpan> escapes)
    {
        tags = [];
        escapes = [];

        int i = 0;
        int len = text.Length;

        while (i < len)
        {
            char c = text[i];

            // Экранированные последовательности
            if (c == '\\' && i + 1 < len)
            {
                char next = text[i + 1];
                if (EscapableChars.Contains(next))
                {
                    escapes.Add(new EscapeSpan(i, 2, next == ' '));
                    i += 2;
                    continue;
                }
            }

            // Удвоенные открывающие скобки и процент
            if ((c == '{' && i + 1 < len && text[i + 1] == '{')
                || (c == '[' && i + 1 < len && text[i + 1] == '[')
                || (c == '%' && i + 1 < len && text[i + 1] == '%'))
            {
                escapes.Add(new EscapeSpan(i, 2, false));
                i += 2;
                continue;
            }

            // Теги разметки
            if (c == '{')
            {
                int closeIdx = -1;
                for (int j = i + 1; j < len; j++)
                {
                    if (text[j] == '\\')
                    {
                        j++;
                        continue;
                    }
                    if (text[j] == '}')
                    {
                        closeIdx = j;
                        break;
                    }
                }

                if (closeIdx > i)
                {
                    int tagLen = closeIdx - i + 1;
                    string tagText = text.Substring(i, tagLen);
                    var match = SingleTagStructureRegex().Match(tagText);
                    if (match.Success)
                    {
                        tags.Add(new TagSpan(i, tagLen, match));
                        i = closeIdx + 1;
                        continue;
                    }
                }
            }

            i++;
        }
    }

    private void ColorizeTextContent(string text, int lineStartOffset, List<TagSpan> tags)
    {
        if (tags.Count == 0)
        {
            return;
        }

        var italicStack = new Stack<bool>();
        var boldStack = new Stack<bool>();
        var underlineStack = new Stack<bool>();
        var strikeStack = new Stack<bool>();
        var plainStack = new Stack<bool>();
        var colorStack = new Stack<IBrush?>();
        int lastIndex = 0;

        void ApplyRange(int from, int to)
        {
            if (to > from)
            {
                bool isPlain = plainStack.Count > 0;

                ApplyTextStyles(
                    lineStartOffset + from,
                    lineStartOffset + to,
                    !isPlain && italicStack.Count > 0,
                    !isPlain && boldStack.Count > 0,
                    !isPlain && underlineStack.Count > 0,
                    !isPlain && strikeStack.Count > 0,
                    colorStack.TryPeek(out var brush) ? brush : null);
            }
        }

        foreach (var tag in tags)
        {
            ApplyRange(lastIndex, tag.StartIndex);

            var match = tag.StructureMatch;
            bool isClosing = match.Groups["closing_bracket_slash"].Success;
            string tagName = match.Groups["tag_name"].Value.ToLowerInvariant();

            switch (tagName, isClosing)
            {
                case ("i", false): italicStack.Push(true); break;
                case ("i", true): italicStack.TryPop(out _); break;

                case ("b", false): boldStack.Push(true); break;
                case ("b", true): boldStack.TryPop(out _); break;

                case ("u", false): underlineStack.Push(true); break;
                case ("u", true): underlineStack.TryPop(out _); break;

                case ("s", false): strikeStack.Push(true); break;
                case ("s", true): strikeStack.TryPop(out _); break;

                case ("plain", false): plainStack.Push(true); break;
                case ("plain", true): plainStack.TryPop(out _); break;

                case ("color", false):
                    colorStack.Push(TryParseColor(match.Groups["attribute"].Value));
                    break;
                case ("color", true):
                    colorStack.TryPop(out _);
                    break;
            }

            lastIndex = tag.StartIndex + tag.Length;
        }

        ApplyRange(lastIndex, text.Length);
    }

    private void ApplyTextStyles(
        int start,
        int end,
        bool isItalic,
        bool isBold,
        bool isUnderline,
        bool isStrike,
        IBrush? customColor)
    {
        if (start >= end)
        {
            return;
        }

        ChangeLinePart(start, end, e =>
        {
            if (customColor is not null)
            {
                e.TextRunProperties.SetForegroundBrush(customColor);
            }

            if (isItalic || isBold)
            {
                var tf = e.TextRunProperties.Typeface;

                var style = isItalic
                    ? FontStyle.Italic
                    : FontStyle.Normal;

                var weight = isBold
                    ? FontWeight.Bold
                    : FontWeight.Normal;

                e.TextRunProperties.SetTypeface(new Typeface(tf.FontFamily, style, weight, tf.Stretch));
            }

            if (isUnderline || isStrike)
            {
                var decorations = new TextDecorationCollection();
                IBrush linePenBrush = customColor ?? e.TextRunProperties.ForegroundBrush;

                if (isUnderline)
                {
                    decorations.Add(new TextDecoration
                    {
                        Location = TextDecorationLocation.Underline,
                        Stroke = linePenBrush,
                        StrokeThickness = 1
                    });
                }

                if (isStrike)
                {
                    decorations.Add(new TextDecoration
                    {
                        Location = TextDecorationLocation.Strikethrough,
                        Stroke = linePenBrush,
                        StrokeThickness = 1
                    });
                }

                e.TextRunProperties.SetTextDecorations(decorations);
            }
        });
    }

    private void ColorizeEscapes(int lineStartOffset, List<EscapeSpan> escapes)
    {
        var textView = CurrentContext?.TextView;

        var escapeSymbolBrush = GetThemeBrush(textView, "ThemeRenpyEscapeSymbolTextColor", Brushes.Magenta);
        var escapeSpaceBgBrush = GetThemeBrush(textView, "ThemeRenpyEscapeSpaceBackground", Brushes.Yellow);

        foreach (var esc in escapes)
        {
            int start = lineStartOffset + esc.StartIndex;
            int end = start + esc.Length;

            ChangeLinePart(start, end, e =>
            {
                e.TextRunProperties.SetForegroundBrush(escapeSymbolBrush);

                if (esc.IsEscapedSpace)
                {
                    e.BackgroundBrush = escapeSpaceBgBrush;
                }
            });
        }
    }

    private void ColorizeTags(int lineStartOffset, List<TagSpan> tags)
    {
        var textView = CurrentContext?.TextView;

        var tagBgBrush = GetThemeBrush(textView, "ThemeRenpyTagBackground", Brushes.Transparent);
        var bracketBrush = GetThemeBrush(textView, "ThemeRenpyTagBracketColor", Brushes.Gray);
        var tagNameBrush = GetThemeBrush(textView, "ThemeRenpyTagNameColor", Brushes.DarkCyan);
        var equalsBrush = GetThemeBrush(textView, "ThemeRenpyTagEqualsColor", Brushes.Gray);
        var attributeBrush = GetThemeBrush(textView, "ThemeRenpyTagArgumentColor", Brushes.DarkGoldenrod);

        foreach (var tag in tags)
        {
            int tagOffset = lineStartOffset + tag.StartIndex;
            var match = tag.StructureMatch;

            ChangeLinePart(tagOffset, tagOffset + tag.Length, e => e.TextRunProperties.SetBackgroundBrush(tagBgBrush));

            ApplyGroupStyle(match, "opening_bracket", tagOffset, e => e.TextRunProperties.SetForegroundBrush(bracketBrush));
            ApplyGroupStyle(match, "closing_bracket_slash", tagOffset, e => e.TextRunProperties.SetForegroundBrush(bracketBrush));
            ApplyGroupStyle(match, "closing_bracket", tagOffset, e => e.TextRunProperties.SetForegroundBrush(bracketBrush));
            ApplyGroupStyle(match, "equals_sign", tagOffset, e => e.TextRunProperties.SetForegroundBrush(equalsBrush));
            ApplyGroupStyle(match, "attribute", tagOffset, e => e.TextRunProperties.SetForegroundBrush(attributeBrush));

            ApplyGroupStyle(match, "tag_name", tagOffset, e =>
            {
                e.TextRunProperties.SetForegroundBrush(tagNameBrush);
                var tf = e.TextRunProperties.Typeface;
                e.TextRunProperties.SetTypeface(new Typeface(tf.FontFamily, FontStyle.Normal, FontWeight.Bold, tf.Stretch));
            });
        }
    }

    private void ApplyGroupStyle(Match match, string groupName, int tagOffset, Action<VisualLineElement> styleAction)
    {
        var group = match.Groups[groupName];
        if (group.Success && group.Length > 0)
        {
            int start = tagOffset + group.Index;
            ChangeLinePart(start, start + group.Length, styleAction);
        }
    }

    private static IBrush GetThemeBrush(TextView? textView, string key, IBrush defaultBrush)
    {
        var themeVariant = Application.Current?.ActualThemeVariant ?? ThemeVariant.Default;
        if (textView is not null
            && textView.TryFindResource(key, themeVariant, out var tvRes)
            && tvRes is IBrush tvBrush)
        {
            return tvBrush;
        }
        if (Application.Current is not null
            && Application.Current.TryFindResource(key, themeVariant, out var appRes)
            && appRes is IBrush appBrush)

        {
            return appBrush;
        }
        return defaultBrush;
    }

    private static IBrush? TryParseColor(string colorHex)
    {
        if (string.IsNullOrWhiteSpace(colorHex))
        {
            return null;
        }
        if (!colorHex.StartsWith('#'))
        {
            colorHex = $"#{colorHex}";
        }
        return Color.TryParse(colorHex, out var color)
            ? new SolidColorBrush(color)
            : null;
    }
}
