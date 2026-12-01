using Tazkarti.API.DTOs.Bookings;

namespace Tazkarti.API.Services.Interfaces;

public interface IBookingService
{
    Task<BookingResponseDto> CreateBookingAsync(int userId, CreateBookingDto dto);
    Task<BookingResponseDto> GetBookingByIdAsync(int bookingId, int userId, bool isAdmin);
    Task<BookingResponseDto> CancelBookingAsync(int bookingId, int userId, bool isAdmin);
}
