namespace PersonalApp.Model
{
    public class OtpVerification
    {
        public long Id { get; set; }

        public string MobileNumber { get; set; }
            = string.Empty;

        public string Role { get; set; }
            = string.Empty;

        public string OtpHash { get; set; }
            = string.Empty;

        public DateTime ExpiryTime { get; set; }

        public int Attempts { get; set; }

        public bool IsVerified { get; set; }

        public DateTime CreatedDate { get; set; }
        public string? OtpCode { get; set; }

    }
}