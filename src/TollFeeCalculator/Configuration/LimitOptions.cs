namespace TollFeeCalculator.Configuration;

/// <summary>Limits on the input. Requests outside them are rejected.</summary>
public sealed record LimitOptions
{
    /// <summary>Maximum number of passes per vehicle in one request.</summary>
    public int MaxPassesPerVehicle { get; init; }

    /// <summary>Maximum number of days one request can cover.</summary>
    public int MaxPeriodDays { get; init; }

    /// <summary>How many minutes into the future a pass may be, to allow for clock differences.</summary>
    public int AllowedClockSkewMinutes { get; init; }
}
