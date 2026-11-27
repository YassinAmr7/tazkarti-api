namespace Tazkarti.API.DTOs.Bookings;

public class BookingItemDto
{
    public int SeatId { get; set; }
    public string RowLabel { get; set; } = string.Empty;
    public int SeatNumber { get; set; }

    public string Label => $"{RowLabel}{SeatNumber}";
}
