using System;
using System.Collections.Generic;
using System.Linq;

namespace RenPyTranslator.Core.Validation;

public static partial class RenpySyntaxValidator
{
    private static readonly HashSet<string> StandardPairedTags = new(StringComparer.Ordinal)
    {
        "i", "b", "u", "s", "color", "size", "font", "alpha", "a",
        "k", "outlinecolor", "cps", "rt", "rb", "alt", "noalt", "shader"
    };

    private static readonly HashSet<string> SelfClosingTags = new(StringComparer.Ordinal)
    {
        "w", "p", "nw", "fast", "plain", "clear", "done", "space", "vspace", "image"
    };

    private static readonly HashSet<char> ValidEscapes =
    [
        'n', '\\', '\'', '"', ' ', '{', '}', '[', ']'
    ];

    private static bool IsValidHexColor(ReadOnlySpan<char> value)
    {
        if (value.Length is not (4 or 5 or 7 or 9) || value[0] != '#')
        {
            return false;
        }

        foreach (char c in value[1..])
        {
            if (!char.IsAsciiHexDigit(c))
            {
                return false;
            }
        }

        return true;
    }

    public static ValidationResult Validate(string? translatedText, string? originalText = null)
    {
        if (string.IsNullOrEmpty(translatedText))
        {
            return new ValidationResult([]);
        }

        var issues = new HashSet<ValidationIssue>();

        var openTags = new Stack<string>();
        var translatedVars = new HashSet<string>(StringComparer.Ordinal);
        var translatedControlTags = new HashSet<string>(StringComparer.Ordinal);

        int i = 0;
        int len = translatedText.Length;
        int consecutiveSpaces = 0;

        while (i < len)
        {
            char c = translatedText[i];

            if (c != ' ')
            {
                consecutiveSpaces = 0;
            }
            else
            {
                consecutiveSpaces++;

                if (consecutiveSpaces == 2)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Warning,
                        "Обнаружены повторяющиеся пробелы. При отображении в игре они схлопнутся в один. Используйте '\\ ' для сохранения отступа."
                    ));
                }
            }

            // Экранированные последовательности
            if (c == '\\')
            {
                if (i + 1 >= len)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "Одиночный символ '\\' в конце строки экранирует закрывающую кавычку и сломает .rpy файл."
                    ));
                    break;
                }

                char next = translatedText[i + 1];
                if (!ValidEscapes.Contains(next))
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Warning,
                        $"Нестандартная escape-последовательность '\\{next}'."
                    ));
                }

                consecutiveSpaces = next == ' ' ? 1 : 0;

                i += 2;
                continue;
            }

            if (c == '"')
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "Неэкранированные двойные кавычки '\"' внутри строки (используйте '\\\"')."
                ));
                i++;
                continue;
            }

            // Теги разметки (удваивается только открывающая скобка)
            if (c == '{')
            {
                if (i + 1 < len && translatedText[i + 1] == '{')
                {
                    i += 2;
                    continue;
                }

                int closeIdx = FindClosingBracket(translatedText, i + 1, '}');
                if (closeIdx == -1)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "Незакрытая фигурная скобка '{' в теге разметки."
                    ));
                    break;
                }

                string rawTag = translatedText[(i + 1)..closeIdx];
                ValidateTag(rawTag, openTags, translatedControlTags, issues);

                i = closeIdx + 1;
                continue;
            }

            // Интерполяция переменных (удваивается только открывающая скобка)
            if (c == '[')
            {
                if (i + 1 < len && translatedText[i + 1] == '[')
                {
                    i += 2;
                    continue;
                }

                int closeIdx = FindClosingBracket(translatedText, i + 1, ']');
                if (closeIdx == -1)
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "Незакрытая квадратная скобка '[' в интерполяции переменной."
                    ));
                    break;
                }

                string varExpr = translatedText[(i + 1)..closeIdx].Trim();
                if (string.IsNullOrEmpty(varExpr))
                {
                    issues.Add(new ValidationIssue(
                        ValidationSeverity.Error,
                        "Пустые квадратные скобки '[]' в тексте."
                    ));
                }
                else
                {
                    translatedVars.Add(varExpr);
                }

                i = closeIdx + 1;
                continue;
            }

            i++;
        }

        while (openTags.Count > 0)
        {
            string unclosed = openTags.Pop();

            if (StandardPairedTags.Contains(unclosed))
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    $"Тег '{{{unclosed}}}' не закрыт до конца строки (действие стиля распространится до конца реплики)."
                ));
            }
        }

        if (!string.IsNullOrEmpty(originalText))
        {
            CompareWithOriginal(originalText, translatedVars, translatedControlTags, issues);
        }

        return new ValidationResult(issues.OrderBy(i => i.Severity).ToList());
    }

    private static int FindClosingBracket(string text, int startIndex, char closingChar)
    {
        for (int j = startIndex; j < text.Length; j++)
        {
            if (text[j] == '\\')
            {
                j++;
                continue;
            }

            if (text[j] == closingChar)
            {
                return j;
            }
        }
        return -1;
    }

    private static void ValidateTag(
        string rawTag,
        Stack<string> openTags,
        HashSet<string> controlTags,
        HashSet<ValidationIssue> issues)
    {
        if (string.IsNullOrWhiteSpace(rawTag))
        {
            issues.Add(new ValidationIssue(
                ValidationSeverity.Error,
                "Обнаружен пустой тег '{}'."
            ));
            return;
        }

        if (rawTag.StartsWith('/'))
        {
            string tagName = rawTag[1..].Trim();
            if (string.IsNullOrEmpty(tagName))
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    "Некорректный закрывающий тег '{/}'."
                ));
                return;
            }

            if (openTags.Count == 0)
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    $"Лишний закрывающий тег '{{/{tagName}}}': нет соответствующего открывающего тега."
                ));
                return;
            }

            string topTag = openTags.Peek();
            if (topTag == tagName)
            {
                openTags.Pop();
            }
            else if (openTags.Contains(tagName))
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    $"Нарушен порядок вложенности тегов: закрыт '{{/{tagName}}}' раньше '{{/{topTag}}}' (стили могут сброситься некорректно)."
                ));

                while (openTags.Count > 0 && openTags.Pop() != tagName)
                { }
            }
            else
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Error,
                    $"Закрывающий тег '{{/{tagName}}}' не соответствует открытому тегу '{{{topTag}}}'."
                ));
            }

            return;
        }

        int eqIdx = rawTag.IndexOf('=');
        string name = (eqIdx >= 0 ? rawTag[..eqIdx] : rawTag).Trim();
        string? arg = eqIdx >= 0
            ? rawTag[(eqIdx + 1)..].Trim()
            : null;

        if (eqIdx >= 0 && string.IsNullOrEmpty(arg))
        {
            issues.Add(new ValidationIssue(
                ValidationSeverity.Error,
                $"У тега '{{{name}=}}' отсутствует значение аргумента после '='."
            ));
        }

        ValidateTagArgument(name, arg, issues);

        if (SelfClosingTags.Contains(name))
        {
            if (name is "w" or "p" or "nw" or "fast")
            {
                controlTags.Add(name);
            }
            return;
        }

        openTags.Push(name);
    }

    private static void ValidateTagArgument(string name, string? arg, HashSet<ValidationIssue> issues)
    {
        if (arg is not null && arg.Contains('['))
        {
            return;
        }

        if (name is "color" or "outlinecolor"
            && arg is not null
            && arg.StartsWith('#') && !IsValidHexColor(arg))
        {
            issues.Add(new ValidationIssue(
                ValidationSeverity.Error,
                $"Некорректный HEX-код цвета '{arg}' в теге '{{{name}}}' (ожидается 3, 4, 6 или 8 hex-символов)."
            ));
        }
    }

    private static void CompareWithOriginal(
        string originalText,
        HashSet<string> translatedVars,
        HashSet<string> translatedControlTags,
        HashSet<ValidationIssue> issues)
    {
        var origVars = new HashSet<string>(StringComparer.Ordinal);
        var origControl = new HashSet<string>(StringComparer.Ordinal);

        int i = 0;
        while (i < originalText.Length)
        {
            char c = originalText[i];
            if (c == '\\')
            {
                i += 2;
                continue;
            }

            if (c == '[')
            {
                if (i + 1 < originalText.Length && originalText[i + 1] == '[')
                {
                    i += 2;
                    continue;
                }

                int close = FindClosingBracket(originalText, i + 1, ']');
                if (close > i)
                {
                    origVars.Add(originalText[(i + 1)..close].Trim());
                    i = close + 1;
                    continue;
                }
            }

            if (c == '{')
            {
                if (i + 1 < originalText.Length && originalText[i + 1] == '{')
                {
                    i += 2;
                    continue;
                }

                int close = FindClosingBracket(originalText, i + 1, '}');
                if (close > i)
                {
                    string raw = originalText[(i + 1)..close];
                    int eq = raw.IndexOf('=');
                    string tagName = (eq >= 0 ? raw[..eq] : raw).Trim();
                    if (tagName is "w" or "p" or "nw" or "fast")
                    {
                        origControl.Add(tagName);
                    }

                    i = close + 1;
                    continue;
                }
            }

            i++;
        }

        foreach (string v in origVars)
        {
            if (!translatedVars.Contains(v))
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    $"В переводе отсутствует переменная '[{v}]', присутствующая в оригинале."
                ));
            }
        }

        foreach (string tag in origControl)
        {
            if (!translatedControlTags.Contains(tag))
            {
                issues.Add(new ValidationIssue(
                    ValidationSeverity.Warning,
                    $"В переводе отсутствует управляющий тег '{{{tag}}}', присутствующий в оригинале."
                ));
            }
        }
    }
}
