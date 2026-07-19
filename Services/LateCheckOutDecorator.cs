using System;
using System.Collections.Generic;
using System.Linq;
using HotelManagementSystem.Models;
using HotelManagementSystem.Services;

namespace HotelManagementSystem.Services
{
	public class LateCheckOutDecorator : IBookingService
	{
		private readonly IBookingService _bookingService;
		public const decimal LateCheckOutPenalty = 10.00m; 

		public LateCheckOutDecorator(IBookingService bookingService)
		{
			_bookingService = bookingService ?? throw new ArgumentNullException(nameof(bookingService));
		}

		public Booking? BookRoom(int customerId, int roomId, DateTime checkIn, DateTime checkOut)
		{
			return _bookingService.BookRoom(customerId, roomId, checkIn, checkOut);
		}

		public bool CheckIn(int bookingId, int customerId)
		{
			return _bookingService.CheckIn(bookingId, customerId);
		}

        public bool CheckOut(int bookingId)
        {
            return _bookingService.CheckOut(bookingId);
        }

        public bool CancelBooking(int bookingIdOrRoomId)
		{
			return _bookingService.CancelBooking(bookingIdOrRoomId);
		}

		public bool ProcessPaymentForBooking(int bookingId)
		{
			return _bookingService.ProcessPaymentForBooking(bookingId);
		}

		public List<Booking> GetBookingsByCustomer(int customerId)
		{
			return _bookingService.GetBookingsByCustomer(customerId);
		}
	}
}
