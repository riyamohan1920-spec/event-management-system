using EventManagement.Application.Common;
using EventManagement.Application.Dtos;
using EventManagement.Application.Services;
using EventManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Tests;

public class EventServiceTests
{
    private static EventRequest Request(int capacity = 10, int startsInDays = 5) => new("Workshop", "Desc",
        EventCategory.Workshop, "Lab", DateTime.UtcNow.AddDays(startsInDays), DateTime.UtcNow.AddDays(startsInDays).AddHours(3), capacity);

    [Fact]
    public async Task Create_StartsAsDraft_AndRequiresValidDates()
    {
        using var t = new TestDb();
        var svc = new EventService(t.Db);
        var created = await svc.CreateAsync(Request(), "org-1", default);
        Assert.Equal("Draft", created.Status);

        var bad = Request() with { EndUtc = DateTime.UtcNow.AddDays(1) };
        await Assert.ThrowsAsync<ValidationException>(() => svc.CreateAsync(bad, "org-1", default));
        await Assert.ThrowsAsync<ValidationException>(() => svc.CreateAsync(Request(capacity: 0), "org-1", default));
    }

    [Fact]
    public async Task Publish_ThenAppearsInPublicSearch()
    {
        using var t = new TestDb();
        var svc = new EventService(t.Db);
        var created = await svc.CreateAsync(Request(), "org-1", default);
        Assert.Empty(await svc.SearchPublishedAsync(null, null, default));
        await svc.PublishAsync(created.Id, "org-1", false, default);
        Assert.Single(await svc.SearchPublishedAsync("Workshop", EventCategory.Workshop, default));
    }

    [Fact]
    public async Task Update_ByAnotherOrganiser_IsForbidden_ButAdminAllowed()
    {
        using var t = new TestDb();
        var svc = new EventService(t.Db);
        var created = await svc.CreateAsync(Request(), "org-1", default);
        await Assert.ThrowsAsync<ForbiddenException>(() => svc.UpdateAsync(created.Id, Request(), "org-2", false, default));
        var updated = await svc.UpdateAsync(created.Id, Request(capacity: 99), "admin", true, default);
        Assert.Equal(99, updated.Capacity);
    }

    [Fact]
    public async Task Update_CapacityBelowConfirmed_IsRejected_AndIncreasePromotesWaitlist()
    {
        using var t = new TestDb();
        var events = new EventService(t.Db);
        var bookings = new BookingService(t.Db);
        var ev = await t.SeedEventAsync(capacity: 1);
        await bookings.BookAsync(ev.Id, "u1", default);
        await bookings.BookAsync(ev.Id, "u2", default); // waitlisted

        await events.UpdateAsync(ev.Id, Request(capacity: 2), "org-1", false, default);
        var all = await t.Db.Bookings.AsNoTracking().ToListAsync();
        Assert.All(all, b => Assert.Equal(BookingStatus.Confirmed, b.Status));

        await Assert.ThrowsAsync<ValidationException>(() => events.UpdateAsync(ev.Id, Request(capacity: 1), "org-1", false, default));
    }

    [Fact]
    public async Task Cancel_CancelsAllBookings_AndNotifiesParticipants()
    {
        using var t = new TestDb();
        var ev = await t.SeedEventAsync(capacity: 1);
        var bookings = new BookingService(t.Db);
        await bookings.BookAsync(ev.Id, "u1", default);
        await bookings.BookAsync(ev.Id, "u2", default);

        await new EventService(t.Db).CancelAsync(ev.Id, "org-1", false, default);

        Assert.All(await t.Db.Bookings.AsNoTracking().ToListAsync(), b => Assert.Equal(BookingStatus.Cancelled, b.Status));
        Assert.Equal(2, await t.Db.Notifications.CountAsync(n => n.Message.Contains("cancelled by the organiser")));
    }
}
