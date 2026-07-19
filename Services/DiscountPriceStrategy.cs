public class DiscountPriceStrategy : IPricingStrategy
{
    public decimal CalculatePrice(decimal basePrice, decimal discountRate)
    {
        return basePrice * (1 - discountRate / 100);
    }
}

