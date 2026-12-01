using Tazkarti.API.Models.Enums;

namespace Tazkarti.API.DTOs.Bookings;

public class BookingResponseDto
{
    public int BookingId { get; set; }
    public int EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public string EventLocation { get; set; } = string.Empty;
    public string? EventImageUrl { get; set; }
    public EventCategory EventCategory { get; set; }
    public DateTime EventDate { get; set; }
    public DateTime BookingDate { get; set; }
    public decimal TotalPrice { get; set; }
    public BookingStatus Status { get; set; }
    public List<BookingItemDto> Seats { get; set; } = [];
}
