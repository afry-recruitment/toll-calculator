namespace TollFeeCalculator;

/// <summary>The type of vehicle. Which types are toll-free is set in configuration.</summary>
public enum VehicleType
{
    // Starts at 1 so a missing value is invalid instead of meaning Car.
    /// <summary>A car that pays the normal fee.</summary>
    Car = 1,

    /// <summary>A motorbike.</summary>
    Motorbike = 2,

    /// <summary>A tractor.</summary>
    Tractor = 3,

    /// <summary>An emergency vehicle, such as an ambulance or fire engine.</summary>
    Emergency = 4,

    /// <summary>A diplomatic vehicle.</summary>
    Diplomat = 5,

    /// <summary>A foreign-registered vehicle.</summary>
    Foreign = 6,

    /// <summary>A military vehicle.</summary>
    Military = 7,
}
