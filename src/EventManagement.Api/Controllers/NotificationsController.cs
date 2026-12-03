using EventManagement.Api.Extensions;
using EventManagement.Application.Dtos;
using EventManagement.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController(INotificationService notifications) : ControllerBase
{
    [HttpGet] public Task<List<NotificationDto>> List(CancellationToken ct) => notifications.GetMineAsync(User.UserId(), ct);

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> Read(int id, CancellationToken ct) { await notifications.MarkReadAsync(id, User.UserId(), ct); return NoContent(); }

    [HttpPost("read-all")]
    public async Task<IActionResult> ReadAll(CancellationToken ct) { await notifications.MarkAllReadAsync(User.UserId(), ct); return NoContent(); }
}
