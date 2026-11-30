namespace TollFeeCalculator;

internal static class FeeSchedule
{
    // Each period starts at From and lasts until the next period starts. Must stay sorted.
    public static readonly (TimeOnly From, int Fee)[] Periods =
    [
        (new TimeOnly(0, 0), 0),
        (new TimeOnly(6, 0), 8),
        (new TimeOnly(6, 30), 13),
        (new TimeOnly(7, 0), 18),
        (new TimeOnly(8, 0), 13),
        (new TimeOnly(8, 30), 8),
        (new TimeOnly(15, 0), 13),
        (new TimeOnly(15, 30), 18),
        (new TimeOnly(17, 0), 13),
        (new TimeOnly(18, 0), 8),
        (new TimeOnly(18, 30), 0),
    ];
}
