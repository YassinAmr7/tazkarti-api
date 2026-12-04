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
        int confirmed = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.Confirmed);
        int cancelled = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.Cancelled);

        // revenue counts confirmed bookings only
        decimal totalRevenue = await _context.Bookings
            .Where(b => b.Status == BookingStatus.Confirmed)
            .SumAsync(b => b.TotalPrice);

        int ticketsSold = await _context.BookingSeats
            .CountAsync(bs => bs.Booking.Status == BookingStatus.Confirmed);

        int totalEvents = await _context.Events.CountAsync();
        int activeEvents = await _context.Events.CountAsync(e => e.IsActive);
        int totalClients = await _context.Users.CountAsync(u => u.Role == UserRole.Client);

        // per-event numbers in one query, so there is no extra query per event
        List<EventStatsDto> rows = await _context.Events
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

        int allBookedSeats = 0;
        int allSeats = 0;

        foreach (EventStatsDto row in rows)
        {
            row.OccupancyRate = Rate(row.BookedSeats, row.TotalSeats);
            allBookedSeats += row.BookedSeats;
            allSeats += row.TotalSeats;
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
            OverallOccupancyRate = Rate(allBookedSeats, allSeats),
            EventBreakdown = rows
        };
    }

    // booked / total, between 0 and 1 and rounded to 3 decimals; 0 when there are no seats
    private static double Rate(int booked, int total)
    {
        if (total == 0)
        {
            return 0;
        }

        return Math.Round((double)booked / total, 3);
    }
}
