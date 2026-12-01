// Services/Implementations/BookingService.cs
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Tazkarti.API.Common.Exceptions;
using Tazkarti.API.Data;
using Tazkarti.API.DTOs.Bookings;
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
                SeatNumber = bs.Seat.SeatNumber,
                
            })
            .ToList()
    };

    public async Task<BookingResponseDto> CreateBookingAsync(int userId, CreateBookingDto dto)
    {
        if (dto.SeatIds.Distinct().Count() != dto.SeatIds.Count)
            throw new ValidationException("The same seat was selected more than once.");

        var ev = await _context.Events
            .AsNoTracking()
            .Where(e => e.EventId == dto.EventId && e.IsActive)
            .Select(e => new { e.EventId, e.TicketPrice, e.EventDate })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("Event not found.");

        if (ev.EventDate <= DateTime.UtcNow)
            throw new ValidationException("This event has already started, so it can no longer be booked.");

        // tracked on purpose: this loads each seat's xmin version for the concurrency check
        List<Seat> seats = await _context.Seats
            .Where(s => dto.SeatIds.Contains(s.SeatId))
            .ToListAsync();

        if (seats.Count != dto.SeatIds.Count || seats.Any(s => s.EventId != ev.EventId))
            throw new ValidationException("One or more selected seats do not belong to this event.");

        var alreadyBooked = seats.Where(s => s.IsBooked).ToList();
        if (alreadyBooked.Count > 0)
        {
            _logger.LogWarning("Booking conflict: user {UserId}, event {EventId}, seats already booked: {Seats}",
                userId, ev.EventId, Labels(alreadyBooked));
            throw new ConflictException(
                $"The following seat(s) are already booked: {Labels(alreadyBooked)}. Please re-select.");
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

            var taken = await _context.Seats
                .AsNoTracking()
                .Where(s => dto.SeatIds.Contains(s.SeatId) && s.IsBooked)
                .OrderBy(s => s.RowLabel).ThenBy(s => s.SeatNumber)
                .ToListAsync();

            _logger.LogWarning("Booking race lost: user {UserId}, event {EventId}, seats: {Seats}",
                userId, ev.EventId, Labels(taken));

            throw new ConflictException(taken.Count > 0
                ? $"The following seat(s) are already booked: {Labels(taken)}. Please re-select."
                : "The seats were changed by another request. Please re-select and try again.");
        }

        return await LoadDtoAsync(booking.BookingId);
    }

    public async Task<BookingResponseDto> GetBookingByIdAsync(int bookingId, int userId, bool isAdmin)
    {
        int? ownerId = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.BookingId == bookingId)
            .Select(b => (int?)b.UserId)
            .FirstOrDefaultAsync();

        if (ownerId == null)
            throw new NotFoundException("Booking not found.");

        if (!isAdmin && ownerId != userId)
            throw new ForbiddenException("You can only view your own bookings.");

        return await LoadDtoAsync(bookingId);
    }

    public async Task<BookingResponseDto> CancelBookingAsync(int bookingId, int userId, bool isAdmin)
    {
        Booking booking = await _context.Bookings
            .Include(b => b.Event)
            .Include(b => b.BookingSeats).ThenInclude(bs => bs.Seat)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId)
            ?? throw new NotFoundException("Booking not found.");

        if (!isAdmin && booking.UserId != userId)
            throw new ForbiddenException("You can only cancel your own bookings.");

        if (booking.Status == BookingStatus.Cancelled)
            throw new ConflictException("This booking is already cancelled.");

        if (booking.Event.EventDate <= DateTime.UtcNow)
            throw new ValidationException("This booking cannot be cancelled because the event has already started.");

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

    private static string Labels(IEnumerable<Seat> seats) =>
        string.Join(", ", seats
            .OrderBy(s => s.RowLabel).ThenBy(s => s.SeatNumber)
            .Select(s => $"{s.RowLabel}{s.SeatNumber}"));
}