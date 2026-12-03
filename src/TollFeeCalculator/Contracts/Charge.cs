namespace TollFeeCalculator;

/// <summary>Passes charged once, at the highest fee among them.</summary>
/// <param name="WindowStart">The pass that started the window, in local time.</param>
/// <param name="Passes">The passes, as sent by the caller.</param>
/// <param name="Fee">Fee in SEK.</param>
public sealed record Charge(
    DateTimeOffset WindowStart,
    IReadOnlyList<DateTimeOffset> Passes,
    int Fee);
