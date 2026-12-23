namespace PersonalApp.Services
{
    public interface ISmsService
    {
        Task<bool> SendOtpAsync(
            string mobileNumber,
            string otp);
    }
}