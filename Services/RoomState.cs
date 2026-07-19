namespace HotelManagementSystem.State
{

    public class AvailableState : IRoomState
    {
        public string GetAvailabilityStatus() => "Available";
        public string GetMaintenanceStatus() => "Not under maintenance";
    }

    public class BookedState : IRoomState
    {
        public string GetAvailabilityStatus() => "Booked";
        public string GetMaintenanceStatus() => "Not under maintenance";
    }

    public class UnderMaintenanceState : IRoomState
    {
        public string GetAvailabilityStatus() => "Unavailable";
        public string GetMaintenanceStatus() => "Under maintenance";
    }
}
