
namespace PersonalApp.Model
{
    public class SellerReviewReply
    {
        public int ReplyId { get; set; }

        public int ReviewId { get; set; }

        // SellerId matches Product.SellerId.
        // Its FK target needs confirmation from your seller model.
        public int SellerId { get; set; }

        public string ReplyText { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedDate { get; set; }

        public ProductReview Review { get; set; } = null!;
    }
}
