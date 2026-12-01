using System.Data.Common;
using System.Linq.Expressions;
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

public class AdminEventService : IAdminEventService
{
    private readonly AppDbContext _context;

    public AdminEventService(AppDbContext context)
    {
        _context = context;
    }

    // one projection reused by every query below; EF translates it to SQL, counts included
    private static readonly Expression<Func<Event, AdminEventDto>> ToAdminEventDto = e => new AdminEventDto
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
        CreatedAt = e.CreatedAt,
        HasBookings = e.Bookings.Any(),
        ConfirmedBookings = e.Bookings.Count(b => b.Status == BookingStatus.Confirmed)
    };

    public async Task<PagedResult<AdminEventDto>> GetEventsAsync(AdminEventQueryParameters query)
    {
        var events = _context.Events.AsNoTracking();

        if (query.IsActive.HasValue)
        {
            bool isActive = query.IsActive.Value;
            events = events.Where(e => e.IsActive == isActive);
        }

        return await EventService.ApplyFilters(events, query)
            .OrderBy(e => e.EventDate)
            .ThenBy(e => e.EventId)
            .Select(ToAdminEventDto)
            .ToPagedResultAsync(query);
    }

    public async Task<AdminEventDto> GetEventByIdAsync(int eventId)
    {
        var adminEvent = await _context.Events
            .AsNoTracking()
            .Where(e => e.EventId == eventId)
            .Select(ToAdminEventDto)
            .FirstOrDefaultAsync();

        if (adminEvent == null)
        {
            throw new NotFoundException("Event not found.");
        }

        return adminEvent;
    }

    public async Task<AdminEventDto> CreateEventAsync(EventCreateDto dto)
    {
        DateTime eventDate = ToUtc(dto.EventDate);
        Validate(dto.Title, dto.Description, dto.Location, dto.TicketPrice,
                 dto.TotalRows, dto.SeatsPerRow, eventDate);
        EventCategory category = ValidateCategory(dto.Category);

        var newEvent = new Event
        {
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Location = dto.Location.Trim(),
            ImageUrl = NormalizeImageUrl(dto.ImageUrl),
            Category = category,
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
        EventCategory category = ValidateCategory(dto.Category);

        Event? existing = await _context.Events.FirstOrDefaultAsync(e => e.EventId == eventId);
        if (existing == null)
        {
            throw new NotFoundException("Event not found.");
        }

        bool layoutChanged = existing.TotalRows != dto.TotalRows
                          || existing.SeatsPerRow != dto.SeatsPerRow;

        if (layoutChanged)
        {
            bool hasBookings = await _context.Bookings.AnyAsync(b => b.EventId == eventId);
            if (hasBookings)
            {
                throw new ConflictException(
                    "The seat layout cannot be changed because this event already has bookings.");
            }
        }

        existing.Title = dto.Title.Trim();
        existing.Description = dto.Description.Trim();
        existing.Location = dto.Location.Trim();
        existing.ImageUrl = NormalizeImageUrl(dto.ImageUrl);
        existing.Category = category;
        existing.EventDate = eventDate;
        existing.TicketPrice = dto.TicketPrice;

        if (!layoutChanged)
        {
            await _context.SaveChangesAsync();
            return await GetEventByIdAsync(eventId);
        }

        // no bookings exist, so the seats can be replaced safely (all-or-nothing)
        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            await _context.Seats.Where(s => s.EventId == eventId).ExecuteDeleteAsync();
        }
        catch (DbException)
        {
            // a booking was made after the check above, so its seats can no longer be deleted
            throw new ConflictException(
                "The seat layout cannot be changed because this event already has bookings.");
        }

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
        Event? existing = await _context.Events.FirstOrDefaultAsync(e => e.EventId == eventId);
        if (existing == null)
        {
            throw new NotFoundException("Event not found.");
        }

        // existing bookings stay confirmed; the event is only hidden or shown
        existing.IsActive = dto.IsActive;
        await _context.SaveChangesAsync();

        return await GetEventByIdAsync(eventId);
    }

    private static List<Seat> GenerateSeats(int totalRows, int seatsPerRow)
    {
        var seats = new List<Seat>();

        for (int row = 0; row < totalRows; row++)
        {
            string rowLabel = ((char)('A' + row)).ToString();
            for (int number = 1; number <= seatsPerRow; number++)
            {
                seats.Add(new Seat { RowLabel = rowLabel, SeatNumber = number, IsBooked = false });
            }
        }

        return seats;
    }

    // the DTO attributes already check most of this; these checks protect the service if it is called directly
    private static void Validate(string title, string description, string location,
        decimal price, int totalRows, int seatsPerRow, DateTime eventDateUtc)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length < 3 || title.Trim().Length > 150)
        {
            throw new ValidationException("Title must be between 3 and 150 characters.");
        }
        if (description != null && description.Length > 1000)
        {
            throw new ValidationException("Description cannot exceed 1000 characters.");
        }
        if (string.IsNullOrWhiteSpace(location) || location.Trim().Length > 150)
        {
            throw new ValidationException("Location is required and cannot exceed 150 characters.");
        }
        if (price <= 0)
        {
            throw new ValidationException("Ticket price must be greater than 0.");
        }
        if (totalRows < 1 || totalRows > 26)
        {
            throw new ValidationException("Total rows must be between 1 and 26.");
        }
        if (seatsPerRow < 1 || seatsPerRow > 100)
        {
            throw new ValidationException("Seats per row must be between 1 and 100.");
        }
        if (eventDateUtc <= DateTime.UtcNow)
        {
            throw new ValidationException("Event date must be in the future.");
        }
    }

    // the category is required, and a number outside the 8 known values is rejected
    private static EventCategory ValidateCategory(EventCategory? category)
    {
        if (category == null || !Enum.IsDefined(category.Value))
        {
            throw new ValidationException("Category must be one of: " + string.Join(", ", Enum.GetNames<EventCategory>()) + ".");
        }

        return category.Value;
    }

    // an empty image url means "no image"; otherwise it must be a full http or https link
    private static string? NormalizeImageUrl(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return null;
        }

        string trimmed = imageUrl.Trim();

        bool isValidUrl = Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri)
                          && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        if (!isValidUrl)
        {
            throw new ValidationException("Image URL must be a full http or https link.");
        }

        return trimmed;
    }

    // npgsql only accepts UTC values for timestamptz columns
    private static DateTime ToUtc(DateTime value)
    {
        if (value.Kind == DateTimeKind.Utc)
        {
            return value;
        }
        if (value.Kind == DateTimeKind.Local)
        {
            return value.ToUniversalTime();
        }
        return DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }
}
