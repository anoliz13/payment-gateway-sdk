using System.Threading.Tasks;
using PaymentGateway.Sdk.Models;

namespace PaymentGateway.Sdk
{
    /// <summary>
    /// Unified interface for interacting with Indonesian payment gateways.
    /// </summary>
    public interface IPaymentGateway
    {
        /// <summary>
        /// Creates a new payment transaction.
        /// </summary>
        /// <param name="request">Transaction details.</param>
        /// <returns>A <see cref="TransactionResponse"/> containing the gateway result.</returns>
        Task<TransactionResponse> CreateTransactionAsync(TransactionRequest request);

        /// <summary>
        /// Queries the current status of a transaction.
        /// </summary>
        /// <param name="orderId">The merchant-assigned order identifier.</param>
        /// <returns>A <see cref="TransactionResponse"/> with the current status.</returns>
        Task<TransactionResponse> GetTransactionStatusAsync(string orderId);

        /// <summary>
        /// Processes a refund for an existing transaction.
        /// </summary>
        /// <param name="request">Refund details.</param>
        /// <returns>A <see cref="RefundResponse"/> containing the refund result.</returns>
        Task<RefundResponse> RefundAsync(RefundRequest request);
    }
}
