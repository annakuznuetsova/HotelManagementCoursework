using System;
using System.Collections.Generic;
using System.Linq;
using Npgsql;
using HotelManagementSystem.Models;
using HotelManagementSystem.State;

namespace HotelManagementSystem.Repositories
{
    public class RoomRepository
    {
        private readonly IRoomFactory _roomFactory;
        private readonly string _connectionString;
        private readonly List<Room> rooms = new List<Room>();
        private const int FixedHotelId = 1;

        public RoomRepository(string connectionString, IRoomFactory roomFactory)
        {
            _connectionString = connectionString;
            _roomFactory = roomFactory;
            LoadRoomsFromDatabase();
        }

        private void LoadRoomsFromDatabase()
        {
            rooms.Clear();
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT * FROM room", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var room = _roomFactory.CreateRoom(
                            reader.GetInt32(0),
                            Enum.TryParse(reader.GetString(1), out RoomType type) ? type : throw new Exception("Invalid RoomType"),
                            Enum.TryParse(reader.GetString(2), out BedType bedType) ? bedType : throw new Exception("Invalid BedType"),
                            reader.GetDecimal(3),
                            reader.GetBoolean(4),
                            reader.GetBoolean(5),
                            reader.GetBoolean(6),
                            reader.GetString(8),
                            reader.GetInt32(7)
                        );

                        bool isAvailable = reader.GetBoolean(4);
                        bool isUnderMaintenance = reader.GetBoolean(5);

                        if (isUnderMaintenance)
                            room.SetState(new UnderMaintenanceState());
                        else if (isAvailable)
                            room.SetState(new AvailableState());
                        else
                            room.SetState(new BookedState());

                        rooms.Add(room);
                    }
                }
            }
        }

        public List<Room> GetRooms() => new List<Room>(rooms); 
        public void RefreshRooms() => LoadRoomsFromDatabase();

        public void AddRoom(Room room)
        {
            const int fixedHotelId = 1;
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();

                using (var cmd = new NpgsqlCommand(
                    "INSERT INTO room (type, bedtype, price, isavailable, isundermaintenance, allowspets, smoking_policy, hotelid) " +
                    "VALUES (@type, @bedType, @price, @isAvailable, @isUnderMaintenance, @allowsPets, @smokingPolicy, @hotelid) RETURNING roomid", conn))
                {
                    cmd.Parameters.AddWithValue("@type", room.Type.ToString());
                    cmd.Parameters.AddWithValue("@bedType", room.BedType.ToString());
                    cmd.Parameters.AddWithValue("@price", room.Price);
                    cmd.Parameters.AddWithValue("@isAvailable", room.IsAvailable);
                    cmd.Parameters.AddWithValue("@isUnderMaintenance", room.IsUnderMaintenance);
                    cmd.Parameters.AddWithValue("@allowsPets", room.AllowsPets);
                    cmd.Parameters.AddWithValue("@smokingPolicy", room.SmokingPolicy ?? "Non-smoking");
                    cmd.Parameters.AddWithValue("@hotelid", fixedHotelId);

                    room.RoomID = Convert.ToInt32(cmd.ExecuteScalar()); 
                }
            }

            rooms.Add(room);
            Console.WriteLine($"Room added successfully! Assigned RoomID: {room.RoomID}");
        }

        public List<Room> GetAllRooms() => rooms;

        public List<Room> GetAvailableRooms()
        {
            return rooms
                .Where(r => r.IsAvailable && !r.IsUnderMaintenance)
                .ToList();
        }

        public Room? GetRoomById(int roomId) => rooms.FirstOrDefault(r => r.RoomID == roomId);

        public void UpdateRoom(Room updatedRoom)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(
                    "UPDATE room SET type=@type, bedtype=@bedType, price=@price, isavailable=@isAvailable, isundermaintenance=@isUnderMaintenance, allowspets=@allowsPets, smoking_policy=@smokingPolicy WHERE roomid=@roomId", conn))
                {
                    cmd.Parameters.AddWithValue("@type", updatedRoom.Type.ToString());
                    cmd.Parameters.AddWithValue("@bedType", updatedRoom.BedType.ToString());
                    cmd.Parameters.AddWithValue("@price", updatedRoom.Price);
                    cmd.Parameters.AddWithValue("@isAvailable", updatedRoom.IsAvailable);
                    cmd.Parameters.AddWithValue("@isUnderMaintenance", updatedRoom.IsUnderMaintenance);
                    cmd.Parameters.AddWithValue("@allowsPets", updatedRoom.AllowsPets);
                    cmd.Parameters.AddWithValue("@smokingPolicy", updatedRoom.SmokingPolicy ?? "Non-smoking");
                    cmd.Parameters.AddWithValue("@roomId", updatedRoom.RoomID);
                    cmd.ExecuteNonQuery();
                }
            }

            var room = GetRoomById(updatedRoom.RoomID);
            if (room != null)
            {
                room.Type = updatedRoom.Type;
                room.BedType = updatedRoom.BedType;
                room.Price = updatedRoom.Price;
                room.IsAvailable = updatedRoom.IsAvailable;
                room.IsUnderMaintenance = updatedRoom.IsUnderMaintenance;
                room.AllowsPets = updatedRoom.AllowsPets;
                room.SmokingPolicy = updatedRoom.SmokingPolicy!;
                Console.WriteLine("Room updated successfully!");
            }
            else
            {
                Console.WriteLine("Room not found!");
            }
        }

        public void DeleteRoom(int roomId)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();

                using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM booking WHERE roomid=@roomId", conn))
                {
                    cmd.Parameters.AddWithValue("@roomId", roomId);
                    int bookingCount = Convert.ToInt32(cmd.ExecuteScalar());

                    if (bookingCount > 0)
                    {
                        Console.WriteLine($"Cannot delete Room {roomId} because it currently has active bookings.");
                        return; 
                    }
                }

                using (var cmd = new NpgsqlCommand("DELETE FROM room WHERE roomid=@roomId", conn))
                {
                    cmd.Parameters.AddWithValue("@roomId", roomId);
                    cmd.ExecuteNonQuery();
                }
            }

            var room = GetRoomById(roomId);
            if (room != null)
            {
                rooms.Remove(room);
                Console.WriteLine("Room deleted successfully!");
            }
            else
            {
                Console.WriteLine("Room not found!");
            }
        }
    }
}
