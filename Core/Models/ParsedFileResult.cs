using RenPyTranslator.Data.Entities.Project;
using System.Collections.Generic;

namespace RenPyTranslator.Core.Models;

public record ParsedFileResult(
    List<SourceLineEntity> SourceLines,
    List<TranslationEntryEntity> TranslationEntries
)
{
    public bool HasTranslations => TranslationEntries.Count > 0;
}