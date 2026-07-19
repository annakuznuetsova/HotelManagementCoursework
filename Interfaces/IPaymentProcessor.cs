public interface IPaymentProcessor
{
    bool ProcessPayment(int bookingId);
}
