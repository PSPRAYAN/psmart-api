using Microsoft.Extensions.Options;
using PersonalApp.Model;
using System.Text.Json;

namespace PersonalApp.Services
{
    public class TwoFactorSmsService : ISmsService
    {
        private readonly HttpClient _httpClient;
        private readonly TwoFactorSettings _settings;

        public TwoFactorSmsService(
            HttpClient httpClient,
            IOptions<TwoFactorSettings> options)
        {
            _httpClient = httpClient;
            _settings = options.Value;
        }

        public async Task<bool> SendOtpAsync(
            string mobileNumber,
            string otp)
        {
            if (string.IsNullOrWhiteSpace(_settings.ApiKey) ||
                string.IsNullOrWhiteSpace(_settings.TemplateName))
            {
                return false;
            }

            if (mobileNumber.Length != 10 ||
                !mobileNumber.All(char.IsDigit))
            {
                return false;
            }

            string url =
                $"{_settings.BaseUrl}/" +
                $"{Uri.EscapeDataString(_settings.ApiKey)}/SMS/" +
                $"{Uri.EscapeDataString(mobileNumber)}/" +
                $"{Uri.EscapeDataString(otp)}/" +
                $"{Uri.EscapeDataString(_settings.TemplateName)}";

            try
            {
                using var response =
                    await _httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                    return false;

                string result =
                    await response.Content.ReadAsStringAsync();

                using var json =
                    JsonDocument.Parse(result);

                return json.RootElement.TryGetProperty(
                    "Status", out var status) &&
                    string.Equals(
                        status.GetString(),
                        "Success",
                        StringComparison.OrdinalIgnoreCase);
            }
            catch (HttpRequestException)
            {
                return false;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}