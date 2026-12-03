namespace EventManagement.Domain.Entities;

public enum EventCategory { Conference, Training, Workshop, Webinar, Hackathon, Cultural }

/// <summary>Draft -> Published -> Completed, or Cancelled from Draft/Published.</summary>
public enum EventStatus { Draft, Published, Completed, Cancelled }

public enum BookingStatus { Confirmed, Waitlisted, Cancelled }
