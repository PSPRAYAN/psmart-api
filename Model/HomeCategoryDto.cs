namespace PersonalApp.Model
{
    public class HomeCategoryDto
    {
        public int ProductTypeId { get; set; }

        public string TypeName { get; set; } = "";

        public int DisplayOrder { get; set; }

        public List<Product> Products { get; set; }
            = new();
    }
}
