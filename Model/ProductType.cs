namespace PersonalApp.Model
{
    public class ProductType
    {
        public int ProductTypeId { get; set; }
        public string TypeName { get; set; }= string.Empty;
        public bool Status { get; set; }
        public int DisplayOrder { get; set; }

        // NEW FIELD
        public int? ParentProductTypeId { get; set; }
        public string? ImageUrl { get; set; }
    }
}
