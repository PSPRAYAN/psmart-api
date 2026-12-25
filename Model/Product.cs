namespace PersonalApp.Model
{
    public class Product
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; }

        public string Description { get; set; }

        public decimal MRP { get; set; }

        public decimal SellerPrice { get; set; }

        public decimal ProfitPercentage { get; set; }

        public decimal SellingPrice { get; set; }

        public decimal DiscountPercentage { get; set; }

        public int Quantity { get; set; }

        public int SellerId { get; set; }

        public string Status { get; set; }

        public int ProductTypeId { get; set; }

        public DateTime CreatedDate { get; set; }
        public string? SourcePlatform { get; set; }
        public string? SourceProductId { get; set; }
        public string? SourceUrl { get; set; }
        public DateTime? LastVerifiedDate { get; set; }


        public ICollection<ProductImage> ProductImages
        {
            get;
            set;
        }
        = new List<ProductImage>();
        public ICollection<ProductReview> Reviews { get; set; }
   = new List<ProductReview>();
    }

   
}
