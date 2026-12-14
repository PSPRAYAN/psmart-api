namespace PersonalApp.Model
{
    public class Product
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; }

        public string Description { get; set; }

        public decimal Price { get; set; }

        public int Quantity { get; set; }

        public decimal OfferPercentage { get; set; }

        public int SellerId { get; set; }

        public string Status { get; set; }
        public int ProductTypeId { get; set; }
        public ICollection<ProductImage> ProductImages { get; set; }
       = new List<ProductImage>();
        public ICollection<Cart> Carts
        {
            get;
            set;
        }
        public DateTime CreatedDate { get; set; }
    }
}
