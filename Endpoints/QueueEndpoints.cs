using Microsoft.EntityFrameworkCore;
using QueueSystem.Data;
using QueueSystem.Models;
using QueueSystem.Services;

namespace QueueSystem.Endpoints;

// Public-facing API used by the kiosk, display and staff pages.
public static class QueueEndpoints
{
    public static void MapQueueEndpoints(this WebApplication app)
    {
        app.MapGet("/api/services", async (AppDbContext db) =>
            await db.Services.Where(s => s.IsActive)
                .OrderBy(s => s.Id)
                .Select(s => new ServiceDto(s.Id, s.Name, s.Prefix, s.IsActive))
                .ToListAsync());

        app.MapGet("/api/counters", async (AppDbContext db) =>
        {
            var counters = await db.Counters.Include(c => c.CounterServices)
                .Where(c => c.IsActive).OrderBy(c => c.Id).ToListAsync();
            return counters.Select(c => new CounterDto(c.Id, c.Name, c.IsActive,
                c.CounterServices.Select(cs => cs.ServiceId).ToArray())).ToList();
        });

        app.MapPost("/api/tickets", async Task<IResult> (IssueTicketRequest req, QueueService queue, AppDbContext db) =>
        {
            try
            {
                var ticket = await queue.IssueTicketAsync(req.ServiceId);
                var serviceName = await db.Services.Where(s => s.Id == ticket.ServiceId).Select(s => s.Name).FirstOrDefaultAsync() ?? "";
                return Results.Ok(ToDto(ticket, serviceName, null));
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        app.MapPost("/api/staff/call-next", async Task<IResult> (CallNextRequest req, QueueService queue, AppDbContext db, ICallDevice device) =>
        {
            try
            {
                var ticket = await queue.CallNextAsync(req.CounterId, req.ServiceId);
                if (ticket == null)
                    return Results.Ok(new { ticket = (TicketDto?)null });

                var loaded = await LoadTicket(db, ticket.Id);
                var dto = ToDto(loaded!, loaded!.Service?.Name ?? "", loaded.Counter?.Name);
                await device.ShowNumberAsync(dto.Code, dto.CounterName ?? "");
                return Results.Ok(new { ticket = dto });
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        app.MapPost("/api/staff/recall", (TicketActionRequest req, QueueService queue, AppDbContext db, ICallDevice device) =>
            DoTicketAction(req.TicketId, queue.RecallAsync, db, device));

        app.MapPost("/api/staff/complete", (TicketActionRequest req, QueueService queue, AppDbContext db) =>
            DoTicketAction(req.TicketId, queue.CompleteAsync, db, null));

        app.MapPost("/api/staff/no-show", (TicketActionRequest req, QueueService queue, AppDbContext db) =>
            DoTicketAction(req.TicketId, queue.MarkNoShowAsync, db, null));

        app.MapPost("/api/staff/transfer", async Task<IResult> (TransferRequest req, QueueService queue, AppDbContext db) =>
        {
            try
            {
                var ticket = await queue.TransferAsync(req.TicketId, req.NewServiceId);
                var loaded = await LoadTicket(db, ticket.Id);
                return Results.Ok(new { ticket = ToDto(loaded!, loaded!.Service?.Name ?? "", null) });
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        app.MapGet("/api/staff/current", async Task<IResult> (int counterId, QueueService queue) =>
        {
            var ticket = await queue.GetCurrentForCounterAsync(counterId);
            return ticket == null
                ? Results.Ok(new { ticket = (TicketDto?)null })
                : Results.Ok(new { ticket = ToDto(ticket, ticket.Service?.Name ?? "", null) });
        });

        // Waiting tickets today, grouped per service, for the staff page.
        app.MapGet("/api/staff/waiting", async (AppDbContext db) =>
        {
            var today = QueueService.Today();
            return await db.Tickets
                .Where(t => t.Date == today && t.Status == TicketStatus.Waiting)
                .GroupBy(t => new { t.ServiceId, t.Service!.Name })
                .Select(g => new { serviceId = g.Key.ServiceId, serviceName = g.Key.Name, waiting = g.Count() })
                .ToListAsync();
        });

        // State for the big "Now Serving" screen: latest called ticket per
        // counter, the single most recent call, and total waiting.
        app.MapGet("/api/display/state", async (AppDbContext db) =>
        {
            var today = QueueService.Today();

            var called = await db.Tickets
                .Include(t => t.Service)
                .Include(t => t.Counter)
                .Where(t => t.Date == today && t.Status == TicketStatus.Called && t.CounterId != null)
                .OrderByDescending(t => t.CalledAt)
                .ToListAsync();

            var byCounter = called
                .GroupBy(t => t.CounterId!.Value)
                .Select(g => g.First())
                .Select(t => new DisplayCounterState(t.CounterId!.Value, t.Counter?.Name ?? "", t.Code, t.Service?.Name ?? "", t.CalledAt))
                .OrderBy(s => s.CounterId)
                .ToArray();

            var latest = byCounter
                .OrderByDescending(s => s.CalledAt)
                .FirstOrDefault();

            var waiting = await db.Tickets.CountAsync(t => t.Date == today && t.Status == TicketStatus.Waiting);

            return new DisplayState(byCounter, latest, waiting);
        });
    }

    private static async Task<IResult> DoTicketAction(
        int ticketId,
        Func<int, Task<Ticket>> action,
        AppDbContext db,
        ICallDevice? device)
    {
        try
        {
            var ticket = await action(ticketId);
            var loaded = await LoadTicket(db, ticket.Id);
            var dto = ToDto(loaded!, loaded!.Service?.Name ?? "", loaded.Counter?.Name);
            if (device != null)
                await device.ShowNumberAsync(dto.Code, dto.CounterName ?? "");
            return Results.Ok(new { ticket = dto });
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<Ticket?> LoadTicket(AppDbContext db, int id) =>
        await db.Tickets.Include(t => t.Service).Include(t => t.Counter).FirstOrDefaultAsync(t => t.Id == id);

    private static TicketDto ToDto(Ticket t, string serviceName, string? counterName) =>
        new(t.Id, t.Code, t.Number, t.ServiceId, serviceName, t.CounterId, counterName,
            t.Status.ToString(), t.RecallCount, t.CreatedAt, t.CalledAt);
}
