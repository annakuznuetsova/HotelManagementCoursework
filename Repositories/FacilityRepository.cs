using System;
using System.Collections.Generic;
using Npgsql;
using HotelManagementSystem.Models;

namespace HotelManagementSystem.Repositories
{
    public class FacilityRepository
    {
        private readonly string _connectionString;

        public FacilityRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<Facility> GetAllFacilities()
        {
            var facilities = new List<Facility>();

            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("SELECT facilityid, name, costpercentage, usagecount FROM facility", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        facilities.Add(new Facility
                        {
                            FacilityID = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            CostPercentage = reader.GetInt32(2),
                            UsageCount = reader.GetInt32(3)
                        });
                    }
                }
            }
            return facilities;
        }

        public void AddFacility(string name, int costPercentage)
        {
            using (var conn = new NpgsqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand("INSERT INTO facility (name, costpercentage) VALUES (@name, @costPercentage)", conn))
                {
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@costPercentage", costPercentage);

                    int rowsAffected = cmd.ExecuteNonQuery();
                    if (rowsAffected > 0)
                    {
                        Console.WriteLine($"Facility '{name}' added successfully!");
                    }
                    else
                    {
                        Console.WriteLine("Failed to add the facility.");
                    }
                }
            }
        }

        public void IncrementUsage(int facilityId)
        {
            using (var conn =
                new NpgsqlConnection(_connectionString))
            {
                conn.Open();

                using (var cmd = new NpgsqlCommand(
                    "UPDATE facility " +
                    "SET usagecount = usagecount + 1 " +
                    "WHERE facilityid = @id",
                    conn))
                {
                    cmd.Parameters.AddWithValue(
                        "@id",
                        facilityId);

                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
