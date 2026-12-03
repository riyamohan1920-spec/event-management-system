using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Tests;

/// <summary>Fresh in-memory SQLite database per test (real relational behaviour, no external server).</summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    public AppDbContext Db { get; }

    public TestDb()
    {
        _connection.Open();
        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        Db.Database.EnsureCreated();
    }

    public async Task<Event> SeedEventAsync(int capacity = 2, EventStatus status = EventStatus.Published,
        string organiserId = "org-1", int startsInDays = 7)
    {
        var ev = new Event
        {
            Title = "Test Event", Venue = "Hall", Capacity = capacity, Status = status, OrganiserId = organiserId,
            StartUtc = DateTime.UtcNow.AddDays(startsInDays), EndUtc = DateTime.UtcNow.AddDays(startsInDays).AddHours(2)
        };
        Db.Events.Add(ev);
        await Db.SaveChangesAsync();
        return ev;
    }

    public void Dispose() { Db.Dispose(); _connection.Dispose(); }
}
