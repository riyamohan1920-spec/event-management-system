using EventManagement.Application.Common;
using EventManagement.Application.Dtos;
using EventManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Application.Services;

public interface IEventService
{
    Task<List<EventDto>> SearchPublishedAsync(string? search, EventCategory? category, CancellationToken ct);
    Task<List<EventDto>> GetManagedAsync(string userId, bool isAdmin, CancellationToken ct);
    Task<EventDto> GetAsync(int id, string? userId, bool isAdmin, CancellationToken ct);
    Task<EventDto> CreateAsync(EventRequest request, string organiserId, CancellationToken ct);
    Task<EventDto> UpdateAsync(int id, EventRequest request, string userId, bool isAdmin, CancellationToken ct);
    Task<EventDto> PublishAsync(int id, string userId, bool isAdmin, CancellationToken ct);
    Task<EventDto> CompleteAsync(int id, string userId, bool isAdmin, CancellationToken ct);
    Task CancelAsync(int id, string userId, bool isAdmin, CancellationToken ct);
    Task DeleteAsync(int id, string userId, bool isAdmin, CancellationToken ct);
}

public class EventService(IAppDbContext db) : IEventService
{
    private static IQueryable<EventDto> Project(IQueryable<Event> q) => q.Select(e => new EventDto(
        e.Id, e.Title, e.Description, e.Category.ToString(), e.Venue, e.StartUtc, e.EndUtc, e.Capacity,
        e.Bookings.Count(b => b.Status == BookingStatus.Confirmed),
        e.Bookings.Count(b => b.Status == BookingStatus.Waitlisted),
        Math.Max(0, e.Capacity - e.Bookings.Count(b => b.Status == BookingStatus.Confirmed)),
        e.Status.ToString(), e.OrganiserId));

    public async Task<List<EventDto>> SearchPublishedAsync(string? search, EventCategory? category, CancellationToken ct)
    {
        var q = db.Events.AsNoTracking().Where(e => e.Status == EventStatus.Published && e.EndUtc > DateTime.UtcNow);
        if (category.HasValue) q = q.Where(e => e.Category == category.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(e => e.Title.Contains(s) || e.Venue.Contains(s) || e.Description.Contains(s));
        }
        return await Project(q.OrderBy(e => e.StartUtc)).ToListAsync(ct);
    }

    public async Task<List<EventDto>> GetManagedAsync(string userId, bool isAdmin, CancellationToken ct)
    {
        var q = db.Events.AsNoTracking().Where(e => isAdmin || e.OrganiserId == userId);
        return await Project(q.OrderByDescending(e => e.StartUtc)).ToListAsync(ct);
    }

    public async Task<EventDto> GetAsync(int id, string? userId, bool isAdmin, CancellationToken ct)
    {
        var dto = await Project(db.Events.AsNoTracking().Where(e => e.Id == id)).FirstOrDefaultAsync(ct)
                  ?? throw new NotFoundException("Event not found.");
        // Unpublished events are only visible to their owner / admin.
        if (dto.Status != nameof(EventStatus.Published) && dto.Status != nameof(EventStatus.Completed)
            && !isAdmin && dto.OrganiserId != userId)
            throw new NotFoundException("Event not found.");
        return dto;
    }

    public async Task<EventDto> CreateAsync(EventRequest r, string organiserId, CancellationToken ct)
    {
        Validate(r, isNew: true);
        var ev = new Event
        {
            Title = r.Title.Trim(), Description = r.Description?.Trim() ?? "", Category = r.Category,
            Venue = r.Venue?.Trim() ?? "", StartUtc = r.StartUtc, EndUtc = r.EndUtc,
            Capacity = r.Capacity, OrganiserId = organiserId, Status = EventStatus.Draft
        };
        db.Events.Add(ev);
        await db.SaveChangesAsync(ct);
        return await GetAsync(ev.Id, organiserId, true, ct);
    }

    public async Task<EventDto> UpdateAsync(int id, EventRequest r, string userId, bool isAdmin, CancellationToken ct)
    {
        var ev = await LoadOwnedAsync(id, userId, isAdmin, ct);
        if (ev.Status is EventStatus.Cancelled or EventStatus.Completed)
            throw new ConflictException($"A {ev.Status.ToString().ToLower()} event cannot be edited.");
        Validate(r, isNew: false);

        var confirmed = await db.Bookings.CountAsync(b => b.EventId == id && b.Status == BookingStatus.Confirmed, ct);
        if (r.Capacity < confirmed)
            throw new ValidationException($"Capacity cannot be lower than the {confirmed} confirmed bookings.");

        ev.Title = r.Title.Trim(); ev.Description = r.Description?.Trim() ?? ""; ev.Category = r.Category;
        ev.Venue = r.Venue?.Trim() ?? ""; ev.StartUtc = r.StartUtc; ev.EndUtc = r.EndUtc; ev.Capacity = r.Capacity;
        await db.SaveChangesAsync(ct);

        // Capacity may have grown: give the new seats to the waitlist.
        if (ev.Status == EventStatus.Published)
        {
            await WaitlistPromoter.PromoteAsync(db, ev, ct);
            await db.SaveChangesAsync(ct);
        }
        return await GetAsync(id, userId, isAdmin, ct);
    }

    public async Task<EventDto> PublishAsync(int id, string userId, bool isAdmin, CancellationToken ct)
    {
        var ev = await LoadOwnedAsync(id, userId, isAdmin, ct);
        if (ev.Status != EventStatus.Draft) throw new ConflictException("Only draft events can be published.");
        if (ev.StartUtc <= DateTime.UtcNow) throw new ConflictException("Cannot publish an event that already started.");
        ev.Status = EventStatus.Published;
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, userId, isAdmin, ct);
    }

    public async Task<EventDto> CompleteAsync(int id, string userId, bool isAdmin, CancellationToken ct)
    {
        var ev = await LoadOwnedAsync(id, userId, isAdmin, ct);
        if (ev.Status != EventStatus.Published) throw new ConflictException("Only published events can be completed.");
        if (ev.StartUtc > DateTime.UtcNow) throw new ConflictException("The event has not started yet.");
        ev.Status = EventStatus.Completed;
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, userId, isAdmin, ct);
    }

    public async Task CancelAsync(int id, string userId, bool isAdmin, CancellationToken ct)
    {
        var ev = await LoadOwnedAsync(id, userId, isAdmin, ct);
        if (ev.Status is EventStatus.Cancelled or EventStatus.Completed)
            throw new ConflictException($"Event is already {ev.Status.ToString().ToLower()}.");

        ev.Status = EventStatus.Cancelled;
        var active = await db.Bookings.Where(b => b.EventId == id && b.Status != BookingStatus.Cancelled).ToListAsync(ct);
        foreach (var b in active)
        {
            b.Status = BookingStatus.Cancelled;
            b.CancelledUtc = DateTime.UtcNow;
            db.Notifications.Add(new Notification
            {
                UserId = b.UserId,
                Message = $"The event \"{ev.Title}\" has been cancelled by the organiser."
            });
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, string userId, bool isAdmin, CancellationToken ct)
    {
        var ev = await LoadOwnedAsync(id, userId, isAdmin, ct);
        if (ev.Status != EventStatus.Draft)
            throw new ConflictException("Only draft events can be deleted. Cancel the event instead.");
        db.Events.Remove(ev);
        await db.SaveChangesAsync(ct);
    }

    private async Task<Event> LoadOwnedAsync(int id, string userId, bool isAdmin, CancellationToken ct)
    {
        var ev = await db.Events.FirstOrDefaultAsync(e => e.Id == id, ct)
                 ?? throw new NotFoundException("Event not found.");
        if (!isAdmin && ev.OrganiserId != userId) throw new ForbiddenException("You can only manage your own events.");
        return ev;
    }

    private static void Validate(EventRequest r, bool isNew)
    {
        if (string.IsNullOrWhiteSpace(r.Title)) throw new ValidationException("Title is required.");
        if (r.Title.Length > 200) throw new ValidationException("Title must be 200 characters or fewer.");
        if (r.Capacity < 1) throw new ValidationException("Capacity must be at least 1.");
        if (r.EndUtc <= r.StartUtc) throw new ValidationException("End time must be after the start time.");
        if (isNew && r.StartUtc <= DateTime.UtcNow) throw new ValidationException("Start time must be in the future.");
    }
}
