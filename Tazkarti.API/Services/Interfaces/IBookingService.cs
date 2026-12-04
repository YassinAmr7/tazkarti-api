using Tazkarti.API.DTOs.Admin;
using Tazkarti.API.DTOs.Bookings;
using Tazkarti.API.DTOs.Common;

namespace Tazkarti.API.Services.Interfaces;

public interface IBookingService
{
    Task<PagedResult<BookingResponseDto>> GetMyBookingsAsync(int userId, BookingQueryParameters query);
    Task<PagedResult<AdminBookingDto>> GetAllBookingsAsync(AdminBookingQueryParameters query);
    Task<BookingResponseDto> CreateBookingAsync(int userId, CreateBookingDto dto);
    Task<BookingResponseDto> GetBookingByIdAsync(int bookingId, int userId, bool isAdmin);
    Task<BookingResponseDto> CancelBookingAsync(int bookingId, int userId, bool isAdmin);
}
