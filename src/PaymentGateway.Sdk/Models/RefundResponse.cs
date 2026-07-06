namespace PaymentGateway.Sdk.Models
{
    /// <summary>
    /// Response returned after processing a refund.
    /// </summary>
    public class RefundResponse
    {
        /// <summary>Refund identifier assigned by the gateway.</summary>
        public string RefundId { get; set; } = string.Empty;

        /// <summary>Order identifier of the refunded transaction.</summary>
        public string OrderId { get; set; } = string.Empty;

        /// <summary>Amount that was refunded.</summary>
        public long RefundAmount { get; set; }

        /// <summary>Current status of the refund.</summary>
        public TransactionStatus Status { get; set; }

        /// <summary>The raw JSON payload returned by the gateway.</summary>
        public string RawResponse { get; set; } = string.Empty;
    }
}
