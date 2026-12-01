// Services/Implementations/AdminEventService.cs
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Tazkarti.API.Common;
using Tazkarti.API.Common.Exceptions;
using Tazkarti.API.Data;
using Tazkarti.API.DTOs.Admin;
using Tazkarti.API.DTOs.Common;
using Tazkarti.API.DTOs.Events;
using Tazkarti.API.Models.Entities;
using Tazkarti.API.Models.Enums;
using Tazkarti.API.Services.Interfaces;

namespace Tazkarti.API.Services.Implementations;

public class AdminEventService : IAdminEventService
{
    private readonly AppDbContext _context;

    public AdminEventService(AppDbContext context)
    {
        _context = context;
    }

    private static readonly Expression<Func<Event, AdminEventDto>> ToDto = e => new AdminEventDto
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
        CreatedAt = e.CreatedAt,
        HasBookings = e.Bookings.Any(),
        ConfirmedBookings = e.Bookings.Count(b => b.Status == BookingStatus.Confirmed)
    };

    public async Task<PagedResult<AdminEventDto>> GetEventsAsync(AdminEventQueryParameters query)
    {
        var events = _context.Events.AsNoTracking();

        if (query.IsActive.HasValue)
        {
            events = events.Where(e => e.IsActive == query.IsActive.Value);
        }

        return await EventService.ApplyFilters(events, query)
            .OrderBy(e => e.EventDate)
            .ThenBy(e => e.EventId)
            .Select(ToDto)
            .ToPagedResultAsync(query);
    }

    public async Task<AdminEventDto> GetEventByIdAsync(int eventId)
    {
        return await _context.Events
            .AsNoTracking()
            .Where(e => e.EventId == eventId)
            .Select(ToDto)
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("Event not found.");
    }

    public async Task<AdminEventDto> CreateEventAsync(EventCreateDto dto)
    {
        DateTime eventDate = ToUtc(dto.EventDate);
        Validate(dto.Title, dto.Description, dto.Location, dto.TicketPrice,
                 dto.TotalRows, dto.SeatsPerRow, eventDate);

        var newEvent = new Event
        {
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim() ?? string.Empty,
            Location = dto.Location.Trim(),
            EventDate = eventDate,
            TicketPrice = dto.TicketPrice,
            TotalRows = dto.TotalRows,
            SeatsPerRow = dto.SeatsPerRow,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        // seats are added to the event, so the event and all seats go in one SaveChanges
        foreach (Seat seat in GenerateSeats(dto.TotalRows, dto.SeatsPerRow))
        {
            newEvent.Seats.Add(seat);
        }

        _context.Events.Add(newEvent);
        await _context.SaveChangesAsync();

        return await GetEventByIdAsync(newEvent.EventId);
    }

    public async Task<AdminEventDto> UpdateEventAsync(int eventId, EventUpdateDto dto)
    {
        DateTime eventDate = ToUtc(dto.EventDate);
        Validate(dto.Title, dto.Description, dto.Location, dto.TicketPrice,
                 dto.TotalRows, dto.SeatsPerRow, eventDate);

        Event? existing = await _context.Events.FirstOrDefaultAsync(e => e.EventId == eventId)
            ?? throw new NotFoundException("Event not found.");

        bool layoutChanged = existing.TotalRows != dto.TotalRows
                          || existing.SeatsPerRow != dto.SeatsPerRow;

        bool hasBookings = false;
        if (layoutChanged)
        {
            hasBookings = await _context.Bookings.AnyAsync(b => b.EventId == eventId);
            if (hasBookings)
            {
                throw new ConflictException(
                    "The seat layout cannot be changed because this event already has bookings.");
            }
        }

        existing.Title = dto.Title.Trim();
        existing.Description = dto.Description?.Trim() ?? string.Empty;
        existing.Location = dto.Location.Trim();
        existing.EventDate = eventDate;
        existing.TicketPrice = dto.TicketPrice;

        if (!layoutChanged)
        {
            await _context.SaveChangesAsync();
            return await GetEventByIdAsync(eventId);
        }

        // no bookings exist, so the seats can be replaced safely (all-or-nothing)
        await using var transaction = await _context.Database.BeginTransactionAsync();

        await _context.Seats.Where(s => s.EventId == eventId).ExecuteDeleteAsync();

        existing.TotalRows = dto.TotalRows;
        existing.SeatsPerRow = dto.SeatsPerRow;

        foreach (Seat seat in GenerateSeats(dto.TotalRows, dto.SeatsPerRow))
        {
            seat.EventId = eventId;
            _context.Seats.Add(seat);
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return await GetEventByIdAsync(eventId);
    }

    public async Task<AdminEventDto> SetStatusAsync(int eventId, EventStatusUpdateDto dto)
    {
        Event existing = await _context.Events.FirstOrDefaultAsync(e => e.EventId == eventId)
            ?? throw new NotFoundException("Event not found.");

        // existing bookings stay confirmed; the event is only hidden or shown
        existing.IsActive = dto.IsActive;
        await _context.SaveChangesAsync();

        return await GetEventByIdAsync(eventId);
    }

    private static IEnumerable<Seat> GenerateSeats(int totalRows, int seatsPerRow)
    {
        for (int row = 0; row < totalRows; row++)
        {
            string rowLabel = ((char)('A' + row)).ToString();
            for (int number = 1; number <= seatsPerRow; number++)
            {
                yield return new Seat { RowLabel = rowLabel, SeatNumber = number, IsBooked = false };
            }
        }
    }

    private static void Validate(string title, string? description, string location,
        decimal price, int totalRows, int seatsPerRow, DateTime eventDateUtc)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length is < 3 or > 150)
            throw new ValidationException("Title must be between 3 and 150 characters.");
        if (description is { Length: > 1000 })
            throw new ValidationException("Description cannot exceed 1000 characters.");
        if (string.IsNullOrWhiteSpace(location) || location.Trim().Length > 150)
            throw new ValidationException("Location is required and cannot exceed 150 characters.");
        if (price <= 0)
            throw new ValidationException("Ticket price must be greater than 0.");
        if (totalRows is < 1 or > 26)
            throw new ValidationException("Total rows must be between 1 and 26.");
        if (seatsPerRow is < 1 or > 100)
            throw new ValidationException("Seats per row must be between 1 and 100.");
        if (eventDateUtc <= DateTime.UtcNow)
            throw new ValidationException("Event date must be in the future.");
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}