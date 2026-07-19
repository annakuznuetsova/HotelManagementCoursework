namespace HotelManagementSystem.Models
{
    public class Employee
    {
        public int EmployeeID { get; set; }
        public required string FirstName { get; set; }
        public required string LastName { get; set; }
        public DateTime BirthDate { get; set; }
        public required string PhoneNumber { get; set; }
        public required string Role { get; set; }
        public decimal Salary { get; set; }
    }
}
