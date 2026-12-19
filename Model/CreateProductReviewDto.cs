using System.ComponentModel.DataAnnotations;

namespace PersonalApp.Model
{

    namespace PersonalApp.DTO.ProductReviews
    {
        public class CreateProductReviewDto
        {
            [Required]
            public int ProductId { get; set; }

            [Required]
            public int OrderItemId { get; set; }

            [Range(1, 5)]
            public int Rating { get; set; }

            [MaxLength(200)]
            public string? ReviewTitle { get; set; }

            [MaxLength(3000)]
            public string? ReviewText { get; set; }

            public List<IFormFile>? Images { get; set; }
        }
    }
}
