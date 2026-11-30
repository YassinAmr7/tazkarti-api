using Tazkarti.API.Models.Enums;

namespace Tazkarti.API.Models.Entities;

public class Booking
{
    public int BookingId { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;
    public DateTime BookingDate { get; set; } = DateTime.UtcNow;
    public decimal TotalPrice { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    public ICollection<BookingSeat> BookingSeats { get; set; } = new List<BookingSeat>();
}
