using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Tazkarti.API.Common;
using Tazkarti.API.Common.Exceptions;
using Tazkarti.API.Data;
using Tazkarti.API.DTOs.Admin;
using Tazkarti.API.DTOs.Bookings;
using Tazkarti.API.DTOs.Common;
using Tazkarti.API.Models.Entities;
using Tazkarti.API.Models.Enums;
using Tazkarti.API.Services.Interfaces;

namespace Tazkarti.API.Services.Implementations;

public class BookingService : IBookingService
{
    private readonly AppDbContext _context;
    private readonly ILogger<BookingService> _logger;

    public BookingService(AppDbContext context, ILogger<BookingService> logger)
    {
        _context = context;
        _logger = logger;
    }

    // shared with BE2 for GET /bookings/my and /admin/bookings
    internal static readonly Expression<Func<Booking, BookingResponseDto>> ToDto = b => new BookingResponseDto
    {
        BookingId = b.BookingId,
        EventId = b.EventId,
        EventTitle = b.Event.Title,
        EventLocation = b.Event.Location,
        EventImageUrl = b.Event.ImageUrl,
        EventCategory = b.Event.Category,
        EventDate = b.Event.EventDate,
        BookingDate = b.BookingDate,
        TotalPrice = b.TotalPrice,
        Status = b.Status,
        Seats = b.BookingSeats
            .OrderBy(bs => bs.Seat.RowLabel)
            .ThenBy(bs => bs.Seat.SeatNumber)
            .Select(bs => new BookingItemDto
            {
                SeatId = bs.SeatId,
                RowLabel = bs.Seat.RowLabel,
                SeatNumber = bs.Seat.SeatNumber
            })
            .ToList()
    };

    // the same booking fields as ToDto, plus who made the booking
    private static readonly Expression<Func<Booking, AdminBookingDto>> ToAdminDto = b => new AdminBookingDto
    {
        BookingId = b.BookingId,
        EventId = b.EventId,
        EventTitle = b.Event.Title,
        EventLocation = b.Event.Location,
        EventImageUrl = b.Event.ImageUrl,
        EventCategory = b.Event.Category,
        EventDate = b.Event.EventDate,
        BookingDate = b.BookingDate,
        TotalPrice = b.TotalPrice,
        Status = b.Status,
        Seats = b.BookingSeats
            .OrderBy(bs => bs.Seat.RowLabel)
            .ThenBy(bs => bs.Seat.SeatNumber)
            .Select(bs => new BookingItemDto
            {
                SeatId = bs.SeatId,
                RowLabel = bs.Seat.RowLabel,
                SeatNumber = bs.Seat.SeatNumber
            })
            .ToList(),
        UserId = b.UserId,
        ClientName = b.User.FullName,
        ClientEmail = b.User.Email
    };

    public async Task<PagedResult<AdminBookingDto>> GetAllBookingsAsync(AdminBookingQueryParameters query)
    {
        var bookings = _context.Bookings.AsNoTracking();

        if (query.EventId.HasValue)
        {
            int eventId = query.EventId.Value;
            bookings = bookings.Where(b => b.EventId == eventId);
        }

        if (query.Status.HasValue)
        {
            BookingStatus status = query.Status.Value;
            bookings = bookings.Where(b => b.Status == status);
        }

        // search matches the client's name or email
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string pattern = FilterHelpers.ContainsPattern(query.Search);
            bookings = bookings.Where(b =>
                EF.Functions.ILike(b.User.FullName, pattern) || EF.Functions.ILike(b.User.Email, pattern));
        }

        if (query.StartDate.HasValue && query.EndDate.HasValue
            && FilterHelpers.ToUtcDate(query.StartDate.Value) > FilterHelpers.ToUtcDate(query.EndDate.Value))
        {
            throw new ValidationException("Start date must be before or equal to end date.");
        }

        if (query.StartDate.HasValue)
        {
            DateTime startDate = FilterHelpers.ToUtcDate(query.StartDate.Value);
            bookings = bookings.Where(b => b.BookingDate >= startDate);
        }

        if (query.EndDate.HasValue)
        {
            // bookings before the start of the next day, so the whole end date is included
            DateTime dayAfterEndDate = FilterHelpers.ToUtcDate(query.EndDate.Value).AddDays(1);
            bookings = bookings.Where(b => b.BookingDate < dayAfterEndDate);
        }

        // newest first; the id keeps the order stable when two bookings share the same time
        return await bookings
            .OrderByDescending(b => b.BookingDate)
            .ThenByDescending(b => b.BookingId)
            .Select(ToAdminDto)
            .ToPagedResultAsync(query);
    }

    public async Task<PagedResult<BookingResponseDto>> GetMyBookingsAsync(int userId, BookingQueryParameters query)
    {
        var bookings = _context.Bookings
            .AsNoTracking()
            .Where(b => b.UserId == userId);

        if (query.Status.HasValue)
        {
            BookingStatus status = query.Status.Value;
            bookings = bookings.Where(b => b.Status == status);
        }

        // newest first; the id keeps the order stable when two bookings share the same time
        return await bookings
            .OrderByDescending(b => b.BookingDate)
            .ThenByDescending(b => b.BookingId)
            .Select(ToDto)
            .ToPagedResultAsync(query);
    }

    public async Task<BookingResponseDto> CreateBookingAsync(int userId, CreateBookingDto dto)
    {
        if (dto.SeatIds.Distinct().Count() != dto.SeatIds.Count)
        {
            throw new ValidationException("The same seat was selected more than once.");
        }

        Event? ev = await _context.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EventId == dto.EventId && e.IsActive);

        if (ev == null)
        {
            throw new NotFoundException("Event not found.");
        }

        if (ev.EventDate <= DateTime.UtcNow)
        {
            throw new ValidationException("This event has already started, so it can no longer be booked.");
        }

        // tracked on purpose: this loads each seat's xmin version for the concurrency check
        List<Seat> seats = await _context.Seats
            .Where(s => dto.SeatIds.Contains(s.SeatId))
            .ToListAsync();

        bool allSeatsBelongToEvent = seats.Count == dto.SeatIds.Count
                                     && seats.All(s => s.EventId == ev.EventId);
        if (!allSeatsBelongToEvent)
        {
            throw new ValidationException("One or more selected seats do not belong to this event.");
        }

        List<Seat> alreadyBooked = seats.Where(s => s.IsBooked).ToList();
        if (alreadyBooked.Count > 0)
        {
            _logger.LogWarning("Booking conflict: user {UserId}, event {EventId}, seats already booked: {Seats}",
                userId, ev.EventId, Labels(alreadyBooked));
            throw new ConflictException(
                "The following seat(s) are already booked: " + Labels(alreadyBooked) + ". Please re-select.");
        }

        var booking = new Booking
        {
            UserId = userId,
            EventId = ev.EventId,
            BookingDate = DateTime.UtcNow,
            TotalPrice = ev.TicketPrice * seats.Count,   // always calculated on the server
            Status = BookingStatus.Confirmed
        };

        foreach (Seat seat in seats)
        {
            seat.IsBooked = true;
            booking.BookingSeats.Add(new BookingSeat { Seat = seat });
        }

        _context.Bookings.Add(booking);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // another request changed one of these seats after we read it; nothing was saved
            _context.ChangeTracker.Clear();

            List<Seat> taken = await _context.Seats
                .AsNoTracking()
                .Where(s => dto.SeatIds.Contains(s.SeatId) && s.IsBooked)
                .ToListAsync();

            _logger.LogWarning("Booking race lost: user {UserId}, event {EventId}, seats: {Seats}",
                userId, ev.EventId, Labels(taken));

            if (taken.Count > 0)
            {
                throw new ConflictException(
                    "The following seat(s) are already booked: " + Labels(taken) + ". Please re-select.");
            }

            throw new ConflictException("The seats were changed by another request. Please re-select and try again.");
        }

        return await LoadDtoAsync(booking.BookingId);
    }

    public async Task<BookingResponseDto> GetBookingByIdAsync(int bookingId, int userId, bool isAdmin)
    {
        Booking? booking = await _context.Bookings
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.BookingId == bookingId);

        if (booking == null)
        {
            throw new NotFoundException("Booking not found.");
        }

        if (!isAdmin && booking.UserId != userId)
        {
            throw new ForbiddenException("You can only view your own bookings.");
        }

        return await LoadDtoAsync(bookingId);
    }

    public async Task<BookingResponseDto> CancelBookingAsync(int bookingId, int userId, bool isAdmin)
    {
        Booking? booking = await _context.Bookings
            .Include(b => b.Event)
            .Include(b => b.BookingSeats).ThenInclude(bs => bs.Seat)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId);

        if (booking == null)
        {
            throw new NotFoundException("Booking not found.");
        }

        if (!isAdmin && booking.UserId != userId)
        {
            throw new ForbiddenException("You can only cancel your own bookings.");
        }

        if (booking.Status == BookingStatus.Cancelled)
        {
            throw new ConflictException("This booking is already cancelled.");
        }

        if (booking.Event.EventDate <= DateTime.UtcNow)
        {
            throw new ValidationException("This booking cannot be cancelled because the event has already started.");
        }

        booking.Status = BookingStatus.Cancelled;
        foreach (BookingSeat bookingSeat in booking.BookingSeats)
        {
            bookingSeat.Seat.IsBooked = false;
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Cancel conflict on booking {BookingId} by user {UserId}", bookingId, userId);
            throw new ConflictException("The booking was changed by another request. Please refresh and try again.");
        }

        return await LoadDtoAsync(bookingId);
    }

    private async Task<BookingResponseDto> LoadDtoAsync(int bookingId)
    {
        return await _context.Bookings
            .AsNoTracking()
            .Where(b => b.BookingId == bookingId)
            .Select(ToDto)
            .FirstAsync();
    }

    // turns seats into "A1, A2, B5" for messages and logs
    private static string Labels(List<Seat> seats)
    {
        List<string> labels = seats
            .OrderBy(s => s.RowLabel)
            .ThenBy(s => s.SeatNumber)
            .Select(s => s.RowLabel + s.SeatNumber)
            .ToList();

        return string.Join(", ", labels);
    }
}
