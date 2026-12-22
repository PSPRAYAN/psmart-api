using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PersonalApp.Model
{
    [Table("out_of_stock_attempts", Schema = "public")]
    public class OutOfStockAttempt
    {
        [Key, Column("id")]
        public long Id { get; set; }
        [Column("customer_id")]
        public int CustomerId { get; set; }
        [Column("product_id")]
        public int ProductId { get; set; }
        [Column("product_name")]
        public string ProductName { get; set; } = "";
        [Column("requested_quantity")]
        public int RequestedQuantity { get; set; }
        [Column("available_quantity")]
        public int AvailableQuantity { get; set; }
        [Column("source")]
        public string Source { get; set; } = "Checkout";
        [Column("attempted_at")]
        public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;
    }
}
