using System.ComponentModel.DataAnnotations;

namespace PersonalApp.Model
{
    public class SellerReviewReplyDto
    {
        [Required]
        [MaxLength(2000)]
        public string ReplyText { get; set; } = string.Empty;
    }
}
