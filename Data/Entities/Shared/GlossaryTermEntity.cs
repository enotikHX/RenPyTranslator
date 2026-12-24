using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RenPyTranslator.Data.Entities.Shared;

[Table("GlossaryTerms")]
public class GlossaryTermEntity
{
    [Key]
    public int Id { get; set; }

    public int DictionaryId { get; set; }

    public string SourceTerm { get; set; } = string.Empty;

    public string TargetTerm { get; set; } = string.Empty;

    public string? Comment { get; set; }

    public ICollection<GlossaryVariationEntity> Variations { get; set; } = [];

    [ForeignKey(nameof(DictionaryId))]
    public DictionaryEntity? Dictionary { get; set; }
}
