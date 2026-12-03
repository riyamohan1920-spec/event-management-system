namespace EventManagement.Application.Common;

public abstract class AppException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
public class ValidationException(string message) : AppException(message, 400);
public class ForbiddenException(string message = "You do not have access to this resource.") : AppException(message, 403);
public class NotFoundException(string message) : AppException(message, 404);
public class ConflictException(string message) : AppException(message, 409);
