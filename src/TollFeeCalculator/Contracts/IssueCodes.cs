namespace TollFeeCalculator;

/// <summary>Codes for <see cref="CalculationIssue.Code"/>. They don't change between versions.</summary>
public static class IssueCodes
{
    /// <summary>The vehicle id is empty.</summary>
    public const string MissingVehicleId = nameof(MissingVehicleId);

    /// <summary>The vehicle type isn't a known value.</summary>
    public const string UndefinedVehicleType = nameof(UndefinedVehicleType);

    /// <summary>A pass has no timestamp.</summary>
    public const string DefaultTimestamp = nameof(DefaultTimestamp);

    /// <summary>A pass is in the future.</summary>
    public const string FutureTimestamp = nameof(FutureTimestamp);

    /// <summary>More passes than allowed for one vehicle.</summary>
    public const string TooManyPasses = nameof(TooManyPasses);

    /// <summary>The passes cover more days than allowed.</summary>
    public const string PeriodTooLong = nameof(PeriodTooLong);

    /// <summary>A day calculation got passes from more than one day.</summary>
    public const string PassesOnSeveralDays = nameof(PassesOnSeveralDays);

    /// <summary>Warning: the same pass was sent more than once. It is only charged once.</summary>
    public const string DuplicatePasses = nameof(DuplicatePasses);
}
