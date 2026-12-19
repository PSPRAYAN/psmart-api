namespace PersonalApp.Model
{
    public class ProductReviewResponseDto
    {
        public int ReviewId { get; set; }

        public int ProductId { get; set; }

        public int OrderItemId { get; set; }

        public int CustomerId { get; set; }

        public int Rating { get; set; }

        public string? ReviewTitle { get; set; }

        public string? ReviewText { get; set; }

        public string Status { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; }

        public List<string> Images { get; set; } = new();

        public string? SellerReply { get; set; }
    }
}
