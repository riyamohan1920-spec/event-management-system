using EventManagement.Domain.Entities;

namespace EventManagement.Application.Dtos;

public record EventRequest(string Title, string Description, EventCategory Category, string Venue,
    DateTime StartUtc, DateTime EndUtc, int Capacity);

public record EventDto(int Id, string Title, string Description, string Category, string Venue,
    DateTime StartUtc, DateTime EndUtc, int Capacity, int ConfirmedCount, int WaitlistCount,
    int SeatsLeft, string Status, string OrganiserId);

public record BookingDto(int Id, int EventId, string EventTitle, DateTime EventStartUtc, string Status,
    DateTime BookedUtc, bool Attended, int? WaitlistPosition);

public record AttendeeDto(int BookingId, string UserId, string Status, DateTime BookedUtc, bool Attended);

public record NotificationDto(int Id, string Message, DateTime CreatedUtc, bool IsRead);

public record EventStatDto(int EventId, string Title, DateTime StartUtc, int Capacity, int Confirmed, int Waitlisted);

public record DashboardDto(int TotalEvents, int PublishedEvents, int CancelledEvents, int ConfirmedBookings,
    int WaitlistedBookings, double AverageFillRatePercent, List<EventStatDto> UpcomingEvents);

public record AttendanceReportDto(int EventId, string Title, int Confirmed, int Attended, int NoShows,
    double AttendanceRatePercent);
