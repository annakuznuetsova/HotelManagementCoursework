public interface IPricingStrategy
{
    decimal CalculatePrice(decimal basePrice, decimal discountRate);
}
