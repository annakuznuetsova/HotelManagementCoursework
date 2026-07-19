using System.Collections.Generic;
using HotelManagementSystem.Models;

public interface IFacilityAnalyticsService
{
    void RecordUsage(int facilityId);

    Facility GetMostPopularFacility();

    Facility GetLeastPopularFacility();

    List<Facility> GetFacilityRanking();
}