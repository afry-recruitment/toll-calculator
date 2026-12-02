namespace TollFeeCalculator
{
    public class Foreign : IVehicle
    {
        public bool IsTollFree => true;
        public string GetVehicleType()
        {
            return "Foreign";
        }
    }
}
