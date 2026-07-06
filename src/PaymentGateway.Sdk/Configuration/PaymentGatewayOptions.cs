namespace PaymentGateway.Sdk.Configuration
{
    /// <summary>
    /// Top-level configuration options for the SDK.
    /// </summary>
    public class PaymentGatewayOptions
    {
        /// <summary>Configuration section name used when binding from appsettings.json.</summary>
        public const string SectionName = "PaymentGateway";

        /// <summary>The active payment provider to use at runtime.</summary>
        public PaymentProvider Provider { get; set; } = PaymentProvider.Midtrans;
    }

    /// <summary>
    /// Supported payment gateway providers.
    /// </summary>
    public enum PaymentProvider
    {
        /// <summary>Midtrans (formerly Veritrans).</summary>
        Midtrans,
        /// <summary>Xendit.</summary>
        Xendit
    }
}
