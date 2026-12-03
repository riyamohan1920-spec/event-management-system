using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EventManagement.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider sp, IConfiguration config)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        // Use migrations when they exist (SQL Server / Azure SQL); otherwise create the schema directly (SQLite dev).
        if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
        else await db.Database.EnsureCreatedAsync();

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles.All)
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var adminEmail = config["Seed:AdminEmail"];
        var adminPassword = config["Seed:AdminPassword"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
            await EnsureUserAsync(users, logger, adminEmail, "System Admin", adminPassword, Roles.SuperAdmin);

        if (config.GetValue<bool>("Seed:DemoData") && !await db.Events.AnyAsync())
        {
            var organiser = await EnsureUserAsync(users, logger, "organiser@xyzevents.local", "Olivia Organiser", "Organiser@12345", Roles.Organiser);
            await EnsureUserAsync(users, logger, "participant@xyzevents.local", "Paul Participant", "Participant@12345", Roles.Participant);
            var now = DateTime.UtcNow.Date;
            db.Events.AddRange(
                new Event { Title = "Cloud Native Conference", Description = "A day of talks on Azure, containers and CI/CD.", Category = EventCategory.Conference, Venue = "Main Auditorium", StartUtc = now.AddDays(14).AddHours(9), EndUtc = now.AddDays(14).AddHours(17), Capacity = 200, Status = EventStatus.Published, OrganiserId = organiser.Id },
                new Event { Title = ".NET Hands-on Workshop", Description = "Build a Web API with EF Core and JWT.", Category = EventCategory.Workshop, Venue = "Lab 2", StartUtc = now.AddDays(7).AddHours(10), EndUtc = now.AddDays(7).AddHours(14), Capacity = 2, Status = EventStatus.Published, OrganiserId = organiser.Id },
                new Event { Title = "Internal Hackathon", Description = "24-hour build sprint.", Category = EventCategory.Hackathon, Venue = "Innovation Hub", StartUtc = now.AddDays(30).AddHours(9), EndUtc = now.AddDays(31).AddHours(9), Capacity = 50, Status = EventStatus.Draft, OrganiserId = organiser.Id });
            await db.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(UserManager<ApplicationUser> users, ILogger logger,
        string email, string fullName, string password, string role)
    {
        var user = await users.FindByEmailAsync(email);
        if (user != null) return user;
        user = new ApplicationUser { UserName = email, Email = email, FullName = fullName, EmailConfirmed = true };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not seed {email}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        await users.AddToRoleAsync(user, role);
        logger.LogInformation("Seeded {Role} account {Email}", role, email);
        return user;
    }
}
