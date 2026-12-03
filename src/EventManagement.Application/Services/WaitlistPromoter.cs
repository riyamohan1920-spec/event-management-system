using EventManagement.Application.Common;
using EventManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Application.Services;

/// <summary>Moves waitlisted bookings (oldest first) into free seats. Caller must call SaveChanges.</summary>
internal static class WaitlistPromoter
{
    public static async Task PromoteAsync(IAppDbContext db, Event ev, CancellationToken ct)
    {
        var confirmed = await db.Bookings.CountAsync(
            b => b.EventId == ev.Id && b.Status == BookingStatus.Confirmed, ct);
        var free = ev.Capacity - confirmed;
        if (free <= 0) return;

        var next = await db.Bookings
            .Where(b => b.EventId == ev.Id && b.Status == BookingStatus.Waitlisted)
            .OrderBy(b => b.BookedUtc).ThenBy(b => b.Id)
            .Take(free).ToListAsync(ct);

        foreach (var b in next)
        {
            b.Status = BookingStatus.Confirmed;
            db.Notifications.Add(new Notification
            {
                UserId = b.UserId,
                Message = $"Good news! A seat opened up - your booking for \"{ev.Title}\" is now confirmed."
            });
        }
    }
}
