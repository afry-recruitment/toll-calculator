namespace TollFeeCalculator
{
    public class Car : IVehicle
    {
        public bool IsTollFree => false;

        public string GetVehicleType()
        {
            return "Car";
        }
    }
}