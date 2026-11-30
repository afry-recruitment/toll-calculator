using System.Collections.Frozen;
using Tolling.Vehicles;

namespace Tolling.Rules;

internal static class TollFreeVehicles
{
    private static readonly FrozenSet<VehicleType> _vehicleTypes =
    [
        VehicleType.Motorbike,
        VehicleType.Tractor,
        VehicleType.Emergency,
        VehicleType.Diplomat,
        VehicleType.Foreign,
        VehicleType.Military
    ];

    public static bool IsTollFree(VehicleType vehicleType) => _vehicleTypes.Contains(vehicleType);
}
