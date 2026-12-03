using EventManagement.Application.Common;
using EventManagement.Application.Services;
using EventManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Tests;

public class BookingServiceTests
{
    [Fact]
    public async Task Book_WithFreeSeat_IsConfirmed()
    {
        using var t = new TestDb();
        var ev = await t.SeedEventAsync(capacity: 2);
        var result = await new BookingService(t.Db).BookAsync(ev.Id, "u1", default);
        Assert.Equal("Confirmed", result.Status);
        Assert.Null(result.WaitlistPosition);
    }

    [Fact]
    public async Task Book_WhenFull_GoesToWaitlistInOrder()
    {
        using var t = new TestDb();
        var ev = await t.SeedEventAsync(capacity: 1);
        var svc = new BookingService(t.Db);
        await svc.BookAsync(ev.Id, "u1", default);
        var second = await svc.BookAsync(ev.Id, "u2", default);
        var third = await svc.BookAsync(ev.Id, "u3", default);
        Assert.Equal("Waitlisted", second.Status);
        Assert.Equal(1, second.WaitlistPosition);
        Assert.Equal(2, third.WaitlistPosition);
    }

    [Fact]
    public async Task Book_Twice_Throws()
    {
        using var t = new TestDb();
        var ev = await t.SeedEventAsync();
        var svc = new BookingService(t.Db);
        await svc.BookAsync(ev.Id, "u1", default);
        await Assert.ThrowsAsync<ConflictException>(() => svc.BookAsync(ev.Id, "u1", default));
    }

    [Fact]
    public async Task Book_DraftEvent_Throws()
    {
        using var t = new TestDb();
        var ev = await t.SeedEventAsync(status: EventStatus.Draft);
        await Assert.ThrowsAsync<ConflictException>(() => new BookingService(t.Db).BookAsync(ev.Id, "u1", default));
    }

    [Fact]
    public async Task Cancel_ConfirmedBooking_PromotesOldestWaitlisted()
    {
        using var t = new TestDb();
        var ev = await t.SeedEventAsync(capacity: 1);
        var svc = new BookingService(t.Db);
        var first = await svc.BookAsync(ev.Id, "u1", default);
        await svc.BookAsync(ev.Id, "u2", default);
        await svc.BookAsync(ev.Id, "u3", default);

        await svc.CancelAsync(first.Id, "u1", false, default);

        var bookings = await t.Db.Bookings.AsNoTracking().ToListAsync();
        Assert.Equal(BookingStatus.Confirmed, bookings.Single(b => b.UserId == "u2").Status);
        Assert.Equal(BookingStatus.Waitlisted, bookings.Single(b => b.UserId == "u3").Status);
        Assert.Contains(await t.Db.Notifications.ToListAsync(), n => n.UserId == "u2" && n.Message.Contains("confirmed"));
    }

    [Fact]
    public async Task Cancel_SomeoneElsesBooking_IsForbidden()
    {
        using var t = new TestDb();
        var ev = await t.SeedEventAsync();
        var svc = new BookingService(t.Db);
        var b = await svc.BookAsync(ev.Id, "u1", default);
        await Assert.ThrowsAsync<ForbiddenException>(() => svc.CancelAsync(b.Id, "intruder", false, default));
    }

    [Fact]
    public async Task MarkAttendance_ByOtherOrganiser_IsForbidden()
    {
        using var t = new TestDb();
        var ev = await t.SeedEventAsync(organiserId: "org-1");
        var svc = new BookingService(t.Db);
        var b = await svc.BookAsync(ev.Id, "u1", default);
        await Assert.ThrowsAsync<ForbiddenException>(() => svc.MarkAttendanceAsync(b.Id, true, "org-2", false, default));
        await svc.MarkAttendanceAsync(b.Id, true, "org-1", false, default);
        Assert.True((await t.Db.Bookings.SingleAsync()).Attended);
    }
}
