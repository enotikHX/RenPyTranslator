using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RenPyTranslator.Data.Entities.Project;

[Table("ProjectInfo")]
public class ProjectInfoEntity
{
    [Key]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public string ToolVersion { get; set; } = string.Empty;
}
