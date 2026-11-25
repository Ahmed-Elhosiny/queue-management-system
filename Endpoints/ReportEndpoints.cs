using Microsoft.EntityFrameworkCore;
using QueueSystem.Data;
using QueueSystem.Models;
using QueueSystem.Services;

namespace QueueSystem.Endpoints;

// Daily report API: how many tickets per service, how long people waited,
// and how long service took.
public static class ReportEndpoints
{
    public static void MapReportEndpoints(this WebApplication app)
    {
        // GET /api/reports/daily?date=2026-11-25  (date optional, defaults to today)
        app.MapGet("/api/reports/daily", async (string? date, AppDbContext db) =>
        {
            var day = string.IsNullOrWhiteSpace(date) ? QueueService.Today() : date.Trim();

            var tickets = await db.Tickets
                .Include(t => t.Service)
                .Where(t => t.Date == day)
                .ToListAsync();

            var rows = tickets
                .GroupBy(t => new { t.ServiceId, Name = t.Service?.Name ?? "" })
                .Select(g => new ServiceReportRow(
                    g.Key.ServiceId,
                    g.Key.Name,
                    Issued: g.Count(),
                    Completed: g.Count(t => t.Status == TicketStatus.Completed),
                    NoShow: g.Count(t => t.Status == TicketStatus.NoShow),
                    StillWaiting: g.Count(t => t.Status == TicketStatus.Waiting),
                    AvgWaitMinutes: AverageMinutes(g.Where(t => t.CalledAt != null).Select(t => (t.CalledAt!.Value - t.CreatedAt).TotalMinutes)),
                    AvgServiceMinutes: AverageMinutes(g.Where(t => t.CalledAt != null && t.CompletedAt != null).Select(t => (t.CompletedAt!.Value - t.CalledAt!.Value).TotalMinutes))
                ))
                .OrderBy(r => r.ServiceId)
                .ToArray();

            return new { date = day, services = rows, totalIssued = rows.Sum(r => r.Issued) };
        });
    }

    private static double? AverageMinutes(IEnumerable<double> values)
    {
        var list = values.ToList();
        return list.Count == 0 ? null : Math.Round(list.Average(), 1);
    }
}
