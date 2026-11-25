namespace QueueSystem.Models;

// A staff desk / window that calls tickets, e.g. "شباك 1".
public class Counter
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;

    // If empty, the counter can call tickets from every service.
    public List<CounterService> CounterServices { get; set; } = new();
}

// Join row: which services a counter is allowed to call.
public class CounterService
{
    public int CounterId { get; set; }
    public Counter? Counter { get; set; }
    public int ServiceId { get; set; }
    public Service? Service { get; set; }
}
