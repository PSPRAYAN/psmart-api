
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PersonalApp.Model
{
    public class SellerReviewReply
    {
        [Key]
        public int ReplyId { get; set; }

        public int ReviewId { get; set; }

        public int SellerId { get; set; }

        [Required]
        [MaxLength(2000)]
        public string ReplyText { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedDate { get; set; }

        [ForeignKey(nameof(ReviewId))]
        public ProductReview Review { get; set; } = null!;
    }
}
