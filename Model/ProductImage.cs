using System.ComponentModel.DataAnnotations;

namespace PersonalApp.Model
{
    public class ProductImage
    {
        [Key]
        public int ImageId { get; set; }

        public int ProductId { get; set; }

        public string ImageUrl { get; set; }

        public int DisplayOrder { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    }

}
