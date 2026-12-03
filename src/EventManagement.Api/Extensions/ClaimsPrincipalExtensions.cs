using System.Security.Claims;
using EventManagement.Domain.Constants;

namespace EventManagement.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string UserId(this ClaimsPrincipal user) =>
        user.FindFirstValue("sub") ?? throw new UnauthorizedAccessException("Missing user id claim.");

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(Roles.SuperAdmin);
}
