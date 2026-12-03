using System.Collections.Frozen;
using Microsoft.Extensions.Options;
using TollFeeCalculator.Configuration;
using TollFeeCalculator.Rules;
using TollFeeCalculator.Validation;

namespace TollFeeCalculator;

/// <summary>
/// Calculates toll fees per vehicle. Stores nothing and is safe to share between threads.
/// </summary>
public sealed class TollCalculator
{
    private readonly TollTimeZone _timeZone;
    private readonly TollFreeDates _tollFreeDates;
    private readonly FrozenSet<VehicleType> _tollFreeVehicleTypes;
    private readonly DayFeeCalculator _dayFees;
    private readonly RequestValidator _validator;

    /// <param name="options">The fee rules.</param>
    /// <param name="timeProvider">Gives the current time, used to reject passes in the future.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException">The options are invalid.</exception>
    public TollCalculator(TollFeeOptions options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);

        var validation = new TollFeeOptionsValidator().Validate(Options.DefaultName, options);
        if (validation.Failed)
        {
            throw new ArgumentException($"Invalid toll fee options: {validation.FailureMessage}", nameof(options));
        }

        _timeZone = new TollTimeZone(options.TimeZone);
        _tollFreeDates = new TollFreeDates(options.TollFreeDates);
        _tollFreeVehicleTypes = options.TollFreeVehicleTypes.ToFrozenSet();
        _dayFees = new DayFeeCalculator(
            new FeeSchedule(options.FeeSchedule), options.SingleChargeWindowMinutes, options.DailyMaxFee);
        _validator = new RequestValidator(options.Limits, _timeZone, timeProvider);
    }

    /// <summary>Calculates the fee for one vehicle and one day. Passes on more than one day are rejected.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="ArgumentException">The request has no list of passes.</exception>
    public VehicleTollResult CalculateDay(VehicleTollRequest request) => Calculate(request, singleDay: true);

    /// <summary>Calculates the fee for one vehicle over all days that have passes.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="ArgumentException">The request has no list of passes.</exception>
    public VehicleTollResult CalculatePeriod(VehicleTollRequest request) => Calculate(request, singleDay: false);

    private VehicleTollResult Calculate(VehicleTollRequest request, bool singleDay)
    {
        var validation = _validator.Validate(request);
        if (!validation.IsValid)
        {
            return VehicleTollResult.Rejected(request.VehicleId ?? string.Empty, validation.Errors, validation.Warnings);
        }

        var passesPerDay = request.Passes
            .Distinct()
            .Order()
            .Select(pass => new LocalPass(pass, _timeZone.ToLocal(pass)))
            .GroupBy(pass => DateOnly.FromDateTime(pass.Local.DateTime))
            .ToList();

        if (singleDay && passesPerDay.Count > 1)
        {
            CalculationIssue error = new(IssueCodes.PassesOnSeveralDays, "A day calculation needs passes from one local day.");
            return VehicleTollResult.Rejected(request.VehicleId, [error], validation.Warnings);
        }

        var vehicleIsFree = _tollFreeVehicleTypes.Contains(request.VehicleType);
        var days = passesPerDay
            .Select(day => _dayFees.Calculate(
                day.Key,
                [.. day],
                vehicleIsFree ? TollFreeReason.TollFreeVehicle : _tollFreeDates.ReasonFor(day.Key)))
            .ToList();

        return VehicleTollResult.Calculated(request.VehicleId, days, validation.Warnings);
    }
}
