using System;
using System.Collections.Generic;
using System.Net.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using PaymentGateway.Sdk.Configuration;
using PaymentGateway.Sdk.Gateways;

namespace PaymentGateway.Sdk.Validation
{
    /// <summary>
    /// Validates Midtrans payment notification (webhook) callbacks.
    /// Uses SHA-512 signature verification: SHA512(order_id + status_code + gross_amount + server_key).
    /// </summary>
    public class MidtransWebhookValidator : IWebhookValidator
    {
        private readonly MidtransOptions _options;
        private readonly ILogger<MidtransWebhookValidator> _logger;

        /// <summary>Initializes a new instance of <see cref="MidtransWebhookValidator"/>.</summary>
        public MidtransWebhookValidator(IOptions<MidtransOptions> options, ILogger<MidtransWebhookValidator> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        /// <inheritdoc />
        public bool Validate(HttpRequestMessage request, string rawBody)
        {
            if (string.IsNullOrWhiteSpace(rawBody))
            {
                _logger.LogWarning("Midtrans webhook validation failed: empty body");
                return false;
            }

            try
            {
                var payload = JsonConvert.DeserializeObject<Dictionary<string, object>>(rawBody);
                if (payload == null)
                {
                    _logger.LogWarning("Midtrans webhook validation failed: unable to parse body");
                    return false;
                }

                var orderId = payload.GetValueOrDefault("order_id")?.ToString();
                var statusCode = payload.GetValueOrDefault("status_code")?.ToString();
                var grossAmount = payload.GetValueOrDefault("gross_amount")?.ToString();
                var signatureKey = payload.GetValueOrDefault("signature_key")?.ToString();

                if (string.IsNullOrWhiteSpace(orderId) ||
                    string.IsNullOrWhiteSpace(statusCode) ||
                    string.IsNullOrWhiteSpace(grossAmount) ||
                    string.IsNullOrWhiteSpace(signatureKey))
                {
                    _logger.LogWarning("Midtrans webhook validation failed: missing required fields");
                    return false;
                }

                var isValid = MidtransGateway.ValidateSignature(
                    orderId, statusCode, grossAmount, _options.ServerKey, signatureKey);

                if (!isValid)
                    _logger.LogWarning("Midtrans webhook signature mismatch for OrderId={OrderId}", orderId);

                return isValid;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Midtrans webhook validation failed with exception");
                return false;
            }
        }
    }
}
