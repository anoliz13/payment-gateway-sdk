using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PaymentGateway.Sdk.Configuration;
using PaymentGateway.Sdk.Exceptions;
using PaymentGateway.Sdk.Gateways;
using PaymentGateway.Sdk.Models;
using RichardSzalay.MockHttp;
using Xunit;

namespace PaymentGateway.Sdk.Tests.GatewayTests
{
    public class XenditGatewayTests
    {
        private readonly MockHttpMessageHandler _mockHttp;
        private readonly XenditOptions _options;
        private readonly XenditGateway _gateway;

        public XenditGatewayTests()
        {
            _mockHttp = new MockHttpMessageHandler();
            _options = new XenditOptions
            {
                ApiKey = "xnd_development_test-key",
                IsProduction = false
            };

            var httpClient = _mockHttp.ToHttpClient();
            httpClient.BaseAddress = new Uri(_options.BaseUrl);

            _gateway = new XenditGateway(
                httpClient,
                Options.Create(_options),
                NullLogger<XenditGateway>.Instance);
        }

        [Fact]
        public async Task CreateTransactionAsync_ShouldReturnTransactionResponse_OnSuccess()
        {
            _mockHttp.Expect(HttpMethod.Post, "https://api.xendit.co/v2/invoices")
                .Respond("application/json",
                    "{\"id\":\"inv-123\",\"status\":\"PENDING\",\"invoice_url\":\"https://checkout.xendit.co/inv-123\",\"external_id\":\"order-001\",\"amount\":50000}");

            var request = new TransactionRequest
            {
                OrderId = "order-001",
                GrossAmount = 50000,
                CustomerDetails = new CustomerDetails
                {
                    Name = "Jane Doe",
                    Email = "jane@example.com",
                    Phone = "08123456789"
                },
                PaymentMethod = PaymentMethod.GoPay
            };

            var result = await _gateway.CreateTransactionAsync(request);

            result.TransactionId.Should().Be("inv-123");
            result.Status.Should().Be(TransactionStatus.Pending);
            result.PaymentUrl.Should().Be("https://checkout.xendit.co/inv-123");
            result.RawResponse.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task CreateTransactionAsync_ShouldThrowAuthenticationException_On401()
        {
            _mockHttp.Expect(HttpMethod.Post, "https://api.xendit.co/v2/invoices")
                .Respond(HttpStatusCode.Unauthorized, "application/json",
                    "{\"error\":\"Unauthorized\"}");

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
        public async Task CreateTransactionAsync_ShouldThrowValidationException_On422()
        {
            _mockHttp.Expect(HttpMethod.Post, "https://api.xendit.co/v2/invoices")
                .Respond(HttpStatusCode.UnprocessableEntity, "application/json",
                    "{\"error\":[\"amount is invalid\"]}");

            var request = new TransactionRequest
            {
                OrderId = "order-003",
                GrossAmount = 0
            };

            Func<Task> act = () => _gateway.CreateTransactionAsync(request);

            await act.Should().ThrowAsync<ValidationException>()
                .WithMessage("*422*");
        }

        [Fact]
        public async Task GetTransactionStatusAsync_ShouldReturnPending_ForPendingOrder()
        {
            _mockHttp.Expect(HttpMethod.Get, "https://api.xendit.co/v2/invoices?external_id=order-001")
                .Respond("application/json",
                    "[{\"id\":\"inv-123\",\"status\":\"PENDING\",\"external_id\":\"order-001\"}]");

            var result = await _gateway.GetTransactionStatusAsync("order-001");

            result.Status.Should().Be(TransactionStatus.Pending);
            result.TransactionId.Should().Be("inv-123");
        }

        [Fact]
        public async Task GetTransactionStatusAsync_ShouldReturnSettled_ForPaidOrder()
        {
            _mockHttp.Expect(HttpMethod.Get, "https://api.xendit.co/v2/invoices?external_id=order-002")
                .Respond("application/json",
                    "[{\"id\":\"inv-456\",\"status\":\"PAID\",\"external_id\":\"order-002\"}]");

            var result = await _gateway.GetTransactionStatusAsync("order-002");

            result.Status.Should().Be(TransactionStatus.Settled);
        }

        [Fact]
        public async Task RefundAsync_ShouldReturnRefundResponse_OnSuccess()
        {
            // First call: resolve invoice ID
            _mockHttp.Expect(HttpMethod.Get, "https://api.xendit.co/v2/invoices?external_id=order-001")
                .Respond("application/json",
                    "[{\"id\":\"inv-123\",\"status\":\"PAID\",\"external_id\":\"order-001\"}]");

            // Second call: perform refund
            _mockHttp.Expect(HttpMethod.Post, "https://api.xendit.co/v2/invoices/inv-123/refunds")
                .Respond("application/json",
                    "{\"id\":\"ref-001\",\"amount\":25000,\"status\":\"REFUNDED\"}");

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
        public async Task RefundAsync_ShouldThrowPaymentGatewayException_WhenInvoiceNotFound()
        {
            _mockHttp.Expect(HttpMethod.Get, "https://api.xendit.co/v2/invoices?external_id=order-001")
                .Respond("application/json", "[]");

            var request = new RefundRequest
            {
                OrderId = "order-001",
                RefundAmount = 25000
            };

            Func<Task> act = () => _gateway.RefundAsync(request);

            await act.Should().ThrowAsync<PaymentGatewayException>()
                .WithMessage("*Invoice not found*");
        }
    }
}
