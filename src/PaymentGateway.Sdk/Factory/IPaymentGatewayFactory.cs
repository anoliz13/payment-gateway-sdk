using PaymentGateway.Sdk.Configuration;

namespace PaymentGateway.Sdk.Factory
{
    /// <summary>
    /// Resolves the correct <see cref="IPaymentGateway"/> implementation at runtime
    /// based on the configured <see cref="PaymentProvider"/>.
    /// </summary>
    public interface IPaymentGatewayFactory
    {
        /// <summary>
        /// Returns the gateway instance for the configured provider.
        /// </summary>
        /// <returns>An <see cref="IPaymentGateway"/> implementation.</returns>
        IPaymentGateway GetGateway();

        /// <summary>
        /// Returns a gateway instance for the specified provider.
        /// </summary>
        /// <param name="provider">The desired provider.</param>
        /// <returns>An <see cref="IPaymentGateway"/> implementation.</returns>
        IPaymentGateway GetGateway(PaymentProvider provider);
    }
}
