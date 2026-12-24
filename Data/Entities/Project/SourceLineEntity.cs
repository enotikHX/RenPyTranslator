using RenPyTranslator.Data.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace RenPyTranslator.Data.Entities.Project;

[Table("SourceLines")]
public class SourceLineEntity
{
    public int FileId { get; set; }

    public int LineNumber { get; set; }

    public string Content { get; set; } = string.Empty;

    public LineType Type { get; set; }

    [ForeignKey(nameof(FileId))]
    public ProjectFileEntity? File { get; set; }

    public override string? ToString()
    {
        return Content;
    }
}
