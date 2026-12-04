namespace TollFeeCalculator.Configuration;

/// <summary>Toll fee rules, read from the "TollFee" section of appsettings.json.</summary>
public sealed record TollFeeOptions
{
    /// <summary>Name of the configuration section.</summary>
    public const string SectionName = "TollFee";

    /// <summary>Time zone for the fee schedule and dates, e.g. "Europe/Stockholm".</summary>
    public string TimeZone { get; init; } = string.Empty;

    /// <summary>Maximum fee per day, in SEK.</summary>
    public int DailyMaxFee { get; init; }

    /// <summary>Passes within this many minutes are charged once, at the highest fee.</summary>
    public int SingleChargeWindowMinutes { get; init; }

    /// <summary>Fee per time of day. Times outside the ranges are free.</summary>
    public IReadOnlyList<FeeScheduleEntry> FeeSchedule { get; init; } = [];

    /// <summary>Vehicle types that never pay.</summary>
    public IReadOnlyList<VehicleType> TollFreeVehicleTypes { get; init; } = [];

    /// <summary>Toll-free dates besides weekends and holidays.</summary>
    public TollFreeDateOptions TollFreeDates { get; init; } = new();

    /// <summary>Limits on the input.</summary>
    public LimitOptions Limits { get; init; } = new();
}
