namespace PaymentGateway.Sdk.Models
{
    /// <summary>
    /// Customer details for a payment transaction.
    /// </summary>
    public class CustomerDetails
    {
        /// <summary>Customer's full name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Customer's email address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Customer's phone number.</summary>
        public string Phone { get; set; } = string.Empty;
    }
}
