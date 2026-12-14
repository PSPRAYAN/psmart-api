using System.ComponentModel.DataAnnotations;

namespace PersonalApp.Model
{
    public class CustomerAddress
    {
        [Key]
        public int AddressId { get; set; }

        public int CustomerId { get; set; }

        public string FullName { get; set; }

        public string MobileNumber { get; set; }

        public string HouseNo { get; set; }

        public string Area { get; set; }

        public string Landmark { get; set; }

        public string City { get; set; }

        public string State { get; set; }

        public string Pincode { get; set; }

        public bool IsDefault { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}