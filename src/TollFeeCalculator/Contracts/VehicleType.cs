namespace TollFeeCalculator;

/// <summary>The type of vehicle. Which types are toll-free is set in configuration.</summary>
public enum VehicleType
{
    // Starts at 1 so a missing value is invalid instead of meaning Car.
    Car = 1,
    Motorbike = 2,
    Tractor = 3,
    Emergency = 4,
    Diplomat = 5,
    Foreign = 6,
    Military = 7,
}
