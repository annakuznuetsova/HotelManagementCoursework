using System;
using System.Collections.Generic;
using System.Linq;
using Npgsql;
using HotelManagementSystem.Models;

namespace HotelManagementSystem.Repositories
{
    public abstract class BaseRepository<T>
    {
        protected readonly string ConnectionString;

        protected BaseRepository(string connectionString)
        {
            ConnectionString = connectionString;
        }

        protected List<T> ExecuteQuery(string sql, Func<NpgsqlDataReader, T> mapFunction, Dictionary<string, object>? parameters = null)
        {
            var results = new List<T>();
            using (var conn = new NpgsqlConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(sql, conn))
                {
                    if (parameters != null)
                    {
                        foreach (var param in parameters)
                        {
                            cmd.Parameters.AddWithValue(param.Key, param.Value);
                        }
                    }

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            results.Add(mapFunction(reader));
                        }
                    }
                }
            }
            return results;
        }
    }

    public class BookingRepository : BaseRepository<Booking>
    {

        private readonly string? _connectionString;
        public BookingRepository(string connectionString) : base(connectionString)
        {
            _connectionString = connectionString;
        }

        private void LoadBookingsFromDatabase()
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT bookingid, customerid, roomid, checkindate::DATE, checkoutdate::DATE, totalprice, checked_in, ispaid FROM booking", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var booking = new Booking
                        {
                            BookingID = reader.GetInt32(0),
                            CustomerID = reader.GetInt32(1),
                            RoomID = reader.GetInt32(2),
                            CheckInDate = reader.GetDateTime(3),
                            CheckOutDate = reader.GetDateTime(4),
                            TotalPrice = reader.GetDecimal(5),
                            CheckedIn = reader.GetBoolean(6)
                        };
                        //bookings.Add(booking);
                    }
                }
            }
        }

        public void AddBooking(Booking booking)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(
                    "INSERT INTO booking (customerid, roomid, checkindate, checkoutdate, totalprice, checked_in, ispaid) " +
                    "VALUES (@customerId, @roomId, @checkIn, @checkOut, @totalPrice, FALSE, FALSE) RETURNING bookingid", conn))
                {
                    cmd.Parameters.AddWithValue("@customerId", booking.CustomerID);
                    cmd.Parameters.AddWithValue("@roomId", booking.RoomID);
                    cmd.Parameters.AddWithValue("@checkIn", booking.CheckInDate);
                    cmd.Parameters.AddWithValue("@checkOut", booking.CheckOutDate);
                    cmd.Parameters.AddWithValue("@totalPrice", booking.TotalPrice);
                    cmd.Parameters.AddWithValue("@checkedIn", booking.CheckedIn);

                    booking.BookingID = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            booking.CheckedIn = false;
            Console.WriteLine($"Booking successful! Your Booking ID is {booking.BookingID}. Total cost: ${booking.TotalPrice:F2}");
        }


        public List<Booking> GetAllBookings() => ExecuteQuery(
            "SELECT bookingid, customerid, roomid, checkindate, checkoutdate, totalprice, checked_in, ispaid FROM booking", reader => new Booking
                {
                    BookingID = reader.GetInt32(0),
                    CustomerID = reader.GetInt32(1),
                    RoomID = reader.GetInt32(2),
                    CheckInDate = reader.GetDateTime(3),
                    CheckOutDate = reader.GetDateTime(4),
                    TotalPrice = reader.GetDecimal(5),
                    CheckedIn = reader.GetBoolean(6),
                    IsPaid = reader.GetBoolean(7)
                });

        public Booking? GetBookingById(int bookingId)
        {
            var results = ExecuteQuery(
                "SELECT bookingid, customerid, roomid, checkindate, checkoutdate, totalprice, checked_in, ispaid FROM booking WHERE bookingid = @bookingId",
                reader => new Booking
                {
                    BookingID = reader.GetInt32(0),
                    CustomerID = reader.GetInt32(1),
                    RoomID = reader.GetInt32(2),
                    CheckInDate = reader.GetDateTime(3),
                    CheckOutDate = reader.GetDateTime(4),
                    TotalPrice = reader.GetDecimal(5),
                    CheckedIn = reader.GetBoolean(6),
                    IsPaid = reader.GetBoolean(7)
                },
                new Dictionary<string, object> { { "@bookingId", bookingId } });

            return results.FirstOrDefault();
        }

        public void UpdateBooking(Booking updatedBooking)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(
                    "UPDATE booking SET checkindate=@checkIn, checkoutdate=@checkOut, totalprice=@totalPrice, checked_in=@checkedIn, ispaid=@isPaid " +
                    "WHERE bookingid=@bookingId", conn))
                {
                    cmd.Parameters.AddWithValue("@checkIn", updatedBooking.CheckInDate);
                    cmd.Parameters.AddWithValue("@checkOut", updatedBooking.CheckOutDate);
                    cmd.Parameters.AddWithValue("@totalPrice", updatedBooking.TotalPrice);
                    cmd.Parameters.AddWithValue("@checkedIn", updatedBooking.CheckedIn);
                    cmd.Parameters.AddWithValue("@isPaid", updatedBooking.IsPaid);
                    cmd.Parameters.AddWithValue("@bookingId", updatedBooking.BookingID);
                    cmd.ExecuteNonQuery();
                }
            }

            var booking = GetBookingById(updatedBooking.BookingID);
            if (booking != null)
            {
                booking.CheckInDate = updatedBooking.CheckInDate;
                booking.CheckOutDate = updatedBooking.CheckOutDate;
                booking.TotalPrice = updatedBooking.TotalPrice;
                booking.CheckedIn = updatedBooking.CheckedIn;
                booking.IsPaid = updatedBooking.IsPaid;
                Console.WriteLine("Booking updated successfully!");
            }
            else
            {
                Console.WriteLine("Booking not found!");
            }
        }

        public void DeleteBooking(int bookingId)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("DELETE FROM booking WHERE bookingid=@bookingId", conn))
                {
                    cmd.Parameters.AddWithValue("@bookingId", bookingId);
                    cmd.ExecuteNonQuery();
                }
            }

            var booking = GetBookingById(bookingId);
            if (booking != null)
            {
                Console.WriteLine("Booking deleted successfully!");
            }
        }

        public List<Booking> ViewAllBookings()
        {
            var allBookings = new List<Booking>();
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT bookingid, customerid, roomid, checkindate::DATE, checkoutdate::DATE, totalprice, checked_in, ispaid FROM booking", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var booking = new Booking
                        {
                            BookingID = reader.GetInt32(0),
                            CustomerID = reader.GetInt32(1),
                            RoomID = reader.GetInt32(2),
                            CheckInDate = reader.GetDateTime(3),
                            CheckOutDate = reader.GetDateTime(4),
                            TotalPrice = reader.GetDecimal(5),
                            CheckedIn = reader.GetBoolean(6),
                            IsPaid = reader.GetBoolean(7)
                        };
                        allBookings.Add(booking);
                    }
                }
            }
            return allBookings;
        }

        public void MarkBookingAsPaid(int bookingId)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("UPDATE booking SET ispaid = TRUE WHERE bookingid = @bookingId", conn))
                {
                    cmd.Parameters.AddWithValue("@bookingId", bookingId);
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected == 0)
                    {
                        Console.WriteLine("No booking found with that ID!");
                    }
                }
            }
        }

        public List<Booking> ViewUnpaidBookings()
        {
            var unpaidBookings = new List<Booking>();

            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT bookingid, customerid, roomid, checkindate::DATE, checkoutdate::DATE, totalprice, checked_in, ispaid FROM booking WHERE ispaid = FALSE", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var booking = new Booking
                        {
                            BookingID = reader.GetInt32(0),
                            CustomerID = reader.GetInt32(1),
                            RoomID = reader.GetInt32(2),
                            CheckInDate = reader.GetFieldValue<DateTime>(3),
                            CheckOutDate = reader.GetFieldValue<DateTime>(4),
                            TotalPrice = reader.GetDecimal(5),
                            CheckedIn = reader.GetBoolean(6),
                            IsPaid = reader.GetBoolean(7)
                        };
                        unpaidBookings.Add(booking);
                    }
                }
            }
            return unpaidBookings;
        }

        public Booking? GetBookingByRoomId(int roomId)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(
                    "SELECT bookingid, customerid, roomid, checkindate, checkoutdate, totalprice, checked_in, ispaid FROM booking WHERE roomid = @roomId", conn))
                {
                    cmd.Parameters.AddWithValue("@roomId", roomId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Booking
                            {
                                BookingID = reader.GetInt32(0),
                                CustomerID = reader.GetInt32(1),
                                RoomID = reader.GetInt32(2),
                                CheckInDate = reader.GetDateTime(3),
                                CheckOutDate = reader.GetDateTime(4),
                                TotalPrice = reader.GetDecimal(5),
                                CheckedIn = reader.GetBoolean(6),
                                IsPaid = reader.GetBoolean(7)
                            };
                        }
                    }
                }
            }
            return null;
        }

        public List<Booking> GetBookingsByCustomer(int customerId)
        {
            var customerBookings = new List<Booking>();

            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(
                    "SELECT bookingid, customerid, roomid, checkindate, checkoutdate, totalprice, checked_in, ispaid FROM booking WHERE customerid = @customerId", conn))
                {
                    cmd.Parameters.AddWithValue("@customerId", customerId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            customerBookings.Add(new Booking
                            {
                                BookingID = reader.GetInt32(0),
                                CustomerID = reader.GetInt32(1),
                                RoomID = reader.GetInt32(2),
                                CheckInDate = reader.GetDateTime(3),
                                CheckOutDate = reader.GetDateTime(4),
                                TotalPrice = reader.GetDecimal(5),
                                CheckedIn = reader.GetBoolean(6),
                                IsPaid = reader.GetBoolean(7)
                            });
                        }
                    }
                }
            }
            return customerBookings;
        }
    }
}
