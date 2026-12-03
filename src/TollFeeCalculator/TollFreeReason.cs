namespace TollFeeCalculator;

/// <summary>Why a day is free.</summary>
public enum TollFreeReason
{
    /// <summary>Toll-free vehicle type.</summary>
    TollFreeVehicle = 1,

    /// <summary>Saturday or Sunday.</summary>
    Weekend = 2,

    /// <summary>Public holiday.</summary>
    PublicHoliday = 3,

    /// <summary>Day before a public holiday.</summary>
    DayBeforePublicHoliday = 4,

    /// <summary>Toll-free month.</summary>
    TollFreeMonth = 5,

    /// <summary>Toll-free date from configuration.</summary>
    AdditionalDate = 6,

    /// <summary>Midsummer Eve, Christmas Eve or New Year's Eve.</summary>
    HolidayEve = 7,
}
