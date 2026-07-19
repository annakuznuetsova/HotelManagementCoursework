public class SeasonalPriceStrategy : IPricingStrategy
{
    public decimal CalculatePrice(decimal basePrice, decimal discountRate)
    {
        return basePrice * 1.15m;  
    }
}
