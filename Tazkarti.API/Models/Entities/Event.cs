using Tazkarti.API.Models.Enums;

namespace Tazkarti.API.Models.Entities;

public class Event
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public EventCategory Category { get; set; }
    public DateTime EventDate { get; set; }
    public decimal TicketPrice { get; set; }
    public bool IsActive { get; set; } = true;
    public int TotalRows { get; set; }
    public int SeatsPerRow { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Seat> Seats { get; set; } = new List<Seat>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
