using System.Collections.Generic;

namespace PaymentGateway.Sdk.Models
{
    /// <summary>
    /// Response returned after creating or querying a transaction.
    /// </summary>
    public class TransactionResponse
    {
        /// <summary>Gateway-assigned transaction identifier.</summary>
        public string TransactionId { get; set; } = string.Empty;

        /// <summary>Current status of the transaction.</summary>
        public TransactionStatus Status { get; set; }

        /// <summary>Redirect URL for the payer to complete payment (if applicable).</summary>
        public string? PaymentUrl { get; set; }

        /// <summary>The raw JSON payload returned by the gateway.</summary>
        public string RawResponse { get; set; } = string.Empty;

        /// <summary>Additional gateway-specific metadata.</summary>
        public Dictionary<string, string>? Metadata { get; set; }
    }
}
