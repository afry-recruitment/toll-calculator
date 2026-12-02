namespace TollFeeCalculator
{
    public class Diplomat : IVehicle
    {
        public bool IsTollFree => true;
        public string GetVehicleType()
        {
            return "Diplomat";
        }
    }
}
