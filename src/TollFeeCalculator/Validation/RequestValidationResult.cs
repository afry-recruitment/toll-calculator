namespace TollFeeCalculator.Validation;

/// <summary>The errors and warnings for a request. The request is valid if there are no errors.</summary>
internal sealed record RequestValidationResult(
    IReadOnlyList<CalculationIssue> Errors,
    IReadOnlyList<CalculationIssue> Warnings)
{
    public bool IsValid => Errors.Count == 0;
}
