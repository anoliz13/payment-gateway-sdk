using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PaymentGateway.Sdk.Configuration;
using PaymentGateway.Sdk.Gateways;

namespace PaymentGateway.Sdk.Factory
{
    /// <summary>
    /// Default implementation of <see cref="IPaymentGatewayFactory"/>.
    /// </summary>
    internal class PaymentGatewayFactory : IPaymentGatewayFactory
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly PaymentGatewayOptions _options;

        /// <summary>Initializes a new instance of <see cref="PaymentGatewayFactory"/>.</summary>
        public PaymentGatewayFactory(IServiceProvider serviceProvider, IOptions<PaymentGatewayOptions> options)
        {
            _serviceProvider = serviceProvider;
            _options = options.Value;
        }

        /// <inheritdoc />
        public IPaymentGateway GetGateway()
        {
            return GetGateway(_options.Provider);
        }

        /// <inheritdoc />
        public IPaymentGateway GetGateway(PaymentProvider provider)
        {
            return provider switch
            {
                PaymentProvider.Midtrans => _serviceProvider.GetRequiredService<MidtransGateway>(),
                PaymentProvider.Xendit => _serviceProvider.GetRequiredService<XenditGateway>(),
                _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported payment provider")
            };
        }
    }
}
