using Microsoft.EntityFrameworkCore;
using Tazkarti.API.Models.Entities;
using Tazkarti.API.Models.Enums;

namespace Tazkarti.API.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await context.Database.MigrateAsync();

        if (!await context.Users.AnyAsync())
        {
            context.Users.AddRange(
                new User
                {
                    FullName = "System Admin",
                    Email = "admin@tazkarti.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123", workFactor: 11),
                    Role = UserRole.Admin
                },
                new User
                {
                    FullName = "Test Client",
                    Email = "client@tazkarti.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Client@123", workFactor: 11),
                    Role = UserRole.Client
                });
        }

        await AddSampleEventsAsync(context);
        await context.SaveChangesAsync();
    }

    // Runs once per database: a fresh one gets every sample event, an older one gets the missing ones.
    // Bookings, seats, prices and dates of events that already exist are left alone.
    private static async Task AddSampleEventsAsync(AppDbContext context)
    {
        if (await context.Events.AnyAsync(e => e.Title == "Avengers: Doomsday"))
            return;

        var existing = await context.Events.ToListAsync();

        foreach (var sample in SampleEvents.All)
        {
            // The comedy night was seeded under a generic name before.
            var match = existing.FirstOrDefault(e => e.Title == sample.Title
                || (e.Title == "Stand-up Comedy Night" && sample.Title.StartsWith("Bassem Youssef")));

            if (match is null)
            {
                var ev = CreateEvent(sample.Title, sample.Description, sample.Category,
                    sample.Location, sample.Date, sample.Price, sample.Rows, sample.SeatsPerRow);
                ev.ImageUrl = sample.ImageUrl;
                context.Events.Add(ev);
            }
            else if (string.IsNullOrEmpty(match.ImageUrl))
            {
                match.Title = sample.Title;
                match.Description = sample.Description;
                match.ImageUrl = sample.ImageUrl;
            }
        }
    }

    private static Event CreateEvent(string title, string description, EventCategory category,
        string location, DateTime date, decimal price, int rows, int seatsPerRow)
    {
        var ev = new Event
        {
            Title = title,
            Description = description,
            Category = category,
            Location = location,
            EventDate = date,
            TicketPrice = price,
            TotalRows = rows,
            SeatsPerRow = seatsPerRow
        };

        for (var r = 0; r < rows; r++)
        {
            var rowLabel = ((char)('A' + r)).ToString();
            for (var s = 1; s <= seatsPerRow; s++)
                ev.Seats.Add(new Seat { RowLabel = rowLabel, SeatNumber = s });
        }

        return ev;
    }
}
