
namespace PersonalApp.Model
{
    public class ReturnOrderRequestDto
    {
        public int CustomerId { get; set; }

        public int OrderId { get; set; }

        // Order or Items
        public string ReturnType { get; set; } = "Items";

        public string ReturnReason { get; set; } = "";

        public string? AdditionalComments { get; set; }

        public List<ReturnOrderRequestItemDto> Items { get; set; }
            = new();
    }

    public class ReturnOrderRequestItemDto
    {
        public int OrderItemId { get; set; }

        public int ReturnQuantity { get; set; }
    }

    public class AdminReturnUpdateDto
    {
        public string? AdminRemarks { get; set; }
    }

    public class AdminRefundUpdateDto
    {
        public string RefundStatus { get; set; } = "";

        public string? AdminRemarks { get; set; }
    }
}
