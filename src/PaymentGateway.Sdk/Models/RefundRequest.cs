namespace PaymentGateway.Sdk.Models
{
    /// <summary>
    /// Request payload for refunding a transaction.
    /// </summary>
    public class RefundRequest
    {
        /// <summary>Order identifier of the transaction to refund.</summary>
        public string OrderId { get; set; } = string.Empty;

        /// <summary>Refund amount in the smallest currency unit. Must not exceed the original transaction amount.</summary>
        public long RefundAmount { get; set; }

        /// <summary>Reason for the refund (optional, shown to the customer).</summary>
        public string? Reason { get; set; }
    }
}
