namespace EventManagement.Domain.Entities;

/// <summary>In-app notification (booking confirmation, reminder, cancellation alert).</summary>
public class Notification
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; }
}
