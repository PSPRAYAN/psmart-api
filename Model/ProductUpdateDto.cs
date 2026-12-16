namespace PersonalApp.Model
{
    public class ProductUpdateDto
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; }

        public string Description { get; set; }

        public decimal MRP { get; set; }

        public decimal SellerPrice { get; set; }


        public int Quantity { get; set; }

        public string? ExistingImages { get; set; }
        public int ProductTypeId { get; set; }
        public List<IFormFile>? Images { get; set; }
    }
}
