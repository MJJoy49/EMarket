namespace EMarket.BLL.Common
{
    // SMTP settings from appsettings
    public class EmailSettings
    {
        public string Host { get; set; } = "";
        public int Port { get; set; } = 587;
        public bool UseStartTls { get; set; } = true;
        public string UserName { get; set; } = "";
        public string Password { get; set; } = "";
        public string FromEmail { get; set; } = "";
        public string FromName { get; set; } = "EMarket";
    }

    // Web site address (used in email links)
    public class AppSettings
    {
        public string WebBaseUrl { get; set; } = "";
    }
}
