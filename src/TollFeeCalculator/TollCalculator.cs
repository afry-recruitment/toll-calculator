using System.Collections.Frozen;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TollFeeCalculator.Configuration;
using TollFeeCalculator.Rules;
using TollFeeCalculator.Validation;

namespace TollFeeCalculator;

/// <summary>
/// Calculates toll fees per vehicle. Stores nothing and is safe to share between threads.
/// </summary>
public sealed partial class TollCalculator
{
    private readonly ILogger<TollCalculator> _logger;
    private readonly TollTimeZone _timeZone;
    private readonly TollFreeDates _tollFreeDates;
    private readonly FrozenSet<VehicleType> _tollFreeVehicleTypes;
    private readonly DayFeeCalculator _dayFees;
    private readonly RequestValidator _validator;

    /// <param name="options">The fee rules.</param>
    /// <param name="timeProvider">Gives the current time, used to reject passes in the future.</param>
    /// <param name="logger">Logs unexpected errors in <see cref="CalculateBatch"/>. Optional.</param>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> or <paramref name="timeProvider"/> is null.</exception>
    /// <exception cref="ArgumentException">The options are invalid.</exception>
    public TollCalculator(TollFeeOptions options, TimeProvider timeProvider, ILogger<TollCalculator>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _logger = logger ?? NullLogger<TollCalculator>.Instance;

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

    /// <summary>
    /// Calculates the period fee for each vehicle, one at a time, in the same order as the input.
    /// A vehicle that fails doesn't stop the others. A vehicle id used twice is rejected the second time.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="requests"/> is null.</exception>
    /// <exception cref="ArgumentException">An item in <paramref name="requests"/> is null. Thrown while enumerating.</exception>
    public IEnumerable<VehicleTollResult> CalculateBatch(IEnumerable<VehicleTollRequest> requests)
    {
        ArgumentNullException.ThrowIfNull(requests);
        return CalculateEach(requests);
    }

    private IEnumerable<VehicleTollResult> CalculateEach(IEnumerable<VehicleTollRequest> requests)
    {
        var seenVehicleIds = new HashSet<string>(StringComparer.Ordinal);
        var position = 0;

        foreach (var request in requests)
        {
            if (request is null)
            {
                throw new ArgumentException($"The request at position {position} is null.", nameof(requests));
            }

            yield return CalculateOne(request, position, seenVehicleIds);
            position++;
        }
    }

    private VehicleTollResult CalculateOne(VehicleTollRequest request, int position, HashSet<string> seenVehicleIds)
    {
        var vehicleId = request.VehicleId ?? string.Empty;

        // Two results for the same vehicle could be billed twice and get past the daily cap.
        // Empty ids are left to the validator.
        if (!string.IsNullOrWhiteSpace(vehicleId) && !seenVehicleIds.Add(vehicleId))
        {
            CalculationIssue error = new(IssueCodes.DuplicateVehicleId, "The vehicle id was already used in this batch.");
            return VehicleTollResult.Rejected(vehicleId, [error], []);
        }

        try
        {
            return CalculatePeriod(request);
        }
        catch (Exception exception)
        {
            // Only the position is logged. The vehicle id and passes are personal data.
            LogCalculationFailed(position, exception);
            return VehicleTollResult.Failed(
                vehicleId, new CalculationIssue(IssueCodes.UnexpectedError, "The calculation failed unexpectedly."));
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Toll calculation failed for the vehicle at batch position {Position}.")]
    private partial void LogCalculationFailed(int position, Exception exception);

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
