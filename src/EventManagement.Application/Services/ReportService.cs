using EventManagement.Application.Common;
using EventManagement.Application.Dtos;
using EventManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Application.Services;

public interface IReportService
{
    Task<DashboardDto> GetDashboardAsync(string userId, bool isAdmin, CancellationToken ct);
    Task<AttendanceReportDto> GetAttendanceAsync(int eventId, string userId, bool isAdmin, CancellationToken ct);
}

public class ReportService(IAppDbContext db) : IReportService
{
    public async Task<DashboardDto> GetDashboardAsync(string userId, bool isAdmin, CancellationToken ct)
    {
        var stats = await db.Events.AsNoTracking()
            .Where(e => isAdmin || e.OrganiserId == userId)
            .Select(e => new
            {
                e.Id, e.Title, e.StartUtc, e.Capacity, e.Status,
                Confirmed = e.Bookings.Count(b => b.Status == BookingStatus.Confirmed),
                Waitlisted = e.Bookings.Count(b => b.Status == BookingStatus.Waitlisted)
            }).ToListAsync(ct);

        var published = stats.Where(s => s.Status == EventStatus.Published).ToList();
        var fill = published.Count == 0 ? 0 : published.Average(s => 100.0 * s.Confirmed / s.Capacity);
        var upcoming = published.Where(s => s.StartUtc > DateTime.UtcNow).OrderBy(s => s.StartUtc).Take(5)
            .Select(s => new EventStatDto(s.Id, s.Title, s.StartUtc, s.Capacity, s.Confirmed, s.Waitlisted)).ToList();

        return new DashboardDto(stats.Count, published.Count, stats.Count(s => s.Status == EventStatus.Cancelled),
            stats.Sum(s => s.Confirmed), stats.Sum(s => s.Waitlisted), Math.Round(fill, 1), upcoming);
    }

    public async Task<AttendanceReportDto> GetAttendanceAsync(int eventId, string userId, bool isAdmin, CancellationToken ct)
    {
        var ev = await db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId, ct)
                 ?? throw new NotFoundException("Event not found.");
        if (!isAdmin && ev.OrganiserId != userId) throw new ForbiddenException("You can only view reports for your own events.");

        var confirmed = await db.Bookings.CountAsync(b => b.EventId == eventId && b.Status == BookingStatus.Confirmed, ct);
        var attended = await db.Bookings.CountAsync(
            b => b.EventId == eventId && b.Status == BookingStatus.Confirmed && b.Attended, ct);
        var rate = confirmed == 0 ? 0 : Math.Round(100.0 * attended / confirmed, 1);
        return new AttendanceReportDto(ev.Id, ev.Title, confirmed, attended, confirmed - attended, rate);
    }
}
