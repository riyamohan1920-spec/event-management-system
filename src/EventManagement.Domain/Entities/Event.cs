namespace EventManagement.Domain.Entities;

public class Event
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public EventCategory Category { get; set; }
    public string Venue { get; set; } = "";
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public int Capacity { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Draft;

    /// <summary>Identity user id of the organiser who owns the event.</summary>
    public string OrganiserId { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public List<Booking> Bookings { get; set; } = new();
}
