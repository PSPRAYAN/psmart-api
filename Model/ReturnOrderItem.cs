
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PersonalApp.Model
{
    public class ReturnOrderItem
    {
        [Key]
        public int ReturnOrderItemId { get; set; }

        public int ReturnOrderId { get; set; }

        public int OrderItemId { get; set; }

        public int ProductId { get; set; }

        public int ReturnQuantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal ReturnAmount { get; set; }

        [JsonIgnore]
        public ReturnOrder? ReturnOrder { get; set; }
    }
}
