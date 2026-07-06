namespace PaymentGateway.Sdk.Configuration
{
    /// <summary>
    /// Configuration options for the Midtrans payment gateway.
    /// </summary>
    public class MidtransOptions
    {
        /// <summary>Configuration section name used when binding from appsettings.json.</summary>
        public const string SectionName = "Midtrans";

        /// <summary>Midtrans server key (used for API authentication and webhook verification).</summary>
        public string ServerKey { get; set; } = string.Empty;

        /// <summary>Midtrans client key (used for front-end tokenisation).</summary>
        public string ClientKey { get; set; } = string.Empty;

        /// <summary>
        /// When <c>true</c> the production API base URL is used;
        /// otherwise the sandbox URL is used.
        /// </summary>
        public bool IsProduction { get; set; }

        /// <summary>
        /// Returns the appropriate base URL based on <see cref="IsProduction"/>.
        /// </summary>
        public string BaseUrl => IsProduction
            ? "https://api.midtrans.com/v2/"
            : "https://api.sandbox.midtrans.com/v2/";
    }
}
