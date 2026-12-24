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

        public async Task<bool> SendOrderSmsAsync(
       string mobileNumber,
       int orderId,
       string status,
       decimal? amount = null,
       string customerName = "Customer")
        {
            if (!_settings.EnableOrderSms ||
                string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                return false;
            }

            string? normalized = NormalizeIndianMobile(mobileNumber);
            if (normalized == null)
            {
                return false;
            }

            string template = status.Contains("Placed", StringComparison.OrdinalIgnoreCase)
                ? _settings.OrderPlacedTemplate
                : _settings.OrderStatusTemplate;

            if (string.IsNullOrWhiteSpace(template))
            {
                return false;
            }

            string safeCustomerName = string.IsNullOrWhiteSpace(customerName)
                ? "Customer"
                : customerName.Trim();

            string amountText = amount.HasValue ? amount.Value.ToString("0.00") : "0.00";
            string senderId = string.IsNullOrWhiteSpace(_settings.SenderId)
                ? "PSORD"
                : _settings.SenderId.Trim();

            string baseUrl = string.IsNullOrWhiteSpace(_settings.BaseUrl)
                ? "https://2factor.in/API/V1"
                : _settings.BaseUrl.TrimEnd('/');

            string url =
                $"{baseUrl}/{Uri.EscapeDataString(_settings.ApiKey)}/ADDON_SERVICES/SEND/TSMS";

            var formFields = new Dictionary<string, string>
            {
                ["From"] = senderId,
                ["To"] = "91" + normalized,
                ["TemplateName"] = template,
                ["VAR1"] = safeCustomerName,
                ["VAR2"] = orderId.ToString(),
                ["VAR3"] = status,
                ["VAR4"] = amountText
            };

            try
            {
                using var content = new FormUrlEncodedContent(formFields);
                using var response = await _httpClient.PostAsync(url, content);

                if (!response.IsSuccessStatusCode)
                    return false;

                string result = await response.Content.ReadAsStringAsync();
                using var json = JsonDocument.Parse(result);

                return json.RootElement.TryGetProperty("Status", out var apiStatus) &&
                       string.Equals(
                           apiStatus.GetString(),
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


        private static string? NormalizeIndianMobile(string? mobile)
        {
            if (string.IsNullOrWhiteSpace(mobile)) return null;
            string digits = mobile.Trim().Replace(" ", "").Replace("-", "");
            if (digits.StartsWith("+91")) digits = digits[3..];
            else if (digits.StartsWith("91") && digits.Length == 12) digits = digits[2..];
            return (digits.Length == 10 && digits.All(char.IsDigit)) ? digits : null;
        }

    }
}