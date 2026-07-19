using System;
using HotelManagementSystem.Repositories;

public class RealPaymentProcessor : IPaymentProcessor
{
    private readonly BookingRepository _bookingRepo;

    public RealPaymentProcessor(BookingRepository bookingRepo)
    {
        _bookingRepo = bookingRepo;
    }

    public bool ProcessPayment(int bookingId)
    {
        var booking = _bookingRepo.GetBookingById(bookingId);
        if (booking == null || booking.IsPaid)
        {
            Console.WriteLine("Invalid or already paid booking.");
            return false;
        }

        _bookingRepo.MarkBookingAsPaid(bookingId);
        booking.IsPaid = true;
        return true;
    }
}
