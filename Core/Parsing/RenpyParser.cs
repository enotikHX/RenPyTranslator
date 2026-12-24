using CommunityToolkit.HighPerformance.Buffers;
using RenPyTranslator.Core.Models;
using RenPyTranslator.Data.Entities.Project;
using RenPyTranslator.Data.Enums;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace RenPyTranslator.Core.Parsing;

public static partial class RenpyParser
{
    [GeneratedRegex(@"^translate\s+(?<language>\S+)\s+(?<target>[^:]+):")]
    private static partial Regex TranslateHeaderPattern();

    private enum TranslateBlockMode
    {
        None,
        Dialogue,
        Strings,
        Python,
        Style
    }

    public static ParsedFileResult? ParseFile(string filePath, bool skipFilesWithoutTranslations = true)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Файл не найден.", filePath);
        }

        string[] lines = File.ReadAllLines(filePath);

        if (lines.Length == 0)
        {
            return null;
        }

        var sourceLines = new List<SourceLineEntity>();
        var entries = new List<TranslationEntryEntity>();

        var miscBuffer = new List<string>();
        int miscStartLine = -1;

        var translateMode = TranslateBlockMode.None;
        var currentLang = string.Empty;
        var currentDialogueId = string.Empty;
        int dialogueIndexInBlock = 0;

        var stringCountersByLang = new Dictionary<string, int>(StringComparer.Ordinal);
        var seenLineIds = new HashSet<(string Lang, string LineId)>();

        string? pendingOldLine = null;

        void AddMisc(int lineNumber, string line)
        {
            if (miscBuffer.Count == 0)
            {
                miscStartLine = lineNumber;
            }

            miscBuffer.Add(line);
        }

        void FlushMisc()
        {
            if (miscBuffer.Count == 0)
            {
                return;
            }

            sourceLines.Add(new SourceLineEntity
            {
                LineNumber = miscStartLine,
                Content = string.Join("\n", miscBuffer),
                Type = LineType.Miscellaneous
            });

            miscBuffer.Clear();
            miscStartLine = -1;
        }

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            int lineNumber = i + 1;

            var trimmedStart = line.AsSpan().TrimStart();

            // Пустые строки и комментарии с любым отступом не завершают блок
            if (trimmedStart.IsEmpty || trimmedStart[0] == '#')
            {
                AddMisc(lineNumber, line);
                continue;
            }

            // Не-комментарий на отступе 0: завершает предыдущий блок translate
            if (!char.IsWhiteSpace(line[0]))
            {
                translateMode = TranslateBlockMode.None;
                pendingOldLine = null;

                var headerMatch = TranslateHeaderPattern().Match(line);

                if (headerMatch.Success)
                {
                    FlushMisc();

                    currentLang = StringPool.Shared.GetOrAdd(headerMatch.Groups["language"].ValueSpan);
                    string target = headerMatch.Groups["target"].Value.Trim();

                    LineType headerType;

                    if (target == "strings")
                    {
                        translateMode = TranslateBlockMode.Strings;
                        headerType = LineType.TranslateStringsHeader;
                    }
                    else if (target == "python")
                    {
                        translateMode = TranslateBlockMode.Python;
                        headerType = LineType.TranslatePythonHeader;
                    }
                    else if (target.StartsWith("style ", StringComparison.Ordinal))
                    {
                        translateMode = TranslateBlockMode.Style;
                        headerType = LineType.TranslateStyleHeader;
                    }
                    else
                    {
                        translateMode = TranslateBlockMode.Dialogue;
                        currentDialogueId = target;
                        dialogueIndexInBlock = 0;
                        headerType = LineType.TranslateDialogueHeader;
                    }

                    sourceLines.Add(new SourceLineEntity
                    {
                        LineNumber = lineNumber,
                        Content = line,
                        Type = headerType
                    });

                    continue;
                }

                // Код вне блоков translate на отступе 0 (в будущем здесь будут label/screen/init)
                AddMisc(lineNumber, line);

                continue;
            }

            // Строки внутри активного блока (отступ > 0)
            switch (translateMode)
            {
                case TranslateBlockMode.Dialogue:
                    if (DialogueLine.TryParse(line, out _))
                    {
                        FlushMisc();

                        sourceLines.Add(new SourceLineEntity
                        {
                            LineNumber = lineNumber,
                            Content = line,
                            Type = LineType.DialogueLine
                        });

                        string baseLineId = $"{currentDialogueId}#{dialogueIndexInBlock}";
                        string uniqueLineId = baseLineId;
                        int dupCounter = 1;

                        while (!seenLineIds.Add((currentLang, uniqueLineId)))
                        {
                            uniqueLineId = $"{baseLineId}~dup{dupCounter}";
                            dupCounter++;
                        }

                        entries.Add(new TranslationEntryEntity
                        {
                            Language = currentLang,
                            LineId = uniqueLineId,
                            TargetLineNumber = lineNumber,
                            RawOriginalLine = line
                        });

                        dialogueIndexInBlock++;
                    }
                    else
                    {
                        AddMisc(lineNumber, line);
                    }
                    break;

                case TranslateBlockMode.Strings:
                    if (IsStringEntry(trimmedStart, "old"))
                    {
                        FlushMisc();
                        pendingOldLine = line;

                        sourceLines.Add(new SourceLineEntity
                        {
                            LineNumber = lineNumber,
                            Content = line,
                            Type = LineType.UIPairOld
                        });
                    }
                    else if (IsStringEntry(trimmedStart, "new"))
                    {
                        FlushMisc();

                        sourceLines.Add(new SourceLineEntity
                        {
                            LineNumber = lineNumber,
                            Content = line,
                            Type = LineType.UIPairNew
                        });

                        if (pendingOldLine is not null)
                        {
                            stringCountersByLang.TryGetValue(currentLang, out int strIndex);
                            stringCountersByLang[currentLang] = strIndex + 1;

                            var (newText, _) = OldNewPair.ParseLine(line);

                            entries.Add(new TranslationEntryEntity
                            {
                                Language = currentLang,
                                LineId = $"strings#{strIndex}",
                                TargetLineNumber = lineNumber,
                                RawOriginalLine = pendingOldLine,
                                TranslatedLine = string.IsNullOrEmpty(newText) ? null : line
                            });

                            pendingOldLine = null;
                        }
                    }
                    else
                    {
                        AddMisc(lineNumber, line);
                    }
                    break;

                case TranslateBlockMode.Python:
                    FlushMisc();
                    sourceLines.Add(new SourceLineEntity
                    {
                        LineNumber = lineNumber,
                        Content = line,
                        Type = LineType.TranslatePythonContent
                    });
                    break;

                case TranslateBlockMode.Style:
                    FlushMisc();
                    sourceLines.Add(new SourceLineEntity
                    {
                        LineNumber = lineNumber,
                        Content = line,
                        Type = LineType.TranslateStyleContent
                    });
                    break;

                case TranslateBlockMode.None:
                default:
                    AddMisc(lineNumber, line);
                    break;
            }
        }

        FlushMisc();

        var result = new ParsedFileResult(sourceLines, entries);
        if (skipFilesWithoutTranslations && !result.HasTranslations)
        {
            return null;
        }

        return result;
    }

    private static bool IsStringEntry(ReadOnlySpan<char> trimmedStart, ReadOnlySpan<char> keyword)
    {
        if (!trimmedStart.StartsWith(keyword, StringComparison.Ordinal))
        {
            return false;
        }

        ReadOnlySpan<char> rest = trimmedStart[keyword.Length..].TrimStart();
        return !rest.IsEmpty && rest[0] == '"';
    }
}