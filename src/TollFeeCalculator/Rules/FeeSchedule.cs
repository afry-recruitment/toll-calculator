using TollFeeCalculator.Configuration;

namespace TollFeeCalculator.Rules;

/// <summary>Looks up the fee for a time of day.</summary>
internal sealed class FeeSchedule
{
    private const int NoFee = 0;

    private readonly FeeScheduleEntry[] _entries;

    /// <param name="entries">Ranges that have passed validation.</param>
    /// <exception cref="ArgumentNullException"><paramref name="entries"/> is null.</exception>
    public FeeSchedule(IReadOnlyList<FeeScheduleEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        _entries = [.. entries];
    }

    /// <summary>The fee at this local time, or 0 if no range matches.</summary>
    public int FeeAt(TimeOnly localTime)
    {
        foreach (var entry in _entries)
        {
            if (localTime >= entry.From && localTime < entry.Until)
            {
                return entry.Fee;
            }
        }

        return NoFee;
    }
}
