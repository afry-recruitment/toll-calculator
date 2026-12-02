namespace TollFeeCalculator
{
    public interface IVehicle
    {
        bool IsTollFree { get; }
        string GetVehicleType();
    }
}