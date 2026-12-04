// Services/Implementations/StatsService.cs
using Microsoft.EntityFrameworkCore;
using Tazkarti.API.Data;
using Tazkarti.API.DTOs.Admin;
using Tazkarti.API.Models.Enums;
using Tazkarti.API.Services.Interfaces;

namespace Tazkarti.API.Services.Implementations;

public class StatsService : IStatsService
{
    private readonly AppDbContext _context;

    public StatsService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AdminStatsDto> GetStatsAsync()
    {
        // booking counts by status (one query)
        var bookingCounts = await _context.Bookings
            .AsNoTracking()
            .GroupBy(b => b.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int confirmed = bookingCounts.FirstOrDefault(x => x.Status == BookingStatus.Confirmed)?.Count ?? 0;
        int cancelled = bookingCounts.FirstOrDefault(x => x.Status == BookingStatus.Cancelled)?.Count ?? 0;

        // revenue counts confirmed bookings only
        decimal totalRevenue = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.Status == BookingStatus.Confirmed)
            .SumAsync(b => b.TotalPrice);

        int ticketsSold = await _context.BookingSeats
            .AsNoTracking()
            .CountAsync(bs => bs.Booking.Status == BookingStatus.Confirmed);

        int totalEvents = await _context.Events.CountAsync();
        int activeEvents = await _context.Events.CountAsync(e => e.IsActive);
        int totalClients = await _context.Users.CountAsync(u => u.Role == UserRole.Client);

        // per-event numbers (one query, no N+1)
        var rows = await _context.Events
            .AsNoTracking()
            .OrderBy(e => e.EventDate)
            .ThenBy(e => e.EventId)
            .Select(e => new EventStatsDto
            {
                EventId = e.EventId,
                Title = e.Title,
                EventDate = e.EventDate,
                IsActive = e.IsActive,
                TotalSeats = e.Seats.Count(),
                BookedSeats = e.Seats.Count(s => s.IsBooked),
                Revenue = e.Bookings
                    .Where(b => b.Status == BookingStatus.Confirmed)
                    .Sum(b => b.TotalPrice),
                ConfirmedBookings = e.Bookings.Count(b => b.Status == BookingStatus.Confirmed)
            })
            .ToListAsync();

        foreach (EventStatsDto row in rows)
        {
            row.OccupancyRate = Rate(row.BookedSeats, row.TotalSeats);
        }

        return new AdminStatsDto
        {
            TotalRevenue = totalRevenue,
            ConfirmedBookings = confirmed,
            CancelledBookings = cancelled,
            TicketsSold = ticketsSold,
            TotalEvents = totalEvents,
            ActiveEvents = activeEvents,
            TotalClients = totalClients,
            OverallOccupancyRate = Rate(rows.Sum(r => r.BookedSeats), rows.Sum(r => r.TotalSeats)),
            EventBreakdown = rows
        };
    }

    // between 0 and 1, rounded to 3 decimals like the contract example; 0 when there are no seats
    private static double Rate(int booked, int total) =>
        total == 0 ? 0 : Math.Round((double)booked / total, 3);
}