namespace PersonalApp.Model
{
    public class TwoFactorSettings
    {
        public string BaseUrl { get; set; }
            = "https://2factor.in/API/V1";

        public string ApiKey { get; set; }
            = string.Empty;

        public string TemplateName { get; set; }
            = "PSPrayan";
        public string SenderId { get; set; } = string.Empty;
        public string OrderPlacedTemplate { get; set; } = string.Empty;
        public string OrderStatusTemplate { get; set; } = string.Empty;
        public bool EnableOrderSms { get; set; } = false;
    }
}