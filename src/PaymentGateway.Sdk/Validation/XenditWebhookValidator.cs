using System;
using System.Linq;
using System.Net.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentGateway.Sdk.Configuration;

namespace PaymentGateway.Sdk.Validation
{
    /// <summary>
    /// Validates Xendit webhook callbacks using the X-Callback-Token header.
    /// </summary>
    public class XenditWebhookValidator : IWebhookValidator
    {
        private readonly XenditOptions _options;
        private readonly ILogger<XenditWebhookValidator> _logger;

        private const string CallbackTokenHeader = "X-Callback-Token";

        /// <summary>Initializes a new instance of <see cref="XenditWebhookValidator"/>.</summary>
        public XenditWebhookValidator(IOptions<XenditOptions> options, ILogger<XenditWebhookValidator> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        /// <inheritdoc />
        public bool Validate(HttpRequestMessage request, string rawBody)
        {
            if (string.IsNullOrWhiteSpace(_options.CallbackToken))
            {
                _logger.LogWarning("Xendit webhook validation skipped: CallbackToken not configured");
                return false;
            }

            if (request.Headers.TryGetValues(CallbackTokenHeader, out var values))
            {
                var token = values.FirstOrDefault();
                var isValid = string.Equals(token, _options.CallbackToken, StringComparison.OrdinalIgnoreCase);

                if (!isValid)
                    _logger.LogWarning("Xendit webhook token mismatch");

                return isValid;
            }

            _logger.LogWarning("Xendit webhook validation failed: missing X-Callback-Token header");
            return false;
        }
    }
}
