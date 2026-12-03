namespace EventManagement.Domain.Entities;

public class Booking
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    /// <summary>Identity user id of the participant.</summary>
    public string UserId { get; set; } = "";
    public BookingStatus Status { get; set; }
    public DateTime BookedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CancelledUtc { get; set; }
    public bool Attended { get; set; }
    public bool ReminderSent { get; set; }
}
