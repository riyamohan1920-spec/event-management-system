using System.ComponentModel.DataAnnotations;

namespace EventManagement.Api.Models;

public class RegisterRequest
{
    [Required, MaxLength(150)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(8)] public string Password { get; set; } = "";
}
public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}
public class ForgotPasswordRequest { [Required, EmailAddress] public string Email { get; set; } = ""; }
public class ResetPasswordRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Token { get; set; } = "";
    [Required, MinLength(8)] public string NewPassword { get; set; } = "";
}
public class UpdateProfileRequest { [Required, MaxLength(150)] public string FullName { get; set; } = ""; }
public class ChangeRoleRequest { [Required] public string Role { get; set; } = ""; }
public class AttendanceRequest { public bool Attended { get; set; } }
public class BookRequest { public int EventId { get; set; } }

public record UserInfo(string Id, string FullName, string Email, string[] Roles);
public record AuthResponse(string Token, DateTime ExpiresUtc, UserInfo User);
public record AttendeeResponse(int BookingId, string UserId, string FullName, string Email, string Status, DateTime BookedUtc, bool Attended);
