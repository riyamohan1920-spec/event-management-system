using EventManagement.Application.Services;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Tests;

public class ReminderAndReportTests
{
    [Fact]
    public async Task Reminders_AreSentOnce_ForEventsStartingWithin24Hours()
    {
        using var t = new TestDb();
        var soon = await t.SeedEventAsync(startsInDays: 0);
        soon.StartUtc = DateTime.UtcNow.AddHours(5); soon.EndUtc = soon.StartUtc.AddHours(2);
        var later = await t.SeedEventAsync(startsInDays: 10);
        await t.Db.SaveChangesAsync();

        var bookings = new BookingService(t.Db);
        await bookings.BookAsync(soon.Id, "u1", default);
        await bookings.BookAsync(later.Id, "u1", default);

        var notifications = new NotificationService(t.Db);
        Assert.Equal(1, await notifications.SendDueRemindersAsync(default));
        Assert.Equal(0, await notifications.SendDueRemindersAsync(default)); // idempotent
    }

    [Fact]
    public async Task AttendanceReport_CountsAttendedAndNoShows()
    {
        using var t = new TestDb();
        var ev = await t.SeedEventAsync(capacity: 5);
        var bookings = new BookingService(t.Db);
        var b1 = await bookings.BookAsync(ev.Id, "u1", default);
        await bookings.BookAsync(ev.Id, "u2", default);
        await bookings.MarkAttendanceAsync(b1.Id, true, "org-1", false, default);

        var report = await new ReportService(t.Db).GetAttendanceAsync(ev.Id, "org-1", false, default);
        Assert.Equal(2, report.Confirmed);
        Assert.Equal(1, report.Attended);
        Assert.Equal(1, report.NoShows);
        Assert.Equal(50.0, report.AttendanceRatePercent);
    }

    [Fact]
    public async Task Dashboard_ScopesToOrganiser_AndAdminSeesAll()
    {
        using var t = new TestDb();
        await t.SeedEventAsync(organiserId: "org-1");
        await t.SeedEventAsync(organiserId: "org-2");
        var reports = new ReportService(t.Db);
        Assert.Equal(1, (await reports.GetDashboardAsync("org-1", false, default)).TotalEvents);
        Assert.Equal(2, (await reports.GetDashboardAsync("admin", true, default)).TotalEvents);
    }
}
