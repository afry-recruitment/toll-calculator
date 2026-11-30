using Tolling.Rules;
using Tolling.Vehicles;

namespace Tolling;

public class TollCalculator
{
    private const decimal MaxDailyFee = 60m;
    private static readonly TimeSpan _oneHour = TimeSpan.FromHours(1);

    /// <summary>
    /// Calculates the total toll fee for one vehicle for one day.
    /// </summary>
    /// <param name="vehicle">The vehicle that passed.</param>
    /// <param name="day">The day the passes were made.</param>
    /// <param name="passes">The time of each pass on that day.</param>
    /// <returns>The total toll fee for that day.</returns>
    public decimal GetTollFee(IVehicle vehicle, DateOnly day, IEnumerable<TimeOnly> passes)
    {
        ArgumentNullException.ThrowIfNull(vehicle);
        ArgumentNullException.ThrowIfNull(passes);

        if (vehicle.VehicleType == VehicleType.Unknown)
        {
            throw new ArgumentException("The vehicle type must be set.", nameof(vehicle));
        }

        if (TollFreeVehicles.IsTollFree(vehicle.VehicleType) || TollFreeDates.IsTollFree(day))
        {
            return 0m;
        }

        decimal totalFee = GroupPassesWithinAnHour(passes)
            .Sum(passes => passes.Max(TollRates.GetFee));

        return Math.Min(totalFee, MaxDailyFee);
    }

    private static IEnumerable<List<TimeOnly>> GroupPassesWithinAnHour(IEnumerable<TimeOnly> passes)
    {
        List<TimeOnly> passesWithinHour = [];

        foreach (TimeOnly pass in passes.Order())
        {
            if (passesWithinHour is [TimeOnly firstPass, ..] && pass - firstPass >= _oneHour)
            {
                yield return passesWithinHour;
                passesWithinHour = [];
            }

            passesWithinHour.Add(pass);
        }

        if (passesWithinHour.Count > 0)
        {
            yield return passesWithinHour;
        }
    }
}
