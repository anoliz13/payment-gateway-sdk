using System;

namespace PaymentGateway.Sdk.Exceptions
{
    /// <summary>
    /// Base exception for all payment gateway errors.
    /// </summary>
    public class PaymentGatewayException : Exception
    {
        /// <summary>HTTP status code returned by the gateway (if applicable).</summary>
        public int? HttpStatusCode { get; }

        /// <summary>Raw response body from the gateway (if available).</summary>
        public string? RawResponse { get; }

        /// <summary>Initializes a new instance of <see cref="PaymentGatewayException"/>.</summary>
        public PaymentGatewayException(string message)
            : base(message)
        {
        }

        /// <summary>Initializes a new instance with HTTP context.</summary>
        public PaymentGatewayException(string message, int httpStatusCode, string? rawResponse = null)
            : base(message)
        {
            HttpStatusCode = httpStatusCode;
            RawResponse = rawResponse;
        }

        /// <summary>Initializes a new instance with inner exception.</summary>
        public PaymentGatewayException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
