namespace TollFeeCalculator
{
    public class Emergency : IVehicle
    {
        public bool IsTollFree => true;
        public string GetVehicleType()
        {
            return "Emergency";
        }
    }
}
