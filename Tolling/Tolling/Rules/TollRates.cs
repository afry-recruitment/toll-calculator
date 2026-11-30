namespace Tolling.Rules;

internal static class TollRates
{
    private sealed record Rate(TimeOnly Start, TimeOnly End, decimal Fee);

    private static readonly Rate[] _rates =
    [
        new(new TimeOnly(6, 0),  new TimeOnly(6, 30), 8m),
        new(new TimeOnly(6, 30), new TimeOnly(7, 0),  13m),
        new(new TimeOnly(7, 0),  new TimeOnly(8, 0),  18m),
        new(new TimeOnly(8, 0),  new TimeOnly(8, 30), 13m),
        new(new TimeOnly(8, 30), new TimeOnly(15, 0), 8m),
        new(new TimeOnly(15, 0), new TimeOnly(15, 30), 13m),
        new(new TimeOnly(15, 30), new TimeOnly(17, 0), 18m),
        new(new TimeOnly(17, 0), new TimeOnly(18, 0), 13m),
        new(new TimeOnly(18, 0), new TimeOnly(18, 30), 8m),
    ];

    public static decimal GetFee(TimeOnly time)
    {
        foreach (Rate rate in _rates)
        {
            if (time >= rate.Start && time < rate.End)
            {
                return rate.Fee;
            }
        }

        return 0m;
    }
}
