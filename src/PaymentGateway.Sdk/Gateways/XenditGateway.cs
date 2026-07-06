using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using PaymentGateway.Sdk.Configuration;
using PaymentGateway.Sdk.Exceptions;
using PaymentGateway.Sdk.Models;

namespace PaymentGateway.Sdk.Gateways
{
    /// <summary>
    /// Payment gateway implementation for Xendit Invoice API (v2).
    /// </summary>
    internal class XenditGateway : IPaymentGateway
    {
        private readonly HttpClient _httpClient;
        private readonly XenditOptions _options;
        private readonly ILogger<XenditGateway> _logger;

        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            ContractResolver = new DefaultContractResolver
            {
                NamingStrategy = new SnakeCaseNamingStrategy()
            },
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.None
        };

        /// <summary>Initializes a new instance of <see cref="XenditGateway"/>.</summary>
        public XenditGateway(HttpClient httpClient, IOptions<XenditOptions> options, ILogger<XenditGateway> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;

            ValidateOptions();

            _httpClient.BaseAddress = new Uri(_options.BaseUrl);
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", Convert.ToBase64String(
                    Encoding.UTF8.GetBytes($"{_options.ApiKey}:")));
            _httpClient.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
        }

        private void ValidateOptions()
        {
            if (string.IsNullOrWhiteSpace(_options.ApiKey))
                throw new ValidationException("Xendit ApiKey is required");
        }

        /// <inheritdoc />
        public async Task<TransactionResponse> CreateTransactionAsync(TransactionRequest request)
        {
            _logger.LogInformation("Creating Xendit invoice for OrderId={OrderId}, Amount={Amount}",
                request.OrderId, request.GrossAmount);

            var payload = BuildCreatePayload(request);
            var json = JsonConvert.SerializeObject(payload, JsonSettings);
            _logger.LogDebug("Xendit invoice payload: {Payload}", json);

            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("invoices", content);

            var raw = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                ThrowForStatus(response.StatusCode, raw);

            var result = JsonConvert.DeserializeObject<Dictionary<string, object>>(raw);

            return new TransactionResponse
            {
                TransactionId = result?.GetValueOrDefault("id")?.ToString() ?? string.Empty,
                Status = MapStatus(result?.GetValueOrDefault("status")?.ToString()),
                PaymentUrl = result?.GetValueOrDefault("invoice_url")?.ToString(),
                RawResponse = raw
            };
        }

        /// <inheritdoc />
        public async Task<TransactionResponse> GetTransactionStatusAsync(string orderId)
        {
            _logger.LogInformation("Querying Xendit invoice for OrderId={OrderId}", orderId);

            var response = await _httpClient.GetAsync($"invoices?external_id={Uri.EscapeDataString(orderId)}");
            var raw = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                ThrowForStatus(response.StatusCode, raw);

            // Xendit returns an array; take the most recent match
            var results = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(raw);
            var latest = results?.Count > 0 ? results[^1] : null;

            return new TransactionResponse
            {
                TransactionId = latest?.GetValueOrDefault("id")?.ToString() ?? string.Empty,
                Status = MapStatus(latest?.GetValueOrDefault("status")?.ToString()),
                RawResponse = raw
            };
        }

        /// <inheritdoc />
        public async Task<RefundResponse> RefundAsync(RefundRequest request)
        {
            _logger.LogInformation("Refunding Xendit invoice for OrderId={OrderId}, Amount={Amount}",
                request.OrderId, request.RefundAmount);

            var payload = new Dictionary<string, object>
            {
                ["amount"] = request.RefundAmount,
                ["reason"] = request.Reason ?? "Customer requested refund"
            };

            var json = JsonConvert.SerializeObject(payload, JsonSettings);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // Xendit refund endpoint: POST /invoices/{invoice_id}/refunds
            // We first need to get the invoice ID from the external_id
            var invoiceId = await ResolveInvoiceIdAsync(request.OrderId);

            var response = await _httpClient.PostAsync($"invoices/{invoiceId}/refunds", content);
            var raw = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                ThrowForStatus(response.StatusCode, raw);

            var result = JsonConvert.DeserializeObject<Dictionary<string, object>>(raw);

            return new RefundResponse
            {
                RefundId = result?.GetValueOrDefault("id")?.ToString() ?? string.Empty,
                OrderId = request.OrderId,
                RefundAmount = request.RefundAmount,
                Status = TransactionStatus.Refunded,
                RawResponse = raw
            };
        }

        private async Task<string> ResolveInvoiceIdAsync(string orderId)
        {
            var response = await _httpClient.GetAsync($"invoices?external_id={Uri.EscapeDataString(orderId)}");
            var raw = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                ThrowForStatus(response.StatusCode, raw);

            var results = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(raw);
            var latest = results?.Count > 0 ? results[^1] : null;

            return latest?.GetValueOrDefault("id")?.ToString()
                   ?? throw new PaymentGatewayException($"Invoice not found for OrderId={orderId}");
        }

        private static Dictionary<string, object?> BuildCreatePayload(TransactionRequest request)
        {
            var payload = new Dictionary<string, object?>
            {
                ["external_id"] = request.OrderId,
                ["amount"] = request.GrossAmount,
                ["description"] = $"Payment for order {request.OrderId}",
                ["invoice_duration"] = request.ExpiryDuration
            };

            if (request.CustomerDetails != null)
            {
                payload["customer"] = new Dictionary<string, string>
                {
                    ["given_names"] = request.CustomerDetails.Name,
                    ["email"] = request.CustomerDetails.Email,
                    ["mobile_number"] = request.CustomerDetails.Phone
                };

                payload["customer_notification_preference"] = new Dictionary<string, object>
                {
                    ["invoice_paid"] = new[] { "email", "whatsapp" }
                };
            }

            if (request.Items is { Count: > 0 })
            {
                var items = new List<Dictionary<string, object>>();
                foreach (var item in request.Items)
                {
                    items.Add(new Dictionary<string, object>
                    {
                        ["name"] = item.Name,
                        ["quantity"] = item.Quantity,
                        ["price"] = item.Price,
                        ["category"] = item.Category ?? "General"
                    });
                }
                payload["items"] = items;
            }

            // Map payment method to Xendit payment channel
            var channel = MapPaymentMethod(request.PaymentMethod);
            if (channel != null)
                payload["payment_methods"] = new[] { channel };

            // Success / failure redirect URLs (placeholder — consumers should override)
            payload["success_redirect_url"] = "https://example.com/success";
            payload["failure_redirect_url"] = "https://example.com/failure";

            return payload;
        }

        private static string? MapPaymentMethod(PaymentMethod method)
        {
            return method switch
            {
                Models.PaymentMethod.BankTransfer => "BCA",
                Models.PaymentMethod.CreditCard => "CREDIT_CARD",
                Models.PaymentMethod.GoPay => "GOPAY",
                Models.PaymentMethod.OVO => "OVO",
                Models.PaymentMethod.DANA => "DANA",
                Models.PaymentMethod.LinkAja => "LINKAJA",
                Models.PaymentMethod.ConvenienceStore => "ALFAMART",
                Models.PaymentMethod.QRIS => "QRIS",
                Models.PaymentMethod.Akulaku => "AKULAKU",
                Models.PaymentMethod.Kredivo => "KREDIVO",
                _ => null
            };
        }

        internal static TransactionStatus MapStatus(string? xenditStatus)
        {
            return xenditStatus?.ToLowerInvariant() switch
            {
                "pending" => TransactionStatus.Pending,
                "paid" => TransactionStatus.Settled,
                "settled" => TransactionStatus.Settled,
                "expired" => TransactionStatus.Failed,
                "denied" => TransactionStatus.Failed,
                "failed" => TransactionStatus.Failed,
                "cancelled" or "canceled" => TransactionStatus.Cancelled,
                "refunded" => TransactionStatus.Refunded,
                _ => TransactionStatus.Unknown
            };
        }

        private static void ThrowForStatus(HttpStatusCode statusCode, string rawBody)
        {
            var code = (int)statusCode;
            var message = $"Xendit returned HTTP {code}";
            var raw = rawBody?.Length > 2000 ? rawBody[..2000] : rawBody;

            if (code is 401 or 403)
                throw new AuthenticationException(message, code, raw);

            if (code is 400 or 422)
                throw new ValidationException(message, code, raw);

            throw new PaymentGatewayException(message, code, raw);
        }
    }
}
