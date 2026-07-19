using System;

public class Maid : IObserver
{
    public int EmployeeID { get; }
    public string Name { get; }

    public int AssignedRooms { get; private set; }

    public Maid(int employeeId, string name)
    {
        EmployeeID = employeeId;
        Name = name;
    }

    public void Update(int roomId)
    {
        AssignedRooms++;

        Console.WriteLine(
            $"Maid {Name} assigned Room {roomId}. " +
            $"Current workload: {AssignedRooms}");
    }

    public void CompleteCleaning()
    {
        if (AssignedRooms > 0)
            AssignedRooms--;
    }
}
