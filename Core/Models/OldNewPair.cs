using CommunityToolkit.HighPerformance.Buffers;
using System;

namespace RenPyTranslator.Core.Models;

public struct OldNewPair : IEquatable<OldNewPair>
{
    public string Old { get; set; } = string.Empty;
    public string New { get; set; } = string.Empty;
    public string? CommentOld { get; set; }
    public string? CommentNew { get; set; }

    public OldNewPair() { }

    public OldNewPair(string rawOldLine, string rawNewLine)
    {
        (Old, CommentOld) = ParseLine(rawOldLine);
        (New, CommentNew) = ParseLine(rawNewLine);
    }

    public static (string Text, string? Comment) ParseLine(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return (string.Empty, null);
        }

        ReadOnlySpan<char> span = line.AsSpan().Trim();

        if (span.Length >= 3 && span[..3] is "old" or "new")
        {
            span = span[3..].TrimStart();
        }

        if (span.IsEmpty || span[0] != '"')
        {
            return (new string(span), null);
        }

        span = span[1..];

        int closeQuoteIndex = -1;
        for (int i = 0; i < span.Length; i++)
        {
            if (span[i] == '"')
            {
                int backslashes = 0;
                while (i - 1 - backslashes >= 0 && span[i - 1 - backslashes] == '\\')
                {
                    backslashes++;
                }

                if (backslashes % 2 == 0)
                {
                    closeQuoteIndex = i;
                    break;
                }
            }
        }

        if (closeQuoteIndex == -1)
        {
            return (new string(span), null);
        }

        string text = new(span[..closeQuoteIndex]);
        ReadOnlySpan<char> tail = span[(closeQuoteIndex + 1)..];

        string? comment = !tail.IsEmpty && tail.TrimStart().StartsWith('#')
            ? StringPool.Shared.GetOrAdd(tail)
            : null;

        return (text, comment);
    }

    public static string ExtractIndent(string? rawLine)
    {
        if (string.IsNullOrEmpty(rawLine))
        {
            return "    ";
        }

        int len = 0;
        while (len < rawLine.Length && char.IsWhiteSpace(rawLine[len]))
        {
            len++;
        }

        return len > 0
            ? rawLine[..len]
            : string.Empty;
    }

    public readonly string FormatOldLine(string indent = "    ") => $"{indent}old \"{Old}\"{CommentOld}";

    public readonly string FormatNewLine(string indent = "    ") => $"{indent}new \"{New}\"{CommentNew}";

    public readonly string PrintOut(string indent = "    ") => $"{FormatOldLine(indent)}\n{FormatNewLine(indent)}";

    public readonly bool IsTranslated() => !string.IsNullOrEmpty(Old) && !string.IsNullOrEmpty(New) && Old != New;

    public override readonly string ToString() => $"{Old} -> {New}";

    public override readonly bool Equals(object? obj) => obj is OldNewPair pair && Equals(pair);

    public readonly bool Equals(OldNewPair other) =>
        Old == other.Old &&
        New == other.New &&
        CommentOld == other.CommentOld &&
        CommentNew == other.CommentNew;

    public override readonly int GetHashCode() => HashCode.Combine(Old, New, CommentOld, CommentNew);

    public static bool operator ==(OldNewPair left, OldNewPair right) => left.Equals(right);
    public static bool operator !=(OldNewPair left, OldNewPair right) => !(left == right);
}
