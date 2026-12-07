**Live demo:** https://eventmgmt-riya-hnghagghgvgxbpfp.centralindia-01.azurewebsites.net
# XYZ Events - Event Management System

Individual capstone project for **Wipro COE - .NET Full Stack**. A full-stack platform that replaces Excel/e-mail based
event management at *XYZ Events Pvt Ltd*: users register, organisers publish events, participants book seats (with automatic
waitlist), and admins manage roles and see reports.

**Stack:** ASP.NET Core 8 Web API (Clean Architecture) · EF Core + SQL Server / Azure SQL (SQLite for zero-install local dev) ·
ASP.NET Identity + JWT · React 18 (Vite) · xUnit · GitHub Actions · Azure App Service.

## Features (mapped to the capstone requirements)

| Module | Implemented |
|---|---|
| User management | Register, login, password reset (token flow), profile update, JWT auth, role-based authorization |
| Roles | `SuperAdmin` (users/roles, all reports), `Organiser` (own events, bookings, attendance), `Participant` (browse, book, cancel) |
| Events | Create/edit/delete (drafts), publish, cancel, complete, categories, capacity tracking, status lifecycle `Draft -> Published -> Completed / Cancelled` |
| Bookings | Book, cancel, history, **capacity validation, automatic waitlist, auto-promotion** when a seat frees up or capacity grows |
| Notifications | In-app: booking confirmation, waitlist promotion, cancellation alerts, 24h event reminders (background worker) |
| Reports | Dashboard API (events, bookings, fill rate, upcoming) and per-event attendance report |

## Run it locally (no database install needed)

Prerequisites: .NET 8 SDK, Node 20+.

```bash
# 1. API  ->  http://localhost:5080  (Swagger at /swagger). Uses SQLite + seeded demo data in Development.
dotnet run --project src/EventManagement.Api

# 2. Frontend (new terminal)  ->  http://localhost:5173
cd frontend && npm install && npm run dev
```

Seeded demo accounts (Development only):

| Role | Email | Password |
|---|---|---|
| SuperAdmin | admin@xyzevents.local | Admin@12345 |
| Organiser | organiser@xyzevents.local | Organiser@12345 |
| Participant | participant@xyzevents.local | Participant@12345 |

> The `appsettings.Development.json` key and demo passwords are for local use only. Real environments get secrets from
> Azure App Settings / Key Vault / `dotnet user-secrets` - never commit them.

## Tests

```bash
dotnet test
```
Service-level xUnit tests run against an in-memory SQLite database: capacity & waitlist rules, promotion on cancel,
authorization (ownership) checks, reminders and reports.

## Using SQL Server / Azure SQL

Set `Database:Provider=SqlServer` and `ConnectionStrings:Default`, then create the initial migration once and commit it:

```bash
dotnet tool install --global dotnet-ef
# bash
Database__Provider=SqlServer ConnectionStrings__Default="Server=localhost;Database=EventMgmt;Trusted_Connection=True;TrustServerCertificate=True" \
dotnet ef migrations add InitialCreate -p src/EventManagement.Infrastructure -s src/EventManagement.Api -o Persistence/Migrations
```
(PowerShell: set `$env:Database__Provider` and `$env:ConnectionStrings__Default` first.) Migrations are applied automatically at startup.

## Configuration

| Setting | Purpose |
|---|---|
| `ConnectionStrings:Default` | Database connection (Azure: App Service -> Connection strings / Key Vault reference) |
| `Database:Provider` | `SqlServer` (default) or `Sqlite` |
| `Jwt:Key` (>= 32 chars), `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiryMinutes` | Token signing |
| `Cors:AllowedOrigins` | Allowed browser origins (only needed when the SPA is hosted elsewhere) |
| `Seed:AdminEmail` / `Seed:AdminPassword` | Creates the first SuperAdmin on startup (set once in Azure) |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Enables Application Insights |
| `Swagger:Enabled` | Swagger UI toggle |

Health endpoint: `GET /health`.

## Repository layout

```
src/
  EventManagement.Domain          entities, enums, role constants (no dependencies)
  EventManagement.Application     use-case services, DTOs, IAppDbContext (business rules live here)
  EventManagement.Infrastructure  EF Core DbContext, Identity, JWT, seeding
  EventManagement.Api             controllers, auth wiring, middleware, background worker, serves the SPA
tests/EventManagement.Tests       xUnit tests
frontend/                         React (Vite) SPA with role-based routing
docs/                             architecture, Azure deployment, Git workflow, capstone checklist
.github/workflows/                ci.yml (build+test), deploy.yml (Azure on main)
```

## Docs
[Architecture](docs/ARCHITECTURE.md) · [Azure deployment](docs/AZURE_DEPLOYMENT.md) · [Git workflow](docs/GIT_WORKFLOW.md) · [Capstone checklist](docs/CAPSTONE_CHECKLIST.md)

## Known limitations / future work
- Booking uses read-then-write capacity checks; under heavy concurrency add a transaction/row-version guard.
- Password-reset tokens are logged (and returned in Development) because no e-mail provider is configured - plug in an `IEmailSender`.
- JWT is kept in `localStorage` for simplicity; an HttpOnly-cookie flow would be more robust.
