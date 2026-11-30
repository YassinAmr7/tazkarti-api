namespace Tazkarti.API.Models.Entities;

public class Seat
{
    public int SeatId { get; set; }
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;
    public string RowLabel { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public bool IsBooked { get; set; }

    // concurrency token, mapped to postgres xmin
    public uint Version { get; set; }

    public ICollection<BookingSeat> BookingSeats { get; set; } = new List<BookingSeat>();
}
