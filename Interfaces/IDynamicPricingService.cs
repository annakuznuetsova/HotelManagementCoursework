using System;

public interface IDynamicPricingService
{
    decimal CalculateDynamicPrice(
        int roomId,
        int customerId,
        DateTime checkIn,
        DateTime checkOut
    );
}