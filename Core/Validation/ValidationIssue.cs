namespace RenPyTranslator.Core.Validation;

public record ValidationIssue(ValidationSeverity Severity, string Message)
{
    public bool IsError => Severity == ValidationSeverity.Error;
    public bool IsWarning => Severity == ValidationSeverity.Warning;
}
