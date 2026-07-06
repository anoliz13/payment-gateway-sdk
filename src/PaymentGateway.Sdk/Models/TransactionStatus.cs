namespace PaymentGateway.Sdk.Models
{
    /// <summary>
    /// Normalised transaction status across all supported gateways.
    /// </summary>
    public enum TransactionStatus
    {
        /// <summary>Transaction is pending and awaiting payment.</summary>
        Pending,
        /// <summary>Transaction has been completed successfully.</summary>
        Settled,
        /// <summary>Transaction has failed.</summary>
        Failed,
        /// <summary>Transaction has been cancelled by the user or merchant.</summary>
        Cancelled,
        /// <summary>Transaction was refunded.</summary>
        Refunded,
        /// <summary>Transaction is currently being processed.</summary>
        Processing,
        /// <summary>Transaction status is unknown or cannot be determined.</summary>
        Unknown
    }
}
