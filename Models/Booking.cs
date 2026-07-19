using System;

namespace HotelManagementSystem.Models
{
    public class Booking
    {
        public int BookingID { get; set; }
        public int CustomerID { get; set; }
        public int RoomID { get; set; }
        public int SuiteID { get; set; }
        public DateTime CheckInDate { get; set; }
        public DateTime CheckOutDate { get; set; }
        public decimal TotalPrice { get; set; }
        public bool CheckedIn { get; set; } = false;
        public bool IsPaid { get; set; } = false; 
    }
}
