namespace PaymentGateway.Sdk.Configuration
{
    /// <summary>
    /// Configuration options for the Xendit payment gateway.
    /// </summary>
    public class XenditOptions
    {
        /// <summary>Configuration section name used when binding from appsettings.json.</summary>
        public const string SectionName = "Xendit";

        /// <summary>Xendit secret API key.</summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// When <c>true</c> the production API base URL is used;
        /// otherwise the sandbox URL is used.
        /// </summary>
        public bool IsProduction { get; set; }

        /// <summary>
        /// Callback verification token sent in Xendit webhook headers.
        /// </summary>
        public string? CallbackToken { get; set; }

        /// <summary>
        /// Returns the appropriate base URL based on <see cref="IsProduction"/>.
        /// </summary>
        public string BaseUrl => IsProduction
            ? "https://api.xendit.co/v2/"
            : "https://api.xendit.co/v2/";
    }
}
