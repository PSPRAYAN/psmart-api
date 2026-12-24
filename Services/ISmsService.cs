namespace PersonalApp.Services
{
    public interface ISmsService
    {
        Task<bool> SendOtpAsync(
            string mobileNumber,
            string otp);

        Task<bool> SendOrderSmsAsync(
            string mobileNumber,
            int orderId,
            string status,
            decimal? amount = null,
            string customerName = "Customer") => Task.FromResult(false);
    }

}