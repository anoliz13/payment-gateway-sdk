namespace PaymentGateway.Sdk.Exceptions
{
    /// <summary>
    /// Thrown when authentication with the payment gateway fails
    /// (e.g., invalid API key, invalid server key).
    /// </summary>
    public class AuthenticationException : PaymentGatewayException
    {
        /// <summary>Initializes a new instance of <see cref="AuthenticationException"/>.</summary>
        public AuthenticationException(string message)
            : base(message)
        {
        }

        /// <summary>Initializes a new instance with HTTP context.</summary>
        public AuthenticationException(string message, int httpStatusCode, string? rawResponse = null)
            : base(message, httpStatusCode, rawResponse)
        {
        }
    }
}
