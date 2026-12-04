namespace TollFeeCalculator;

/// <summary>A vehicle and its passes. The passes can be in any order.</summary>
/// <param name="VehicleId">Your id for the vehicle. Returned in the result.</param>
/// <param name="VehicleType">Decides whether the vehicle is toll-free.</param>
/// <param name="Passes">When the vehicle passed a toll station.</param>
public sealed record VehicleTollRequest(
    string VehicleId,
    VehicleType VehicleType,
    IReadOnlyList<DateTimeOffset> Passes);
