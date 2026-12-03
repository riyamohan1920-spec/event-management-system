using EventManagement.Application.Common;
using EventManagement.Application.Dtos;
using EventManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Application.Services;

public interface IBookingService
{
    Task<BookingDto> BookAsync(int eventId, string userId, CancellationToken ct);
    Task CancelAsync(int bookingId, string userId, bool isAdmin, CancellationToken ct);
    Task<List<BookingDto>> GetMineAsync(string userId, CancellationToken ct);
    Task<List<AttendeeDto>> GetAttendeesAsync(int eventId, string userId, bool isAdmin, CancellationToken ct);
    Task MarkAttendanceAsync(int bookingId, bool attended, string userId, bool isAdmin, CancellationToken ct);
}

public class BookingService(IAppDbContext db) : IBookingService
{
    public async Task<BookingDto> BookAsync(int eventId, string userId, CancellationToken ct)
    {
        var ev = await db.Events.FirstOrDefaultAsync(e => e.Id == eventId, ct)
                 ?? throw new NotFoundException("Event not found.");
        if (ev.Status != EventStatus.Published)
            throw new ConflictException("Bookings are only open for published events.");
        if (ev.StartUtc <= DateTime.UtcNow)
            throw new ConflictException("This event has already started.");

        var duplicate = await db.Bookings.AnyAsync(
            b => b.EventId == eventId && b.UserId == userId && b.Status != BookingStatus.Cancelled, ct);
        if (duplicate) throw new ConflictException("You already have an active booking for this event.");

        var confirmed = await db.Bookings.CountAsync(
            b => b.EventId == eventId && b.Status == BookingStatus.Confirmed, ct);
        var status = confirmed < ev.Capacity ? BookingStatus.Confirmed : BookingStatus.Waitlisted;

        var booking = new Booking { EventId = eventId, UserId = userId, Status = status };
        db.Bookings.Add(booking);
        db.Notifications.Add(new Notification
        {
            UserId = userId,
            Message = status == BookingStatus.Confirmed
                ? $"Your booking for \"{ev.Title}\" is confirmed."
                : $"\"{ev.Title}\" is full - you have been added to the waitlist."
        });
        await db.SaveChangesAsync(ct);

        return (await GetMineAsync(userId, ct)).First(b => b.Id == booking.Id);
    }

    public async Task CancelAsync(int bookingId, string userId, bool isAdmin, CancellationToken ct)
    {
        var booking = await db.Bookings.Include(b => b.Event).FirstOrDefaultAsync(b => b.Id == bookingId, ct)
                      ?? throw new NotFoundException("Booking not found.");
        if (booking.UserId != userId && !isAdmin) throw new ForbiddenException();
        if (booking.Status == BookingStatus.Cancelled) throw new ConflictException("Booking is already cancelled.");
        if (booking.Event.StartUtc <= DateTime.UtcNow) throw new ConflictException("Cannot cancel after the event has started.");

        var wasConfirmed = booking.Status == BookingStatus.Confirmed;
        booking.Status = BookingStatus.Cancelled;
        booking.CancelledUtc = DateTime.UtcNow;
        db.Notifications.Add(new Notification
        {
            UserId = booking.UserId,
            Message = $"Your booking for \"{booking.Event.Title}\" has been cancelled."
        });
        await db.SaveChangesAsync(ct); // save first so the freed seat is visible to the promoter

        if (wasConfirmed && booking.Event.Status == EventStatus.Published)
        {
            await WaitlistPromoter.PromoteAsync(db, booking.Event, ct);
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<List<BookingDto>> GetMineAsync(string userId, CancellationToken ct)
    {
        var bookings = await db.Bookings.AsNoTracking().Include(b => b.Event)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.Event.StartUtc).ToListAsync(ct);

        var result = new List<BookingDto>();
        foreach (var b in bookings)
        {
            int? position = null;
            if (b.Status == BookingStatus.Waitlisted)
            {
                var ahead = await db.Bookings.CountAsync(x => x.EventId == b.EventId
                    && x.Status == BookingStatus.Waitlisted
                    && (x.BookedUtc < b.BookedUtc || (x.BookedUtc == b.BookedUtc && x.Id < b.Id)), ct);
                position = ahead + 1;
            }
            result.Add(new BookingDto(b.Id, b.EventId, b.Event.Title, b.Event.StartUtc,
                b.Status.ToString(), b.BookedUtc, b.Attended, position));
        }
        return result;
    }

    public async Task<List<AttendeeDto>> GetAttendeesAsync(int eventId, string userId, bool isAdmin, CancellationToken ct)
    {
        await EnsureOwnerAsync(eventId, userId, isAdmin, ct);
        return await db.Bookings.AsNoTracking()
            .Where(b => b.EventId == eventId && b.Status != BookingStatus.Cancelled)
            .OrderBy(b => b.Status).ThenBy(b => b.BookedUtc)
            .Select(b => new AttendeeDto(b.Id, b.UserId, b.Status.ToString(), b.BookedUtc, b.Attended))
            .ToListAsync(ct);
    }

    public async Task MarkAttendanceAsync(int bookingId, bool attended, string userId, bool isAdmin, CancellationToken ct)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId, ct)
                      ?? throw new NotFoundException("Booking not found.");
        await EnsureOwnerAsync(booking.EventId, userId, isAdmin, ct);
        if (booking.Status != BookingStatus.Confirmed)
            throw new ConflictException("Attendance can only be marked for confirmed bookings.");
        booking.Attended = attended;
        await db.SaveChangesAsync(ct);
    }

    private async Task EnsureOwnerAsync(int eventId, string userId, bool isAdmin, CancellationToken ct)
    {
        var ev = await db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId, ct)
                 ?? throw new NotFoundException("Event not found.");
        if (!isAdmin && ev.OrganiserId != userId) throw new ForbiddenException("You can only manage your own events.");
    }
}
