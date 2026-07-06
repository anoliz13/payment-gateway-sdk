using System.Collections.Generic;

namespace PaymentGateway.Sdk.Models
{
    /// <summary>
    /// Request payload for creating a payment transaction.
    /// </summary>
    public class TransactionRequest
    {
        /// <summary>Unique order identifier assigned by the merchant.</summary>
        public string OrderId { get; set; } = string.Empty;

        /// <summary>Total transaction amount in the smallest currency unit (e.g., IDR 10000 = Rp 10.000).</summary>
        public long GrossAmount { get; set; }

        /// <summary>Customer billing and contact information.</summary>
        public CustomerDetails? CustomerDetails { get; set; }

        /// <summary>Desired payment method.</summary>
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.BankTransfer;

        /// <summary>Line items included in this transaction.</summary>
        public List<Item>? Items { get; set; }

        /// <summary>Expiry duration for the payment in minutes. Defaults to 1440 (24 hours).</summary>
        public int ExpiryDuration { get; set; } = 1440;
    }
}
