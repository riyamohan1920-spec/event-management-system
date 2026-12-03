using EventManagement.Api.Extensions;
using EventManagement.Api.Models;
using EventManagement.Application.Dtos;
using EventManagement.Application.Services;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize]
public class BookingsController(IBookingService bookings) : ControllerBase
{
    [HttpPost]
    public Task<BookingDto> Book(BookRequest req, CancellationToken ct) => bookings.BookAsync(req.EventId, User.UserId(), ct);

    [HttpGet("mine")]
    public Task<List<BookingDto>> Mine(CancellationToken ct) => bookings.GetMineAsync(User.UserId(), ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await bookings.CancelAsync(id, User.UserId(), User.IsAdmin(), ct);
        return NoContent();
    }

    [HttpPut("{id:int}/attendance"), Authorize(Roles = $"{Roles.Organiser},{Roles.SuperAdmin}")]
    public async Task<IActionResult> Attendance(int id, AttendanceRequest req, CancellationToken ct)
    {
        await bookings.MarkAttendanceAsync(id, req.Attended, User.UserId(), User.IsAdmin(), ct);
        return NoContent();
    }
}
