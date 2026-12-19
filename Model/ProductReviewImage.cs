
using System.ComponentModel.DataAnnotations;

namespace PersonalApp.Model
{
    public class ProductReviewImage
    {
        [Key]
        public int ReviewImageId { get; set; }

        public int ReviewId { get; set; }

        // Store the image URL/path, not the image binary.
        public string ImageUrl { get; set; } = string.Empty;

        public int DisplayOrder { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public ProductReview Review { get; set; } = null!;
    }
}
