namespace TollFeeCalculator;

/// <summary>The result for one vehicle. Created with Calculated, Rejected or Failed.</summary>
public sealed record VehicleTollResult
{
    // Lists are copied so the caller can't change the result afterwards.
    private VehicleTollResult(
        string vehicleId,
        CalculationStatus status,
        IReadOnlyList<DailyFee> days,
        IReadOnlyList<CalculationIssue> errors,
        IReadOnlyList<CalculationIssue> warnings)
    {
        VehicleId = vehicleId;
        Status = status;
        Days = days;
        TotalFee = days.Sum(day => day.Fee);
        Errors = errors;
        Warnings = warnings;
    }

    /// <summary>The id from the request.</summary>
    public string VehicleId { get; }

    /// <summary>Whether the fee was calculated.</summary>
    public CalculationStatus Status { get; }

    /// <summary>Total fee in SEK. 0 unless calculated.</summary>
    public int TotalFee { get; }

    /// <summary>Fee per day, in date order. Empty unless calculated.</summary>
    public IReadOnlyList<DailyFee> Days { get; }

    /// <summary>Why it was rejected or failed.</summary>
    public IReadOnlyList<CalculationIssue> Errors { get; }

    /// <summary>Problems that didn't stop the calculation.</summary>
    public IReadOnlyList<CalculationIssue> Warnings { get; }

    /// <summary>A calculated result. The total is the sum of the days.</summary>
    /// <exception cref="ArgumentNullException">Any argument is null.</exception>
    public static VehicleTollResult Calculated(
        string vehicleId, IReadOnlyList<DailyFee> days, IReadOnlyList<CalculationIssue> warnings)
    {
        ArgumentNullException.ThrowIfNull(vehicleId);
        ArgumentNullException.ThrowIfNull(days);
        ArgumentNullException.ThrowIfNull(warnings);

        return new VehicleTollResult(vehicleId, CalculationStatus.Calculated, [.. days], [], [.. warnings]);
    }

    /// <summary>Invalid input. No fee.</summary>
    /// <exception cref="ArgumentNullException">Any argument is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="errors"/> is empty.</exception>
    public static VehicleTollResult Rejected(
        string vehicleId, IReadOnlyList<CalculationIssue> errors, IReadOnlyList<CalculationIssue> warnings)
    {
        ArgumentNullException.ThrowIfNull(vehicleId);
        ArgumentNullException.ThrowIfNull(errors);
        ArgumentNullException.ThrowIfNull(warnings);
        if (errors.Count == 0)
        {
            throw new ArgumentException("A rejected result must say why it was rejected.", nameof(errors));
        }

        return new VehicleTollResult(vehicleId, CalculationStatus.Rejected, [], [.. errors], [.. warnings]);
    }

    /// <summary>Unexpected error. No fee.</summary>
    /// <exception cref="ArgumentNullException">Any argument is null.</exception>
    public static VehicleTollResult Failed(string vehicleId, CalculationIssue error)
    {
        ArgumentNullException.ThrowIfNull(vehicleId);
        ArgumentNullException.ThrowIfNull(error);

        return new VehicleTollResult(vehicleId, CalculationStatus.Failed, [], [error], []);
    }
}
