using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RenPyTranslator.Data.Entities.Global;

[Table("RecentProjects")]
public class RecentProjectEntity
{
    [Key]
    public int Id { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string FilePath { get; set; } = string.Empty;

    public DateTime LastOpenedAt { get; set; }
}