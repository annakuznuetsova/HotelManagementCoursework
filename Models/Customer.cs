namespace HotelManagementSystem.Models
{
    public class Customer
    {
        public int CustomerID { get; set; }
        public required string FirstName { get; set; }
        public required string LastName { get; set; }
        public required string Email { get; set; }
        public required string PhoneNumber { get; set; }
        public required string PasswordHash { get; set; }
        public decimal Discount { get; set; }
    }
}
