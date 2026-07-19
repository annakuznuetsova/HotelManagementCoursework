using System;
using System.Collections.Generic;
using System.Linq;
using Npgsql;
using HotelManagementSystem.Models;

namespace HotelManagementSystem.Repositories
{
    public class HousekeepingRepository : ISubject
    {
        private readonly string _connectionString;
        private readonly List<IObserver> _observers = new();
        private readonly IHousekeepingOptimizationService _optimizationService;

        public HousekeepingRepository(
            string connectionString,
            IHousekeepingOptimizationService optimizationService)
        {
            _connectionString = connectionString;
            _optimizationService = optimizationService;
        }


        public void Attach(IObserver observer)
        {
            _observers.Add(observer);
        }

        public void Detach(IObserver observer)
        {
            _observers.Remove(observer);
        }

        public void Notify(int roomId)
        {
            foreach (var observer in _observers)
            {
                observer.Update(roomId);
            }
        }

        public void MarkRoomAsDirty(int roomId)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("UPDATE room SET is_under_maintenance = TRUE WHERE roomid = @roomId", conn))
                {
                    cmd.Parameters.AddWithValue("@roomId", roomId);
                    cmd.ExecuteNonQuery();
                }
            }
            Console.WriteLine($"Room {roomId} marked as dirty and needs cleaning.");
            //Notify(roomId);
            var maid = _optimizationService.GetBestMaid();

            maid.Update(roomId);
        }

        public void CleanRoom(int roomId)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("UPDATE room SET is_under_maintenance = FALSE, isavailable = TRUE WHERE roomid = @roomId", conn))
                {
                    cmd.Parameters.AddWithValue("@roomId", roomId);
                    cmd.ExecuteNonQuery();
                }
            }
            Console.WriteLine($"Room {roomId} has been cleaned and is now available.");
        }

        public List<int> GetDirtyRooms()
        {
            var dirtyRooms = new List<int>();
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT roomid FROM room WHERE is_under_maintenance = true", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        dirtyRooms.Add(reader.GetInt32(0));
                    }
                }
            }
            return dirtyRooms;
        }

        public void OrderSupplies(string supplyType, int quantity)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(
                    "INSERT INTO housekeeping_orders (supply_type, quantity, order_date) VALUES (@supplyType, @quantity, @orderDate)", conn))
                {
                    cmd.Parameters.AddWithValue("@supplyType", supplyType);
                    cmd.Parameters.AddWithValue("@quantity", quantity);
                    cmd.Parameters.AddWithValue("@orderDate", DateTime.Now);
                    cmd.ExecuteNonQuery();
                }
            }
            Console.WriteLine($"{quantity} units of {supplyType} ordered successfully.");
        }

        public List<(int OrderID, string SupplyType, int Quantity, DateTime OrderDate)> ViewAllOrders()
        {
            var orders = new List<(int, string, int, DateTime)>();

            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT order_id, supply_type, quantity, order_date FROM housekeeping_orders", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        orders.Add((reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2), reader.GetDateTime(3)));
                    }
                }
            }

            return orders;
        }
    }
}
