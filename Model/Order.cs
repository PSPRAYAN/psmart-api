namespace PersonalApp.Model
{
    public class Order
    {
        public int OrderId { get; set; }

        public int CustomerId { get; set; }

        public DateTime OrderDate { get; set; }

        public DateTime? DeliveredDate { get; set; }

        public decimal TotalAmount { get; set; }

        public string? DeliveryAddress { get; set; }

        public string? Status { get; set; }
        public string OrderStatus { get; set; }
        public DateTime? ExpectedDeliveryDate { get; set; }

    }
}