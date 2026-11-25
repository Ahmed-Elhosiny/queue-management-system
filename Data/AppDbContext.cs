using Microsoft.EntityFrameworkCore;
using QueueSystem.Models;

namespace QueueSystem.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Service> Services => Set<Service>();
    public DbSet<Counter> Counters => Set<Counter>();
    public DbSet<CounterService> CounterServices => Set<CounterService>();
    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CounterService>().HasKey(cs => new { cs.CounterId, cs.ServiceId });

        modelBuilder.Entity<Ticket>()
            .HasOne(t => t.Service)
            .WithMany()
            .HasForeignKey(t => t.ServiceId);

        modelBuilder.Entity<Ticket>()
            .HasOne(t => t.Counter)
            .WithMany()
            .HasForeignKey(t => t.CounterId);

        modelBuilder.Entity<CounterService>()
            .HasOne(cs => cs.Counter)
            .WithMany(c => c.CounterServices)
            .HasForeignKey(cs => cs.CounterId);

        modelBuilder.Entity<CounterService>()
            .HasOne(cs => cs.Service)
            .WithMany()
            .HasForeignKey(cs => cs.ServiceId);
    }
}
