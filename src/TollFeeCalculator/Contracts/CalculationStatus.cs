namespace TollFeeCalculator;

/// <summary>Whether the fee could be calculated.</summary>
public enum CalculationStatus
{
    /// <summary>Calculated. TotalFee is the amount to bill.</summary>
    Calculated = 1,

    /// <summary>Invalid input. See Errors.</summary>
    Rejected = 2,

    /// <summary>Unexpected error. See Errors.</summary>
    Failed = 3,
}
