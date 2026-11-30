using Microsoft.EntityFrameworkCore;
using Tazkarti.API.Common;
using Tazkarti.API.Common.Exceptions;
using Tazkarti.API.Data;
using Tazkarti.API.DTOs.Common;
using Tazkarti.API.DTOs.Events;
using Tazkarti.API.Models.Entities;
using Tazkarti.API.Services.Interfaces;

namespace Tazkarti.API.Services.Implementations;

public class EventService : IEventService
{
    private readonly AppDbContext _context;

    public EventService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<EventSummaryDto>> GetEventsAsync(EventQueryParameters query)
    {
        var events = _context.Events.AsNoTracking().Where(e => e.IsActive);

        return await ApplyFilters(events, query)
            .OrderBy(e => e.EventDate)
            .ThenBy(e => e.EventId)
            .Select(e => new EventSummaryDto
            {
                EventId = e.EventId,
                Title = e.Title,
                Location = e.Location,
                EventDate = e.EventDate,
                TicketPrice = e.TicketPrice,
                AvailableSeats = e.Seats.Count(s => !s.IsBooked)
            })
            .ToPagedResultAsync(query);
    }

    public async Task<EventDetailDto> GetEventByIdAsync(int eventId)
    {
        return await _context.Events
                   .AsNoTracking()
                   .Where(e => e.EventId == eventId && e.IsActive)
                   .Select(e => new EventDetailDto
                   {
                       EventId = e.EventId,
                       Title = e.Title,
                       Description = e.Description,
                       Location = e.Location,
                       EventDate = e.EventDate,
                       TicketPrice = e.TicketPrice,
                       IsActive = e.IsActive,
                       TotalRows = e.TotalRows,
                       SeatsPerRow = e.SeatsPerRow,
                       TotalSeats = e.Seats.Count(),
                       AvailableSeats = e.Seats.Count(s => !s.IsBooked),
                       CreatedAt = e.CreatedAt
                   })
                   .FirstOrDefaultAsync()
               ?? throw new NotFoundException("Event not found.");
    }

    public async Task<List<SeatDto>> GetSeatsAsync(int eventId)
    {
        var exists = await _context.Events.AnyAsync(e => e.EventId == eventId && e.IsActive);
        if (!exists)
            throw new NotFoundException("Event not found.");

        return await _context.Seats
            .AsNoTracking()
            .Where(s => s.EventId == eventId)
            .OrderBy(s => s.RowLabel)
            .ThenBy(s => s.SeatNumber)
            .Select(s => new SeatDto
            {
                SeatId = s.SeatId,
                RowLabel = s.RowLabel,
                SeatNumber = s.SeatNumber,
                IsBooked = s.IsBooked
            })
            .ToListAsync();
    }

    // search on title/location and an inclusive date range, shared by the public and admin lists
    private static IQueryable<Event> ApplyFilters(IQueryable<Event> events, EventQueryParameters query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{EscapeLikePattern(query.Search.Trim())}%";
            events = events.Where(e =>
                EF.Functions.ILike(e.Title, pattern) || EF.Functions.ILike(e.Location, pattern));
        }

        var startDate = query.StartDate.HasValue ? ToUtcDate(query.StartDate.Value) : (DateTime?)null;
        var endDate = query.EndDate.HasValue ? ToUtcDate(query.EndDate.Value) : (DateTime?)null;

        if (startDate > endDate)
            throw new ValidationException("Start date must be before or equal to end date.");

        if (startDate.HasValue)
            events = events.Where(e => e.EventDate >= startDate.Value);

        if (endDate.HasValue)
        {
            var endExclusive = endDate.Value.AddDays(1);
            events = events.Where(e => e.EventDate < endExclusive);
        }

        return events;
    }

    // npgsql only accepts UTC values for timestamptz columns
    private static DateTime ToUtcDate(DateTime value)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
        return utc.Date;
    }

    private static string EscapeLikePattern(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
