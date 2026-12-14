namespace PersonalApp.Model
{
    public class PlaceOrderDto
    {
        public int CustomerId { get; set; }

        public string DeliveryAddress { get; set; } = "";
    }
}