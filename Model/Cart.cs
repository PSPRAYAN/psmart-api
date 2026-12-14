namespace PersonalApp.Model
{
    public class Cart
    {
        public int CartId { get; set; }

        public int CustomerId { get; set; }

        public int ProductId { get; set; }

        public int Quantity { get; set; }

        public DateTime CreatedDate
        {
            get;
            set;
        }
        public Product Product { get; set; }
    }
}