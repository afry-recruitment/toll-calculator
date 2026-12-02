namespace TollFeeCalculator
{
    public class Military : IVehicle
    {
        public bool IsTollFree => true;
        public string GetVehicleType()
        {
            return "Military";
        }
    }
}
