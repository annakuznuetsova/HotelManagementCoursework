using System;
using HotelManagementSystem.Repositories;

public class PaymentProxy : IPaymentProcessor
{
    private readonly IPaymentProcessor _realProcessor;
    private readonly BookingRepository _bookingRepo;

    public PaymentProxy(IPaymentProcessor realProcessor, BookingRepository bookingRepo)
    {
        _realProcessor = realProcessor;
        _bookingRepo = bookingRepo;
    }

    public bool ProcessPayment(int bookingId)
    {
        var booking = _bookingRepo.GetBookingById(bookingId);
        if (booking == null)
        {
            Console.WriteLine("Booking not found.");
            return false;
        }

        if (booking.CheckedIn)
        {
            Console.WriteLine("Payment denied. Customer already checked in.");
            return false;
        }

        return _realProcessor.ProcessPayment(bookingId);
    }
}
