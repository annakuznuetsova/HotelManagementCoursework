namespace HotelManagementSystem.State
{
    public interface IRoomState
    {
        string GetAvailabilityStatus();
        string GetMaintenanceStatus();
    }
}
