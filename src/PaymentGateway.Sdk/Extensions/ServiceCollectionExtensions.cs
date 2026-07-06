using System;
using System.Net.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using PaymentGateway.Sdk.Configuration;
using PaymentGateway.Sdk.Factory;
using PaymentGateway.Sdk.Gateways;
using PaymentGateway.Sdk.Polly;
using PaymentGateway.Sdk.Validation;

namespace PaymentGateway.Sdk.Extensions
{
    /// <summary>
    /// Extension methods for registering the Payment Gateway SDK services with DI.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers the Midtrans payment gateway with HttpClientFactory and Polly resilience.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/>.</param>
        /// <param name="configuration">The application configuration root.</param>
        /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
        public static IServiceCollection AddMidtransGateway(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.Configure<MidtransOptions>(
                configuration.GetSection(MidtransOptions.SectionName));

            services.AddTransient<MidtransGateway>();

            services.AddHttpClient(nameof(MidtransGateway))
                .AddPolicyHandler((sp, _) =>
                {
                    var logger = sp.GetRequiredService<ILogger<MidtransGateway>>();
                    return PaymentGatewayPolicyBuilder.BuildResiliencePipeline(logger);
                })
                .ConfigureHttpClient(c => c.Timeout = System.Threading.Timeout.InfiniteTimeSpan);

            return services;
        }

        /// <summary>
        /// Registers the Xendit payment gateway with HttpClientFactory and Polly resilience.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/>.</param>
        /// <param name="configuration">The application configuration root.</param>
        /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
        public static IServiceCollection AddXenditGateway(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.Configure<XenditOptions>(
                configuration.GetSection(XenditOptions.SectionName));

            services.AddTransient<XenditGateway>();

            services.AddHttpClient(nameof(XenditGateway))
                .AddPolicyHandler((sp, _) =>
                {
                    var logger = sp.GetRequiredService<ILogger<XenditGateway>>();
                    return PaymentGatewayPolicyBuilder.BuildResiliencePipeline(logger);
                })
                .ConfigureHttpClient(c => c.Timeout = System.Threading.Timeout.InfiniteTimeSpan);

            return services;
        }

        /// <summary>
        /// Registers the <see cref="IPaymentGatewayFactory"/> and configures
        /// <see cref="PaymentGatewayOptions"/> from configuration.
        /// Call <c>AddMidtransGateway</c> and/or <c>AddXenditGateway</c> first.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/>.</param>
        /// <param name="configuration">The application configuration root.</param>
        /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
        public static IServiceCollection AddPaymentGatewayFactory(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.Configure<PaymentGatewayOptions>(
                configuration.GetSection(PaymentGatewayOptions.SectionName));

            services.TryAddTransient<IPaymentGatewayFactory, PaymentGatewayFactory>();

            return services;
        }

        /// <summary>
        /// Registers the <see cref="IWebhookValidator"/> for the configured provider.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/>.</param>
        /// <param name="provider">The provider to register the validator for.</param>
        /// <returns>The same <see cref="IServiceCollection"/> for chaining.</returns>
        public static IServiceCollection AddWebhookValidator(
            this IServiceCollection services,
            PaymentProvider provider)
        {
            services.TryAddTransient<IWebhookValidator>(sp =>
            {
                return provider switch
                {
                    PaymentProvider.Midtrans => (IWebhookValidator)
                        ActivatorUtilities.CreateInstance<MidtransWebhookValidator>(sp),
                    PaymentProvider.Xendit => (IWebhookValidator)
                        ActivatorUtilities.CreateInstance<XenditWebhookValidator>(sp),
                    _ => throw new ArgumentOutOfRangeException(nameof(provider))
                };
            });

            return services;
        }
    }
}
