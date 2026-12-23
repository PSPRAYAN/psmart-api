namespace PersonalApp.Model
{
    using System.ComponentModel.DataAnnotations;

    namespace PersonalApp.DTOs
    {
        public class VerifyOtpRequest
        {
            [Required]
            public string MobileNumber { get; set; } = string.Empty;

            [Required]
            public string Otp { get; set; } = string.Empty;
        }
    }
}
