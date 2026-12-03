using EventManagement.Api.Extensions;
using EventManagement.Api.Models;
using EventManagement.Domain.Constants;
using EventManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.SuperAdmin)]
public class UsersController(UserManager<ApplicationUser> users) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<UserInfo>>> List()
    {
        var all = await users.Users.OrderBy(u => u.Email).ToListAsync();
        var result = new List<UserInfo>();
        foreach (var u in all)
            result.Add(new UserInfo(u.Id, u.FullName, u.Email ?? "", (await users.GetRolesAsync(u)).ToArray()));
        return result;
    }

    /// <summary>Sets the user's single role (replaces existing roles).</summary>
    [HttpPut("{id}/role")]
    public async Task<ActionResult<UserInfo>> SetRole(string id, ChangeRoleRequest req)
    {
        if (!Roles.All.Contains(req.Role)) return BadRequest(new { error = $"Role must be one of: {string.Join(", ", Roles.All)}." });
        if (id == User.UserId() && req.Role != Roles.SuperAdmin)
            return BadRequest(new { error = "You cannot remove your own SuperAdmin role." });

        var user = await users.FindByIdAsync(id);
        if (user == null) return NotFound(new { error = "User not found." });

        var current = await users.GetRolesAsync(user);
        await users.RemoveFromRolesAsync(user, current);
        await users.AddToRoleAsync(user, req.Role);
        return new UserInfo(user.Id, user.FullName, user.Email ?? "", new[] { req.Role });
    }
}
