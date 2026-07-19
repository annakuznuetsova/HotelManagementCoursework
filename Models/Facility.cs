namespace HotelManagementSystem.Models
{
    public class Facility
    {
        public int FacilityID { get; set; }
        public required string Name { get; set; }
        public int CostPercentage { get; set; }
        public int UsageCount { get; set; }
    }
}
