using System.Collections.Generic;
using System;
using HotelManagementSystem.Models;

namespace HotelManagementSystem.Services
{
    public interface IBookingService
    {
        Booking? BookRoom(int customerId, int roomId, DateTime checkIn, DateTime checkOut);
        bool CheckIn(int bookingId, int customerId);
        bool CheckOut(int bookingId);
        bool CancelBooking(int bookingIdOrRoomId);
        bool ProcessPaymentForBooking(int bookingId);
        List<Booking> GetBookingsByCustomer(int customerId);
    }
}
