namespace TollFeeCalculator.Rules;

/// <summary>Converts passes to the configured time zone.</summary>
internal sealed class TollTimeZone
{
    private readonly TimeZoneInfo _timeZone;

    /// <param name="timeZoneId">A time zone id that has passed validation.</param>
    /// <exception cref="ArgumentNullException"><paramref name="timeZoneId"/> is null.</exception>
    /// <exception cref="TimeZoneNotFoundException">The time zone doesn't exist.</exception>
    public TollTimeZone(string timeZoneId)
    {
        ArgumentNullException.ThrowIfNull(timeZoneId);
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
    }

    public DateTimeOffset ToLocal(DateTimeOffset pass) => TimeZoneInfo.ConvertTime(pass, _timeZone);
}
