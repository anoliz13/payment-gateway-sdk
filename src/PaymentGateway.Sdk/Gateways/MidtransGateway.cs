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
    /// Payment gateway implementation for Midtrans Core API (v2).
    /// </summary>
    internal class MidtransGateway : IPaymentGateway
    {
        private readonly HttpClient _httpClient;
        private readonly MidtransOptions _options;
        private readonly ILogger<MidtransGateway> _logger;

        private static readonly JsonSerializerSettings JsonSettings = new()
        {
            ContractResolver = new SnakeCaseNamingStrategy(), // Midtrans uses snake_case
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.None
        };

        /// <summary>Initializes a new instance of <see cref="MidtransGateway"/>.</summary>
        public MidtransGateway(HttpClient httpClient, IOptions<MidtransOptions> options, ILogger<MidtransGateway> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;

            ValidateOptions();

            _httpClient.BaseAddress = new Uri(_options.BaseUrl);
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", Convert.ToBase64String(
                    Encoding.UTF8.GetBytes($"{_options.ServerKey}:")));
            _httpClient.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
        }

        private void ValidateOptions()
        {
            if (string.IsNullOrWhiteSpace(_options.ServerKey))
                throw new ValidationException("Midtrans ServerKey is required");
        }

        /// <inheritdoc />
        public async Task<TransactionResponse> CreateTransactionAsync(TransactionRequest request)
        {
            _logger.LogInformation("Creating Midtrans transaction for OrderId={OrderId}, Amount={Amount}",
                request.OrderId, request.GrossAmount);

            var payload = BuildCreatePayload(request);
            var json = JsonConvert.SerializeObject(payload, JsonSettings);
            _logger.LogDebug("Midtrans charge payload: {Payload}", MaskSensitiveData(json));

            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("charge", content);

            var raw = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                ThrowForStatus(response.StatusCode, raw);

            var result = JsonConvert.DeserializeObject<Dictionary<string, object>>(raw);

            return new TransactionResponse
            {
                TransactionId = result?.GetValueOrDefault("transaction_id")?.ToString() ?? string.Empty,
                Status = MapStatus(result?.GetValueOrDefault("transaction_status")?.ToString()),
                PaymentUrl = result?.GetValueOrDefault("redirect_url")?.ToString(),
                RawResponse = raw
            };
        }

        /// <inheritdoc />
        public async Task<TransactionResponse> GetTransactionStatusAsync(string orderId)
        {
            _logger.LogInformation("Querying Midtrans status for OrderId={OrderId}", orderId);

            var response = await _httpClient.GetAsync($"{orderId}/status");
            var raw = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                ThrowForStatus(response.StatusCode, raw);

            var result = JsonConvert.DeserializeObject<Dictionary<string, object>>(raw);

            return new TransactionResponse
            {
                TransactionId = result?.GetValueOrDefault("transaction_id")?.ToString() ?? string.Empty,
                Status = MapStatus(result?.GetValueOrDefault("transaction_status")?.ToString()),
                RawResponse = raw
            };
        }

        /// <inheritdoc />
        public async Task<RefundResponse> RefundAsync(RefundRequest request)
        {
            _logger.LogInformation("Refunding Midtrans transaction for OrderId={OrderId}, Amount={Amount}",
                request.OrderId, request.RefundAmount);

            var payload = new Dictionary<string, object>
            {
                ["refund_amount"] = request.RefundAmount,
                ["reason"] = request.Reason ?? string.Empty
            };

            var json = JsonConvert.SerializeObject(payload, JsonSettings);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync($"{request.OrderId}/refund", content);
            var raw = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                ThrowForStatus(response.StatusCode, raw);

            var result = JsonConvert.DeserializeObject<Dictionary<string, object>>(raw);

            return new RefundResponse
            {
                RefundId = result?.GetValueOrDefault("refund_id")?.ToString() ?? string.Empty,
                OrderId = request.OrderId,
                RefundAmount = request.RefundAmount,
                Status = MapStatus(result?.GetValueOrDefault("transaction_status")?.ToString()),
                RawResponse = raw
            };
        }

        private static Dictionary<string, object?> BuildCreatePayload(TransactionRequest request)
        {
            var payload = new Dictionary<string, object?>
            {
                ["transaction_details"] = new Dictionary<string, object>
                {
                    ["order_id"] = request.OrderId,
                    ["gross_amount"] = request.GrossAmount
                },
                ["customer_details"] = request.CustomerDetails == null
                    ? null
                    : new Dictionary<string, string>
                    {
                        ["first_name"] = request.CustomerDetails.Name,
                        ["email"] = request.CustomerDetails.Email,
                        ["phone"] = request.CustomerDetails.Phone
                    }
            };

            // Expiry
            payload["expiry"] = new Dictionary<string, object>
            {
                ["duration"] = request.ExpiryDuration,
                ["unit"] = "minutes"
            };

            // Payment method mapping
            var (paymentType, bank) = MapPaymentMethod(request.PaymentMethod);
            payload["payment_type"] = paymentType;
            if (bank != null)
                payload[paymentType == "bank_transfer" ? "bank_transfer" : paymentType] =
                    new Dictionary<string, string> { ["bank"] = bank };

            // Items
            if (request.Items is { Count: > 0 })
            {
                var items = new List<Dictionary<string, object>>();
                foreach (var item in request.Items)
                {
                    items.Add(new Dictionary<string, object>
                    {
                        ["id"] = item.Id,
                        ["name"] = item.Name,
                        ["price"] = item.Price,
                        ["quantity"] = item.Quantity
                    });
                }
                payload["item_details"] = items;
            }

            return payload;
        }

        private static (string paymentType, string? bank) MapPaymentMethod(PaymentMethod method)
        {
            return method switch
            {
                Models.PaymentMethod.BankTransfer => ("bank_transfer", "bca"),
                Models.PaymentMethod.CreditCard => ("credit_card", null),
                Models.PaymentMethod.GoPay => ("gopay", null),
                Models.PaymentMethod.OVO => ("ovo", null),
                Models.PaymentMethod.DANA => ("dana", null),
                Models.PaymentMethod.LinkAja => ("linkaja", null),
                Models.PaymentMethod.ConvenienceStore => ("cstore", null),
                Models.PaymentMethod.QRIS => ("qris", null),
                Models.PaymentMethod.Akulaku => ("akulaku", null),
                Models.PaymentMethod.Kredivo => ("kredivo", null),
                _ => ("bank_transfer", "bca")
            };
        }

        internal static TransactionStatus MapStatus(string? midtransStatus)
        {
            return midtransStatus?.ToLowerInvariant() switch
            {
                "pending" => TransactionStatus.Pending,
                "settlement" => TransactionStatus.Settled,
                "capture" => TransactionStatus.Settled,
                "accept" => TransactionStatus.Settled,
                "success" => TransactionStatus.Settled,
                "deny" => TransactionStatus.Failed,
                "cancel" => TransactionStatus.Cancelled,
                "expire" => TransactionStatus.Failed,
                "failure" => TransactionStatus.Failed,
                "refund" or "partial_refund" => TransactionStatus.Refunded,
                "authorize" => TransactionStatus.Processing,
                _ => TransactionStatus.Unknown
            };
        }

        /// <summary>
        /// Validates a Midtrans payment notification signature.
        /// Signature = SHA512(orderId + statusCode + grossAmount + serverKey)
        /// </summary>
        internal static bool ValidateSignature(string orderId, string statusCode, string grossAmount, string serverKey, string signature)
        {
            using var sha512 = System.Security.Cryptography.SHA512.Create();
            var raw = $"{orderId}{statusCode}{grossAmount}{serverKey}";
            var hash = sha512.ComputeHash(Encoding.UTF8.GetBytes(raw));
            var computed = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            return computed == signature.ToLowerInvariant();
        }

        private static void ThrowForStatus(HttpStatusCode statusCode, string rawBody)
        {
            var code = (int)statusCode;
            var message = $"Midtrans returned HTTP {code}";
            var raw = rawBody?.Length > 2000 ? rawBody[..2000] : rawBody;

            if (code == 401 || code == 403)
                throw new AuthenticationException(message, code, raw);

            if (code is 400 or 422)
                throw new ValidationException(message, code, raw);

            throw new PaymentGatewayException(message, code, raw);
        }

        private static string MaskSensitiveData(string json)
        {
            // Mask potential sensitive fields like card numbers
            foreach (var field in new[] { "card_number", "cvv", "password", "token" })
            {
                var search = $"\"{field}\":\"";
                var idx = json.IndexOf(search, StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    var end = json.IndexOf('"', idx + search.Length);
                    if (end > idx)
                    {
                        json = json[..(idx + search.Length)] + new string('*', 8) + json[end..];
                    }
                }
            }
            return json;
        }
    }
}
