using Microsoft.EntityFrameworkCore;
using PersonalApp.Model;

namespace PersonalApp.DAL
{
    public class AppDbContext:DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<Persons> Persons { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<ProductType> ProductTypes { get; set; }
        public DbSet<Cart> Carts
        {
            get;
            set;
        }
        public DbSet<Order> Orders { get; set; }

        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<CustomerAddress> CustomerAddress { get; set; }
        public DbSet<DeliveryAgent> DeliveryAgent{ get; set; }

        public DbSet<AgentOrder> AgentOrder { get; set; }

        public DbSet<ReturnRequest> ReturnRequests { get; set; }

        public DbSet<ReturnProof> ReturnProofs { get; set; }

        public DbSet<ProductReview> ProductReviews { get; set; }
        public DbSet<ProductReviewImage> ProductReviewImages { get; set; }
        public DbSet<SellerReviewReply> SellerReviewReplies { get; set; }

    }
}
