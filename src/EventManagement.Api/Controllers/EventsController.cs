using EventManagement.Api.Extensions;
using EventManagement.Api.Models;
using EventManagement.Application.Dtos;
using EventManagement.Application.Services;
using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Api.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController(IEventService events, IBookingService bookings,
    UserManager<ApplicationUser> users) : ControllerBase
{
    private const string Manage = $"{Roles.Organiser},{Roles.SuperAdmin}";

    /// <summary>Public catalogue of upcoming published events.</summary>
    [HttpGet, AllowAnonymous]
    public Task<List<EventDto>> Search([FromQuery] string? search, [FromQuery] EventCategory? category, CancellationToken ct) =>
        events.SearchPublishedAsync(search, category, ct);

    /// <summary>Events the caller manages (all events for SuperAdmin).</summary>
    [HttpGet("mine"), Authorize(Roles = Manage)]
    public Task<List<EventDto>> Mine(CancellationToken ct) => events.GetManagedAsync(User.UserId(), User.IsAdmin(), ct);

    [HttpGet("{id:int}"), AllowAnonymous]
    public Task<EventDto> Get(int id, CancellationToken ct) =>
        events.GetAsync(id, User.Identity?.IsAuthenticated == true ? User.UserId() : null, User.IsAdmin(), ct);

    [HttpPost, Authorize(Roles = Manage)]
    public async Task<ActionResult<EventDto>> Create(EventRequest req, CancellationToken ct)
    {
        var created = await events.CreateAsync(req, User.UserId(), ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}"), Authorize(Roles = Manage)]
    public Task<EventDto> Update(int id, EventRequest req, CancellationToken ct) =>
        events.UpdateAsync(id, req, User.UserId(), User.IsAdmin(), ct);

    [HttpPost("{id:int}/publish"), Authorize(Roles = Manage)]
    public Task<EventDto> Publish(int id, CancellationToken ct) => events.PublishAsync(id, User.UserId(), User.IsAdmin(), ct);

    [HttpPost("{id:int}/complete"), Authorize(Roles = Manage)]
    public Task<EventDto> Complete(int id, CancellationToken ct) => events.CompleteAsync(id, User.UserId(), User.IsAdmin(), ct);

    [HttpPost("{id:int}/cancel"), Authorize(Roles = Manage)]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await events.CancelAsync(id, User.UserId(), User.IsAdmin(), ct);
        return NoContent();
    }

    [HttpDelete("{id:int}"), Authorize(Roles = Manage)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await events.DeleteAsync(id, User.UserId(), User.IsAdmin(), ct);
        return NoContent();
    }

    [HttpGet("{id:int}/attendees"), Authorize(Roles = Manage)]
    public async Task<List<AttendeeResponse>> Attendees(int id, CancellationToken ct)
    {
        var list = await bookings.GetAttendeesAsync(id, User.UserId(), User.IsAdmin(), ct);
        var ids = list.Select(a => a.UserId).Distinct().ToList();
        var names = await users.Users.Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new { u.FullName, u.Email }, ct);
        return list.Select(a => new AttendeeResponse(a.BookingId, a.UserId,
            names.GetValueOrDefault(a.UserId)?.FullName ?? "Unknown", names.GetValueOrDefault(a.UserId)?.Email ?? "",
            a.Status, a.BookedUtc, a.Attended)).ToList();
    }
}
