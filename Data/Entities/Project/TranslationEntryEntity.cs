using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace RenPyTranslator.Data.Entities.Project;

[Table("TranslationEntries")]
public class TranslationEntryEntity
{
    public int FileId { get; set; }

    public string Language { get; set; } = string.Empty;

    public string LineId { get; set; } = string.Empty;

    public int TargetLineNumber { get; set; }

    public string RawOriginalLine { get; set; } = string.Empty;

    public string? TranslatedLine { get; set; }

    public bool HasValidationErrors { get; set; }

    [ForeignKey(nameof(FileId))]
    public ProjectFileEntity? File { get; set; }

    [NotMapped]
    public bool IsInterfaceString => LineId.StartsWith("strings#", StringComparison.Ordinal);

    public override string? ToString()
    {
        return TranslatedLine;
    }
}
