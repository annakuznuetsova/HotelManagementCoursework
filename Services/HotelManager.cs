using System;

public class HotelManager
{
    private static readonly Lazy<HotelManager> _instance = new(() => new HotelManager());
    public static HotelManager Instance => _instance.Value;

    public string HotelName { get; private set; }
    public decimal DiscountRate { get; private set; }
    public decimal LateCheckOutFee { get; private set; }

    private HotelManager()
    {
        HotelName = "Hotel Aurum Celeste";
        DiscountRate = 0m;
        LateCheckOutFee = 10m;
    }

    public void SetDiscountRate(decimal newRate)
    {
        if (newRate < 0 || newRate > 1)
        {
            Console.WriteLine("Discount has to be in range from 0% to 100%!");
            return;
        }
        DiscountRate = newRate;
        Console.WriteLine($"Discount updated: {DiscountRate * 100}%");
    }

    public void SetLateCheckOutFee(decimal newFee)
    {
        if (newFee < 0)
        {
            Console.WriteLine("Late check-out fee cannot be negative!");
            return;
        }
        LateCheckOutFee = newFee;
        Console.WriteLine($"Late check-out fee updated: ${LateCheckOutFee}");
    }
}
