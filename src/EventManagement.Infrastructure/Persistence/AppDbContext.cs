using EventManagement.Application.Common;
using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options), IAppDbContext
{
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>().Property(u => u.FullName).HasMaxLength(150);

        builder.Entity<Event>(e =>
        {
            e.Property(x => x.Title).IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.Venue).HasMaxLength(200);
            e.Property(x => x.OrganiserId).IsRequired().HasMaxLength(450);
            e.Property(x => x.Category).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(x => new { x.Status, x.StartUtc });
            e.HasIndex(x => x.OrganiserId);
            e.HasMany(x => x.Bookings).WithOne(x => x.Event).HasForeignKey(x => x.EventId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Booking>(b =>
        {
            b.Property(x => x.UserId).IsRequired().HasMaxLength(450);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            b.HasIndex(x => new { x.EventId, x.UserId });
            b.HasIndex(x => x.UserId);
        });

        builder.Entity<Notification>(n =>
        {
            n.Property(x => x.UserId).IsRequired().HasMaxLength(450);
            n.Property(x => x.Message).IsRequired().HasMaxLength(500);
            n.HasIndex(x => new { x.UserId, x.IsRead });
        });
    }
}
