using Microsoft.EntityFrameworkCore;
using PersonalApp.Model;

namespace PersonalApp.DAL
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(
            DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        // USERS
        public DbSet<User> Users { get; set; }

        // PERSONS
        public DbSet<Persons> Persons { get; set; }

        // PRODUCTS
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<ProductType> ProductTypes { get; set; }

        // CART
        public DbSet<Cart> Carts { get; set; }

        // ORDERS
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }

        // CUSTOMER ADDRESS
        public DbSet<CustomerAddress> CustomerAddress { get; set; }

        // DELIVERY AGENTS
        public DbSet<DeliveryAgent> DeliveryAgent { get; set; }
        public DbSet<AgentOrder> AgentOrder { get; set; }

        // RETURNS
        public DbSet<ReturnRequest> ReturnRequests { get; set; }
        public DbSet<ReturnProof> ReturnProofs { get; set; }

        // REVIEWS
        public DbSet<ProductReview> ProductReviews { get; set; }

        public DbSet<ProductReviewImage> ProductReviewImages
        {
            get;
            set;
        }

        public DbSet<SellerReviewReply> SellerReviewReplies
        {
            get;
            set;
        }
        public DbSet<ReturnOrder> ReturnOrders { get; set; }

        public DbSet<ReturnOrderItem> ReturnOrderItems { get; set; }
        public DbSet<OutOfStockAttempt> OutOfStockAttempts
        { get; set; }
        public DbSet<OtpVerification> OtpVerifications
        {
            get;
            set;
        }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // USERS
            modelBuilder.Entity<User>()
                .ToTable("Users", "public");

            // PERSONS
            modelBuilder.Entity<Persons>()
                .ToTable("Persons", "public");

            modelBuilder.Entity<Persons>()
                .Property(x => x.Id)
                .HasColumnName("ID");

            modelBuilder.Entity<Persons>()
                .HasKey(x => x.Id);

            // PRODUCTS
            modelBuilder.Entity<Product>()
                .ToTable("Products", "public");

            modelBuilder.Entity<ProductImage>()
                .ToTable("ProductImages", "public");

            modelBuilder.Entity<ProductType>()
                .ToTable("ProductTypes", "public");

            // CART
            modelBuilder.Entity<Cart>()
                .ToTable("Carts", "public");

            // ORDERS
            modelBuilder.Entity<Order>()
                .ToTable("Orders", "public");

            modelBuilder.Entity<OrderItem>()
                .ToTable("OrderItems", "public");

            // CUSTOMER ADDRESS
            modelBuilder.Entity<CustomerAddress>()
                .ToTable("CustomerAddress", "public");

            // DELIVERY AGENTS
            modelBuilder.Entity<DeliveryAgent>()
                .ToTable("DeliveryAgent", "public");

            modelBuilder.Entity<DeliveryAgent>()
                .Property(x => x.UserId)
                .ValueGeneratedNever();

            modelBuilder.Entity<AgentOrder>()
                .ToTable("AgentOrder", "public");

            modelBuilder.Entity<AgentOrder>()
                .HasKey(x => x.AgentOrderId);

            // RETURNS
            modelBuilder.Entity<ReturnRequest>()
                .ToTable("ReturnRequest", "public");

            modelBuilder.Entity<ReturnRequest>()
                .HasKey(x => x.ReturnRequestId);

            modelBuilder.Entity<ReturnProof>()
                .ToTable("ReturnProof", "public");

            modelBuilder.Entity<ReturnProof>()
                .HasKey(x => x.ReturnProofId);

            // PRODUCT REVIEWS
            modelBuilder.Entity<ProductReview>()
                .ToTable("ProductReviews", "public");

            modelBuilder.Entity<ProductReviewImage>()
                .ToTable("ProductReviewImages", "public");

            modelBuilder.Entity<SellerReviewReply>()
                .ToTable("SellerReviewReplies", "public");
            modelBuilder.Entity<ReturnOrder>()
    .ToTable("ReturnOrders");
            modelBuilder.Entity<OtpVerification>()
    .ToTable("OtpVerifications", "public");

            modelBuilder.Entity<ReturnOrderItem>()
                .ToTable("ReturnOrderItems");
            modelBuilder.Entity<ReturnOrder>()
    .HasMany(x => x.Items)
    .WithOne(x => x.ReturnOrder)
    .HasForeignKey(x => x.ReturnOrderId)
    .OnDelete(DeleteBehavior.Cascade);
        }
    }
}