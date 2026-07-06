using System.Net.Http;

namespace PaymentGateway.Sdk.Validation
{
    /// <summary>
    /// Validates incoming webhook callbacks from payment gateways.
    /// </summary>
    public interface IWebhookValidator
    {
        /// <summary>
        /// Validates an HTTP request as a genuine webhook callback.
        /// </summary>
        /// <param name="request">The incoming <see cref="HttpRequestMessage"/>.</param>
        /// <param name="rawBody">Raw request body (JSON payload).</param>
        /// <returns><c>true</c> if the signature / token is valid; otherwise <c>false</c>.</returns>
        bool Validate(HttpRequestMessage request, string rawBody);
    }
}
