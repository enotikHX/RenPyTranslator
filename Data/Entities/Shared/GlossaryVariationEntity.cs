using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RenPyTranslator.Data.Entities.Shared;

[Table("GlossaryVariations")]
public class GlossaryVariationEntity
{
    [Key]
    public int Id { get; set; }
    
    public int TermId { get; set; }
    public bool IsSource { get; set; }
    public string FormText { get; set; } = string.Empty;

    [ForeignKey(nameof(TermId))]
    public GlossaryTermEntity? Term { get; set; }
}
