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
    }
}