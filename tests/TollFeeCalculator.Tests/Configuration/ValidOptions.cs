using System.Globalization;
using TollFeeCalculator.Configuration;

namespace TollFeeCalculator.Tests.Configuration;

// A valid config. Each test changes one thing.
internal static class ValidOptions
{
    public const string TimeZone = "Europe/Stockholm";
    public const int DailyMaxFee = 60;
    public const int SingleChargeWindowMinutes = 60;
    public const int LowFee = 8;
    public const int HighFee = 18;
    public const int July = 7;
    public const int MaxPassesPerVehicle = 5000;
    public const int MaxPeriodDays = 366;
    public const int AllowedClockSkewMinutes = 5;

    public static TollFeeOptions Create() => new()
    {
        TimeZone = TimeZone,
        DailyMaxFee = DailyMaxFee,
        SingleChargeWindowMinutes = SingleChargeWindowMinutes,
        FeeSchedule =
        [
            Entry("06:00", "07:00", LowFee),
            Entry("07:00", "08:00", HighFee),
        ],
        TollFreeVehicleTypes = [VehicleType.Motorbike],
        TollFreeDates = new TollFreeDateOptions
        {
            DayBeforePublicHoliday = true,
            TollFreeMonths = [July],
        },
        Limits = new LimitOptions
        {
            MaxPassesPerVehicle = MaxPassesPerVehicle,
            MaxPeriodDays = MaxPeriodDays,
            AllowedClockSkewMinutes = AllowedClockSkewMinutes,
        },
    };

    public static FeeScheduleEntry Entry(string from, string until, int fee) => new()
    {
        From = TimeOnly.Parse(from, CultureInfo.InvariantCulture),
        Until = TimeOnly.Parse(until, CultureInfo.InvariantCulture),
        Fee = fee,
    };
}
