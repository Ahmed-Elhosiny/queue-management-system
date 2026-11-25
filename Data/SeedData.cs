using QueueSystem.Models;

namespace QueueSystem.Data;

// First-run defaults matching the client's request: teller, VIP service, new account.
public static class SeedData
{
    public static void Initialize(AppDbContext db)
    {
        if (!db.Services.Any())
        {
            db.Services.AddRange(
                new Service { Name = "صراف", Prefix = "A" },
                new Service { Name = "خدمة VIP", Prefix = "V" },
                new Service { Name = "فتح حساب", Prefix = "H" }
            );
        }

        if (!db.Counters.Any())
        {
            db.Counters.AddRange(
                new Counter { Name = "شباك 1" },
                new Counter { Name = "شباك 2" },
                new Counter { Name = "شباك 3" }
            );
        }

        db.SaveChanges();
    }
}
