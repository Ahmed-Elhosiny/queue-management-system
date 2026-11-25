using Microsoft.EntityFrameworkCore;
using QueueSystem.Data;
using QueueSystem.Endpoints;
using QueueSystem.Services;

var builder = WebApplication.CreateBuilder(args);

// Local SQLite database file, created next to the app on first run.
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("QueueDb") ?? "Data Source=queue.db"));

builder.Services.AddScoped<QueueService>();

// External "Now Serving" call device. NullCallDevice is a placeholder until
// the Marvel device SDK is known; see Services/ICallDevice.cs.
builder.Services.AddSingleton<ICallDevice, NullCallDevice>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    SeedData.Initialize(db);
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapQueueEndpoints();
app.MapAdminEndpoints();
app.MapReportEndpoints();

app.Run();
