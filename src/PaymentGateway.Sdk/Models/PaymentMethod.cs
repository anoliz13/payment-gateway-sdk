namespace PaymentGateway.Sdk.Models
{
    /// <summary>
    /// Supported payment methods across Midtrans and Xendit.
    /// </summary>
    public enum PaymentMethod
    {
        /// <summary>Bank transfer via any supported bank.</summary>
        BankTransfer,
        /// <summary>Credit or debit card.</summary>
        CreditCard,
        /// <summary>GoPay e-wallet.</summary>
        GoPay,
        /// <summary>OVO e-wallet.</summary>
        OVO,
        /// <summary>DANA e-wallet.</summary>
        DANA,
        /// <summary>LinkAja e-wallet.</summary>
        LinkAja,
        /// <summary>Convenience store payment (e.g. Indomaret, Alfamart).</summary>
        ConvenienceStore,
        /// <summary>QRIS payment.</summary>
        QRIS,
        /// <summary>Akulaku paylater.</summary>
        Akulaku,
        /// <summary>Kredivo paylater.</summary>
        Kredivo
    }
}
