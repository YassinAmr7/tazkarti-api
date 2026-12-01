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

        if (await context.Users.AnyAsync())
            return;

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

        var today = DateTime.UtcNow.Date;

        context.Events.AddRange(
            CreateEvent("Al Ahly vs Zamalek", "Egyptian Premier League derby.", EventCategory.Sports,
                "Cairo International Stadium", today.AddDays(14).AddHours(18), 150m, 10, 20),
            CreateEvent("Amr Diab Live", "New Year's concert.", EventCategory.Concerts,
                "New Administrative Capital Arena", today.AddDays(30).AddHours(20), 1200m, 8, 15),
            CreateEvent("Stand-up Comedy Night", "An evening with local comedians.", EventCategory.Theatre,
                "El Sawy Culturewheel, Zamalek", today.AddDays(7).AddHours(19), 250m, 5, 10));

        await context.SaveChangesAsync();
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
