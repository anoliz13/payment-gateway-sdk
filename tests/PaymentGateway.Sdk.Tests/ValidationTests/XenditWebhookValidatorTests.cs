using System.Net.Http;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PaymentGateway.Sdk.Configuration;
using PaymentGateway.Sdk.Validation;
using Xunit;

namespace PaymentGateway.Sdk.Tests.ValidationTests
{
    public class XenditWebhookValidatorTests
    {
        [Fact]
        public void Validate_ShouldReturnTrue_WhenCallbackTokenMatches()
        {
            var options = new XenditOptions
            {
                ApiKey = "test-key",
                CallbackToken = "my-secret-token"
            };

            var validator = new XenditWebhookValidator(
                Options.Create(options),
                NullLogger<XenditWebhookValidator>.Instance);

            var request = new HttpRequestMessage(HttpMethod.Post, "https://example.com/webhook");
            request.Headers.Add("X-Callback-Token", "my-secret-token");

            var result = validator.Validate(request, "{}");

            result.Should().BeTrue();
        }

        [Fact]
        public void Validate_ShouldReturnFalse_WhenCallbackTokenMismatches()
        {
            var options = new XenditOptions
            {
                ApiKey = "test-key",
                CallbackToken = "my-secret-token"
            };

            var validator = new XenditWebhookValidator(
                Options.Create(options),
                NullLogger<XenditWebhookValidator>.Instance);

            var request = new HttpRequestMessage(HttpMethod.Post, "https://example.com/webhook");
            request.Headers.Add("X-Callback-Token", "wrong-token");

            var result = validator.Validate(request, "{}");

            result.Should().BeFalse();
        }

        [Fact]
        public void Validate_ShouldReturnFalse_WhenCallbackTokenHeaderIsMissing()
        {
            var options = new XenditOptions
            {
                ApiKey = "test-key",
                CallbackToken = "my-secret-token"
            };

            var validator = new XenditWebhookValidator(
                Options.Create(options),
                NullLogger<XenditWebhookValidator>.Instance);

            var request = new HttpRequestMessage(HttpMethod.Post, "https://example.com/webhook");

            var result = validator.Validate(request, "{}");

            result.Should().BeFalse();
        }

        [Fact]
        public void Validate_ShouldReturnFalse_WhenCallbackTokenNotConfigured()
        {
            var options = new XenditOptions
            {
                ApiKey = "test-key",
                CallbackToken = null
            };

            var validator = new XenditWebhookValidator(
                Options.Create(options),
                NullLogger<XenditWebhookValidator>.Instance);

            var request = new HttpRequestMessage(HttpMethod.Post, "https://example.com/webhook");
            request.Headers.Add("X-Callback-Token", "some-token");

            var result = validator.Validate(request, "{}");

            result.Should().BeFalse();
        }
    }
}
