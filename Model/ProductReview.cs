
namespace PersonalApp.Model
{
    public class ProductReview
    {
        public int ReviewId { get; set; }

        public int ProductId { get; set; }
        public int OrderItemId { get; set; }

        // These IDs match the existing project fields.
        // Their User/Persons FK mappings need confirmation.
        public int CustomerId { get; set; }

        public int Rating { get; set; }

        public string? ReviewTitle { get; set; }
        public string? ReviewText { get; set; }

        // Pending, Approved, Rejected
        public string Status { get; set; } = "Pending";

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedDate { get; set; }

        public Product Product { get; set; } = null!;
        public OrderItem OrderItem { get; set; } = null!;

        public ICollection<ProductReviewImage> Images { get; set; }
            = new List<ProductReviewImage>();

        public SellerReviewReply? SellerReply { get; set; }
    }
}
