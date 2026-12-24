using System.Collections.Generic;
using System.Linq;

namespace RenPyTranslator.Core.Validation;

public record ValidationResult(IReadOnlyList<ValidationIssue> Issues)
{
    public bool HasErrors => Issues.Any(i => i.IsError);
    public bool HasWarnings => Issues.Any(i => i.IsWarning);
    public bool IsClean => Issues.Count == 0;
}
