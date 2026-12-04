namespace TollFeeCalculator.Rules;

/// <summary>A pass as the caller sent it, and the same moment in local time.</summary>
internal readonly record struct LocalPass(DateTimeOffset Original, DateTimeOffset Local);

/// <summary>Calculates the fee for one local day.</summary>
internal sealed class DayFeeCalculator
{
    private const int NoFee = 0;

    private readonly FeeSchedule _schedule;
    private readonly TimeSpan _singleChargeWindow;
    private readonly int _dailyMaxFee;

    /// <exception cref="ArgumentNullException"><paramref name="schedule"/> is null.</exception>
    public DayFeeCalculator(FeeSchedule schedule, int singleChargeWindowMinutes, int dailyMaxFee)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        _schedule = schedule;
        _singleChargeWindow = TimeSpan.FromMinutes(singleChargeWindowMinutes);
        _dailyMaxFee = dailyMaxFee;
    }

    /// <param name="date">The local date.</param>
    /// <param name="passes">The passes on that date, sorted and without duplicates.</param>
    /// <param name="freeReason">Why the day is free, or null if fees apply.</param>
    public DailyFee Calculate(DateOnly date, IReadOnlyList<LocalPass> passes, TollFreeReason? freeReason)
    {
        if (freeReason is not null)
        {
            return new DailyFee(date, NoFee, CapApplied: false, Charges: [], freeReason);
        }

        var charges = new List<Charge>();
        LocalPass? windowStart = null;
        var windowPasses = new List<DateTimeOffset>();
        var windowFee = NoFee;

        foreach (var pass in passes)
        {
            var fee = _schedule.FeeAt(TimeOnly.FromDateTime(pass.Local.DateTime));

            if (windowStart is { } start && pass.Local < start.Local + _singleChargeWindow)
            {
                windowPasses.Add(pass.Original);
                windowFee = Math.Max(windowFee, fee);
                continue;
            }

            if (windowStart is { } finished)
            {
                charges.Add(new Charge(finished.Local, windowPasses, windowFee));
                windowStart = null;
            }

            // A free pass doesn't open a window, so it can't pull a later pass into its hour.
            if (fee > NoFee)
            {
                windowStart = pass;
                windowPasses = [pass.Original];
                windowFee = fee;
            }
        }

        if (windowStart is { } last)
        {
            charges.Add(new Charge(last.Local, windowPasses, windowFee));
        }

        var total = charges.Sum(charge => charge.Fee);
        return new DailyFee(date, Math.Min(total, _dailyMaxFee), CapApplied: total > _dailyMaxFee, charges, FreeReason: null);
    }
}
