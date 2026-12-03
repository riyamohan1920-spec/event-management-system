using EventManagement.Api.Extensions;
using EventManagement.Application.Dtos;
using EventManagement.Application.Services;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = $"{Roles.Organiser},{Roles.SuperAdmin}")]
public class ReportsController(IReportService reports) : ControllerBase
{
    [HttpGet("dashboard")]
    public Task<DashboardDto> Dashboard(CancellationToken ct) => reports.GetDashboardAsync(User.UserId(), User.IsAdmin(), ct);

    [HttpGet("events/{id:int}/attendance")]
    public Task<AttendanceReportDto> Attendance(int id, CancellationToken ct) =>
        reports.GetAttendanceAsync(id, User.UserId(), User.IsAdmin(), ct);
}
