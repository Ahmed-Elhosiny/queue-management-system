using Microsoft.EntityFrameworkCore;
using QueueSystem.Data;
using QueueSystem.Models;

namespace QueueSystem.Services;

// Core queue logic. One DbContext per request (scoped), a static lock only
// around ticket numbering so two kiosks can never hand out the same number.
public class QueueService
{
    private static readonly SemaphoreSlim NumberingLock = new(1, 1);

    private readonly AppDbContext _db;

    public QueueService(AppDbContext db)
    {
        _db = db;
    }

    public static string Today() => DateTime.Now.ToString("yyyy-MM-dd");

    public async Task<Ticket> IssueTicketAsync(int serviceId)
    {
        await NumberingLock.WaitAsync();
        try
        {
            var service = await _db.Services.FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive)
                ?? throw new InvalidOperationException("Service not found or inactive.");

            var today = Today();
            var max = await _db.Tickets
                .Where(t => t.ServiceId == serviceId && t.Date == today)
                .MaxAsync(t => (int?)t.Number) ?? 0;

            var ticket = new Ticket
            {
                ServiceId = serviceId,
                Date = today,
                Number = max + 1,
                Code = $"{service.Prefix}-{max + 1:000}",
                Status = TicketStatus.Waiting,
                CreatedAt = DateTime.Now
            };

            _db.Tickets.Add(ticket);
            await _db.SaveChangesAsync();
            return ticket;
        }
        finally
        {
            NumberingLock.Release();
        }
    }

    // Calls the oldest waiting ticket for this counter. If serviceId is given,
    // only that service; otherwise the services assigned to the counter
    // (or every service when the counter has no assignments).
    public async Task<Ticket?> CallNextAsync(int counterId, int? serviceId)
    {
        var counter = await _db.Counters
            .Include(c => c.CounterServices)
            .FirstOrDefaultAsync(c => c.Id == counterId && c.IsActive)
            ?? throw new InvalidOperationException("Counter not found or inactive.");

        var today = Today();
        var allowed = counter.CounterServices.Select(cs => cs.ServiceId).ToList();

        var query = _db.Tickets.Where(t => t.Date == today && t.Status == TicketStatus.Waiting);
        if (serviceId.HasValue)
            query = query.Where(t => t.ServiceId == serviceId.Value);
        else if (allowed.Count > 0)
            query = query.Where(t => allowed.Contains(t.ServiceId));

        var ticket = await query.OrderBy(t => t.Id).FirstOrDefaultAsync();
        if (ticket == null)
            return null;

        ticket.Status = TicketStatus.Called;
        ticket.CounterId = counterId;
        ticket.CalledAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return ticket;
    }

    public async Task<Ticket> RecallAsync(int ticketId)
    {
        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId && t.Status == TicketStatus.Called)
            ?? throw new InvalidOperationException("Ticket not found or not currently called.");

        ticket.RecallCount++;
        ticket.CalledAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return ticket;
    }

    public async Task<Ticket> CompleteAsync(int ticketId)
    {
        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId && t.Status == TicketStatus.Called)
            ?? throw new InvalidOperationException("Ticket not found or not currently called.");

        ticket.Status = TicketStatus.Completed;
        ticket.CompletedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return ticket;
    }

    public async Task<Ticket> MarkNoShowAsync(int ticketId)
    {
        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId && t.Status == TicketStatus.Called)
            ?? throw new InvalidOperationException("Ticket not found or not currently called.");

        ticket.Status = TicketStatus.NoShow;
        ticket.CompletedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return ticket;
    }

    // Moves the ticket to the back of another service's queue. The customer
    // keeps the printed ticket, so the code stays the same.
    public async Task<Ticket> TransferAsync(int ticketId, int newServiceId)
    {
        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId && t.Status == TicketStatus.Called)
            ?? throw new InvalidOperationException("Ticket not found or not currently called.");

        var serviceExists = await _db.Services.AnyAsync(s => s.Id == newServiceId && s.IsActive);
        if (!serviceExists)
            throw new InvalidOperationException("Target service not found or inactive.");

        ticket.ServiceId = newServiceId;
        ticket.Status = TicketStatus.Waiting;
        ticket.CounterId = null;
        ticket.CalledAt = null;
        await _db.SaveChangesAsync();
        return ticket;
    }

    // The ticket a counter is currently serving (latest called, still open).
    public async Task<Ticket?> GetCurrentForCounterAsync(int counterId)
    {
        var today = Today();
        return await _db.Tickets
            .Include(t => t.Service)
            .Where(t => t.Date == today && t.CounterId == counterId && t.Status == TicketStatus.Called)
            .OrderByDescending(t => t.CalledAt)
            .FirstOrDefaultAsync();
    }
}
