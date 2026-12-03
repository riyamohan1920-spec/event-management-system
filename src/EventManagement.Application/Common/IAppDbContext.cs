using EventManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Application.Common;

/// <summary>Abstraction over the EF Core context so services can be tested without the web layer.</summary>
public interface IAppDbContext
{
    DbSet<Event> Events { get; }
    DbSet<Booking> Bookings { get; }
    DbSet<Notification> Notifications { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
