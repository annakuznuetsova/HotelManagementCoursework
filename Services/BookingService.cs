using System;
using System.Collections.Generic;
using HotelManagementSystem.Models;
using HotelManagementSystem.Repositories;
using Npgsql;

namespace HotelManagementSystem.Services
{
    public class BookingService : IBookingService
    {
        private readonly string? _connectionString;

        private readonly BookingRepository? bookingRepo;
        private readonly RoomRepository? roomRepo;
        private readonly HousekeepingRepository? housekeepingRepo;
        private readonly CustomerRepository? customerRepo;
        private readonly IDynamicPricingService _dynamicPricingService;
        private readonly IPricingStrategy? _pricingStrategy;
        private readonly IPaymentProcessor _paymentProcessor;

        public BookingService(string connectionString, BookingRepository bookingRepo, RoomRepository roomRepo, HousekeepingRepository housekeepingRepo, CustomerRepository customerRepo, IDynamicPricingService dynamicPricingService, IPricingStrategy pricingStrategy, IPaymentProcessor paymentProcessor)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            this.bookingRepo = bookingRepo ?? throw new ArgumentNullException(nameof(bookingRepo));
            this.roomRepo = roomRepo ?? throw new ArgumentNullException(nameof(roomRepo));
            this.housekeepingRepo = housekeepingRepo ?? throw new ArgumentNullException(nameof(housekeepingRepo));
            this.customerRepo = customerRepo ?? throw new ArgumentNullException(nameof(customerRepo));
            _dynamicPricingService = dynamicPricingService ?? throw new ArgumentNullException(nameof(dynamicPricingService)); ;
            _pricingStrategy = pricingStrategy ?? throw new ArgumentNullException(nameof(pricingStrategy));
            _paymentProcessor = paymentProcessor ?? throw new ArgumentNullException(nameof(paymentProcessor));
        }

        public Booking? BookRoom(int customerId, int roomId, DateTime checkIn, DateTime checkOut)
        {
            var room = roomRepo!.GetRoomById(roomId);
            if (room == null)
            {
                Console.WriteLine("Room does not exist.");
                return null;
            }

            if (!room.IsAvailable)
            {
                Console.WriteLine("Room is already booked.");
                return null;
            }
            if (checkOut <= checkIn)
            {
                Console.WriteLine("Check-out date must be AFTER the check-in date.");
                return null;
            }

            decimal intelligentPrice =
                _dynamicPricingService.CalculateDynamicPrice(
                    roomId,
                    customerId,
                    checkIn,
                    checkOut);

            Console.WriteLine($"\nDynamic Price Before Discounts: {intelligentPrice:F2}");

            var customer = customerRepo!.GetCustomerById(customerId);

            decimal discountRate =
                customer?.Discount ?? 0;

            decimal finalPrice =
                _pricingStrategy!.CalculatePrice(
                    intelligentPrice,
                    discountRate);

            Console.WriteLine($"Customer Discount: {discountRate}%");

            Console.WriteLine($"Final Booking Price: {finalPrice:F2}");

            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("UPDATE room SET isavailable = FALSE WHERE roomid = @roomId", conn))
                {
                    cmd.Parameters.AddWithValue("@roomId", roomId);
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected == 0)
                    {
                        Console.WriteLine("Failed to mark the room as unavailable!");
                        return null;
                    }
                }
            }

            Booking newBooking = new Booking
            {
                BookingID = bookingRepo!.GetAllBookings().Count + 1,
                CustomerID = customerId,
                RoomID = roomId,
                CheckInDate = checkIn,
                CheckOutDate = checkOut,
                TotalPrice = finalPrice,
                CheckedIn = false,
                IsPaid = false
            };

            bookingRepo.AddBooking(newBooking);
            room.IsAvailable = false; // KEEP AN EYE ON THIS!!!
            return newBooking;
        }

        public bool CheckIn(int bookingId, int customerId)
        {
            var booking = bookingRepo!.GetBookingById(bookingId);
            if (booking == null)
            {
                Console.WriteLine("Booking not found.");
                return false;
            }

            if (booking.CustomerID != customerId)
            {
                Console.WriteLine("Check-in denied: This booking does not belong to you.");
                return false;
            }

            if (booking.CheckedIn)
            {
                Console.WriteLine("You have already checked in.");
                return false;
            }

            if (!booking.IsPaid)
            {
                Console.WriteLine("Check-in denied: Please complete your payment first.");
                return false;
            }

            var room = roomRepo!.GetRoomById(booking.RoomID);
            if (room == null)
            {
                Console.WriteLine("Room not found.");
                return false;
            }

            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();

                using (var cmd = new NpgsqlCommand("UPDATE booking SET checked_in = TRUE WHERE bookingid = @bookingId", conn))
                {
                    cmd.Parameters.AddWithValue("@bookingId", bookingId);
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected == 0)
                    {
                        Console.WriteLine("Failed to update check-in status in database.");
                        return false;
                    }
                }

                using (var cmd = new NpgsqlCommand("UPDATE room SET isavailable = FALSE WHERE roomid = @roomId", conn))
                {
                    cmd.Parameters.AddWithValue("@roomId", booking.RoomID);
                    cmd.ExecuteNonQuery();
                }
            }
            room.IsAvailable = false;
            booking.CheckedIn = true; 
            bookingRepo.UpdateBooking(booking); 

            Console.WriteLine($"Check-in successful! Enjoy your stay in Room {booking.RoomID}.");
            return true;
        }

        public bool CheckOut(int bookingId)
        {
            var booking = bookingRepo!.GetBookingById(bookingId);
            if (booking == null)
            {
                Console.WriteLine("Booking not found.");
                return false;
            }

            if (!booking.CheckedIn)
            {
                Console.WriteLine("Customer has not checked in yet.");
                return false;
            }

            var room = roomRepo!.GetRoomById(booking.RoomID);
            if (room == null)
            {
                Console.WriteLine("Room not found.");
                return false;
            }

            decimal penalty = 0;
            if (DateTime.Now.Date > booking.CheckOutDate.Date)
            {
                penalty = HotelManager.Instance.LateCheckOutFee;
                Console.WriteLine($"Late check-out detected. A ${penalty} fee has been added.");
            }

            booking.CheckedIn = false;
            room.IsAvailable = true;

            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();

                using (var cmd = new NpgsqlCommand("UPDATE booking SET checked_in = FALSE WHERE bookingid = @bookingId", conn))
                {
                    cmd.Parameters.AddWithValue("@bookingId", bookingId);
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = new NpgsqlCommand("UPDATE room SET isavailable = TRUE WHERE roomid = @roomId", conn))
                {
                    cmd.Parameters.AddWithValue("@roomId", booking.RoomID);
                    cmd.ExecuteNonQuery();
                }
            }

            bookingRepo.UpdateBooking(booking);
            bookingRepo.DeleteBooking(booking.BookingID);
            housekeepingRepo!.MarkRoomAsDirty(room.RoomID);

            return true;
        }

        public bool CancelBooking(int bookingIdOrRoomId)
        {
            var booking = bookingRepo!.GetBookingById(bookingIdOrRoomId);

            if (booking == null)
            {
                return false;
            }

            var room = roomRepo!.GetRoomById(booking.RoomID);
            if (room != null)
            {
                room.IsAvailable = true;
            }

            bookingRepo.DeleteBooking(booking.BookingID);
            return true;
        }

        public bool ProcessPaymentForBooking(int bookingId)
        {
            return _paymentProcessor.ProcessPayment(bookingId);
        }

        public List<Booking> GetBookingsByCustomer(int customerId)
        {
            return bookingRepo!.GetBookingsByCustomer(customerId);
        }
    }
}
