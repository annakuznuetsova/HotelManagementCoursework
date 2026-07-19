using System.Collections.Generic;

public class HousekeepingOptimizationService
    : IHousekeepingOptimizationService
{
    private readonly List<Maid> _maids;

    public HousekeepingOptimizationService(
        List<Maid> maids)
    {
        _maids = maids;
    }

    public Maid GetBestMaid()
    {
        return _maids
            .OrderBy(m => m.AssignedRooms)
            .First();
    }
}