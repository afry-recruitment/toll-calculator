using System.Globalization;
using TollFeeCalculator.Configuration;
using TollFeeCalculator.Rules;

namespace TollFeeCalculator.Validation;

/// <summary>Checks a request and returns all errors and warnings.</summary>
internal sealed class RequestValidator
{
    private readonly int _maxPassesPerVehicle;
    private readonly int _maxPeriodDays;
    private readonly TimeSpan _allowedClockSkew;
    private readonly TollTimeZone _timeZone;
    private readonly TimeProvider _timeProvider;

    /// <param name="limits">Limits that have passed validation.</param>
    /// <param name="timeZone">Decides which local day a pass belongs to.</param>
    /// <param name="timeProvider">Gives the current time, used to reject passes in the future.</param>
    /// <exception cref="ArgumentNullException">Any argument is null.</exception>
    public RequestValidator(LimitOptions limits, TollTimeZone timeZone, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(timeZone);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _maxPassesPerVehicle = limits.MaxPassesPerVehicle;
        _maxPeriodDays = limits.MaxPeriodDays;
        _allowedClockSkew = TimeSpan.FromMinutes(limits.AllowedClockSkewMinutes);
        _timeZone = timeZone;
        _timeProvider = timeProvider;
    }

    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="ArgumentException">The request has no list of passes.</exception>
    public RequestValidationResult Validate(VehicleTollRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Passes is null)
        {
            throw new ArgumentException("Passes must not be null. Send an empty list for no passes.", nameof(request));
        }

        var errors = new List<CalculationIssue>();
        var passes = request.Passes;

        if (string.IsNullOrWhiteSpace(request.VehicleId))
        {
            errors.Add(new(IssueCodes.MissingVehicleId, "The vehicle id is empty."));
        }

        if (!Enum.IsDefined(request.VehicleType))
        {
            errors.Add(new(IssueCodes.UndefinedVehicleType, Text($"Vehicle type {(int)request.VehicleType} is not known.")));
        }

        // The limit protects against huge inputs, so don't look at each pass.
        if (passes.Count > _maxPassesPerVehicle)
        {
            errors.Add(new(IssueCodes.TooManyPasses, Text($"{passes.Count} passes, but at most {_maxPassesPerVehicle} are allowed.")));
            return new RequestValidationResult(errors, []);
        }

        var withoutTimestamp = passes.Count(pass => pass == default);
        if (withoutTimestamp > 0)
        {
            errors.Add(new(IssueCodes.DefaultTimestamp, Text($"{withoutTimestamp} passes have no timestamp.")));
        }

        var latestAllowed = _timeProvider.GetUtcNow() + _allowedClockSkew;
        var inFuture = passes.Where(pass => pass > latestAllowed).ToList();
        if (inFuture.Count > 0)
        {
            errors.Add(new(
                IssueCodes.FutureTimestamp,
                Text($"{inFuture.Count} passes are in the future, first {inFuture.Min():O}.")));
        }

        // Passes that are already rejected above would only make the period look wrong.
        var plausible = passes.Where(pass => pass != default && pass <= latestAllowed).ToList();
        if (plausible.Count > 0)
        {
            var firstDay = LocalDate(plausible.Min());
            var lastDay = LocalDate(plausible.Max());
            var days = lastDay.DayNumber - firstDay.DayNumber + 1;
            if (days > _maxPeriodDays)
            {
                errors.Add(new(
                    IssueCodes.PeriodTooLong,
                    Text($"The passes cover {days} days ({firstDay:yyyy-MM-dd} to {lastDay:yyyy-MM-dd}), but at most {_maxPeriodDays} are allowed.")));
            }
        }

        var warnings = new List<CalculationIssue>();
        var duplicates = passes.Count - passes.Distinct().Count();
        if (duplicates > 0)
        {
            warnings.Add(new(IssueCodes.DuplicatePasses, Text($"{duplicates} passes were sent more than once.")));
        }

        return new RequestValidationResult(errors, warnings);
    }

    private DateOnly LocalDate(DateTimeOffset pass) => DateOnly.FromDateTime(_timeZone.ToLocal(pass).DateTime);

    private static string Text(FormattableString message) => message.ToString(CultureInfo.InvariantCulture);
}
