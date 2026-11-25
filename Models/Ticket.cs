namespace QueueSystem.Models;

public enum TicketStatus
{
    Waiting = 0,
    Called = 1,
    Completed = 2,
    NoShow = 3
}

public class Ticket
{
    public int Id { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    // The counter that last called this ticket. Null while waiting.
    public int? CounterId { get; set; }
    public Counter? Counter { get; set; }

    // Local date "yyyy-MM-dd". Numbers restart every day.
    public string Date { get; set; } = "";

    // Sequence number within its service and day.
    public int Number { get; set; }

    // Printed code, e.g. "A-001".
    public string Code { get; set; } = "";

    public TicketStatus Status { get; set; } = TicketStatus.Waiting;

    // How many times the staff pressed "recall" for this ticket.
    public int RecallCount { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? CalledAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
