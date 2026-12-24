using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RenPyTranslator.Data.Entities.Project;

[Table("ProjectFiles")]
public class ProjectFileEntity
{
    [Key]
    public int Id { get; set; }

    public string RelativePath { get; set; } = string.Empty;

    public ICollection<SourceLineEntity> SourceLines { get; set; } = [];

    public ICollection<TranslationEntryEntity> TranslationEntries { get; set; } = [];
}
