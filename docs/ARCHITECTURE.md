# Architecture notes

## Layers (Clean Architecture)
`Api -> Application -> Domain` and `Infrastructure -> Application -> Domain`. Dependencies point inward.

- **Domain** - `Event`, `Booking`, `Notification`, enums, `Roles`. No framework references.
- **Application** - services (`EventService`, `BookingService`, `ReportService`, `NotificationService`) hold all business rules and talk to
  the database through `IAppDbContext`. Errors are domain exceptions (`NotFound`, `Conflict`, `Forbidden`, `Validation`) mapped to HTTP codes by one middleware.
- **Infrastructure** - `AppDbContext : IdentityDbContext` implementing `IAppDbContext`, JWT creation, DB seeding, provider selection (SQL Server / SQLite).
- **Api** - thin controllers (authorization + HTTP mapping only), `ReminderWorker` (`BackgroundService`), static hosting of the React build.

## Data model
```
AspNetUsers (ApplicationUser: FullName) --< roles (AspNetUserRoles)
Event (Id, Title, Description, Category, Venue, StartUtc, EndUtc, Capacity, Status, OrganiserId)
  1 --- * Booking (EventId, UserId, Status[Confirmed|Waitlisted|Cancelled], BookedUtc, Attended, ReminderSent)
Notification (UserId, Message, CreatedUtc, IsRead)
```
`OrganiserId` / `UserId` are Identity user ids (no cross-context FK, keeping Domain free of Identity types).

## Authentication & authorization
- Register always creates a **Participant**; only a SuperAdmin can promote users (`PUT /api/users/{id}/role`).
- Login returns a signed JWT (HS256) with `sub`, `email`, `name`, `role` claims. Key comes from configuration, never source code.
- Controllers use `[Authorize(Roles=...)]`; services additionally enforce **ownership** (an organiser can only manage their own events; SuperAdmin can manage all).
- React hides UI by role, but the API is the real gatekeeper.

## Key decisions
| Decision | Why |
|---|---|
| Waitlist ordered by `BookedUtc, Id`; promotion in `WaitlistPromoter` | One place for the rule; reused on cancel and capacity increase |
| Capacity can't drop below confirmed bookings | Prevents silently overbooking |
| Only Draft events can be deleted; others are cancelled | Keeps booking history and notifies participants |
| SQLite for local dev, SQL Server/Azure SQL for deployed environments | Zero-install start; production parity via migrations |
| SPA served from API `wwwroot` | One App Service, no CORS, one deployment |
| Password reset never reveals if an email exists | Avoids account enumeration |

## Booking flow
`POST /api/bookings {eventId}` -> event must be Published and not started -> reject duplicate active booking -> `Confirmed` if seats remain else `Waitlisted` -> notification.
`DELETE /api/bookings/{id}` -> cancel -> if a confirmed seat was freed, promote oldest waitlisted booking + notify.
