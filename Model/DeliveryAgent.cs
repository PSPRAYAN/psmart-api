using System.ComponentModel.DataAnnotations;

namespace PersonalApp.Model
{
    public class DeliveryAgent
    {
        [Key]
        public int AgentId { get; set; }

        public int UserId { get; set; }

        public string? Area { get; set; }

        public string? VehicleNumber { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}