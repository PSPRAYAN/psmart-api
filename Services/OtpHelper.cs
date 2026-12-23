using System.Security.Cryptography;
using System.Text;

namespace PersonalApp.Services
{
    public static class OtpHelper
    {
        public static string GenerateOtp()
        {
            return RandomNumberGenerator
                .GetInt32(1000, 10000)
                .ToString();
        }

        public static string GenerateHash(
            string otp,
            string mobile,
            string role,
            string secret)
        {
            string data = $"{mobile}:{role}:{otp}";

            using var hmac = new HMACSHA256(
                Encoding.UTF8.GetBytes(secret));

            byte[] hash = hmac.ComputeHash(
                Encoding.UTF8.GetBytes(data));

            return Convert.ToHexString(hash);
        }
    }
}