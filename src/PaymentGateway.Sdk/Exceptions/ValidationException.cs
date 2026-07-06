namespace PaymentGateway.Sdk.Exceptions
{
    /// <summary>
    /// Thrown when a request fails gateway-side validation
    /// (e.g., missing required fields, invalid amount).
    /// </summary>
    public class ValidationException : PaymentGatewayException
    {
        /// <summary>List of validation error messages returned by the gateway.</summary>
        public string[]? ValidationErrors { get; }

        /// <summary>Initializes a new instance of <see cref="ValidationException"/>.</summary>
        public ValidationException(string message)
            : base(message)
        {
        }

        /// <summary>Initializes a new instance with HTTP context.</summary>
        public ValidationException(string message, int httpStatusCode, string? rawResponse = null)
            : base(message, httpStatusCode, rawResponse)
        {
        }

        /// <summary>Initializes a new instance with detailed validation errors.</summary>
        public ValidationException(string message, string[] validationErrors)
            : base(message)
        {
            ValidationErrors = validationErrors;
        }
    }
}
