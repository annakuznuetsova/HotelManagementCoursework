using System;
using System.Collections.Generic;
using HotelManagementSystem.State;

namespace HotelManagementSystem.Models
{
    public class Room
    {
        public int RoomID { get; set; }
        public RoomType Type { get; set; }
        public BedType BedType { get; set; }
        public decimal Price { get; set; }
        public bool IsAvailable { get; set; } = true;
        public bool AllowsPets { get; set; }
        public required string SmokingPolicy { get; set; }
        public bool IsUnderMaintenance { get; set; }
        public int HotelID { get; set; }

        private IRoomState _state = new AvailableState();

        public void SetState(IRoomState newState)
        {
            _state = newState;
        }

        public string GetAvailabilityDisplay() => _state.GetAvailabilityStatus();
        public string GetMaintenanceDisplay() => _state.GetMaintenanceStatus();

        public override string ToString()
        {
            return $"Room {RoomID}: {Type} with {BedType} bed - ${Price:F2}\n" +
                   $"Available: {IsAvailable}, Smoking: {SmokingPolicy}, Pets Allowed: {AllowsPets}\n" +
                   $"Under Maintenance: {IsUnderMaintenance}, Hotel ID: {HotelID}";
        }
    }
}
