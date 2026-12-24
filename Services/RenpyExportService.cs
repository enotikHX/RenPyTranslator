using Microsoft.EntityFrameworkCore;
using RenPyTranslator.Core.Models;
using RenPyTranslator.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RenPyTranslator.Services;

public static class RenpyExportService
{
    public static async Task ExportAsync(string rtdbPath, string outputFolder, string language)
    {
        await using var db = DbContextFactory.CreateProjectContext(rtdbPath);

        var files = await db.ProjectFiles.ToListAsync();
        var encoding = new UTF8Encoding(false);

        foreach (var file in files)
        {
            var sourceLines = await db.SourceLines
                .AsNoTracking()
                .Where(s => s.FileId == file.Id)
                .OrderBy(s => s.LineNumber)
                .ToListAsync();

            var entries = await db.TranslationEntries
                .AsNoTracking()
                .Where(t => t.FileId == file.Id && t.Language == language)
                .ToDictionaryAsync(t => t.TargetLineNumber);

            var output = new StringBuilder();
            foreach (var sourceLine in sourceLines)
            {
                string content = entries.TryGetValue(sourceLine.LineNumber, out var entry)
                    ? ResolveLineContent(
                        sourceLine.Content,
                        entry.RawOriginalLine,
                        entry.TranslatedLine,
                        entry.IsInterfaceString)
                    : sourceLine.Content;

                output.AppendLine(content);
            }

            var outputPath = Path.Combine(outputFolder, file.RelativePath);
            var directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            await File.WriteAllTextAsync(outputPath, output.ToString(), encoding);
        }
    }
    private static string ResolveLineContent(string sourceContent, string rawOriginalLine, string? translatedLine, bool isInterface)
    {
        string indent = GetIndent(sourceContent);

        // Наличие значащего текста перевода
        if (!string.IsNullOrWhiteSpace(translatedLine))
        {
            string translatedText = isInterface
                ? OldNewPair.ParseLine(translatedLine).Text
                : (DialogueLine.TryParse(translatedLine, out var dlg)
                    ? dlg.Text ?? string.Empty
                    : translatedLine);

            if (!string.IsNullOrEmpty(translatedText))
            {
                return indent + translatedLine.TrimStart();
            }
        }

        // Текст перевода не нашёлся - сохраняем оригинал

        if (isInterface)
        {
            var (oldText, _) = OldNewPair.ParseLine(rawOriginalLine);
            return new OldNewPair { New = oldText }.FormatNewLine(indent);
        }

        // Реплики
        return sourceContent;
    }

    private static string GetIndent(string line)
    {
        int indentEnd = 0;
        while (indentEnd < line.Length
            && char.IsWhiteSpace(line[indentEnd])
            && line[indentEnd] != '\n')
        {
            indentEnd++;
        }

        return line[..indentEnd];
    }
}