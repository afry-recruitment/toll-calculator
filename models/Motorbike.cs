namespace TollFeeCalculator
{
    public class Motorbike : IVehicle
    {
        public bool IsTollFree => true;
        public string GetVehicleType()
        {
            return "Motorbike";
        }
    }
}
