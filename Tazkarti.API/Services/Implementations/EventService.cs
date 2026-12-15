using Microsoft.EntityFrameworkCore;
using Tazkarti.API.Common;
using Tazkarti.API.Common.Exceptions;
using Tazkarti.API.Data;
using Tazkarti.API.DTOs.Common;
using Tazkarti.API.DTOs.Events;
using Tazkarti.API.Models.Entities;
using Tazkarti.API.Models.Enums;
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
        // the public catalog only lists events that can still be booked
        DateTime now = DateTime.UtcNow;
        var events = _context.Events
            .AsNoTracking()
            .Where(e => e.IsActive && e.EventDate > now);

        return await ApplyFilters(events, query)
            .OrderBy(e => e.EventDate)
            .ThenBy(e => e.EventId)
            .Select(e => new EventSummaryDto
            {
                EventId = e.EventId,
                Title = e.Title,
                Location = e.Location,
                ImageUrl = e.ImageUrl,
                Category = e.Category,
                EventDate = e.EventDate,
                TicketPrice = e.TicketPrice,
                AvailableSeats = e.Seats.Count(s => !s.IsBooked)
            })
            .ToPagedResultAsync(query);
    }

    public async Task<EventDetailDto> GetEventByIdAsync(int eventId)
    {
        var eventDetail = await _context.Events
            .AsNoTracking()
            .Where(e => e.EventId == eventId && e.IsActive)
            .Select(e => new EventDetailDto
            {
                EventId = e.EventId,
                Title = e.Title,
                Description = e.Description,
                Location = e.Location,
                ImageUrl = e.ImageUrl,
                Category = e.Category,
                EventDate = e.EventDate,
                TicketPrice = e.TicketPrice,
                IsActive = e.IsActive,
                TotalRows = e.TotalRows,
                SeatsPerRow = e.SeatsPerRow,
                TotalSeats = e.Seats.Count(),
                AvailableSeats = e.Seats.Count(s => !s.IsBooked),
                CreatedAt = e.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (eventDetail == null)
        {
            throw new NotFoundException("Event not found.");
        }

        return eventDetail;
    }

    public async Task<List<SeatDto>> GetSeatsAsync(int eventId)
    {
        bool eventExists = await _context.Events.AnyAsync(e => e.EventId == eventId && e.IsActive);
        if (!eventExists)
        {
            throw new NotFoundException("Event not found.");
        }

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

    // search on title/location, category filter and an inclusive date range, shared by the public and admin lists
    internal static IQueryable<Event> ApplyFilters(IQueryable<Event> events, EventQueryParameters query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string pattern = FilterHelpers.ContainsPattern(query.Search);
            events = events.Where(e =>
                EF.Functions.ILike(e.Title, pattern) || EF.Functions.ILike(e.Location, pattern));
        }

        if (query.Category.HasValue)
        {
            EventCategory category = query.Category.Value;
            events = events.Where(e => e.Category == category);
        }

        if (query.StartDate.HasValue && query.EndDate.HasValue
            && FilterHelpers.ToUtcDate(query.StartDate.Value) > FilterHelpers.ToUtcDate(query.EndDate.Value))
        {
            throw new ValidationException("Start date must be before or equal to end date.");
        }

        if (query.StartDate.HasValue)
        {
            DateTime startDate = FilterHelpers.ToUtcDate(query.StartDate.Value);
            events = events.Where(e => e.EventDate >= startDate);
        }

        if (query.EndDate.HasValue)
        {
            // events before the start of the next day, so the whole end date is included
            DateTime dayAfterEndDate = FilterHelpers.ToUtcDate(query.EndDate.Value).AddDays(1);
            events = events.Where(e => e.EventDate < dayAfterEndDate);
        }

        return events;
    }
}
