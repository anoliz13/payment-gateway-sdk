using System;
using System.Net.Http;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace PaymentGateway.Sdk.Polly
{
    /// <summary>
    /// Builds Polly resilience policies (retry, circuit breaker, timeout) for gateway HTTP calls.
    /// </summary>
    public static class PaymentGatewayPolicyBuilder
    {
        /// <summary>
        /// Creates a combined resilience pipeline: timeout -> retry -> circuit breaker.
        /// </summary>
        /// <param name="logger">Optional logger for recording retry attempts.</param>
        /// <param name="retryCount">Number of retries (default 3).</param>
        /// <param name="timeoutSeconds">Per-try timeout in seconds (default 30).</param>
        /// <returns>A <see cref="System.Func{T,R}"/> suitable for <c>AddPolicyHandler</c>.</returns>
        public static IAsyncPolicy<HttpResponseMessage> BuildResiliencePipeline(
            ILogger? logger = null,
            int retryCount = 3,
            int timeoutSeconds = 30)
        {
            var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(timeoutSeconds);

            var retryPolicy = Policy
                .HandleResult<HttpResponseMessage>(r =>
                    !r.IsSuccessStatusCode || r.StatusCode == System.Net.HttpStatusCode.RequestTimeout)
                .Or<HttpRequestException>()
                .Or<TimeoutRejectedException>()
                .WaitAndRetryAsync(
                    retryCount,
                    attempt => TimeSpan.FromMilliseconds(Math.Pow(2, attempt) * 200),
                    (outcome, timespan, attempt, context) =>
                    {
                        logger?.LogInformation(
                            "Retry {Attempt} after {Delay}ms due to {StatusCode} / {Exception}",
                            attempt,
                            timespan.TotalMilliseconds,
                            outcome.Result?.StatusCode,
                            outcome.Exception?.GetType().Name);
                    });

            var circuitBreakerPolicy = Policy
                .HandleResult<HttpResponseMessage>(r =>
                    (int)r.StatusCode >= 500 || r.StatusCode == System.Net.HttpStatusCode.RequestTimeout)
                .Or<HttpRequestException>()
                .CircuitBreakerAsync(
                    handledEventsAllowedBeforeBreaking: 3,
                    durationOfBreak: TimeSpan.FromSeconds(30),
                    onBreak: (outcome, breakDelay) =>
                    {
                        logger?.LogWarning(
                            "Circuit breaker opened for {Delay}s due to {StatusCode}",
                            breakDelay.TotalSeconds,
                            outcome.Result?.StatusCode);
                    },
                    onReset: () =>
                    {
                        logger?.LogInformation("Circuit breaker reset");
                    });

            return Policy.WrapAsync(timeoutPolicy, retryPolicy, circuitBreakerPolicy);
        }
    }
}
