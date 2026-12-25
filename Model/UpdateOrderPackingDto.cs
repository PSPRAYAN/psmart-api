namespace PersonalApp.Model
{
    public class UpdateOrderPackingDto
    {
        public string OrderStatus { get; set; } = "Processing";
        public DateTime ExpectedDeliveryDate { get; set; }
    }
}
