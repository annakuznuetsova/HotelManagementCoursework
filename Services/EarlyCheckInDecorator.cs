using System;
using System.Collections.Generic;
using System.Linq;
using HotelManagementSystem.Models;
using HotelManagementSystem.Services;

namespace HotelManagementSystem.Services
{
    public class EarlyCheckInDecorator : IBookingService
    {
        private readonly IBookingService _innerService;

        public EarlyCheckInDecorator(IBookingService innerService)
        {
            _innerService = innerService ?? throw new ArgumentNullException(nameof(innerService));
        }

        public Booking? BookRoom(int customerId, int roomId, DateTime checkIn, DateTime checkOut)
        {
            return _innerService.BookRoom(customerId, roomId, checkIn, checkOut);
        }

        public bool CheckIn(int bookingId, int customerId)
        {
            var bookings = _innerService.GetBookingsByCustomer(customerId);
            var booking = bookings.Find(b => b.BookingID == bookingId);

            if (booking == null)
            {
                Console.WriteLine("Booking not found.");
                return false;
            }

            if (DateTime.Today.Date < booking.CheckInDate.Date)
            {
                Console.WriteLine("Early check-in is not allowed. Please wait until your booking start date.");
                return false;
            }

            return _innerService.CheckIn(bookingId, customerId);
        }

        public bool CheckOut(int bookingId) => _innerService.CheckOut(bookingId);
        public bool CancelBooking(int bookingIdOrRoomId) => _innerService.CancelBooking(bookingIdOrRoomId);
        public bool ProcessPaymentForBooking(int bookingId) => _innerService.ProcessPaymentForBooking(bookingId);
        public List<Booking> GetBookingsByCustomer(int customerId) => _innerService.GetBookingsByCustomer(customerId);
    }
}
