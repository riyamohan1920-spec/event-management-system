using EventManagement.Api.Extensions;
using EventManagement.Api.Models;
using EventManagement.Domain.Constants;
using EventManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(UserManager<ApplicationUser> users, IJwtTokenService tokens,
    IHostEnvironment env, ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>Public sign-up. New accounts are always Participants; admins can promote them later.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req)
    {
        var user = new ApplicationUser { UserName = req.Email, Email = req.Email, FullName = req.FullName.Trim() };
        var result = await users.CreateAsync(user, req.Password);
        if (!result.Succeeded) return BadRequest(new { error = string.Join(" ", result.Errors.Select(e => e.Description)) });
        await users.AddToRoleAsync(user, Roles.Participant);
        return Ok(await BuildAuthAsync(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
    {
        var user = await users.FindByEmailAsync(req.Email);
        if (user == null || !await users.CheckPasswordAsync(user, req.Password))
        {
            if (user != null) await users.AccessFailedAsync(user);
            return Unauthorized(new { error = "Invalid email or password." });
        }
        if (await users.IsLockedOutAsync(user)) return StatusCode(423, new { error = "Account locked. Try again later." });
        await users.ResetAccessFailedCountAsync(user);
        return Ok(await BuildAuthAsync(user));
    }

    /// <summary>Always returns 200 so the endpoint cannot be used to discover registered emails.</summary>
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest req)
    {
        var user = await users.FindByEmailAsync(req.Email);
        if (user == null) return Ok(new { message = "If the account exists, a reset token has been sent." });

        var token = await users.GeneratePasswordResetTokenAsync(user);
        // No email provider is wired up: log the token. Replace with an IEmailSender (e.g. SendGrid / ACS) for production.
        logger.LogInformation("Password reset token for {Email}: {Token}", req.Email, token);
        return Ok(new
        {
            message = "If the account exists, a reset token has been sent.",
            devToken = env.IsDevelopment() ? token : null
        });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest req)
    {
        var user = await users.FindByEmailAsync(req.Email);
        if (user == null) return BadRequest(new { error = "Invalid reset request." });
        var result = await users.ResetPasswordAsync(user, req.Token, req.NewPassword);
        if (!result.Succeeded) return BadRequest(new { error = string.Join(" ", result.Errors.Select(e => e.Description)) });
        return Ok(new { message = "Password has been reset." });
    }

    [Authorize, HttpGet("me")]
    public async Task<ActionResult<UserInfo>> Me()
    {
        var user = await users.FindByIdAsync(User.UserId());
        return user == null ? Unauthorized() : Ok(await ToInfoAsync(user));
    }

    [Authorize, HttpPut("me")]
    public async Task<ActionResult<UserInfo>> UpdateProfile(UpdateProfileRequest req)
    {
        var user = await users.FindByIdAsync(User.UserId());
        if (user == null) return Unauthorized();
        user.FullName = req.FullName.Trim();
        await users.UpdateAsync(user);
        return Ok(await ToInfoAsync(user));
    }

    private async Task<UserInfo> ToInfoAsync(ApplicationUser u) =>
        new(u.Id, u.FullName, u.Email ?? "", (await users.GetRolesAsync(u)).ToArray());

    private async Task<AuthResponse> BuildAuthAsync(ApplicationUser user)
    {
        var info = await ToInfoAsync(user);
        var (token, expires) = tokens.CreateToken(user, info.Roles);
        return new AuthResponse(token, expires, info);
    }
}
