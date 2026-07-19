using HotelManagementSystem.Models;
using HotelManagementSystem.Repositories;
using System;
using System.Collections.Generic;

public class DynamicPricingService : IDynamicPricingService
{
    private readonly RoomRepository _roomRepository;
    private readonly BookingRepository _bookingRepository;

    public DynamicPricingService(
        RoomRepository roomRepository,
        BookingRepository bookingRepository)
    {
        _roomRepository = roomRepository;
        _bookingRepository = bookingRepository;
    }

    public decimal CalculateDynamicPrice(
        int roomId,
        int customerId,
        DateTime checkIn,
        DateTime checkOut)
    {

        var room = _roomRepository.GetRoomById(roomId);

        if (room == null)
            throw new Exception("Room not found.");

        decimal basePrice = room.Price * (checkOut - checkIn).Days;

        var occupancyMultiplier =
            GetOccupancyMultiplier();

        var seasonMultiplier =
            GetSeasonMultiplier(checkIn);

        var roomTypeMultiplier =
            GetRoomTypeMultiplier(room);

        var durationMultiplier =
            GetDurationMultiplier(checkIn, checkOut);

        decimal dynamicPrice = basePrice * occupancyMultiplier * seasonMultiplier * roomTypeMultiplier * durationMultiplier;

        Console.WriteLine($"Base Price: {basePrice}");

        Console.WriteLine($"Occupancy Multiplier: {occupancyMultiplier}");

        Console.WriteLine($"Season Multiplier: {seasonMultiplier}");

        Console.WriteLine($"Room Type Multiplier: {roomTypeMultiplier}");

        Console.WriteLine($"Duration Multiplier: {durationMultiplier}");

        Console.WriteLine($"Dynamic Price: {dynamicPrice}");

        var explanations = GeneratePriceExplanation(room, checkIn, checkOut);

        Console.WriteLine("\nPrice Explanation:");

        foreach (var reason in explanations)
        {
            Console.WriteLine($"- {reason}");
        }

        return dynamicPrice;
    }

    private double CalculateOccupancyRate()
    {
        int bookableRooms = _roomRepository
            .GetAllRooms()
            .Count(r => !r.IsUnderMaintenance);

        int availableRooms = _roomRepository
            .GetAvailableRooms()
            .Count;

        int occupiedRooms = bookableRooms - availableRooms;

        if (bookableRooms == 0)
            return 0;

        return (double)occupiedRooms / bookableRooms;
    }

    private decimal GetOccupancyMultiplier()
    {
        double occupancy = CalculateOccupancyRate();

        if (occupancy < 0.3)
            return 0.9m;

        if (occupancy < 0.7)
            return 1.0m;

        if (occupancy < 0.9)
            return 1.15m;

        return 1.3m;
    }

    private decimal GetRoomTypeMultiplier(Room room)
    {
        return room.Type switch
        {
            RoomType.Single => 1.0m,
            RoomType.Double => 1.1m,
            RoomType.Suite => 1.25m,
            RoomType.Deluxe => 1.4m,
            _ => 1.0m
        };
    }

    private decimal GetSeasonMultiplier(DateTime checkIn)
    {
        int month = checkIn.Month;

        if (month >= 6 && month <= 8)
            return 1.20m; // Summer

        if (month == 12 || month <= 2)
            return 1.10m; // Winter holidays

        if (month >= 9 && month <= 11)
            return 0.95m; // Autumn

        return 1.00m; // Spring
    }

    private decimal GetDurationMultiplier(
    DateTime checkIn,
    DateTime checkOut)
    {
        int days = (checkOut - checkIn).Days;

        if (days >= 14)
            return 0.90m;

        if (days >= 7)
            return 0.95m;

        return 1.00m;
    }

    private List<string> GeneratePriceExplanation(
    Room room,
    DateTime checkIn,
    DateTime checkOut)
    {
        List<string> reasons = new();

        if (GetOccupancyMultiplier() < 1)
            reasons.Add("Low occupancy detected (-10%)");

        if (GetOccupancyMultiplier() > 1)
            reasons.Add("High occupancy detected (price increase)");

        if (GetSeasonMultiplier(checkIn) > 1)
            reasons.Add("Peak season detected");

        if (GetRoomTypeMultiplier(room) > 1)
            reasons.Add($"Premium room type: {room.Type}");

        if (GetDurationMultiplier(checkIn, checkOut) < 1)
            reasons.Add("Long-stay discount applied");

        return reasons;
    }
}