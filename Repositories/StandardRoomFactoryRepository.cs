using System;
using HotelManagementSystem.Models;

public class StandardRoomFactory : IRoomFactory
{
    public Room CreateRoom(int roomId, RoomType type, BedType bedType, decimal price,
                           bool isAvailable, bool isUnderMaintenance, bool allowsPets,
                           string smokingPolicy, int hotelId)
    {
        return new Room
        {
            RoomID = roomId,
            Type = type,
            BedType = bedType,
            Price = price,
            IsAvailable = isAvailable,
            IsUnderMaintenance = isUnderMaintenance,
            AllowsPets = allowsPets,
            SmokingPolicy = smokingPolicy,
            HotelID = hotelId
        };
    }
}
