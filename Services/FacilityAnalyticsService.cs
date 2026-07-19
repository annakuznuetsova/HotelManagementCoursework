using HotelManagementSystem.Models;
using HotelManagementSystem.Repositories;
using System;
using System.Collections.Generic;

public class FacilityAnalyticsService
    : IFacilityAnalyticsService
{
    private readonly FacilityRepository _facilityRepo;

    public FacilityAnalyticsService(
        FacilityRepository facilityRepo)
    {
        _facilityRepo = facilityRepo;
    }

    public Facility GetMostPopularFacility()
    {
        return _facilityRepo
            .GetAllFacilities()
            .OrderByDescending(f => f.UsageCount)
            .First();
    }

    public Facility GetLeastPopularFacility()
    {
        return _facilityRepo
            .GetAllFacilities()
            .OrderBy(f => f.UsageCount)
            .First();
    }

    public List<Facility> GetFacilityRanking()
    {
        return _facilityRepo
            .GetAllFacilities()
            .OrderByDescending(f => f.UsageCount)
            .ToList();
    }

    public void RecordUsage(int facilityId)
    {
        _facilityRepo.IncrementUsage(facilityId);

        Console.WriteLine(
            $"Usage recorded for facility {facilityId}");
    }
}