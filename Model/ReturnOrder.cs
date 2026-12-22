
using System.ComponentModel.DataAnnotations;

namespace PersonalApp.Model
{
    public class ReturnOrder
    {
        [Key]
        public int ReturnOrderId { get; set; }

        public int OrderId { get; set; }

        public int CustomerId { get; set; }

        public string ReturnType { get; set; } = "Items";

        public string ReturnReason { get; set; } = "";

        public string? AdditionalComments { get; set; }

        public string ReturnStatus { get; set; } = "Requested";

        public string RefundStatus { get; set; } = "Pending";

        public decimal RefundAmount { get; set; }

        public DateTime RequestedDate { get; set; } = DateTime.UtcNow;

        public DateTime? ApprovedDate { get; set; }

        public DateTime? RejectedDate { get; set; }

        public DateTime? RefundCompletedDate { get; set; }

        public string? AdminRemarks { get; set; }

        public List<ReturnOrderItem> Items { get; set; }
            = new();
    }
}
