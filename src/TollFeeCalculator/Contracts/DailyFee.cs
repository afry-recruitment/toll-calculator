namespace TollFeeCalculator;

/// <summary>The fee for one day.</summary>
/// <param name="Date">Local date.</param>
/// <param name="Fee">Fee in SEK, after the daily cap.</param>
/// <param name="CapApplied">True if the daily cap lowered the fee.</param>
/// <param name="Charges">The charges for the day. Empty if the day is free.</param>
/// <param name="FreeReason">Why the day is free, or null.</param>
public sealed record DailyFee(
    DateOnly Date,
    int Fee,
    bool CapApplied,
    IReadOnlyList<Charge> Charges,
    TollFreeReason? FreeReason);
