namespace TollFeeCalculator.Configuration;

/// <summary>Toll-free date rules from the original code. Configurable since they aren't confirmed.</summary>
public sealed record TollFreeDateOptions
{
    /// <summary>Whether the day before a public holiday is free. The holiday eves are free either way.</summary>
    public bool DayBeforePublicHoliday { get; init; }

    /// <summary>Months that are free, 1-12.</summary>
    public IReadOnlyList<int> TollFreeMonths { get; init; } = [];

    /// <summary>Other free dates.</summary>
    public IReadOnlyList<DateOnly> AdditionalDates { get; init; } = [];
}
