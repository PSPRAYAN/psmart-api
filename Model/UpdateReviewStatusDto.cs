using System.ComponentModel.DataAnnotations;

namespace PersonalApp.Model
{
    public class UpdateReviewStatusDto
    {
        [Required]
        public string Status { get; set; } = string.Empty;
    }
}
