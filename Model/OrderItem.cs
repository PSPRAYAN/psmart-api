namespace PersonalApp.Model
{
    public class OrderItem
    {
        public int OrderItemId { get; set; }

        public int OrderId { get; set; }

        public int ProductId { get; set; }

        public int Quantity { get; set; }

        public decimal Price { get; set; }
        public decimal MRP { get; set; }

        public decimal SellingPrice { get; set; }

        public decimal DiscountPercentage { get; set; }

        public ProductReview? ProductReview { get; set; }
        public string? SourcePlatform { get; set; }
        public string? SourceProductId { get; set; }
        public string? SourceUrl { get; set; }

    }
}