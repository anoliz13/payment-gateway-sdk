using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PaymentGateway.Sdk.Configuration;
using PaymentGateway.Sdk.Exceptions;
using PaymentGateway.Sdk.Gateways;
using PaymentGateway.Sdk.Models;
using RichardSzalay.MockHttp;
using Xunit;

namespace PaymentGateway.Sdk.Tests.GatewayTests
{
    public class MidtransGatewayTests
    {
        private readonly MockHttpMessageHandler _mockHttp;
        private readonly MidtransOptions _options;
        private readonly MidtransGateway _gateway;

        public MidtransGatewayTests()
        {
            _mockHttp = new MockHttpMessageHandler();
            _options = new MidtransOptions
            {
                ServerKey = "SB-Mid-server-test-key",
                ClientKey = "SB-Mid-client-test-key",
                IsProduction = false
            };

            var httpClient = _mockHttp.ToHttpClient();
            httpClient.BaseAddress = new Uri(_options.BaseUrl);

            _gateway = new MidtransGateway(
                httpClient,
                Options.Create(_options),
                NullLogger<MidtransGateway>.Instance);
        }

        [Fact]
        public async Task CreateTransactionAsync_ShouldReturnTransactionResponse_OnSuccess()
        {
            _mockHttp.Expect(HttpMethod.Post, "https://api.sandbox.midtrans.com/v2/charge")
                .Respond("application/json",
                    "{\"transaction_id\":\"trx-123\",\"transaction_status\":\"pending\",\"redirect_url\":\"https://redirect.url\",\"order_id\":\"order-001\",\"gross_amount\":\"50000\"}");

            var request = new TransactionRequest
            {
                OrderId = "order-001",
                GrossAmount = 50000,
                CustomerDetails = new CustomerDetails
                {
                    Name = "John Doe",
                    Email = "john@example.com",
                    Phone = "08123456789"
                },
                PaymentMethod = PaymentMethod.BankTransfer
            };

            var result = await _gateway.CreateTransactionAsync(request);

            result.TransactionId.Should().Be("trx-123");
            result.Status.Should().Be(TransactionStatus.Pending);
            result.PaymentUrl.Should().Be("https://redirect.url");
            result.RawResponse.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task CreateTransactionAsync_ShouldThrowAuthenticationException_On401()
        {
            _mockHttp.Expect(HttpMethod.Post, "https://api.sandbox.midtrans.com/v2/charge")
                .Respond(HttpStatusCode.Unauthorized, "application/json",
                    "{\"status_message\":\"Access denied\"}");

            var request = new TransactionRequest
            {
                OrderId = "order-002",
                GrossAmount = 25000
            };

            Func<Task> act = () => _gateway.CreateTransactionAsync(request);

            await act.Should().ThrowAsync<AuthenticationException>()
                .WithMessage("*401*");
        }

        [Fact]
        public async Task CreateTransactionAsync_ShouldThrowValidationException_On400()
        {
            _mockHttp.Expect(HttpMethod.Post, "https://api.sandbox.midtrans.com/v2/charge")
                .Respond(HttpStatusCode.BadRequest, "application/json",
                    "{\"status_message\":\"Missing required field\"}");

            var request = new TransactionRequest
            {
                OrderId = "order-003",
                GrossAmount = 0
            };

            Func<Task> act = () => _gateway.CreateTransactionAsync(request);

            await act.Should().ThrowAsync<ValidationException>()
                .WithMessage("*400*");
        }

        [Fact]
        public async Task GetTransactionStatusAsync_ShouldReturnPending_ForPendingOrder()
        {
            _mockHttp.Expect(HttpMethod.Get, "https://api.sandbox.midtrans.com/v2/order-001/status")
                .Respond("application/json",
                    "{\"transaction_id\":\"trx-123\",\"transaction_status\":\"pending\",\"order_id\":\"order-001\"}");

            var result = await _gateway.GetTransactionStatusAsync("order-001");

            result.Status.Should().Be(TransactionStatus.Pending);
            result.TransactionId.Should().Be("trx-123");
        }

        [Fact]
        public async Task GetTransactionStatusAsync_ShouldReturnSettled_ForSettledOrder()
        {
            _mockHttp.Expect(HttpMethod.Get, "https://api.sandbox.midtrans.com/v2/order-002/status")
                .Respond("application/json",
                    "{\"transaction_id\":\"trx-456\",\"transaction_status\":\"settlement\",\"order_id\":\"order-002\"}");

            var result = await _gateway.GetTransactionStatusAsync("order-002");

            result.Status.Should().Be(TransactionStatus.Settled);
        }

        [Fact]
        public async Task RefundAsync_ShouldReturnRefundResponse_OnSuccess()
        {
            _mockHttp.Expect(HttpMethod.Post, "https://api.sandbox.midtrans.com/v2/order-001/refund")
                .Respond("application/json",
                    "{\"refund_id\":\"ref-001\",\"transaction_status\":\"refund\",\"order_id\":\"order-001\"}");

            var request = new RefundRequest
            {
                OrderId = "order-001",
                RefundAmount = 25000,
                Reason = "Customer request"
            };

            var result = await _gateway.RefundAsync(request);

            result.RefundId.Should().Be("ref-001");
            result.OrderId.Should().Be("order-001");
            result.RefundAmount.Should().Be(25000);
            result.Status.Should().Be(TransactionStatus.Refunded);
        }

        [Fact]
        public async Task RefundAsync_ShouldThrowPaymentGatewayException_OnServerError()
        {
            _mockHttp.Expect(HttpMethod.Post, "https://api.sandbox.midtrans.com/v2/order-001/refund")
                .Respond(HttpStatusCode.InternalServerError, "application/json",
                    "{\"error\":\"Internal server error\"}");

            var request = new RefundRequest
            {
                OrderId = "order-001",
                RefundAmount = 25000
            };

            Func<Task> act = () => _gateway.RefundAsync(request);

            await act.Should().ThrowAsync<PaymentGatewayException>()
                .WithMessage("*500*");
        }

        [Fact]
        public void ValidateSignature_ShouldReturnTrue_WhenSignatureMatches()
        {
            var orderId = "order-001";
            var statusCode = "200";
            var grossAmount = "50000";
            var serverKey = "SB-Mid-server-test-key";

            // Compute expected signature
            using var sha512 = System.Security.Cryptography.SHA512.Create();
            var raw = $"{orderId}{statusCode}{grossAmount}{serverKey}";
            var hash = sha512.ComputeHash(System.Text.Encoding.UTF8.GetBytes(raw));
            var expectedSignature = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();

            var isValid = MidtransGateway.ValidateSignature(
                orderId, statusCode, grossAmount, serverKey, expectedSignature);

            isValid.Should().BeTrue();
        }

        [Fact]
        public void ValidateSignature_ShouldReturnFalse_WhenSignatureMismatches()
        {
            var isValid = MidtransGateway.ValidateSignature(
                "order-001", "200", "50000", "SB-Mid-server-test-key", "invalid-signature");

            isValid.Should().BeFalse();
        }
    }
}
