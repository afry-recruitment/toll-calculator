using System.Globalization;
using Microsoft.Extensions.Options;

namespace TollFeeCalculator.Configuration;

/// <summary>Validates <see cref="TollFeeOptions"/> and reports all errors, so bad config stops the app at startup.</summary>
public sealed class TollFeeOptionsValidator : IValidateOptions<TollFeeOptions>
{
    private const int MinutesPerDay = 24 * 60;
    private const int FirstMonth = 1;
    private const int LastMonth = 12;

    private const string Section = TollFeeOptions.SectionName;

    /// <inheritdoc />
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
    public ValidateOptionsResult Validate(string? name, TollFeeOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = new List<string>();

        ValidateTimeZone(options.TimeZone, errors);
        ValidateDailyMaxFee(options.DailyMaxFee, errors);
        ValidateSingleChargeWindow(options.SingleChargeWindowMinutes, errors);
        ValidateFeeSchedule(options.FeeSchedule, options.DailyMaxFee, errors);
        ValidateTollFreeVehicleTypes(options.TollFreeVehicleTypes, errors);
        ValidateTollFreeDates(options.TollFreeDates, errors);
        ValidateLimits(options.Limits, errors);

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    private static void ValidateTimeZone(string? timeZone, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(timeZone))
        {
            errors.Add($"{Section}:TimeZone is required.");
        }
        else if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out _))
        {
            errors.Add($"{Section}:TimeZone '{timeZone}' is not a known time zone.");
        }
    }

    private static void ValidateDailyMaxFee(int dailyMaxFee, List<string> errors)
    {
        if (dailyMaxFee <= 0)
        {
            errors.Add($"{Section}:DailyMaxFee must be greater than 0, but was {dailyMaxFee}.");
        }
    }

    private static void ValidateSingleChargeWindow(int windowMinutes, List<string> errors)
    {
        if (windowMinutes is < 1 or > MinutesPerDay)
        {
            errors.Add(
                $"{Section}:SingleChargeWindowMinutes must be between 1 and {MinutesPerDay}, but was {windowMinutes}.");
        }
    }

    private static void ValidateFeeSchedule(
        IReadOnlyList<FeeScheduleEntry>? schedule, int dailyMaxFee, List<string> errors)
    {
        // An empty schedule would make everything free.
        if (schedule is null || schedule.Count == 0)
        {
            errors.Add($"{Section}:FeeSchedule must contain at least one range.");
            return;
        }

        for (var i = 0; i < schedule.Count; i++)
        {
            var entry = schedule[i];
            var path = $"{Section}:FeeSchedule:{i}";

            if (entry.From >= entry.Until)
            {
                errors.Add($"{path}: From ({Time(entry.From)}) must be before Until ({Time(entry.Until)}).");
            }

            if (entry.Fee <= 0)
            {
                errors.Add($"{path}: Fee must be greater than 0, but was {entry.Fee}.");
            }
            else if (dailyMaxFee > 0 && entry.Fee > dailyMaxFee)
            {
                errors.Add($"{path}: Fee ({entry.Fee}) must not be greater than DailyMaxFee ({dailyMaxFee}).");
            }

            if (i == 0)
            {
                continue;
            }

            var previous = schedule[i - 1];
            if (entry.From < previous.From)
            {
                errors.Add($"{path}: ranges must be sorted by From, but {Time(entry.From)} comes after {Time(previous.From)}.");
            }
            else if (entry.From < previous.Until)
            {
                errors.Add(
                    $"{path}: range {Time(entry.From)}-{Time(entry.Until)} overlaps the previous range " +
                    $"{Time(previous.From)}-{Time(previous.Until)}.");
            }
        }
    }

    private static void ValidateTollFreeVehicleTypes(IReadOnlyList<VehicleType>? vehicleTypes, List<string> errors)
    {
        if (vehicleTypes is null)
        {
            return;
        }

        for (var i = 0; i < vehicleTypes.Count; i++)
        {
            if (!Enum.IsDefined(vehicleTypes[i]))
            {
                errors.Add($"{Section}:TollFreeVehicleTypes:{i}: '{vehicleTypes[i]}' is not a known vehicle type.");
            }
        }
    }

    private static void ValidateTollFreeDates(TollFreeDateOptions? tollFreeDates, List<string> errors)
    {
        if (tollFreeDates is null)
        {
            errors.Add($"{Section}:TollFreeDates is required.");
            return;
        }

        var months = tollFreeDates.TollFreeMonths ?? [];
        for (var i = 0; i < months.Count; i++)
        {
            if (months[i] is < FirstMonth or > LastMonth)
            {
                errors.Add(
                    $"{Section}:TollFreeDates:TollFreeMonths:{i}: month must be between {FirstMonth} and {LastMonth}, but was {months[i]}.");
            }
        }
    }

    private static void ValidateLimits(LimitOptions? limits, List<string> errors)
    {
        if (limits is null)
        {
            errors.Add($"{Section}:Limits is required.");
            return;
        }

        if (limits.MaxPassesPerVehicle <= 0)
        {
            errors.Add($"{Section}:Limits:MaxPassesPerVehicle must be greater than 0, but was {limits.MaxPassesPerVehicle}.");
        }

        if (limits.MaxPeriodDays <= 0)
        {
            errors.Add($"{Section}:Limits:MaxPeriodDays must be greater than 0, but was {limits.MaxPeriodDays}.");
        }

        if (limits.AllowedClockSkewMinutes < 0)
        {
            errors.Add(
                $"{Section}:Limits:AllowedClockSkewMinutes must be 0 or greater, but was {limits.AllowedClockSkewMinutes}.");
        }
    }

    private static string Time(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);
}
