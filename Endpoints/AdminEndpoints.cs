using Microsoft.EntityFrameworkCore;
using QueueSystem.Data;
using QueueSystem.Models;

namespace QueueSystem.Endpoints;

// Admin API: manage services and counters.
public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        // All services and counters, including inactive ones.
        app.MapGet("/api/admin/services", async (AppDbContext db) =>
            await db.Services.OrderBy(s => s.Id)
                .Select(s => new ServiceDto(s.Id, s.Name, s.Prefix, s.IsActive))
                .ToListAsync());

        app.MapGet("/api/admin/counters", async (AppDbContext db) =>
        {
            var counters = await db.Counters.Include(c => c.CounterServices).OrderBy(c => c.Id).ToListAsync();
            return counters.Select(c => new CounterDto(c.Id, c.Name, c.IsActive,
                c.CounterServices.Select(cs => cs.ServiceId).ToArray())).ToList();
        });

        app.MapPost("/api/admin/services", async (SaveServiceRequest req, AppDbContext db) =>
        {
            var service = new Service { Name = req.Name.Trim(), Prefix = req.Prefix.Trim().ToUpperInvariant(), IsActive = req.IsActive };
            db.Services.Add(service);
            await db.SaveChangesAsync();
            return Results.Ok(new ServiceDto(service.Id, service.Name, service.Prefix, service.IsActive));
        });

        app.MapPut("/api/admin/services/{id}", async Task<IResult> (int id, SaveServiceRequest req, AppDbContext db) =>
        {
            var service = await db.Services.FindAsync(id);
            if (service == null) return Results.NotFound();
            service.Name = req.Name.Trim();
            service.Prefix = req.Prefix.Trim().ToUpperInvariant();
            service.IsActive = req.IsActive;
            await db.SaveChangesAsync();
            return Results.Ok(new ServiceDto(service.Id, service.Name, service.Prefix, service.IsActive));
        });

        app.MapPost("/api/admin/counters", async (SaveCounterRequest req, AppDbContext db) =>
        {
            var counter = new Counter { Name = req.Name.Trim(), IsActive = req.IsActive };
            db.Counters.Add(counter);
            await db.SaveChangesAsync();
            await SetCounterServices(db, counter.Id, req.ServiceIds);
            var dto = await LoadCounterDto(db, counter.Id);
            return Results.Ok(dto);
        });

        app.MapPut("/api/admin/counters/{id}", async Task<IResult> (int id, SaveCounterRequest req, AppDbContext db) =>
        {
            var counter = await db.Counters.FindAsync(id);
            if (counter == null) return Results.NotFound();
            counter.Name = req.Name.Trim();
            counter.IsActive = req.IsActive;
            await db.SaveChangesAsync();
            await SetCounterServices(db, id, req.ServiceIds);
            var dto = await LoadCounterDto(db, id);
            return Results.Ok(dto);
        });
    }

    private static async Task SetCounterServices(AppDbContext db, int counterId, int[] serviceIds)
    {
        var existing = db.CounterServices.Where(cs => cs.CounterId == counterId);
        db.CounterServices.RemoveRange(existing);
        foreach (var sid in serviceIds.Distinct())
            db.CounterServices.Add(new CounterService { CounterId = counterId, ServiceId = sid });
        await db.SaveChangesAsync();
    }

    private static async Task<CounterDto?> LoadCounterDto(AppDbContext db, int id)
    {
        var counter = await db.Counters.Include(c => c.CounterServices).FirstOrDefaultAsync(c => c.Id == id);
        return counter == null ? null : new CounterDto(counter.Id, counter.Name, counter.IsActive,
            counter.CounterServices.Select(cs => cs.ServiceId).ToArray());
    }
}
