namespace PersonalApp.Model
{
    public class AgentOrder
    {
        public int AgentOrderId { get; set; }

        public int OrderId { get; set; }

        public int AgentId { get; set; }

        public DateTime? AssignedDate { get; set; }

        public DateTime? PickupDate { get; set; }

        public DateTime? OutForDeliveryDate { get; set; }

        public DateTime? DeliveredDate { get; set; }

        public string Status { get; set; } = string.Empty;
    }
}