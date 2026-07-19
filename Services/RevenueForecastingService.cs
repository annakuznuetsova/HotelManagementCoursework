using System;
using HotelManagementSystem.Repositories;

public class RevenueForecastingService
    : IRevenueForecastingService
{
    private readonly BookingRepository _bookingRepo;
    private readonly RoomRepository _roomRepo;

    public RevenueForecastingService(
        BookingRepository bookingRepo,
        RoomRepository roomRepo)
    {
        _bookingRepo = bookingRepo;
        _roomRepo = roomRepo;
    }

    public decimal ForecastNextMonthRevenue()
    {
        DateTime previousMonth =
            DateTime.Today.AddMonths(-1);

        double occupancy =
            GetOccupancyRate(
                previousMonth.Year,
                previousMonth.Month);

        decimal averageRoomPrice =
            _roomRepo
                .GetAllRooms()
                .Average(r => r.Price);

        DateTime nextMonth =
            DateTime.Today.AddMonths(1);

        int roomCount =
            _roomRepo.GetAllRooms().Count;

        int days =
            DateTime.DaysInMonth(
                nextMonth.Year,
                nextMonth.Month);

        return
            averageRoomPrice *
            roomCount *
            days *
            (decimal)occupancy;
    }

    public decimal GetRevenueForMonth(
        int year,
        int month)
    {
        return _bookingRepo
            .GetAllBookings()
            .Where(b =>
                b.CheckInDate.Year == year &&
                b.CheckInDate.Month == month)
            .Sum(b => b.TotalPrice);
    }

    public decimal GetRevenueForYear(int year)
    {
        return _bookingRepo
            .GetAllBookings()
            .Where(b => b.CheckInDate.Year == year)
            .Sum(b => b.TotalPrice);
    }

    public double GetOccupancyRate(
    int year,
    int month)
    {
        DateTime start =
            new DateTime(year, month, 1);

        DateTime end =
            start.AddMonths(1);

        var bookings =
            _bookingRepo.GetAllBookings()
            .Where(b =>
                b.CheckInDate < end &&
                b.CheckOutDate > start)
            .ToList();

        int bookedNights =
            bookings.Sum(
                b => (b.CheckOutDate - b.CheckInDate).Days);

        int roomCount =
            _roomRepo.GetAllRooms().Count;

        int totalNights =
            roomCount *
            DateTime.DaysInMonth(year, month);

        return (double)bookedNights /
               totalNights;
    }
}