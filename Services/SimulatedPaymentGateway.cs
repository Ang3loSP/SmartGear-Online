using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace SmartGear_Online.Services
{
    /// <summary>
    /// Simulated (test-mode) payment gateway. Accepts any card whose last four
    /// digits are exactly four digits, waits a short delay, and always succeeds.
    ///
    /// COMPLIANCE: This is a simulation only. Never process real money through
    /// this gateway. Replace with a real provider (Stripe, PayPal, ...) before
    /// accepting live transactions by swapping the IPaymentGateway registration
    /// in Program.cs.
    /// </summary>
    public class SimulatedPaymentGateway : IPaymentGateway
    {
        private readonly ILogger<SimulatedPaymentGateway> _logger;

        public SimulatedPaymentGateway(ILogger<SimulatedPaymentGateway> logger)
        {
            _logger = logger;
        }

        public async Task<PaymentResult> ProcessPaymentAsync(PaymentInfo paymentInfo)
        {
            try
            {
                _logger.LogInformation("Processing simulated payment.");

                // Simulate payment processing delay
                await Task.Delay(500);

                if (string.IsNullOrWhiteSpace(paymentInfo.CardNumberLast4) || paymentInfo.CardNumberLast4.Length != 4)
                {
                    return new PaymentResult
                    {
                        Success = false,
                        Message = "Invalid card number. Please check and try again."
                    };
                }

                if (string.IsNullOrWhiteSpace(paymentInfo.ExpiryMonth) || string.IsNullOrWhiteSpace(paymentInfo.ExpiryYear))
                {
                    return new PaymentResult
                    {
                        Success = false,
                        Message = "Invalid card expiry date."
                    };
                }

                var transactionId = $"TXN_{DateTime.Now.Ticks}";

                _logger.LogInformation("Simulated payment processed successfully. Transaction ID: {TransactionId}", transactionId);

                return new PaymentResult
                {
                    Success = true,
                    TransactionId = transactionId,
                    TransactionDate = DateTime.UtcNow,
                    Message = "Payment processed successfully (simulated)"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Simulated payment processing failed");
                return new PaymentResult
                {
                    Success = false,
                    Message = "Payment processing failed. Please try again or contact your bank."
                };
            }
        }
    }
}
