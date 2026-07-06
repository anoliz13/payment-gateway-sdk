using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using PaymentGateway.Sdk.Polly;
using Polly;
using Xunit;

namespace PaymentGateway.Sdk.Tests.ResilienceTests
{
    public class RetryPolicyTests
    {
        [Fact]
        public async Task BuildResiliencePipeline_ShouldRetryOnTransientFailure()
        {
            var attempts = 0;
            var policy = PaymentGatewayPolicyBuilder.BuildResiliencePipeline(null, 3, 30);

            var response = await policy.ExecuteAsync(() =>
            {
                attempts++;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.RequestTimeout));
            });

            attempts.Should().Be(4); // 1 original + 3 retries
            response.StatusCode.Should().Be(HttpStatusCode.RequestTimeout);
        }

        [Fact]
        public async Task BuildResiliencePipeline_ShouldSucceedOnFirstAttempt_WhenNoFailure()
        {
            var attempts = 0;
            var policy = PaymentGatewayPolicyBuilder.BuildResiliencePipeline(null, 3, 30);

            var response = await policy.ExecuteAsync(() =>
            {
                attempts++;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
            });

            attempts.Should().Be(1);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task BuildResiliencePipeline_ShouldSucceedAfterRetries()
        {
            var attempts = 0;
            var policy = PaymentGatewayPolicyBuilder.BuildResiliencePipeline(null, 3, 30);

            var response = await policy.ExecuteAsync(() =>
            {
                attempts++;
                return attempts switch
                {
                    1 => Task.FromResult(new HttpResponseMessage(HttpStatusCode.RequestTimeout)),
                    2 => Task.FromResult(new HttpResponseMessage(HttpStatusCode.RequestTimeout)),
                    _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK))
                };
            });

            attempts.Should().Be(3);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public void BuildResiliencePipeline_ShouldNotThrow_WhenConstructed()
        {
            var policy = PaymentGatewayPolicyBuilder.BuildResiliencePipeline(
                NullLogger.Instance, 5, 60);

            policy.Should().NotBeNull();
        }
    }
}
