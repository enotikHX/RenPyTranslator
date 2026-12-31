using CommunityToolkit.HighPerformance.Buffers;
using System;
using System.Text;
using System.Text.RegularExpressions;

namespace RenPyTranslator.Core.Models;

public partial struct DialogueLine : IEquatable<DialogueLine>
{
    [GeneratedRegex(
        """
        ^
        [ ]*
        (?:
            (?<speaker>"[^"\\]*"|\w+) [ ]*
            (?: (?<at_flag>@) [ ]* )?
            (?: (?<attributes>[^"(\#]+?) [ ]* )?
        )?
        (?<text>"(?:\\"|[^"])*")
        (?: [ ]* (?<properties>\(.*\)) )?
        (?: [ ]* (?<modifiers>[^\#]+?) )?
        [ ]*
        (?<comment>\#.*)?
        $
        """,
        RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex RenPyLinePattern();

    public string? Speaker { get; set; }
    public bool AtFlag { get; set; } = false;
    public string? Attributes { get; set; }
    public string? Text { get; set; }
    public string? Properties { get; set; }
    public string? Modifiers { get; set; }
    public string? Comment { get; set; }

    public DialogueLine() { }

    public DialogueLine(
        string? speaker = null,
        bool atFlag = false,
        string? attributes = null,
        string? text = null,
        string? properties = null,
        string? modifiers = null,
        string? comment = null)
    {
        Speaker = speaker;
        AtFlag = atFlag;
        Attributes = attributes is not null
            ? NormalizeSpacesAndPool(attributes)
            : null;
        Text = text is not null
            ? TrimQuotesSpan(text)
            : null;
        Properties = properties is not null
            ? NormalizeSpacesAndPool(properties)
            : null;
        Modifiers = modifiers is not null
            ? NormalizeSpacesAndPool(modifiers)
            : null;
        Comment = comment?.TrimEnd();
    }

    private DialogueLine(
        string? speaker,
        bool atFlag,
        string? attributes,
        string? text,
        string? properties,
        string? modifiers,
        string? comment,
        bool isDirect)
    {
        Speaker = speaker;
        AtFlag = atFlag;
        Attributes = attributes;
        Text = text;
        Properties = properties;
        Modifiers = modifiers;
        Comment = comment;
    }

    public static DialogueLine Parse(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (TryParse(line, out var result))
        {
            return result;
        }

        throw new FormatException($"Некорректная строка диалога Ren'Py: \"{line}\"");
    }

    public static bool TryParse(string? line, out DialogueLine result)
    {
        result = default;

        if (string.IsNullOrWhiteSpace(line)
            || line.StartsWith("translate")
            || line.TrimStart().StartsWith('#'))
        {
            return false;
        }

        var match = RenPyLinePattern().Match(line);
        if (!match.Success)
        {
            return false;
        }

        var speakerGrp = match.Groups["speaker"];
        string? speaker = speakerGrp.Success
            ? StringPool.Shared.GetOrAdd(line.AsSpan(speakerGrp.Index, speakerGrp.Length).Trim())
            : null;

        bool atFlag = match.Groups["at_flag"].Success;

        var attrGrp = match.Groups["attributes"];
        string? attributes = attrGrp.Success
            ? NormalizeSpacesAndPool(line.AsSpan(attrGrp.Index, attrGrp.Length).Trim())
            : null;

        var textGrp = match.Groups["text"];
        string? text = textGrp.Success
            ? TrimQuotesSpan(line.AsSpan(textGrp.Index, textGrp.Length).Trim())
            : null;

        var propGrp = match.Groups["properties"];
        string? properties = propGrp.Success
            ? NormalizeSpacesAndPool(line.AsSpan(propGrp.Index, propGrp.Length).Trim())
            : null;

        var modGrp = match.Groups["modifiers"];
        string? modifiers = modGrp.Success
            ? NormalizeSpacesAndPool(line.AsSpan(modGrp.Index, modGrp.Length).Trim())
            : null;

        var commentGrp = match.Groups["comment"];
        string? comment = commentGrp.Success
            ? StringPool.Shared.GetOrAdd(line.AsSpan(commentGrp.Index, commentGrp.Length).TrimEnd())
            : null;

        result = new DialogueLine(
            speaker,
            atFlag,
            attributes,
            text,
            properties,
            modifiers,
            comment,
            isDirect: true);

        return true;
    }

    private static string? NormalizeSpacesAndPool(ReadOnlySpan<char> span)
    {
        if (span.IsEmpty)
        {
            return null;
        }

        bool needsNormalization = false;
        for (int i = 0; i < span.Length - 1; i++)
        {
            if (span[i] == ' ' && span[i + 1] == ' ')
            {
                needsNormalization = true;
                break;
            }
        }

        if (!needsNormalization)
        {
            return StringPool.Shared.GetOrAdd(span);
        }

        Span<char> buffer = span.Length <= 512
            ? stackalloc char[span.Length]
            : new char[span.Length];

        int pos = 0;
        bool lastWasSpace = false;

        foreach (char c in span)
        {
            if (c == ' ')
            {
                if (!lastWasSpace)
                {
                    buffer[pos++] = c;
                    lastWasSpace = true;
                }
            }
            else
            {
                buffer[pos++] = c;
                lastWasSpace = false;
            }
        }

        return StringPool.Shared.GetOrAdd(buffer[..pos]);
    }

    private static string TrimQuotesSpan(ReadOnlySpan<char> textSpan)
    {
        if (textSpan.IsEmpty)
        {
            return string.Empty;
        }

        if (textSpan[0] == '"')
        {
            textSpan = textSpan[1..];
        }

        if (textSpan.Length > 0
            && textSpan[^1] == '"'
            && (textSpan.Length < 2 || textSpan[^2] != '\\'))
        {
            textSpan = textSpan[..^1];
        }

        return new string(textSpan);
    }

    public override readonly string ToString()
    {
        var builder = new StringBuilder();

        if (!string.IsNullOrEmpty(Speaker))
        {
            builder.Append(Speaker).Append(' ');
        }

        if (AtFlag)
        {
            builder.Append("@ ");
        }

        if (!string.IsNullOrEmpty(Attributes))
        {
            builder.Append(Attributes).Append(' ');
        }

        builder.Append('"').Append(Text).Append('"');

        if (!string.IsNullOrEmpty(Properties))
        {
            builder.Append(' ').Append(Properties);
        }

        if (!string.IsNullOrEmpty(Modifiers))
        {
            builder.Append(' ').Append(Modifiers);
        }

        if (!string.IsNullOrEmpty(Comment))
        {
            if (!Comment.StartsWith(' '))
            {
                builder.Append(' ');
            }

            builder.Append(Comment);
        }

        return builder.ToString();
    }

    public override readonly bool Equals(object? obj) => obj is DialogueLine line && Equals(line);

    public readonly bool Equals(DialogueLine other) =>
        Speaker == other.Speaker &&
        AtFlag == other.AtFlag &&
        Attributes == other.Attributes &&
        Text == other.Text &&
        Properties == other.Properties &&
        Modifiers == other.Modifiers &&
        Comment == other.Comment;

    public override readonly int GetHashCode() =>
        HashCode.Combine(Speaker, AtFlag, Attributes, Text, Properties, Modifiers, Comment);

    public static bool operator ==(DialogueLine left, DialogueLine right) => left.Equals(right);
    public static bool operator !=(DialogueLine left, DialogueLine right) => !(left == right);
}
