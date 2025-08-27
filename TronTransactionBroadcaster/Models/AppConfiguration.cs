using Newtonsoft.Json;

namespace TronTransactionBroadcaster.Models
{
    /// <summary>
    /// Application configuration settings
    /// </summary>
    public class AppConfiguration
    {
        [JsonProperty("TronGrid")]
        public TronGridConfig TronGrid { get; set; } = new();

        [JsonProperty("Application")]
        public ApplicationConfig Application { get; set; } = new();
    }

    /// <summary>
    /// TronGrid API configuration
    /// </summary>
    public class TronGridConfig
    {
        [JsonProperty("ApiKey")]
        public string ApiKey { get; set; } = string.Empty;

        [JsonProperty("BaseUrl")]
        public string BaseUrl { get; set; } = "https://api.trongrid.io";

        [JsonProperty("UseAuthentication")]
        public bool UseAuthentication { get; set; } = false;
    }

    /// <summary>
    /// General application configuration
    /// </summary>
    public class ApplicationConfig
    {
        [JsonProperty("RequestTimeoutSeconds")]
        public int RequestTimeoutSeconds { get; set; } = 30;

        [JsonProperty("UserAgent")]
        public string UserAgent { get; set; } = "TronTransactionBroadcaster/1.0";
    }
}
