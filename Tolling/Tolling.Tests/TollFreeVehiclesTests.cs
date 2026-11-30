using Tolling.Rules;
using Tolling.Vehicles;

namespace Tolling.Tests;

public class TollFreeVehiclesTests
{
    [Theory]
    [InlineData(VehicleType.Motorbike)]
    [InlineData(VehicleType.Tractor)]
    [InlineData(VehicleType.Emergency)]
    [InlineData(VehicleType.Diplomat)]
    [InlineData(VehicleType.Foreign)]
    [InlineData(VehicleType.Military)]
    public void ListedVehicleType_IsTollFree(VehicleType vehicleType)
    {
        Assert.True(TollFreeVehicles.IsTollFree(vehicleType));
    }

    [Fact]
    public void Car_IsNotTollFree()
    {
        Assert.False(TollFreeVehicles.IsTollFree(VehicleType.Car));
    }
}
