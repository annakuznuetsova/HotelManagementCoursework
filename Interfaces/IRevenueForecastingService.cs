public interface IRevenueForecastingService
{
    decimal GetRevenueForMonth(int year, int month);

    decimal GetRevenueForYear(int year);

    decimal ForecastNextMonthRevenue();

    double GetOccupancyRate(int year, int month);
}