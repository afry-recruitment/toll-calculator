namespace TollFeeCalculator.Configuration;

/// <summary>The fee for a time range. From is included, Until is not.</summary>
public sealed record FeeScheduleEntry
{
    /// <summary>Start time, included.</summary>
    public TimeOnly From { get; init; }

    /// <summary>End time, not included.</summary>
    public TimeOnly Until { get; init; }

    /// <summary>Fee in SEK.</summary>
    public int Fee { get; init; }
}
