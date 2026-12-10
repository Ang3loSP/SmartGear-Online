using System.Threading.Tasks;

namespace SmartGear_Online.Services
{
    /// <summary>
    /// Abstraction over a payment gateway so the simulated implementation can
    /// be swapped for a real provider (Stripe, PayPal, ...) without touching
    /// order-placement logic.
    ///
    /// SECURITY / PCI: only the last four digits of the card are ever passed
    /// in — the full PAN and CVV never reach the server (see PaymentInfo).
    /// </summary>
    public interface IPaymentGateway
    {
        Task<PaymentResult> ProcessPaymentAsync(PaymentInfo paymentInfo);
    }
}
