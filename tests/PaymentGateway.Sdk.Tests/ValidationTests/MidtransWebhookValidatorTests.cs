using System;
using System.Net.Http;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PaymentGateway.Sdk.Configuration;
using PaymentGateway.Sdk.Validation;
using Xunit;

namespace PaymentGateway.Sdk.Tests.ValidationTests
{
    public class MidtransWebhookValidatorTests
    {
        private readonly MidtransWebhookValidator _validator;
        private readonly MidtransOptions _options;
        private readonly string _serverKey;

        public MidtransWebhookValidatorTests()
        {
            _serverKey = "SB-Mid-server-test-key";
            _options = new MidtransOptions
            {
                ServerKey = _serverKey,
                ClientKey = "SB-Mid-client-test-key",
                IsProduction = false
            };

            _validator = new MidtransWebhookValidator(
                Options.Create(_options),
                NullLogger<MidtransWebhookValidator>.Instance);
        }

        [Fact]
        public void Validate_ShouldReturnTrue_WhenSignatureIsValid()
        {
            var orderId = "order-001";
            var statusCode = "200";
            var grossAmount = "50000";

            // Compute valid signature
            using var sha512 = System.Security.Cryptography.SHA512.Create();
            var raw = $"{orderId}{statusCode}{grossAmount}{_serverKey}";
            var hash = sha512.ComputeHash(Encoding.UTF8.GetBytes(raw));
            var signature = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();

            var body = $"{{\"order_id\":\"{orderId}\",\"status_code\":\"{statusCode}\",\"gross_amount\":\"{grossAmount}\",\"signature_key\":\"{signature}\"}}";
            var request = new HttpRequestMessage(HttpMethod.Post, "https://example.com/webhook");

            var result = _validator.Validate(request, body);

            result.Should().BeTrue();
        }

        [Fact]
        public void Validate_ShouldReturnFalse_WhenSignatureIsInvalid()
        {
            var body = "{\"order_id\":\"order-001\",\"status_code\":\"200\",\"gross_amount\":\"50000\",\"signature_key\":\"invalid-signature\"}";
            var request = new HttpRequestMessage(HttpMethod.Post, "https://example.com/webhook");

            var result = _validator.Validate(request, body);

            result.Should().BeFalse();
        }

        [Fact]
        public void Validate_ShouldReturnFalse_WhenBodyIsEmpty()
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "https://example.com/webhook");

            var result = _validator.Validate(request, string.Empty);

            result.Should().BeFalse();
        }

        [Fact]
        public void Validate_ShouldReturnFalse_WhenRequiredFieldsMissing()
        {
            var body = "{\"order_id\":\"order-001\"}";
            var request = new HttpRequestMessage(HttpMethod.Post, "https://example.com/webhook");

            var result = _validator.Validate(request, body);

            result.Should().BeFalse();
        }

        [Fact]
        public void Validate_ShouldReturnFalse_WhenBodyIsInvalidJson()
        {
            var body = "not-json";
            var request = new HttpRequestMessage(HttpMethod.Post, "https://example.com/webhook");

            var result = _validator.Validate(request, body);

            result.Should().BeFalse();
        }
    }
}
