using HotelManagementSystem.Models;

public interface IRoomFactory
{
    Room CreateRoom(int roomId, RoomType type, BedType bedType, decimal price,
                    bool isAvailable, bool isUnderMaintenance, bool allowsPets,
                    string smokingPolicy, int hotelId);
}
