namespace TollFeeCalculator;

/// <summary>An error or warning.</summary>
/// <param name="Code">Fixed code that callers can check.</param>
/// <param name="Message">Description of the problem.</param>
public sealed record CalculationIssue(string Code, string Message);
