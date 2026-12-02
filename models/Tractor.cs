namespace TollFeeCalculator
{
    public class Tractor : IVehicle
    {
        public bool IsTollFree => true;
        public string GetVehicleType()
        {
            return "Tractor";
        }
    }
}
