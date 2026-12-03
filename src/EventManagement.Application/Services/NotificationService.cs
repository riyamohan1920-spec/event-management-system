using EventManagement.Application.Common;
using EventManagement.Application.Dtos;
using EventManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Application.Services;

public interface INotificationService
{
    Task<List<NotificationDto>> GetMineAsync(string userId, CancellationToken ct);
    Task MarkReadAsync(int id, string userId, CancellationToken ct);
    Task MarkAllReadAsync(string userId, CancellationToken ct);
    /// <summary>Creates reminders for confirmed bookings whose event starts within 24h. Returns how many were sent.</summary>
    Task<int> SendDueRemindersAsync(CancellationToken ct);
}

public class NotificationService(IAppDbContext db) : INotificationService
{
    public Task<List<NotificationDto>> GetMineAsync(string userId, CancellationToken ct) =>
        db.Notifications.AsNoTracking().Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedUtc).ThenByDescending(n => n.Id).Take(50)
            .Select(n => new NotificationDto(n.Id, n.Message, n.CreatedUtc, n.IsRead)).ToListAsync(ct);

    public async Task MarkReadAsync(int id, string userId, CancellationToken ct)
    {
        var n = await db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct)
                ?? throw new NotFoundException("Notification not found.");
        n.IsRead = true;
        await db.SaveChangesAsync(ct);
    }

    public async Task MarkAllReadAsync(string userId, CancellationToken ct)
    {
        var unread = await db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync(ct);
        foreach (var n in unread) n.IsRead = true;
        await db.SaveChangesAsync(ct);
    }

    public async Task<int> SendDueRemindersAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var horizon = now.AddHours(24);
        var due = await db.Bookings.Include(b => b.Event)
            .Where(b => b.Status == BookingStatus.Confirmed && !b.ReminderSent
                        && b.Event.Status == EventStatus.Published
                        && b.Event.StartUtc > now && b.Event.StartUtc <= horizon)
            .ToListAsync(ct);

        foreach (var b in due)
        {
            b.ReminderSent = true;
            db.Notifications.Add(new Notification
            {
                UserId = b.UserId,
                Message = $"Reminder: \"{b.Event.Title}\" starts at {b.Event.StartUtc:yyyy-MM-dd HH:mm} UTC at {b.Event.Venue}."
            });
        }
        if (due.Count > 0) await db.SaveChangesAsync(ct);
        return due.Count;
    }
}
