namespace PersonalApp.Model
{
    public class ProductCreateDto
    {
        public string ProductName { get; set; }

        public string Description { get; set; }

        public decimal MRP { get; set; }

        public decimal SellerPrice { get; set; }

        public int Quantity { get; set; }

        public int SellerId { get; set; }

        public int ProductTypeId { get; set; }

        public List<IFormFile> Images { get; set; }
    }

}
